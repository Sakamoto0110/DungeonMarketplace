namespace DungeonMarketplace.Core;

public sealed record ExternalResourceKey(string Provider, string Ruleset, string Collection, string Index);
public sealed record ProductSnapshot(Guid ProductId, ExternalResourceKey Source, string Name, string Description, string RequestedLanguage, string? ServedLanguage, bool Approved, long PriceCredits, long Revision)
{
    private readonly IReadOnlyList<CatalogVariantSnapshot> _catalogVariants=Array.Empty<CatalogVariantSnapshot>();
    public IReadOnlyList<CatalogVariantSnapshot> CatalogVariants { get=>_catalogVariants; init=>_catalogVariants=Array.AsReadOnly(value.ToArray()); }
}
public interface ICatalogService
{
    Task<IReadOnlyList<ProductSnapshot>> GetProductsAsync(CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<CatalogMemberSnapshot>>> DiscoverCatalogAsync(Guid sessionId, CatalogQuery query, string requestedLanguage, CancellationToken cancellationToken = default);
    Task<Result<ProductSnapshot>> ImportAsync(CommandContext context, ExternalResourceKey resource, string requestedLanguage, CancellationToken cancellationToken = default);
    Task<Result<ProductSnapshot>> ApproveAsync(CommandContext context, Guid productId, CancellationToken cancellationToken = default);
    Task<Result<ProductSnapshot>> SetPriceAsync(CommandContext context, Guid productId, long priceCredits, long expectedRevision, CancellationToken cancellationToken = default);
}
public interface ICatalogSource
{
    Task<Result<ProductSnapshot>> FetchAsync(ExternalResourceKey resource, string requestedLanguage, CancellationToken cancellationToken = default);
}
