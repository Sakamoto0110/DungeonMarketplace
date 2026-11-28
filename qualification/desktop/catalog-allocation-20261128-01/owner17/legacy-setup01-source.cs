using System.Data.OleDb;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Persistence;

if (args.Length != 3 || args[0] is not ("setup-once" or "fence-readonly")) { Console.Error.WriteLine("Usage: LegacyProbe <setup-once|fence-readonly> <new-marked-fixture> <new-report.json>"); return 2; }
var directory = Path.GetFullPath(args[1]); var report = Path.GetFullPath(args[2]);
if (!Path.GetFileName(directory).StartsWith("functional-position-offer17-", StringComparison.Ordinal) || File.Exists(report)) return 2;
Directory.CreateDirectory(Path.GetDirectoryName(report)!);
var evidence = new List<object>();
var options = new JsonSerializerOptions { WriteIndented = true };
async Task Checkpoint(bool passed, object result)
    => await File.WriteAllTextAsync(report, JsonSerializer.Serialize(new { Passed = passed, Action = args[0], Directory = directory, Result = result, Steps = evidence, Modules = await Modules(), Scope = "Exact frozen16b PUBLIC consumer APIs only, NEW marked fixture only. Synthetic source/Unknown board are substitutions; ACE and local SQL are real. No old app, historical fixture, upgrade path or physical command." }, options));
T Success<T>(Result<T> result, string action)
{
    evidence.Add(new { Action = action, result.Code });
    if (result.Code != ResultCode.Succeeded || result.Value is null) throw new InvalidOperationException("Expected successful bounded setup stage.");
    return result.Value;
}
try
{
    if (args[0] == "setup-once")
    {
        if (Directory.Exists(directory) && Directory.EnumerateFileSystemEntries(directory).Any()) throw new IOException("Never replay setup on a populated fixture.");
        var config = await FreshDemoProvisioner.CreateAsync(directory);
        await File.WriteAllTextAsync(Path.Combine(directory, "functional-fixture.json"), JsonSerializer.Serialize(new { AuthorizedSyntheticDevelopment = true, OwnerPreparedInstallation = false, Scope = "Delivery17 isolated pre-feature Unknown/original-price qualification" }));
        var operation = new { Register = Guid.NewGuid(), Import = Guid.NewGuid(), Approve = Guid.NewGuid(), Price50 = Guid.NewGuid(), Allocate = Guid.NewGuid(), Replenish = Guid.NewGuid(), Purchase = Guid.NewGuid(), Price75 = Guid.NewGuid() };
        await File.WriteAllTextAsync(Path.Combine(directory, "setup-operation-plan.json"), JsonSerializer.Serialize(operation, options));
        var store = await AccessStore.OpenAsync(Path.Combine(directory, "marketplace.accdb"), config.TerminalId);
        var keys = await IdentityKeys.OpenAsync(Path.Combine(directory, "identity.dpapi"), store.CreatedNew);
        using var sql = new SqlEventSink(config.SqlConnection); var clock = new RealClock(); var board = new UnknownBoard();
        await using var market = new Marketplace(store, keys, clock, board, new SyntheticSource(), sql);
        await market.RecoverAsync(); await market.ProvisionDemoStaffAsync(); evidence.Add(new { Action = "Original zero-credit staff provisioning" });
        var admin = Success(await market.LoginAsync("neko-adm", "123456"), "Administrator authentication");
        var actor = Success(await market.LoginAsync("neko-op", "123456"), "Operator authentication");
        var password = "Qualification!" + Guid.NewGuid().ToString("N"); var credential = Encoding.UTF8.GetBytes(password);
        try { await File.WriteAllBytesAsync(Path.Combine(directory, "synthetic-account.dpapi"), ProtectedData.Protect(credential, null, DataProtectionScope.CurrentUser)); }
        finally { CryptographicOperations.ZeroMemory(credential); }
        var customer = Success(await market.RegisterAsync(operation.Register, "Synthetic position offer customer", "position-customer", "position-customer@example.test", password), "Public customer registration; original welcome1000 once"); password = "";
        CommandContext Context(Guid id, SessionSnapshot session, string reason) => new(id, session.SessionId, reason);
        var product = Success(await market.ImportAsync(Context(operation.Import, admin, "Synthetic pre-feature catalog import"), new("dnd5eapi", "2014", "equipment", "wave17-synthetic-rope"), "pt-BR"), "Import synthetic source using real SQL catalog");
        product = Success(await market.ApproveAsync(Context(operation.Approve, admin, "Synthetic pre-feature approval"), product.ProductId), "Original approval");
        product = Success(await market.SetPriceAsync(Context(operation.Price50, admin, "Synthetic original product price50"), product.ProductId, 50, product.Revision), "Original product price50");
        var slot = (await market.GetSlotsAsync()).Single(row => row.Kind == DispensingKind.Spring && row.Address == 0);
        slot = Success(await market.AllocateAsync(Context(operation.Allocate, admin, "Synthetic pre-feature S1 allocation"), slot.SlotId, product.ProductId, 10, slot.Revision), "Original zero-stock S1 allocation");
        slot = Success(await market.ReplenishAsync(Context(operation.Replenish, actor, "Synthetic pre-feature S1 one-unit replenishment"), slot.SlotId, product.ProductId, 1, null, slot.Revision), "Original one-unit S1 replenishment");
        var quote = Success(await market.QuoteAsync(customer.SessionId, slot.SlotId, 1), "Original quote50");
        var purchase = Success(await market.PurchaseAsync(Context(operation.Purchase, customer, "Synthetic pre-feature Unknown50 purchase"), quote), "Original single Unknown admission");
        if (board.Commands != 1 || purchase.Units.Count != 1 || purchase.Units[0].State != UnitState.Unknown || purchase.Units[0].UnitPriceCredits != 50 || purchase.HeldTotalCredits != 50 || purchase.PostedTotalCredits != 0) throw new InvalidOperationException("Unknown hold setup mismatch.");
        product = Success(await market.SetPriceAsync(Context(operation.Price75, admin, "Synthetic current global price75 after original Unknown50 hold"), product.ProductId, 75, product.Revision), "Current global price75; original hold50 unchanged");
        var sync = new SyncService(store, sql, clock); SyncSnapshot status = await sync.GetStatusAsync();
        for (var index = 0; index < 30 && (index == 0 || status.PendingCount > 0); index++) status = await sync.TickAsync();
        if (status.PendingCount != 0 || status.ConflictCount != 0) throw new InvalidOperationException("Base sync did not converge.");
        var finalPurchase = (await market.GetOwnHistoryAsync(customer.SessionId)).Single(row => row.PurchaseId == purchase.PurchaseId);
        var wallet = Success(await market.GetOwnAsync(customer.SessionId), "Original held wallet");
        await SaveExistingBatch(Path.Combine(directory, "marketplace.accdb"), Path.Combine(directory, "feature-base-receipt-batch.json"));
        await Checkpoint(true, new { config.TerminalId, config.DatabaseName, UserId = customer.UserId, Username = customer.Username, ProductId = product.ProductId, CurrentProductPrice = product.PriceCredits, SlotId = slot.SlotId, Purchase = finalPurchase, Wallet = wallet, SyntheticBoardCommands = board.Commands, Sync = status, SetupOperationIds = operation, ExpectedFeatureOffer = 75, ExpectedOriginalD10Charge = 50 });
    }
    else
    {
        var config = await FreshDemoProvisioner.LoadAsync(directory);
        var localRejected = false;
        try { await using var rejected = await AccessStore.OpenAsync(Path.Combine(directory, "marketplace.accdb"), config.TerminalId); }
        catch (InvalidOperationException) { localRejected = true; }
        using var sink = new SqlEventSink(config.SqlConnection);
        var batch = JsonSerializer.Deserialize<EventBatch>(await File.ReadAllTextAsync(Path.Combine(directory, "feature-base-receipt-batch.json")))!;
        var remote = await sink.ApplyAsync(batch);
        var passed = localRejected && remote.Code == ResultCode.UnsupportedConfiguration;
        await Checkpoint(passed, new { LocalFrozen16bOpenRejected = localRejected, Frozen16bRemoteResult = remote.Code, ReusedExistingReceiptBatch = batch.TransactionId, Scope = "Already-receipted base batch; no new event/data. Remote hash check occurs before receipt projection." });
        if (!passed) return 1;
    }
    return 0;
}
catch (Exception exception) { await Checkpoint(false, new { SafeError = exception.GetType().Name, Scope = "Preserve partial setup and operation plan. Do not replay or reset the fixture." }); return 1; }

static async Task<object[]> Modules()
{
    var result = new List<object>();
    foreach (var assembly in new[] { typeof(Marketplace).Assembly, typeof(SlotSnapshot).Assembly })
    { await using var stream = File.OpenRead(assembly.Location); result.Add(new { Path = assembly.Location, Sha256 = Convert.ToHexString(await SHA256.HashDataAsync(stream)), Mvid = assembly.ManifestModule.ModuleVersionId }); }
    return result.ToArray();
}
static async Task SaveExistingBatch(string path, string output)
{
    await using var connection = new OleDbConnection(new OleDbConnectionStringBuilder { Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = path }.ConnectionString); await connection.OpenAsync();
    using var query = new OleDbCommand("SELECT TOP 1 [TransactionId] FROM [OutboxRow] ORDER BY [EventSeq]", connection); var transaction = (string)(await query.ExecuteScalarAsync())!;
    using var group = new OleDbCommand("SELECT * FROM [OutboxRow] WHERE [TransactionId]=? ORDER BY [EventSeq]", connection); group.Parameters.AddWithValue("@p1", transaction);
    await using var reader = await group.ExecuteReaderAsync(); var events = new List<EventEnvelope>();
    while (await reader.ReadAsync())
    {
        string Text(string name) => reader.GetString(reader.GetOrdinal(name));
        events.Add(new(Guid.Parse(Text("EventId")), Guid.Parse(transaction), Text("TerminalId"), Text("StreamId"), Convert.ToInt64(reader["StreamVersion"]), Text("EventType"), DateTimeOffset.Parse(Text("OccurredUtc")), Text("OperationId") is { Length: > 0 } id ? Guid.Parse(id) : Guid.Empty, Convert.FromBase64String(Text("PayloadB64")), Text("PayloadHash")));
    }
    await File.WriteAllTextAsync(output, JsonSerializer.Serialize(new EventBatch(Guid.Parse(transaction), events)));
}
sealed class RealClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    public long Timestamp => Stopwatch.GetTimestamp();
    public TimeSpan GetElapsed(long timestamp) => Stopwatch.GetElapsedTime(timestamp);
    public Task DelayAsync(TimeSpan duration, CancellationToken token = default) => Task.Delay(duration, token);
}
sealed class UnknownBoard : IBoardAdapter
{
    public int Commands { get; private set; }
    public Task<BoardStatus> ProbeAsync(string board, CancellationToken token = default) => Task.FromResult(new BoardStatus(board, true, true, "SyntheticUnknown", 16, null));
    public Task<ActuationEvidence> ActuateOnceAsync(DispatchWorkItem work, CancellationToken token = default) { Commands++; return Task.FromResult(new ActuationEvidence(HardwareOutcome.Unknown, work.AttemptId, DateTimeOffset.UtcNow, [], "SyntheticUnknown")); }
}
sealed class SyntheticSource : ICatalogSource
{
    public Task<Result<ProductSnapshot>> FetchAsync(ExternalResourceKey resource, string language, CancellationToken token = default)
        => Task.FromResult(new Result<ProductSnapshot>(ResultCode.Succeeded, new(Guid.NewGuid(), resource, "Synthetic qualification rope • pre-feature", "Explicit substituted catalog record for delivery17 original-price/Unknown activation proof; not live API evidence.", language, language, false, 0, 1)));
}
