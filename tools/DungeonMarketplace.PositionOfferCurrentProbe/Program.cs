using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Data.OleDb;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;
using DungeonMarketplace.Persistence;

if (args.Length != 3 || args[0] is not ("resolve-original-once" or "stale-quote-once" or "replay-existing-purchase")) { Console.Error.WriteLine("Usage: CurrentProbe <resolve-original-once|stale-quote-once|replay-existing-purchase> <marked-position-offer17-fixture> <new-report.json>"); return 2; }
var directory = Path.GetFullPath(args[1]); var report = Path.GetFullPath(args[2]);
if (!Path.GetFileName(directory).StartsWith("functional-position-offer17-", StringComparison.Ordinal) || File.Exists(report)) return 2;
var marker = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(directory, "functional-fixture.json")));
if (!marker.RootElement.GetProperty("AuthorizedSyntheticDevelopment").GetBoolean() || marker.RootElement.GetProperty("OwnerPreparedInstallation").GetBoolean()) return 2;
Directory.CreateDirectory(Path.GetDirectoryName(report)!); var checks = new List<object>(); var commits = new List<StoreCommitObservation>(); var phase = "Open";
var operations = new { Witness = Guid.NewGuid(), Resolve = Guid.NewGuid(), Price55 = Guid.NewGuid(), Restore50 = Guid.NewGuid(), StaleAdmission = Guid.NewGuid() };
await File.WriteAllTextAsync(report + ".operation-plan.json", JsonSerializer.Serialize(operations));
void Check(string id, bool passed, object? actual = null) { checks.Add(new { Id = id, Passed = passed, Actual = actual }); if (!passed) throw new InvalidOperationException("Bounded assertion failed."); }
T Success<T>(string id, Result<T> result) { Check(id, result.Code == ResultCode.Succeeded && result.Value is not null, result.Code); return result.Value!; }
async Task Save(bool passed, object result)
    => await File.WriteAllTextAsync(report, JsonSerializer.Serialize(new { Passed = passed, Phase = phase, Directory = directory, Checks = checks, Result = result, Commits = commits, Operations = operations,
        Modules = await Modules(), Scope = "Current17 isolated public consumer service/provider supplement. Actual persisted authorization, local feature validation, original Unknown/hold and D10 services. Counting unavailable source and board are explicit substitutions; ACE/SQL sink are real. No app/MCP/native/hardware claim. Never replay this once-only command." }, new JsonSerializerOptions { WriteIndented = true }));
try
{
    var config = await FreshDemoProvisioner.LoadAsync(directory);
    var store = await AccessStore.OpenCurrentFreshAsync(Path.Combine(directory, "marketplace.accdb"), config.TerminalId);
    await PositionOfferFeature.ValidateReadyAsync(store, config);
    Check("activated-local-ready-with-zero-remote-ready-checks", store.PositionOffersEnabled && PositionOfferFeature.RemoteReadinessChecks == 0);
    await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => PositionOfferFeature.ActivateNewAsync(store, config)));
    Check("repeated-activated-ensure-needs-no-remote-check", PositionOfferFeature.RemoteReadinessChecks == 0);
    var source = new CountingSource(); var board = new NeverBoard(); var clock = new RealClock(); using var sink = new SqlEventSink(config.SqlConnection); var remoteCatalog = new CountingCatalog(sink);
    var keys = await IdentityKeys.OpenAsync(Path.Combine(directory, "identity.dpapi"), false); Check("paired-identity-key-available", keys.Available);
    await using var market = new Marketplace(store, keys, clock, board, source, remoteCatalog); store.CommitObserved = commits.Add;
    await market.RecoverAsync(); phase = "Authorization and refusal guards";
    var admin = Success("administrator-auth", await market.LoginAsync("neko-adm", "123456"));
    var op = Success("operator-auth", await market.LoginAsync("neko-op", "123456"));
    var secret = ProtectedData.Unprotect(await File.ReadAllBytesAsync(Path.Combine(directory, "synthetic-account.dpapi")), null, DataProtectionScope.CurrentUser);
    SessionSnapshot customer;
    try { customer = Success("customer-auth", await market.LoginAsync("position-customer", Encoding.UTF8.GetString(secret))); }
    finally { CryptographicOperations.ZeroMemory(secret); }
    var slots = await market.GetSlotsAsync(); var original = slots.Single(row => row.Kind == DispensingKind.Spring && row.Address == 0); var empty = slots.Single(row => row.Kind == DispensingKind.Spring && row.Address == 15);
    if (args[0] == "replay-existing-purchase")
    {
        phase = "Exact persisted original purchase binding replay";
        var bound = await ReadExistingPurchase(Path.Combine(directory, "marketplace.accdb"));
        var before = (await market.GetOwnHistoryAsync(customer.SessionId)).Single(purchase => purchase.PurchaseId == bound.PurchaseId);
        var walletBefore = Success("wallet-before-same-operation-replay", await market.GetOwnAsync(customer.SessionId)); var eventsBefore = commits.Sum(commit => commit.Events.Count);
        Check("original-existing-purchase-is-fulfilled150", before.RequestedQuantity == 3 && before.PostedTotalCredits == 150 && before.HeldTotalCredits == 0 && before.Units.All(unit => unit.State == UnitState.Fulfilled && unit.UnitPriceCredits == 50), before);
        var replayContext = new CommandContext(bound.OperationId, customer.SessionId, "Customer confirmed Spring quantity quote");
        var replayed = Success("same-persisted-operation-and-quote-replay", await market.PurchaseAsync(replayContext, bound.Quote));
        var walletAfter = Success("wallet-after-same-operation-replay", await market.GetOwnAsync(customer.SessionId));
        Check("replay-returns-original-purchase-only", replayed.PurchaseId == before.PurchaseId && replayed.PostedTotalCredits == 150 && replayed.RequestedQuantity == 3);
        Check("replay-does-not-change-wallet", walletBefore == walletAfter && walletAfter.PostedCredits == 800 && walletAfter.HeldCredits == 0, walletAfter);
        Check("replay-does-not-add-purchase", (await market.GetOwnHistoryAsync(customer.SessionId)).Count == 2);
        Check("replay-does-not-add-outbox-event", commits.Sum(commit => commit.Events.Count) == eventsBefore);
        Check("replay-never-dispatches-board", board.Commands == 0);
        var syncReplay = new SyncService(store, sink, clock); var statusReplay = await syncReplay.GetStatusAsync();
        for (var index = 0; index < 30 && (index == 0 || statusReplay.PendingCount > 0); index++) statusReplay = await syncReplay.TickAsync();
        Check("recovery-only-events-converged", statusReplay.PendingCount == 0 && statusReplay.ConflictCount == 0, statusReplay);
        await Save(true, new { ExistingPurchaseId = bound.PurchaseId, ExistingOperationId = bound.OperationId, OriginalQuote = bound.Quote, Replayed = replayed, Wallet = walletAfter, BoardCommands = board.Commands, Sync = statusReplay }); return 0;
    }
    if (args[0] == "stale-quote-once")
    {
        phase = "Position-price stale quote and explicit restore once";
        var s2 = slots.Single(row => row.Kind == DispensingKind.Spring && row.Address == 1);
        Check("ui-prepared-s2-stock3-price50", s2.ProductId is not null && s2.OnHand == 3 && s2.Held == 0 && !s2.HasUnknown && !s2.Busy && s2.UnitPriceCredits == 50, s2);
        var quote = Success("capture-original-s2-quote150", await market.QuoteAsync(customer.SessionId, s2.SlotId, 3));
        Check("original-three-times50-is150", quote.UnitPriceCredits == 50 && quote.TotalCredits == 150);
        var walletBefore = Success("wallet-before-stale-quote", await market.GetOwnAsync(customer.SessionId));
        var priceRequest = new AllocationRequest(s2.Kind, s2.Address, s2.ProductId, s2.Capacity, 55, s2.SlotId, s2.Revision);
        var changed = Success("explicit-position-price50-to55-with-stock", await market.SaveAllocationAsync(new(operations.Price55, admin.SessionId, "Isolated current17 position price50 to55 for stale quote proof"), priceRequest));
        Check("price-edit-keeps-three-units-no-hold", changed.UnitPriceCredits == 55 && changed.OnHand == 3 && changed.Held == 0 && changed.Revision == s2.Revision + 1, changed);
        var rejected = await market.PurchaseAsync(new(operations.StaleAdmission, customer.SessionId, "Isolated rejected stale position quote; no dispatch"), quote);
        Check("stale-acknowledged-price-rejected-before-admission", rejected.Code == ResultCode.QuoteChanged, rejected.Code);
        var fresh = Success("fresh-position-price-quote165", await market.QuoteAsync(customer.SessionId, s2.SlotId, 3));
        Check("future-quote-uses-position55", fresh.UnitPriceCredits == 55 && fresh.TotalCredits == 165);
        var restored = Success("explicit-approved-position-restore55-to50", await market.SaveAllocationAsync(new(operations.Restore50, admin.SessionId, "Explicit approved position price55 to50 restore before sole offline purchase"), priceRequest with { UnitPriceCredits = 50, ExpectedRevision = changed.Revision }));
        var walletAfter = Success("wallet-after-no-admission", await market.GetOwnAsync(customer.SessionId));
        Check("restore-retains-stock-and-wallet", restored.OnHand == 3 && restored.Held == 0 && restored.UnitPriceCredits == 50 && walletBefore == walletAfter && walletAfter.PostedCredits == 950, new { Position = restored, Wallet = walletAfter });
        Check("no-new-purchase-on-stale-quote", (await market.GetOwnHistoryAsync(customer.SessionId)).Count == 1);
        Check("no-board-send-on-stale-quote", board.Commands == 0);
        var syncPrice = new SyncService(store, sink, clock); var statusPrice = await syncPrice.GetStatusAsync();
        for (var index = 0; index < 30 && (index == 0 || statusPrice.PendingCount > 0); index++) statusPrice = await syncPrice.TickAsync();
        Check("real-sql-price-updates-converged", statusPrice.PendingCount == 0 && statusPrice.ConflictCount == 0, statusPrice);
        await Save(true, new { OriginalQuote = quote, Changed = changed, FreshQuote = fresh, Restored = restored, Wallet = walletAfter, Sync = statusPrice, BoardCommands = board.Commands }); return 0;
    }
    Check("backfilled-current-offer75-with-original-held50", original.UnitPriceCredits == 75 && original.OnHand == 1 && original.Held == 1 && original.HasUnknown, original);
    var product = (await market.GetProductsAsync()).Single();
    var untouchedWrites = commits.Count;
    foreach (var actor in new[] { customer, op, admin })
    {
        Check("api-discovery-denied-" + actor.Role, (await market.DiscoverCatalogAsync(actor.SessionId, new("equipment"), "pt-BR")).Code == ResultCode.Forbidden);
        Check("api-import-denied-" + actor.Role, (await market.ImportAsync(new(Guid.NewGuid(), actor.SessionId, "Denied API import probe"), product.Source, "pt-BR")).Code == ResultCode.Forbidden);
        Check("api-download-denied-" + actor.Role, (await market.RefreshCatalogAsync(actor.SessionId)).Code == ResultCode.Forbidden);
    }
    var valid = new AllocationRequest(DispensingKind.Spring, 15, product.ProductId, 10, 75, empty.SlotId, empty.Revision);
    foreach (var actor in new[] { customer, op }) Check("allocation-denied-" + actor.Role, (await market.SaveAllocationAsync(new(Guid.NewGuid(), actor.SessionId, "Denied allocation probe"), valid)).Code == ResultCode.Forbidden);
    Check("blank-configuration-rejected", (await market.SaveAllocationAsync(new(Guid.NewGuid(), admin.SessionId, "Blank position probe"), valid with { ProductId = null, UnitPriceCredits = 0 })).Code == ResultCode.Validation);
    Check("invalid-address-rejected", (await market.SaveAllocationAsync(new(Guid.NewGuid(), admin.SessionId, "Invalid physical address probe"), valid with { Address = 16 })).Code == ResultCode.Validation);
    Check("invalid-kind-rejected", (await market.SaveAllocationAsync(new(Guid.NewGuid(), admin.SessionId, "Invalid physical kind probe"), valid with { Kind = (DispensingKind)99 })).Code == ResultCode.Validation);
    Check("stale-position-rejected", (await market.SaveAllocationAsync(new(Guid.NewGuid(), admin.SessionId, "Stale allocation probe"), valid with { ExpectedRevision = empty.Revision - 1 })).Code == ResultCode.QuoteChanged);
    var held = new AllocationRequest(original.Kind, original.Address, original.ProductId, original.Capacity, 80, original.SlotId, original.Revision);
    Check("held-unknown-price-edit-rejected", (await market.SaveAllocationAsync(new(Guid.NewGuid(), admin.SessionId, "Held original terms price edit probe"), held)).Code == ResultCode.Busy);
    Check("old-stock-allocation-entry-rejected", (await market.AllocateAsync(new(Guid.NewGuid(), admin.SessionId, "Retired Stock allocation probe"), empty.SlotId, product.ProductId, 10, empty.Revision)).Code == ResultCode.UnsupportedConfiguration);
    Check("old-global-price-entry-rejected", (await market.SetPriceAsync(new(Guid.NewGuid(), admin.SessionId, "Retired global price probe"), product.ProductId, 99, product.Revision)).Code == ResultCode.UnsupportedConfiguration);
    Check("denials-performed-no-outbound-request", source.Discoveries == 0 && source.Fetches == 0 && remoteCatalog.Imports == 0 && remoteCatalog.Downloads == 0);
    Check("denials-performed-no-commit", commits.Count == untouchedWrites);
    phase = "Original D10 fulfillment once";
    var purchase = (await market.GetOwnHistoryAsync(customer.SessionId)).Single();
    Check("original-admitted-price-and-hold-remain50", purchase.Units.Count == 1 && purchase.Units[0].UnitPriceCredits == 50 && purchase.HeldTotalCredits == 50 && purchase.PostedTotalCredits == 0 && purchase.Units[0].State == UnitState.Unknown, purchase);
    var attempt = purchase.Units[0].AttemptId!.Value;
    var witness = Success("persist-specific-synthetic-witness", await market.RecordWitnessAsync(new(operations.Witness, admin.SessionId, "Specific isolated pre-feature attempt rotation witness after activation"), new(attempt, "RotationObserved", DateTimeOffset.UtcNow, "Specific synthetic contractual rotation witness for the isolated pre-feature attempt; no physical observation is claimed.")));
    var context = new CommandContext(operations.Resolve, admin.SessionId, "Isolated D10 fulfillment retains original50 while current position offer75"); var request = new ResolutionRequest(attempt, ResolutionOutcome.Fulfilled, [witness]);
    var resolution = Success("original-d10-fulfilled", await market.ResolveAsync(context, request));
    var beforeReplayEvents = commits.Sum(commit => commit.Events.Count); var replay = Success("same-d10-resolution-replay", await market.ResolveAsync(context, request));
    Check("same-resolution-not-reapplied", resolution.ResolutionId == replay.ResolutionId && commits.Sum(commit => commit.Events.Count) == beforeReplayEvents);
    var after = (await market.GetOwnHistoryAsync(customer.SessionId)).Single(); var wallet = Success("original-wallet-after-resolution", await market.GetOwnAsync(customer.SessionId)); var position = (await market.GetSlotsAsync()).Single(row => row.SlotId == original.SlotId);
    Check("d10-exact-original-charge50-not-current75", after.PostedTotalCredits == 50 && after.HeldTotalCredits == 0 && after.Units[0].UnitPriceCredits == 50 && wallet.PostedCredits == 950 && wallet.HeldCredits == 0 && position.UnitPriceCredits == 75 && position.OnHand == 0, new { Purchase = after, Wallet = wallet, Position = position });
    Check("no-board-dispatch-during-d10-or-guards", board.Commands == 0);
    phase = "Real SQL convergence"; var sync = new SyncService(store, sink, clock); var status = await sync.GetStatusAsync();
    for (var index = 0; index < 30 && (index == 0 || status.PendingCount > 0); index++) status = await sync.TickAsync();
    Check("real-sql-converged", status.PendingCount == 0 && status.ConflictCount == 0, status);
    await Save(true, new { Resolution = resolution, Purchase = after, Wallet = wallet, Position = position, Sync = status, SourceCounters = new { source.Discoveries, source.Fetches, remoteCatalog.Imports, remoteCatalog.Downloads }, BoardCommands = board.Commands, RemoteReadinessChecks = PositionOfferFeature.RemoteReadinessChecks });
    return 0;
}
catch (Exception exception) { await Save(false, new { SafeError = exception.GetType().Name, Scope = "Preserve all partial operations/evidence. No rerun/reset or new-ID witness/resolution is authorized by this failure." }); return 1; }

static async Task<object[]> Modules()
{
    var rows = new List<object>(); foreach (var assembly in new[] { typeof(Marketplace).Assembly, typeof(SlotSnapshot).Assembly })
    { await using var file = File.OpenRead(assembly.Location); rows.Add(new { Path = assembly.Location, Sha256 = Convert.ToHexString(await SHA256.HashDataAsync(file)), Mvid = assembly.ManifestModule.ModuleVersionId }); }
    return rows.ToArray();
}
static async Task<(Guid PurchaseId, Guid OperationId, QuoteSnapshot Quote)> ReadExistingPurchase(string path)
{
    var builder = new OleDbConnectionStringBuilder { Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = path }; builder["Mode"] = "Read";
    await using var connection = new OleDbConnection(builder.ConnectionString); await connection.OpenAsync();
    await using var command = new OleDbCommand("SELECT [PurchaseId],[OperationId],[QuoteId],[SlotId],[ProductId],[ExemplarId],[RequestedQuantity],[UnitPrice],[SlotRevision],[ProductRevision] FROM [PurchaseRow] WHERE [RequestedQuantity]=3", connection);
    await using var reader = await command.ExecuteReaderAsync();
    if (!await reader.ReadAsync()) throw new InvalidDataException("Original three-unit purchase is absent.");
    var purchase = Guid.Parse(reader.GetString(0)); var operation = Guid.Parse(reader.GetString(1)); var quantity = Convert.ToInt32(reader[6]); var price = checked((long)Convert.ToDecimal(reader[7])); var exemplar = reader.GetString(5);
    var quote = new QuoteSnapshot(Guid.Parse(reader.GetString(2)), Guid.Parse(reader.GetString(3)), Guid.Parse(reader.GetString(4)), exemplar.Length == 0 ? null : Guid.Parse(exemplar), quantity, price, checked(price * quantity), checked((long)Convert.ToDecimal(reader[8])), checked((long)Convert.ToDecimal(reader[9])));
    if (await reader.ReadAsync()) throw new InvalidDataException("Original three-unit purchase is ambiguous.");
    return (purchase, operation, quote);
}
sealed class RealClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow; public long Timestamp => Stopwatch.GetTimestamp();
    public TimeSpan GetElapsed(long value) => Stopwatch.GetElapsedTime(value); public Task DelayAsync(TimeSpan value, CancellationToken token = default) => Task.Delay(value, token);
}
sealed class NeverBoard : IBoardAdapter
{
    public int Commands { get; private set; }
    public Task<BoardStatus> ProbeAsync(string id, CancellationToken token = default) => Task.FromResult(new BoardStatus(id, false, false, "Explicit no-actuation qualification substitute", 0, null));
    public Task<ActuationEvidence> ActuateOnceAsync(DispatchWorkItem work, CancellationToken token = default) { Commands++; throw new InvalidOperationException("No board dispatch admitted in this probe."); }
}
sealed class CountingSource : ICatalogSource, ICatalogDiscoverySource
{
    public int Discoveries, Fetches;
    public Task<Result<ProductSnapshot>> FetchAsync(ExternalResourceKey key, string language, CancellationToken token = default) { Fetches++; return Task.FromResult(new Result<ProductSnapshot>(ResultCode.RemoteUnavailable, null)); }
    public Task<Result<IReadOnlyList<CatalogMemberSnapshot>>> GetMembersAsync(CatalogQuery query, string language, CancellationToken token = default) { Discoveries++; return Task.FromResult(new Result<IReadOnlyList<CatalogMemberSnapshot>>(ResultCode.RemoteUnavailable, null)); }
}
sealed class CountingCatalog(SqlEventSink sink) : IRemoteCatalogStore
{
    public int Imports, Downloads;
    public Task<Result<ProductSnapshot>> ImportAsync(ProductSnapshot product, CancellationToken token = default) { Imports++; return sink.ImportAsync(product, token); }
    public Task<Result<IReadOnlyList<ProductSnapshot>>> DownloadAsync(CancellationToken token = default) { Downloads++; return sink.DownloadAsync(token); }
}
