using System.Data.Common;
using System.Data.OleDb;
using System.Text.Json;
using System.Security.Cryptography;
using DungeonMarketplace.Persistence;
using Microsoft.Data.SqlClient;
using NekoLib.Pipes;
using NekoLib.Watchdog;

if (args.Length == 3 && args[0] == "watchdog-status")
{
    if (File.Exists(args[2])) return 2;
    var timer = System.Diagnostics.Stopwatch.StartNew();
    try
    {
        var pipe = WatchdogController.ResolvePipeNameForTarget(Path.GetFullPath(args[1]));
        var client = new PipeClient(new PipeClientOptions { PipeName = pipe, ConnectTimeout = TimeSpan.FromSeconds(2), RequestTimeout = TimeSpan.FromSeconds(2), MaxMessageBytes = 128 * 1024 });
        var ping = await client.SendAsync(WatchdogCommands.Ping); var status = await client.SendAsync(WatchdogCommands.Status);
        await File.WriteAllTextAsync(args[2], JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow, ObserverPid = Environment.ProcessId, ElapsedMs = timer.ElapsedMilliseconds, PingOk = ping.Ok, StatusOk = status.Ok, Status = status.Data, Scope = "Separate headless consumer probe; documented read-only Watchdog Ping/Status only" }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("WATCHDOG_READ_ONLY_STATUS_WRITTEN"); return ping.Ok && status.Ok ? 0 : 1;
    }
    catch (Exception exception) { await File.WriteAllTextAsync(args[2], JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow, ObserverPid = Environment.ProcessId, Passed = false, SafeError = exception.GetType().Name, ElapsedMs = timer.ElapsedMilliseconds })); Console.WriteLine(exception.GetType().Name); return 1; }
}

if (args.Length >= 4 && args[0] == "scan-runtime")
{
    var destination = args[^1]; if (File.Exists(destination)) return 2;
    var plaintext = ProtectedData.Unprotect(await File.ReadAllBytesAsync(args[1]), null, DataProtectionScope.CurrentUser);
    string[] seeds;
    try { seeds = JsonSerializer.Deserialize<string[]>(plaintext)!; } finally { CryptographicOperations.ZeroMemory(plaintext); }
    var leaks = new List<string>(); var dumps = new List<string>(); var scanned = 0; var redactedFiles = new List<string>();
    foreach (var directory in args.Skip(2).SkipLast(1)) foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
    {
        var extension = Path.GetExtension(file).ToLowerInvariant(); if (extension == ".dmp") dumps.Add(file);
        if (extension is not (".json" or ".jsonl" or ".log" or ".txt" or ".htm" or ".html" or ".stderr" or ".stdout")) continue;
        var text = await File.ReadAllTextAsync(file); scanned++;
        if (seeds.Any(seed => text.Contains(seed, StringComparison.OrdinalIgnoreCase))) leaks.Add(file);
        if (text.Contains("[REDACTED]", StringComparison.Ordinal)) redactedFiles.Add(file);
    }
    await File.WriteAllTextAsync(destination, JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow, Passed = leaks.Count == 0 && dumps.Count == 0, SeedCount = seeds.Length, FilesScanned = scanned, Leaks = leaks, NativeDumps = dumps, RedactionObservedIn = redactedFiles, Scope = "Random synthetic seed values decrypted only in memory; values not printed or persisted here; runtime text roots only" }, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine(leaks.Count == 0 && dumps.Count == 0 ? "RUNTIME_REDACTION_SCAN_PASS" : "RUNTIME_REDACTION_SCAN_FAIL"); return leaks.Count == 0 && dumps.Count == 0 ? 0 : 1;
}
var offerSnapshot = args.Length == 3 && args[2] is "offers" or "offers-base";
var activatedOfferSnapshot = offerSnapshot && args[2] == "offers";
var stockSnapshot = args.Length == 3 && args[2] == "stock" || offerSnapshot;
var accountSnapshot = stockSnapshot || args.Length == 3 && args[2] == "accounts";
var catalogSnapshot = accountSnapshot || args.Length == 3 && args[2] == "catalog";
if ((args.Length != 2 && !catalogSnapshot) || File.Exists(args[1])) return 2;
try
{
    var directory = Path.GetFullPath(args[0]);
    if (!Path.GetFileName(directory).StartsWith("functional-", StringComparison.Ordinal) || !File.Exists(Path.Combine(directory, "functional-fixture.json"))) return 3;
    var config = await FreshDemoProvisioner.LoadAsync(directory);
    var queries = new Dictionary<string, string>
    {
        ["AccountRow"] = "UserId,PersonalName,Username,Role,Enabled,CreatedUtc",
        ["LedgerRow"] = "EntryId,UserId,Amount,Kind,EffectKey,OriginalChargeId,OperationId,UnitId,PostedUtc",
        ["SlotRow"] = "SlotId,Label,OnHand,Enabled,Revision,BusyUntilUtc",
        ["HoldRow"] = "UnitId,UserId,SlotId,Credits,Quantity,Status",
        ["PurchaseRow"] = "PurchaseId,UserId,SlotId,OperationId,RequestedQuantity,UnitPrice,State,CreatedUtc,UpdatedUtc",
        ["UnitRow"] = "UnitId,PurchaseId,UnitIndex,AttemptId,State,UnitPrice",
        ["AttemptRow"] = "AttemptId,UnitId,BoardId,Address,DurationMs,StartedUtc,Outcome,ReasonCode,ObservedUtc",
        ["OutboxRow"] = "EventId,TransactionId,StreamId,StreamVersion,EventType,OperationId,PayloadHash,State,Attempts",
        ["MovementRow"] = "MovementId,SlotId,Delta,EffectKey,UnitId,OperationId",
        ["ResolutionRow"] = "ResolutionId,AttemptId,Outcome,ActorId,ResolvedUtc"
        ,["AuditRow"] = "AuditId,Kind,ActorId,ActorRole,OperationId,Reason,SubjectId,OccurredUtc"
        ,["OperationRow"] = "OperationKey,ResultId,Kind"
    };
    if (accountSnapshot) queries["LedgerRow"] += ",ActorId";
    if (stockSnapshot)
    {
        queries["MovementRow"] += ",ProductId,ExemplarId,ActorId,Reason,OccurredUtc";
        queries["SlotRow"] += ",Kind,BoardId,Address,ProductId,ExemplarId,Capacity,PendingDisable,LastDurationMs";
    }
    if (catalogSnapshot)
    {
        queries["ProductRow"] = "ProductId,SourceKey,Provider,Ruleset,Collection,ResourceIndex,Name,Approved,Price,Revision,MasterRevision";
        queries["ExemplarRow"] = "ExemplarId,ProductId,Name,Category,HitPoints,AttributesJson,Trait";
    }
    if (offerSnapshot)
    {
        queries["SchemaRow"] = "SchemaId,Version,IdentityKeyVersion,TerminalId,SchemaHash";
        queries["PriceRow"] = "PriceId,ProductId,Price,ActorId,EffectiveUtc";
        queries["EvidenceRow"] = "EvidenceId,AttemptId,EventKind,WitnessId,WitnessRole,ObservedUtc,Summary,Reference,Hash";
        if (activatedOfferSnapshot)
        {
            queries["SlotOfferRow"] = "SlotId,ProductId,UnitPrice,Revision";
            queries["CurrentFreshFeatureRow"] = "FeatureKey,Version,DdlHash,RemoteDigest,BindingHash,AppliedUtc";
        }
    }
    var local = new Dictionary<string, object>();
    var featureMetadata = new Dictionary<string, object>();
    var accessBuilder = new OleDbConnectionStringBuilder { Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = Path.Combine(directory, "marketplace.accdb") };
    accessBuilder["Mode"] = "Read";
    await using (var access = new OleDbConnection(accessBuilder.ConnectionString))
    {
        await access.OpenAsync();
        foreach (var query in queries) local[query.Key] = await Read(access, "SELECT " + query.Value + " FROM [" + query.Key + "]");
        if (offerSnapshot)
        {
            foreach (var table in new[] { "CurrentFreshFeatureRow", "SlotOfferRow" })
            {
                var columns = access.GetSchema("Columns", [null, null, table, null]);
                featureMetadata["AccessColumns:" + table] = columns.Rows.Cast<System.Data.DataRow>().Select(row => new[] { "COLUMN_NAME", "ORDINAL_POSITION", "DATA_TYPE", "CHARACTER_MAXIMUM_LENGTH", "NUMERIC_PRECISION", "NUMERIC_SCALE", "IS_NULLABLE" }.Where(name => columns.Columns.Contains(name)).ToDictionary(name => name, name => row[name] == DBNull.Value ? null : row[name])).ToArray();
                var indexes = access.GetSchema("Indexes", [null, null, null, null, table]);
                featureMetadata["AccessIndexes:" + table] = indexes.Rows.Cast<System.Data.DataRow>().Select(row => new[] { "INDEX_NAME", "PRIMARY_KEY", "UNIQUE", "COLUMN_NAME", "ORDINAL_POSITION" }.Where(name => indexes.Columns.Contains(name)).ToDictionary(name => name, name => row[name] == DBNull.Value ? null : row[name])).ToArray();
            }
        }
    }
    var remote = new Dictionary<string, object>();
    await using (var sql = new SqlConnection(config.SqlConnection))
    {
        await sql.OpenAsync();
        foreach (var table in new[] { "DmpInbox", "DmpLedgerRow", "DmpMovementRow", "DmpPurchaseRow", "DmpUnitRow", "DmpHoldRow", "DmpSlotRow" })
            remote[table] = await Read(sql, "SELECT " + (table == "DmpInbox" ? "TerminalId,EventId,TransactionId,StreamId,StreamVersion,PayloadHash,EventType" : "*") + " FROM [" + table + "]");
        if (accountSnapshot)
        {
            remote["DmpAccountProjectionRow"] = await Read(sql, "SELECT TerminalId,UserId,PersonalName,Username,Role,Enabled,CreatedUtc FROM DmpAccountProjectionRow");
            remote["DmpAuditRow"] = await Read(sql, "SELECT * FROM DmpAuditRow");
        }
        if (catalogSnapshot)
        {
            remote["DmpProductRow"] = await Read(sql, "SELECT TerminalId,ProductId,SourceKey,Provider,Ruleset,Collection,ResourceIndex,Name,Approved,Price,Revision,MasterRevision FROM DmpProductRow");
            remote["DmpCatalogMaster"] = await Read(sql, "SELECT ProductId,SourceKey,Provider,Ruleset,Collection,ResourceIndex,Name FROM DmpCatalogMaster");
            remote["DmpExemplarRow"] = await Read(sql, "SELECT * FROM DmpExemplarRow");
        }
        if (offerSnapshot)
        {
            remote["DmpSchema"] = await Read(sql, "SELECT Marker,Version,SchemaHash FROM DmpSchema");
            featureMetadata["SqlColumns"] = await Read(sql, "SELECT t.name AS TableName,c.name AS ColumnName,c.column_id AS Ordinal,y.name AS TypeName,c.max_length AS MaxLength,c.precision AS NumericPrecision,c.scale AS NumericScale,c.is_nullable AS Nullable FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id JOIN sys.types y ON y.user_type_id=c.user_type_id WHERE t.name IN(N'DmpCurrentFreshFeature',N'DmpSlotOfferRow') ORDER BY t.name,c.column_id");
            if (activatedOfferSnapshot)
            {
                remote["DmpSlotOfferRow"] = await Read(sql, "SELECT * FROM DmpSlotOfferRow");
                remote["DmpCurrentFreshFeature"] = await Read(sql, "SELECT FeatureKey,Version,DdlHash,AppliedUtc FROM DmpCurrentFreshFeature");
            }
        }
    }
    await File.WriteAllTextAsync(args[1], JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow, config.TerminalId, config.DatabaseName, Local = local, Remote = remote, FeatureMetadata = featureMetadata, Scope = "External SELECT-only actual ACE/SQL snapshot and bounded feature metadata; no AccessStore open, recovery, commands or credentials/email/verifiers selected" }, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine("READ_ONLY_SNAPSHOT_WRITTEN"); return 0;
}
catch (Exception exception) { Console.WriteLine(exception.GetType().Name); return 1; }

static async Task<object> Read(DbConnection connection, string statement)
{
    try
    {
        using var command = connection.CreateCommand(); command.CommandText = statement; command.CommandTimeout = 5;
        await using var reader = await command.ExecuteReaderAsync(); var rows = new List<Dictionary<string, object?>>();
        while (await reader.ReadAsync()) { var row = new Dictionary<string, object?>(); for (var field = 0; field < reader.FieldCount; field++) row[reader.GetName(field)] = reader.IsDBNull(field) ? null : reader.GetValue(field); rows.Add(row); }
        return rows;
    }
    catch (Exception exception) { return new { ReadFailed = true, Type = exception.GetType().Name }; }
}
