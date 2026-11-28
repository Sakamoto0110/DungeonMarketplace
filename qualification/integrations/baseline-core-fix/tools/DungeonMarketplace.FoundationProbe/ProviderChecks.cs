using System.Data;
using System.Data.OleDb;
using System.Runtime.InteropServices;
using Microsoft.Data.SqlClient;
using NekoLib.Data.Connection;
using NekoLib.Data.Gateway;
using NekoLib.Data.Query;

namespace DungeonMarketplace.FoundationProbe;

internal static class ProviderChecks
{
    public static async Task<int> RunAsync(string outputDirectory, string fixtureDirectory)
    {
        if (Directory.Exists(outputDirectory) && Directory.EnumerateFileSystemEntries(outputDirectory).Any())
            throw new InvalidOperationException("Provider qualification directory must be new or empty; previous evidence was preserved.");
        Directory.CreateDirectory(fixtureDirectory);
        var results = new List<object>();
        var passed = true;
        foreach (var name in new[] { "Access", "SqlServer" })
        {
            var stage = "Start";
            try
            {
                results.Add(name == "Access" ? await AccessAsync(fixtureDirectory, value => stage = value) : await SqlServerAsync(fixtureDirectory));
            }
            catch (Exception exception)
            {
                passed = false;
                results.Add(new { Provider = name, Passed = false, SafeError = exception.GetType().Name,
                    exception.HResult, Stage = stage, SafeParameter = exception is ArgumentException argument ? argument.ParamName : null,
                    SqlErrorNumber = exception is SqlException sql ? sql.Number : (int?)null });
            }
        }
        var report = new { TestId = "T01-REAL-PROVIDERS", Utc = DateTimeOffset.UtcNow,
            Pid = Environment.ProcessId, Runtime = RuntimeInformation.FrameworkDescription,
            ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(), Environment.Is64BitProcess,
            Headless = true, Results = results, Passed = passed,
            Scope = "Provider primitives only; no business-schema, money or hardware acceptance" };
        await Program.WriteAsync(Path.Combine(outputDirectory, "providers.json"), report);
        Console.WriteLine($"T01 provider checks: {(passed ? "PASS" : "FAIL")}; headless x64.");
        return passed ? 0 : 1;
    }

    private static async Task<object> AccessAsync(string fixtureDirectory, Action<string> stage)
    {
        stage("Build ACE connection configuration");
        var path = Path.Combine(Path.GetFullPath(fixtureDirectory), "foundation-" + Guid.NewGuid().ToString("N") + ".accdb");
        var connectionString = new OleDbConnectionStringBuilder
        {
            Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = path
        }.ConnectionString;
        stage("Resolve ADOX Catalog");
        var type = Type.GetTypeFromProgID("ADOX.Catalog") ?? throw new InvalidOperationException("ADOX registration unavailable.");
        object? catalog = null;
        object? activeConnection = null;
        try
        {
            catalog = Activator.CreateInstance(type)!;
            stage("Create disposable Access file through ADOX");
            dynamic creator = catalog;
            creator.Create(connectionString);
            activeConnection = creator.ActiveConnection;
            ((dynamic)activeConnection).Close();
        }
        finally
        {
            if (activeConnection is not null && Marshal.IsComObject(activeConnection)) Marshal.FinalReleaseComObject(activeConnection);
            if (catalog is not null && Marshal.IsComObject(catalog)) Marshal.FinalReleaseComObject(catalog);
        }
        stage("Create NekoLib.Data ACE gateway");
        using var context = new QueryExecutionContext(new DbConnectionAbstractFactory<OleDbConnection>(connectionString), new AccessQueryTranslator());
        var gateway = new DatabaseGateway(context);
        stage("Create FoundationProbe fixture table");
        await gateway.Insert("CREATE TABLE [FoundationProbe] ([ProbeKey] TEXT(40) NOT NULL, [LeftValue] INTEGER NOT NULL, [RightValue] INTEGER NOT NULL, CONSTRAINT [PK_FoundationProbe] PRIMARY KEY ([ProbeKey]))", null);
        stage("Exercise gateway commit/rollback/parameters/uniqueness");
        var checks = await ExerciseGatewayAsync(gateway, "committed", "rolledback");
        // Reopen independently after all gateway transaction scopes have been disposed.
        stage("Independent ACE reopen");
        using var reopened = new OleDbConnection(connectionString);
        reopened.Open();
        using var read = new OleDbCommand("SELECT [LeftValue], [RightValue] FROM [FoundationProbe] WHERE [ProbeKey] = ?", reopened);
        read.Parameters.AddWithValue("@ignoredByOleDb", "committed");
        using var reader = read.ExecuteReader();
        Require(reader is not null && reader.Read() && Convert.ToInt32(reader.GetValue(0)) == 19 && Convert.ToInt32(reader.GetValue(1)) == 71, "ACE reopen values");
        return new { Provider = "Access", Passed = true, Engine = "Microsoft.ACE.OLEDB.16.0", Bitness = 64,
            File = path, FileCreated = File.Exists(path), ProviderAssembly = typeof(OleDbConnection).Assembly.GetName().Version?.ToString(),
            Checks = checks, ReopenedCommittedValues = new { LeftValue = 19, RightValue = 71 },
            Adapter = "Real ACE through NekoLib.Data DatabaseGateway/AccessQueryTranslator/DbSession" };
    }

    private static async Task<object> SqlServerAsync(string fixtureDirectory)
    {
        var provisioned = await SqlProvisioner.OpenAsync(fixtureDirectory);
        using var context = new QueryExecutionContext(new DbConnectionAbstractFactory<SqlConnection>(provisioned.ConnectionString), new SqlServerQueryTranslator());
        var gateway = new DatabaseGateway(context);
        var prefix = Guid.NewGuid().ToString("N");
        var checks = await ExerciseGatewayAsync(gateway, prefix + "c", prefix + "r");
        await using var reopened = new SqlConnection(provisioned.ConnectionString);
        await reopened.OpenAsync();
        using var command = new SqlCommand("SELECT CAST(IS_SRVROLEMEMBER('sysadmin') AS int), CAST(IS_MEMBER('db_owner') AS int), CAST(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'CREATE TABLE') AS int), CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(50)), DB_NAME()", reopened);
        using var reader = await command.ExecuteReaderAsync();
        Require(await reader.ReadAsync(), "SQL role evidence row");
        var sysadmin = reader.GetInt32(0);
        var owner = reader.GetInt32(1);
        var canCreate = reader.GetInt32(2);
        var version = reader.GetString(3);
        var database = reader.GetString(4);
        Require(sysadmin == 0 && owner == 0 && canCreate == 0, "Scoped SQL privileges");
        return new { Provider = "SqlServer", Passed = true, Server = "127.0.0.1:1433", Database = database,
            ScopedLogin = SqlProvisioner.LoginName, Sysadmin = sysadmin, DbOwner = owner, CanCreateTable = canCreate,
            ServerVersion = version, ProviderAssembly = typeof(SqlConnection).Assembly.GetName().Version?.ToString(),
            SecretStorage = "DPAPI CurrentUser, outside source in ignored fixture directory", Checks = checks,
            Adapter = "Real SQL Server through NekoLib.Data DatabaseGateway/SqlServerQueryTranslator/DbSession",
            SharedServerStopped = false };
    }

    private static async Task<object> ExerciseGatewayAsync(DatabaseGateway gateway, string committedKey, string rollbackKey)
    {
        // Deliberately reverse dictionary enumeration order. OleDb must bind by SQL occurrence.
        var values = new Dictionary<string, object?> { ["@p3"] = 71, ["@p1"] = committedKey, ["@p2"] = 19 };
        using (var session = await gateway.OpenSessionAsync())
        {
            session.BeginTransaction();
            var inserted = await gateway.Insert("INSERT INTO [FoundationProbe] ([ProbeKey], [LeftValue], [RightValue]) VALUES (@p1, @p2, @p3)", values, session);
            Require(inserted == 1, "Affected insert row");
            session.Commit();
        }
        var committed = (await gateway.GetDto<ProbeRow>("SELECT [ProbeKey], [LeftValue], [RightValue] FROM [FoundationProbe] WHERE [ProbeKey] = @p1 AND [LeftValue] = @p2 AND [RightValue] = @p3 AND @p2 <> @p3", values)).Single();
        Require(committed.LeftValue == 19 && committed.RightValue == 71, "Asymmetric repeated parameter values");
        using (var session = await gateway.OpenSessionAsync())
        {
            session.BeginTransaction();
            var rollbackValues = new Dictionary<string, object?> { ["@p3"] = 103, ["@p1"] = rollbackKey, ["@p2"] = 29 };
            await gateway.Insert("INSERT INTO [FoundationProbe] ([ProbeKey], [LeftValue], [RightValue]) VALUES (@p1, @p2, @p3)", rollbackValues, session);
            await gateway.Update("UPDATE [FoundationProbe] SET [LeftValue] = @p2 WHERE [ProbeKey] = @p1", new Dictionary<string, object?> { ["@p1"] = committedKey, ["@p2"] = 999 }, session);
            session.Rollback();
        }
        var after = (await gateway.GetDto<ProbeRow>("SELECT [ProbeKey], [LeftValue], [RightValue] FROM [FoundationProbe] WHERE [ProbeKey] = @p1", new Dictionary<string, object?> { ["@p1"] = committedKey })).Single();
        var rolledBackRows = await gateway.GetDto<ProbeRow>("SELECT [ProbeKey], [LeftValue], [RightValue] FROM [FoundationProbe] WHERE [ProbeKey] = @p1", new Dictionary<string, object?> { ["@p1"] = rollbackKey });
        Require(after.LeftValue == 19 && after.RightValue == 71 && !rolledBackRows.Any(), "Insert/update rollback");
        var uniqueRejected = false;
        try { await gateway.Insert("INSERT INTO [FoundationProbe] ([ProbeKey], [LeftValue], [RightValue]) VALUES (@p1, @p2, @p3)", values); }
        catch (Exception ex) when (ex is OleDbException || ex is SqlException { Number: 2627 or 2601 }) { uniqueRejected = true; }
        Require(uniqueRejected, "Primary key duplicate rejection");
        var final = await gateway.GetDto<ProbeRow>("SELECT [ProbeKey], [LeftValue], [RightValue] FROM [FoundationProbe] WHERE [ProbeKey] = @p1", new Dictionary<string, object?> { ["@p1"] = committedKey });
        Require(final.Count == 1 && final.Single().LeftValue == 19 && final.Single().RightValue == 71, "Duplicate leaves committed row unchanged");
        return new { CommittedKey = committedKey, RollbackKey = rollbackKey, InsertAffectedRows = 1,
            ReversedDictionaryOrder = true, RepeatedParameterOccurrences = true, CommittedValues = new { LeftValue = 19, RightValue = 71 },
            RolledBackInsertCount = 0, RolledBackUpdateValue = after.LeftValue, DuplicateRejected = uniqueRejected, FinalCommittedRowCount = final.Count };
    }

    private static void Require(bool condition, string check)
    {
        if (!condition) throw new InvalidOperationException("Foundation assertion failed: " + check);
    }
}

public sealed class ProbeRow
{
    public string ProbeKey { get; set; } = "";
    public int LeftValue { get; set; }
    public int RightValue { get; set; }
}


