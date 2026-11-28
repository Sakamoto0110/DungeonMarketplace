using System.Data.Common;
using System.Data.OleDb;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DungeonMarketplace.Persistence;
using Microsoft.Data.SqlClient;

// Separate, exact-path SELECT observer. It is never a normal application endpoint.
const string Normal = @"C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\installation-20261125-01";
const string OutputRoot = @"C:\Users\Nekovih\dev\DungeonMarketplace\qualification\desktop\catalog-allocation-20261128-01\normal-observer17\private-exports";
const string Terminal = "DMP-FRESH-71aba2f594d34a9f";
const string Database = "DungeonMarketplace_FreshDemo_71aba2f594d34a9f";
const string ConfigurationHash = "33A99035A8CF84C7E32E4EEBC94BE808327684EC0C3EF38EAFB7EE2D0A2BF9A4";
const string BaseAccess = "3d2a113c7ec7e22d5d702d8c27cddf957a0e26bc0c0f216059bb7acfe4f9cb7d";
const string BaseSql = "a4ec50a9a0634737f36d312ae9e99f41fadcecd2321bb863eb2de4e205169e24";
const string ActiveAccess = "0ba28b00cde1ab949348cf419532cf2f3b0b1f41b1eefc5da980b0b97095c11e";
const string ActiveSql = "9f1fa457982d517a85b28342e512bbb731f7569837791b23ce7bda9fcbc8f274";

Environment.SetEnvironmentVariable("NEKOLIB_SQLSERVER_PASSWORD", null);
Environment.SetEnvironmentVariable("SQLCMDPASSWORD", null);
if (args.Length != 2 || args[0] is not ("base-before" or "active-after") || !Regex.IsMatch(args[1], "^[A-Za-z0-9_-]{1,64}$"))
{ Console.Error.WriteLine("Usage: NormalObserver17 <base-before|active-after> <new-private-report-basename>. No path or SQL arguments are accepted."); return 2; }
var active = args[0] == "active-after";
var output = Path.Combine(OutputRoot, args[1] + ".json");
if (File.Exists(output)) { Console.Error.WriteLine("Preserve the existing private export."); return 2; }
var stage = "DeploymentBinding";
var modules = new List<object>();
try
{
    foreach (var (name, expected) in new[] {
        ("DungeonMarketplace.Core", "6C77CD9248384348C71116DC156FC1855B0B05F2D6D2B5C16AAB835146F60DE1"),
        ("DungeonMarketplace.Persistence", "A306E86FB85EF1CF244ADAE9480F32376D1FB7094C76895D143C82A34FC30FD5") })
    {
        var assembly = Assembly.Load(new AssemblyName(name));
        var location = Path.GetFullPath(assembly.Location);
        if (!string.Equals(location, Path.Combine(AppContext.BaseDirectory, name + ".dll"), StringComparison.OrdinalIgnoreCase) || Hash(location) != expected) throw new InvalidDataException();
        modules.Add(new { Path = location, Sha256 = expected, LoadedModuleVersionId = assembly.ManifestModule.ModuleVersionId, AssemblyVersion = assembly.GetName().Version?.ToString() });
    }
    stage = "ExactNormalPath";
    NoReparsePath(Normal); NoReparsePath(OutputRoot);
    var configPath = Path.Combine(Normal, "fresh-demo.dpapi");
    NoReparsePath(configPath); NoReparsePath(Path.Combine(Normal, "marketplace.accdb"));
    if (Hash(configPath) != ConfigurationHash) throw new InvalidDataException();
    stage = "ProtectedConfigurationBinding";
    // Only these four public Persistence member references are used: LoadAsync and three getters.
    var config = await FreshDemoProvisioner.LoadAsync(Normal);
    if (config.TerminalId != Terminal || config.DatabaseName != Database) throw new InvalidDataException();
    var sqlBinding = new SqlConnectionStringBuilder(config.SqlConnection);
    if (sqlBinding.DataSource != "127.0.0.1,1433" || sqlBinding.InitialCatalog != Database || sqlBinding.UserID != "dmp_demo_71aba2f594d34a9f"
        || sqlBinding.IntegratedSecurity || string.IsNullOrEmpty(sqlBinding.Password) || sqlBinding.Pooling
        || !sqlBinding.TrustServerCertificate || sqlBinding.Encrypt.ToString() is not ("True" or "Mandatory") || sqlBinding.ApplicationName != "DungeonMarketplace Fresh Demo") throw new InvalidDataException();
    stage = "ExclusiveReadProtocol";
    var writerPath = Path.Combine(Normal, "marketplace.accdb.writer.lock"); NoReparsePath(writerPath);
    // Retain the existing consumer's writer-lock file exclusively for the whole sequential export.
    // Open-existing/read only: this observer never creates a data/lock file or writes its contents.
    using var writerLease = new FileStream(writerPath, FileMode.Open, FileAccess.Read, FileShare.None);
    using (var probe = new FileStream(Path.Combine(Normal, "marketplace.accdb"), FileMode.Open, FileAccess.Read, FileShare.None)) { }

    // Copied fixed field lists from the frozen offers reader; credentials/email/verifiers excluded.
    var queries = new Dictionary<string, string>
    {
        ["AccountRow"] = "UserId,PersonalName,Username,Role,Enabled,CreatedUtc",
        ["LedgerRow"] = "EntryId,UserId,Amount,Kind,EffectKey,OriginalChargeId,OperationId,UnitId,PostedUtc,ActorId",
        ["SlotRow"] = "SlotId,Label,OnHand,Enabled,Revision,BusyUntilUtc,Kind,BoardId,Address,ProductId,ExemplarId,Capacity,PendingDisable,LastDurationMs",
        ["HoldRow"] = "UnitId,UserId,SlotId,Credits,Quantity,Status",
        ["PurchaseRow"] = "PurchaseId,UserId,SlotId,OperationId,RequestedQuantity,UnitPrice,State,CreatedUtc,UpdatedUtc",
        ["UnitRow"] = "UnitId,PurchaseId,UnitIndex,AttemptId,State,UnitPrice",
        ["AttemptRow"] = "AttemptId,UnitId,BoardId,Address,DurationMs,StartedUtc,Outcome,ReasonCode,ObservedUtc",
        ["OutboxRow"] = "EventId,TransactionId,StreamId,StreamVersion,EventType,OperationId,PayloadHash,State,Attempts",
        ["MovementRow"] = "MovementId,SlotId,Delta,EffectKey,UnitId,OperationId,ProductId,ExemplarId,ActorId,Reason,OccurredUtc",
        ["ResolutionRow"] = "ResolutionId,AttemptId,Outcome,ActorId,ResolvedUtc",
        ["AuditRow"] = "AuditId,Kind,ActorId,ActorRole,OperationId,Reason,SubjectId,OccurredUtc",
        ["OperationRow"] = "OperationKey,ResultId,Kind",
        ["ProductRow"] = "ProductId,SourceKey,Provider,Ruleset,Collection,ResourceIndex,Name,Approved,Price,Revision,MasterRevision",
        ["ExemplarRow"] = "ExemplarId,ProductId,Name,Category,HitPoints,AttributesJson,Trait",
        ["SchemaRow"] = "SchemaId,Version,IdentityKeyVersion,TerminalId,SchemaHash",
        ["PriceRow"] = "PriceId,ProductId,Price,ActorId,EffectiveUtc",
        ["EvidenceRow"] = "EvidenceId,AttemptId,EventKind,WitnessId,WitnessRole,ObservedUtc,Summary,Reference,Hash"
    };
    var local = new Dictionary<string, List<Dictionary<string, object?>>>();
    var remote = new Dictionary<string, List<Dictionary<string, object?>>>();
    var featureMetadata = new Dictionary<string, object>();
    stage = "AccessReadOnlySelect";
    var accessBinding = new OleDbConnectionStringBuilder { Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = Path.Combine(Normal, "marketplace.accdb") };
    accessBinding["Mode"] = "Read";
    await using (var access = new OleDbConnection(accessBinding.ConnectionString))
    {
        await access.OpenAsync();
        foreach (var query in queries) local[query.Key] = await Read(access, "SELECT " + query.Value + " FROM [" + query.Key + "]");
        var schema = local["SchemaRow"];
        if (schema.Count != 1 || Text(schema[0], "Version") != "2" || Text(schema[0], "TerminalId") != Terminal || Text(schema[0], "SchemaHash") != (active ? ActiveAccess : BaseAccess)) throw new InvalidDataException();
        var tableNames = access.GetSchema("Tables").Rows.Cast<System.Data.DataRow>().Select(row => row["TABLE_NAME"].ToString()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var table in new[] { "CurrentFreshFeatureRow", "SlotOfferRow" })
        {
            var present = tableNames.Contains(table); featureMetadata["AccessPresent:" + table] = present;
            if (active && !present) throw new InvalidDataException();
            local[table] = present ? await Read(access, "SELECT " + (table == "SlotOfferRow" ? "SlotId,ProductId,UnitPrice,Revision" : "FeatureKey,Version,DdlHash,RemoteDigest,BindingHash,AppliedUtc") + " FROM [" + table + "]") : [];
            if (!active && local[table].Count != 0) throw new InvalidDataException();
            if (present)
            {
                var columns = access.GetSchema("Columns", [null, null, table, null]);
                featureMetadata["AccessColumns:" + table] = columns.Rows.Cast<System.Data.DataRow>().Select(row => new[] { "COLUMN_NAME", "ORDINAL_POSITION", "DATA_TYPE", "CHARACTER_MAXIMUM_LENGTH", "NUMERIC_PRECISION", "NUMERIC_SCALE", "IS_NULLABLE" }.Where(columns.Columns.Contains).ToDictionary(name => name, name => row[name] == DBNull.Value ? null : row[name])).ToArray();
                var indexes = access.GetSchema("Indexes", [null, null, null, null, table]);
                featureMetadata["AccessIndexes:" + table] = indexes.Rows.Cast<System.Data.DataRow>().Select(row => new[] { "INDEX_NAME", "PRIMARY_KEY", "UNIQUE", "COLUMN_NAME", "ORDINAL_POSITION" }.Where(indexes.Columns.Contains).ToDictionary(name => name, name => row[name] == DBNull.Value ? null : row[name])).ToArray();
            }
        }
    }
    stage = "SqlFixedSelect";
    await using (var sql = new SqlConnection(config.SqlConnection))
    {
        await sql.OpenAsync();
        foreach (var table in new[] { "DmpInbox", "DmpLedgerRow", "DmpMovementRow", "DmpPurchaseRow", "DmpUnitRow", "DmpHoldRow", "DmpSlotRow" })
            remote[table] = await Read(sql, "SELECT " + (table == "DmpInbox" ? "TerminalId,EventId,TransactionId,StreamId,StreamVersion,PayloadHash,EventType" : "*") + " FROM [" + table + "]");
        remote["DmpAccountProjectionRow"] = await Read(sql, "SELECT TerminalId,UserId,PersonalName,Username,Role,Enabled,CreatedUtc FROM DmpAccountProjectionRow");
        remote["DmpAuditRow"] = await Read(sql, "SELECT * FROM DmpAuditRow");
        remote["DmpProductRow"] = await Read(sql, "SELECT TerminalId,ProductId,SourceKey,Provider,Ruleset,Collection,ResourceIndex,Name,Approved,Price,Revision,MasterRevision FROM DmpProductRow");
        remote["DmpCatalogMaster"] = await Read(sql, "SELECT ProductId,SourceKey,Provider,Ruleset,Collection,ResourceIndex,Name FROM DmpCatalogMaster");
        remote["DmpExemplarRow"] = await Read(sql, "SELECT * FROM DmpExemplarRow");
        remote["DmpSchema"] = await Read(sql, "SELECT Marker,Version,SchemaHash FROM DmpSchema");
        if (remote["DmpSchema"].Count != 1 || Text(remote["DmpSchema"][0], "Version") != "2" || Text(remote["DmpSchema"][0], "Marker") != "DungeonMarketplace.CoreData.v2" || Text(remote["DmpSchema"][0], "SchemaHash") != (active ? ActiveSql : BaseSql)) throw new InvalidDataException();
        var names = await Read(sql, "SELECT name FROM sys.tables WHERE name IN(N'DmpCurrentFreshFeature',N'DmpSlotOfferRow')");
        featureMetadata["SqlPresentTables"] = names;
        featureMetadata["SqlColumns"] = await Read(sql, "SELECT t.name AS TableName,c.name AS ColumnName,c.column_id AS Ordinal,y.name AS TypeName,c.max_length AS MaxLength,c.precision AS NumericPrecision,c.scale AS NumericScale,c.is_nullable AS Nullable FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id JOIN sys.types y ON y.user_type_id=c.user_type_id WHERE t.name IN(N'DmpCurrentFreshFeature',N'DmpSlotOfferRow') ORDER BY t.name,c.column_id");
        foreach (var table in new[] { "DmpCurrentFreshFeature", "DmpSlotOfferRow" })
        {
            var present = names.Any(row => Text(row, "name") == table);
            if (active && !present) throw new InvalidDataException();
            remote[table] = present ? await Read(sql, "SELECT " + (table == "DmpSlotOfferRow" ? "*" : "FeatureKey,Version,DdlHash,AppliedUtc") + " FROM [" + table + "]") : [];
            if (!active && remote[table].Count != 0) throw new InvalidDataException();
        }
    }
    if (active)
    {
        if (local["CurrentFreshFeatureRow"].Count != 1 || remote["DmpCurrentFreshFeature"].Count != 1) throw new InvalidDataException();
        var localMarker = local["CurrentFreshFeatureRow"][0]; var remoteMarker = remote["DmpCurrentFreshFeature"][0];
        var expectedBinding = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Terminal + "|" + Database + "|127.0.0.1,1433"))).ToLowerInvariant();
        if (Text(localMarker, "FeatureKey") != "PositionOffers.v1" || Text(localMarker, "Version") != "1"
            || Text(localMarker, "DdlHash") != "cc6a249b080524078d79d8b0532b7f4836168973963362560270e7aa5ca9f381"
            || Text(localMarker, "RemoteDigest") != ActiveSql || Text(localMarker, "BindingHash") != expectedBinding
            || Text(remoteMarker, "FeatureKey") != "PositionOffers.v1" || Text(remoteMarker, "Version") != "1"
            || Text(remoteMarker, "DdlHash") != "634f6be5d7aa4366c484d25bd6c652d3f9fcbba16eaed7a0a6a49fc96f858418") throw new InvalidDataException();
    }
    stage = "PrivateExport";
    Directory.CreateDirectory(OutputRoot);
    await using var target = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    await JsonSerializer.SerializeAsync(target, new { Passed = true, Utc = DateTimeOffset.UtcNow, Mode = args[0], TerminalId = Terminal, DatabaseName = Database, ManagedAssemblies = modules,
        Local = local, Remote = remote, FeatureMetadata = featureMetadata, ExclusiveWriterLockHeld = true, AccessExclusiveReadProbePassed = true,
        Scope = "Exact prepared-normal path/config/terminal/SQL binding, fixed SELECT-only observer. No AccessStore, recovery, commands, DDL, feature activation, arbitrary SQL/path, credentials/email/verifiers. Private coordinator export; not a user output." }, new JsonSerializerOptions { WriteIndented = true });
    Console.WriteLine("PREPARED_NORMAL_SELECT_EXPORT_WRITTEN"); return 0;
}
catch (Exception exception)
{
    try { NoReparsePath(OutputRoot); }
    catch { Console.Error.WriteLine("NORMAL_OBSERVER_REFUSED_PrivateOutputPath"); return 1; }
    Directory.CreateDirectory(OutputRoot);
    if (!File.Exists(output))
    {
        await using var failure = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await JsonSerializer.SerializeAsync(failure, new { Passed = false, Stage = stage, SafeError = exception.GetType().Name, ManagedAssemblies = modules, Scope = "No raw exception/configuration/credential output. An incomplete export is not preservation acceptance." }, new JsonSerializerOptions { WriteIndented = true });
    }
    Console.Error.WriteLine("NORMAL_OBSERVER_REFUSED_" + stage); return 1;
}

static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
static string? Text(Dictionary<string, object?> row, string key) => row[key]?.ToString();
static void NoReparsePath(string path)
{
    FileSystemInfo? item = File.Exists(path) ? new FileInfo(path) : new DirectoryInfo(path);
    while (item is not null)
    {
        if (item.Exists && (item.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException();
        item = item is FileInfo file ? file.Directory : ((DirectoryInfo)item).Parent;
    }
}
static async Task<List<Dictionary<string, object?>>> Read(DbConnection connection, string statement)
{
    using var command = connection.CreateCommand(); command.CommandText = statement; command.CommandTimeout = 5;
    await using var reader = await command.ExecuteReaderAsync(); var rows = new List<Dictionary<string, object?>>();
    while (await reader.ReadAsync()) { var row = new Dictionary<string, object?>(); for (var field = 0; field < reader.FieldCount; field++) row[reader.GetName(field)] = reader.IsDBNull(field) ? null : reader.GetValue(field); rows.Add(row); }
    return rows;
}
