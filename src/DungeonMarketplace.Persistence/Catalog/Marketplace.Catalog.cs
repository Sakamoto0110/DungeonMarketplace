using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace : IInventoryService, ICatalogService
{
    private static ProductSnapshot ProductSnapshotOf(ProductRow row) => new(GuidOf(row.ProductId), new ExternalResourceKey(row.Provider, row.Ruleset, row.Collection, row.ResourceIndex),
        row.Name, row.Description, row.RequestedLanguage, string.IsNullOrEmpty(row.ServedLanguage) ? null : row.ServedLanguage, row.Approved == 1, checked((long)row.Price), checked((long)row.Revision));
    private static string SourceKey(ExternalResourceKey resource)
    {
        Require(resource.Provider == "dnd5eapi" && resource.Ruleset == "2014" && new[] { "equipment", "magic-items", "monsters", "spells" }.Contains(resource.Collection)
            && resource.Index.Length is > 0 and <= 100 && resource.Index.All(character => char.IsAsciiLetterOrDigit(character) || character == '-'));
        return string.Join('|', resource.Provider, resource.Ruleset, resource.Collection, resource.Index);
    }
    public async Task<IReadOnlyList<ProductSnapshot>> GetProductsAsync(CancellationToken cancellationToken = default)
        => await _store.ReadAsync<IReadOnlyList<ProductSnapshot>>(async tx =>
        {var products=new List<ProductSnapshot>();foreach(var row in await tx.AllAsync<ProductRow>())products.Add(await CatalogRows.EnrichAsync(tx,ProductSnapshotOf(row)));return products.AsReadOnly();}, cancellationToken);
    public Task<Result<IReadOnlyList<CatalogMemberSnapshot>>> DiscoverCatalogAsync(Guid sessionId, CatalogQuery query, string requestedLanguage, CancellationToken cancellationToken = default)
        => ResultAsync(async () =>
        {
            // Authorize the persisted actor before any network request, including direct service callers.
            await _store.ReadAsync(tx => AuthorizeAsync(tx, sessionId, Role.Superuser), cancellationToken);
            Require(requestedLanguage.Length is > 0 and <= 20);
            Require(_source is ICatalogDiscoverySource, ResultCode.UnsupportedConfiguration);
            var discovered = await ((ICatalogDiscoverySource)_source).GetMembersAsync(query, requestedLanguage, cancellationToken);
            Require(discovered.Code == ResultCode.Succeeded && discovered.Value is not null, discovered.Code);
            // An expired/revoked actor cannot receive privileged results after the outbound wait.
            await _store.ReadAsync(tx => AuthorizeAsync(tx, sessionId, Role.Superuser), cancellationToken);
            return discovered.Value!;
        });
    public Task<Result<ProductSnapshot>> ImportAsync(CommandContext context, ExternalResourceKey resource, string requestedLanguage, CancellationToken cancellationToken = default)
        => ResultAsync(async () =>
        {
            ValidateContext(context); var sourceKey = SourceKey(resource); Require(requestedLanguage.Length is > 0 and <= 20);
            Require(!_store.IsDegraded,ResultCode.LocalStoreUnavailable);
            var actorId=await _store.ReadAsync(async tx=>(await AuthorizeAsync(tx,context.SessionId,Role.Superuser)).UserId,cancellationToken);
            var hash = Hashing.Text(actorId+"|"+sourceKey + "|" + requestedLanguage);
            var cached = await _store.ReadAsync(async tx =>
            {
                await AuthorizeAsync(tx, context.SessionId, Role.Superuser);
                var replay = await OperationAsync(tx, "import:" + Id(context.OperationId), hash);
                return replay is null ? null : await CatalogRows.EnrichAsync(tx,ProductSnapshotOf((await tx.ByIdAsync<ProductRow>("ProductId",replay.ResultId))!));
            }, cancellationToken);
            if (cached is not null) return cached;
            var source = await _source.FetchAsync(resource, requestedLanguage, cancellationToken);
            Require(source.Code == ResultCode.Succeeded && source.Value is not null, source.Code);
            Require(SourceKey(source.Value!.Source) == sourceKey && source.Value.Name.Length is > 0 and <= 150 && source.Value.Description.Length <= 100000);
            await _store.ReadAsync(tx => AuthorizeAsync(tx, context.SessionId, Role.Superuser), cancellationToken);
            var imported = await _remoteCatalog.ImportAsync(source.Value, cancellationToken);
            Require(imported.Code == ResultCode.Succeeded && imported.Value is not null, imported.Code);
            var prepared=await PrepareCatalogAsync(imported.Value!,cancellationToken);
            return await _store.WriteAsync("Import", context.OperationId, _clock.UtcNow, async tx =>
            {
                await AuthorizeAsync(tx, context.SessionId, Role.Superuser);
                var replay = await OperationAsync(tx, "import:" + Id(context.OperationId), hash);
                if (replay is not null) return await CatalogRows.EnrichAsync(tx,ProductSnapshotOf((await tx.ByIdAsync<ProductRow>("ProductId", replay.ResultId))!));
                var commit=new CatalogCommit(context,CatalogAction.CacheImport,prepared,0,0);
                var row = await CacheProductAsync(tx, commit.Product);
                await RememberAsync(tx, "import:" + Id(context.OperationId), hash, row.ProductId, "Import"); tx.Reason = context.Reason;
                return await CatalogRows.EnrichAsync(tx,ProductSnapshotOf(row));
            }, cancellationToken);
        });

    private static async Task<ProductRow> CacheProductAsync(AccessTransaction tx, ProductSnapshot imported)
    {
        Require(imported.Name.Length is >0 and <=150 && imported.Description.Length<=100000 && imported.Revision>0);
        var sourceKey = SourceKey(imported.Source);
        CatalogRows.Validate(imported);
        var row = (await tx.QueryAsync<ProductRow>("SELECT * FROM [ProductRow] WHERE [SourceKey]=@p1", sourceKey)).SingleOrDefault();
        if(row is not null)
        {
            Require(row.ProductId==Id(imported.ProductId),ResultCode.Conflict);
            if(row.MasterRevision>=imported.Revision)
            {
                // Availability is local: a newly verified/repaired content-addressed file can
                // activate without inventing a newer source revision or changing retail price.
                if(row.MasterRevision==imported.Revision)await CatalogRows.SaveAsync(tx,imported);
                return row;
            }
        }
        var added = row is null;
        row ??= new ProductRow { ProductId = Id(imported.ProductId), SourceKey = sourceKey, Provider = imported.Source.Provider, Ruleset = imported.Source.Ruleset,
            Collection = imported.Source.Collection, ResourceIndex = imported.Source.Index };
        var oldRevision = row.Revision;
        row.Name = imported.Name; row.Description = imported.Description; row.RequestedLanguage = imported.RequestedLanguage; row.ServedLanguage = imported.ServedLanguage ?? "";
        row.MasterRevision = imported.Revision; row.Revision++;
        if (added) await tx.InsertAsync(row); else await tx.UpdateVersionedAsync(row, "ProductId", oldRevision);
        await CatalogRows.SaveAsync(tx,imported);
        tx.Touch("product", row.ProductId, "CatalogCached"); return row;
    }
    public Task<Result<int>> RefreshCatalogAsync(Guid sessionId, CancellationToken cancellationToken = default)
        => ResultAsync(async () =>
        {
            await _store.ReadAsync(tx => AuthorizeAsync(tx, sessionId, Role.Superuser), cancellationToken);
            var remote = await _remoteCatalog.DownloadAsync(cancellationToken); Require(remote.Code == ResultCode.Succeeded && remote.Value is not null, remote.Code);
            var prepared=new List<ProductSnapshot>();foreach(var product in remote.Value!)prepared.Add(await PrepareCatalogAsync(product,cancellationToken));
            return await _store.WriteAsync("CatalogDownload", Guid.NewGuid(), _clock.UtcNow, async tx =>
            {
                await AuthorizeAsync(tx, sessionId, Role.Superuser); foreach (var product in prepared) await CacheProductAsync(tx, product); return prepared.Count;
            }, cancellationToken);
        });
    private async Task<ProductSnapshot> PrepareCatalogAsync(ProductSnapshot product,CancellationToken token)
    {
        CatalogRows.Validate(product);var variants=new List<CatalogVariantSnapshot>();
        foreach(var variant in product.CatalogVariants)
        {
            var image=_assets is null?variant.Image.Status==CatalogImageStatus.Verified?variant.Image with{Status=CatalogImageStatus.Invalid,CacheKey=""}:variant.Image:await _assets.EnsureLocalAsync(variant.Image,token);
            variants.Add(new CatalogVariantSnapshot(variant.RequestedLanguage,variant.ServedLanguage,variant.Name,variant.Description,variant.SourceUrl,variant.ContentSha256,variant.SourceRevision,variant.FetchedUtc,image,variant.AttributionStatus,variant.AttributionNotice,variant.Attributes));
        }
        return product with{CatalogVariants=variants.AsReadOnly()};
    }
    public Task<Result<ProductSnapshot>> ApproveAsync(CommandContext context, Guid productId, CancellationToken cancellationToken = default)
        => ChangeProductAsync(context, productId, null, null, cancellationToken);
    public Task<Result<ProductSnapshot>> SetPriceAsync(CommandContext context, Guid productId, long priceCredits, long expectedRevision, CancellationToken cancellationToken = default)
        => ChangeProductAsync(context, productId, priceCredits, expectedRevision, cancellationToken);
    private Task<Result<ProductSnapshot>> ChangeProductAsync(CommandContext context, Guid productId, long? price, long? expected, CancellationToken token)
        => ResultAsync(() => _store.WriteAsync(price is null ? "Approve" : "SetPrice", context.OperationId, _clock.UtcNow, async tx =>
        {
            var actor = await AuthorizeAsync(tx, context.SessionId, Role.Administrator); ValidateContext(context);
            Require(price is null || !_store.PositionOffersEnabled, ResultCode.UnsupportedConfiguration);
            var hash = Hashing.Text(JsonSerializer.Serialize(new { Actor = actor.UserId, productId, price, expected, context.Reason }));
            var replay = await OperationAsync(tx, "catalog:" + Id(context.OperationId), hash);
            var row = await tx.ByIdAsync<ProductRow>("ProductId", Id(productId)); Require(row is not null);
            if (replay is not null) return ProductSnapshotOf(row!);
            var commit=new CatalogCommit(context,price is null?CatalogAction.Approve:CatalogAction.SetPrice,ProductSnapshotOf(row),price??0,expected??checked((long)row.Revision));
            if (price is not null) Require(price > 0 && row!.Revision == expected, row!.Revision != expected ? ResultCode.QuoteChanged : ResultCode.Validation);
            var revision = row!.Revision; row.Revision++;
            if (price is null) row.Approved = 1;
            else
            {
                row.Price = commit.PriceCredits;
                await tx.InsertAsync(new PriceRow { PriceId = Id(Guid.NewGuid()), ProductId = row.ProductId, Price = price.Value, ActorId = actor.UserId, EffectiveUtc = Time.Format(_clock.UtcNow) });
            }
            await tx.UpdateVersionedAsync(row, "ProductId", revision); await RememberAsync(tx, "catalog:" + Id(context.OperationId), hash, row.ProductId, "Catalog");
            tx.Reason = context.Reason; tx.Touch("product", row.ProductId, price is null ? "ProductApproved" : "PriceChanged"); return ProductSnapshotOf(row);
        }, token));

}
