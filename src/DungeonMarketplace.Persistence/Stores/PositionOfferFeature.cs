using System.Data;
using System.Data.OleDb;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Runtime.CompilerServices;
using DungeonMarketplace.Core;
using Microsoft.Data.SqlClient;

namespace DungeonMarketplace.Persistence;

public sealed record PositionOfferPreparation(string Directory, bool AlreadyActive, int InitializedOffers, string BackupDirectory, string AccessDigest, string SqlDigest);
public enum PositionOfferPreparationStage { NotStarted, CurrentFreshBinding, LocalBaseOpen, ProtectedBackup, SqlOwnership, SqlFeaturePrepare, AccessFeatureMetadata, AccessFeatureDdl, AccessFeatureCommit, Ready }

/// <summary>Explicit, bounded activation for the supported current fresh demo. No legacy upgrade or automatic restore.</summary>
public static partial class PositionOfferFeature
{
    public const string FeatureKey = "PositionOffers.v1";
    private const string ActivationId = "4470aa28-d1a0-4b20-a849-33d857ebbd84";
    private static readonly ConditionalWeakTable<AccessStore, SemaphoreSlim> ActivationGates = new();
    private static int _remoteReadinessChecks;
    public static int RemoteReadinessChecks => Volatile.Read(ref _remoteReadinessChecks);
    public static PositionOfferPreparationStage PreparationStage { get; private set; }
    internal static string AccessFeatureDigest => AccessStore.SchemaDigest("PositionOffersAccessV1.sql");
    internal static string SqlFeatureDigest => AccessStore.SchemaDigest("PositionOffersSqlV1.sql");
    public static string AccessExtendedDigest => Hashing.Text("DungeonMarketplace.CurrentFresh.PositionOffers.v1|Access|" + AccessStore.SchemaDigest("AccessV2.sql") + "|" + AccessFeatureDigest);
    public static string SqlExtendedDigest => Hashing.Text("DungeonMarketplace.CurrentFresh.PositionOffers.v1|Sql|" + AccessStore.SchemaDigest("SqlV2.sql") + "|" + SqlFeatureDigest);

    private static void ValidateConfiguration(FreshDemoConfiguration configuration)
    {
        var suffix = configuration.TerminalId.StartsWith("DMP-FRESH-", StringComparison.Ordinal) ? configuration.TerminalId[10..] : "";
        var connection = new SqlConnectionStringBuilder(configuration.SqlConnection);
        if (!Regex.IsMatch(suffix, "^[a-f0-9]{16}$", RegexOptions.CultureInvariant)
            || configuration.DatabaseName != "DungeonMarketplace_FreshDemo_" + suffix || connection.InitialCatalog != configuration.DatabaseName
            || connection.DataSource != "127.0.0.1,1433" || connection.UserID != "dmp_demo_" + suffix || connection.IntegratedSecurity)
            throw new InvalidDataException("Unsupported current fresh-demo binding.");
    }
    private static string Binding(FreshDemoConfiguration configuration)
        => Hashing.Text(configuration.TerminalId + "|" + configuration.DatabaseName + "|127.0.0.1,1433");

    internal static async Task ValidateOpenAsync(AccessStore store, CancellationToken token)
    {
        var rows = await store.Gateway.GetDto<CurrentFreshFeatureRow>("SELECT * FROM [CurrentFreshFeatureRow] WHERE [FeatureKey]=@p1", AccessTransaction.Parameters(FeatureKey), token);
        if (rows.Count != 1 || rows[0].Version != 1 || rows[0].DdlHash != AccessFeatureDigest || rows[0].RemoteDigest != SqlExtendedDigest)
            throw new InvalidDataException("Unsupported position-price feature marker.");
        await ValidateAccessLayoutAsync(store.DatabasePath, token);
        store.PositionOfferTablesAvailable = true;
        store.PositionOffersEnabled = true;
    }
    public static async Task ValidateReadyAsync(AccessStore store, FreshDemoConfiguration configuration, CancellationToken token = default)
    {
        ValidateConfiguration(configuration);
        if (!store.PositionOffersEnabled) throw new InvalidOperationException("Esta instalação precisa da configuração de preços por posição antes de abrir a entrega 17.");
        var marker = (await store.Gateway.GetDto<CurrentFreshFeatureRow>("SELECT * FROM [CurrentFreshFeatureRow] WHERE [FeatureKey]=@p1", AccessTransaction.Parameters(FeatureKey), token)).Single();
        if (store.TerminalId != configuration.TerminalId || marker.BindingHash != Binding(configuration)) throw new InvalidDataException("Position-price feature binding mismatch.");
        // A completed local activation reopens offline. Online replay validates the remote extended marker separately.
    }

    internal static async Task ValidateRemoteAsync(SqlConnection connection, SqlTransaction? transaction, CancellationToken token)
    {
        Interlocked.Increment(ref _remoteReadinessChecks);
        await ValidateSqlLayoutAsync(connection, transaction, token);
        await using var command = new SqlCommand("SELECT s.SchemaHash,f.Version,f.DdlHash FROM DmpSchema s CROSS JOIN DmpCurrentFreshFeature f WHERE s.Marker=N'DungeonMarketplace.CoreData.v2' AND s.Version=2 AND f.FeatureKey=@key", connection, transaction);
        command.Parameters.AddWithValue("@key", FeatureKey);
        await using var reader = await command.ExecuteReaderAsync(token);
        if (!await reader.ReadAsync(token) || reader.GetString(0) != SqlExtendedDigest || reader.GetInt32(1) != 1 || reader.GetString(2) != SqlFeatureDigest || await reader.ReadAsync(token))
            throw new InvalidDataException("Remote position-price feature is not prepared.");
    }

    internal static async Task PrepareSqlAsync(SqlConnection connection, string? login, CancellationToken token)
    {
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(token);
        try
        {
            await using var check = new SqlCommand("SELECT SchemaHash FROM DmpSchema WITH (UPDLOCK,HOLDLOCK) WHERE Marker=N'DungeonMarketplace.CoreData.v2' AND Version=2", connection, transaction);
            var digest = await check.ExecuteScalarAsync(token) as string;
            if (digest == SqlExtendedDigest) { await ValidateRemoteAsync(connection, transaction, token); await transaction.CommitAsync(token); return; }
            if (digest != AccessStore.SchemaDigest("SqlV2.sql")) throw new InvalidDataException("Unsupported base SQL schema.");
            await using (var preflight = new SqlCommand("SELECT COUNT(*) FROM sys.tables WHERE name IN(N'DmpCurrentFreshFeature',N'DmpSlotOfferRow')", connection, transaction))
                if (Convert.ToInt32(await preflight.ExecuteScalarAsync(token)) != 0) throw new InvalidDataException("Unexpected feature tables under the base SQL hash.");
            foreach (var statement in AccessStore.ReadSchema("PositionOffersSqlV1.sql"))
            { await using var ddl = new SqlCommand(statement, connection, transaction); await ddl.ExecuteNonQueryAsync(token); }
            await using var marker = new SqlCommand("INSERT INTO DmpCurrentFreshFeature(FeatureKey,Version,DdlHash,AppliedUtc) VALUES(@key,1,@hash,@utc); UPDATE DmpSchema SET SchemaHash=@extended WHERE Marker=N'DungeonMarketplace.CoreData.v2' AND Version=2 AND SchemaHash=@base", connection, transaction);
            marker.Parameters.AddWithValue("@key", FeatureKey); marker.Parameters.AddWithValue("@hash", SqlFeatureDigest); marker.Parameters.AddWithValue("@utc", Time.Format(DateTimeOffset.UtcNow)); marker.Parameters.AddWithValue("@extended", SqlExtendedDigest); marker.Parameters.AddWithValue("@base", digest);
            if (await marker.ExecuteNonQueryAsync(token) != 2) throw new InvalidDataException("SQL feature affected-row mismatch.");
            if (login is not null)
            {
                if (!Regex.IsMatch(login, "^dmp_demo_[a-f0-9]{16}$", RegexOptions.CultureInvariant)) throw new InvalidDataException("Unexpected application identity.");
                await using var grant = new SqlCommand("GRANT SELECT ON OBJECT::dbo.DmpCurrentFreshFeature TO [" + login + "]; GRANT SELECT,INSERT,UPDATE ON OBJECT::dbo.DmpSlotOfferRow TO [" + login + "]", connection, transaction);
                await grant.ExecuteNonQueryAsync(token);
            }
            await transaction.CommitAsync(token);
        }
        catch { try { await transaction.RollbackAsync(CancellationToken.None); } catch { } throw; }
    }

    private static readonly Dictionary<string, string[]> AccessColumns = new()
    {
        ["CurrentFreshFeatureRow"] = ["FeatureKey", "Version", "DdlHash", "RemoteDigest", "BindingHash", "AppliedUtc"],
        ["SlotOfferRow"] = ["SlotId", "ProductId", "UnitPrice", "Revision"]
    };
    private static async Task<HashSet<string>> ValidateAccessLayoutAsync(string path, CancellationToken token, bool allowMissing = false)
    {
        await using var connection = new OleDbConnection(new OleDbConnectionStringBuilder { Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = path }.ConnectionString);
        await connection.OpenAsync(token);
        var tables = connection.GetSchema("Tables").Rows.Cast<DataRow>().Select(row => row["TABLE_NAME"].ToString()!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in AccessColumns)
        {
            if (!tables.Contains(pair.Key)) { if (allowMissing) continue; throw new InvalidDataException("Position-price feature table is missing."); }
            var columns = connection.GetSchema("Columns", [null, null, pair.Key, null]).Rows.Cast<DataRow>().OrderBy(row => Convert.ToInt32(row["ORDINAL_POSITION"])).ToArray();
            if (!columns.Select(row => row["COLUMN_NAME"].ToString()).SequenceEqual(pair.Value)) throw new InvalidDataException("Unsupported feature columns.");
            foreach (var column in columns)
            {
                var name = column["COLUMN_NAME"].ToString()!; var type = Convert.ToInt32(column["DATA_TYPE"]);
                if (Convert.ToBoolean(column["IS_NULLABLE"])) throw new InvalidDataException("Nullable feature column.");
                if (name is "UnitPrice" or "Revision")
                {
                    if (type is not (14 or 131) || Convert.ToInt32(column["NUMERIC_PRECISION"]) != 19 || Convert.ToInt32(column["NUMERIC_SCALE"]) != 0) throw new InvalidDataException("Unsupported feature numeric storage.");
                }
                else if (name == "Version") { if (type != 3 || Convert.ToInt32(column["NUMERIC_PRECISION"]) != 10 || column["NUMERIC_SCALE"] != DBNull.Value) throw new InvalidDataException("Unsupported feature integer storage."); }
                else
                {
                    var length = name switch { "FeatureKey" => 100, "AppliedUtc" => 40, "SlotId" or "ProductId" => 36, _ => 64 };
                    if (type != 130 || Convert.ToInt32(column["CHARACTER_MAXIMUM_LENGTH"]) != length) throw new InvalidDataException("Unsupported feature text storage.");
                }
            }
            var indexes = connection.GetSchema("Indexes", [null, null, null, null, pair.Key]).Rows.Cast<DataRow>().Where(row => row["PRIMARY_KEY"] is true).ToArray();
            if (indexes.Length != 1 || indexes[0]["COLUMN_NAME"].ToString() != pair.Value[0]) throw new InvalidDataException("Unsupported feature primary key.");
            if (allowMissing)
            {
                await using var count = new OleDbCommand("SELECT COUNT(*) FROM [" + pair.Key + "]", connection);
                if (Convert.ToInt32(await count.ExecuteScalarAsync(token)) != 0) throw new InvalidDataException("Base-hash feature tables must be empty before activation.");
            }
        }
        return tables;
    }

    public static async Task<int> ActivateNewAsync(AccessStore store, FreshDemoConfiguration configuration, CancellationToken token = default)
    {
        ValidateConfiguration(configuration);
        if (store.PositionOffersEnabled) { await ValidateReadyAsync(store, configuration, token); return 0; }
        await using var remote = new SqlConnection(configuration.SqlConnection); await remote.OpenAsync(token);
        await ValidateRemoteAsync(remote, null, token);
        return await ActivateLocalAsync(store, configuration, token);
    }
    private static async Task<int> ActivateLocalAsync(AccessStore store, FreshDemoConfiguration configuration, CancellationToken token)
    {
        var gate = ActivationGates.GetValue(store, _ => new SemaphoreSlim(1, 1)); await gate.WaitAsync(token);
        try { return await ActivateLocalCoreAsync(store, configuration, token); }
        finally { gate.Release(); }
    }
    private static async Task<int> ActivateLocalCoreAsync(AccessStore store, FreshDemoConfiguration configuration, CancellationToken token)
    {
        if (store.PositionOffersEnabled) { await ValidateReadyAsync(store, configuration, token); return 0; }
        PreparationStage = PositionOfferPreparationStage.AccessFeatureMetadata;
        var tables = await ValidateAccessLayoutAsync(store.DatabasePath, token, allowMissing: true);
        PreparationStage = PositionOfferPreparationStage.AccessFeatureDdl;
        foreach (var pair in AccessColumns)
            if (!tables.Contains(pair.Key)) await store.Gateway.Insert(AccessStore.ReadSchema("PositionOffersAccessV1.sql").Single(statement => statement.StartsWith("CREATE TABLE [" + pair.Key + "]", StringComparison.Ordinal)), null, token);
        PreparationStage = PositionOfferPreparationStage.AccessFeatureMetadata;
        await ValidateAccessLayoutAsync(store.DatabasePath, token);
        store.PositionOfferTablesAvailable = true;
        PreparationStage = PositionOfferPreparationStage.AccessFeatureCommit;
        var count = await store.WriteAsync("PositionOffersActivation", Guid.Parse(ActivationId), DateTimeOffset.UtcNow, async tx =>
        {
            var schema = (await tx.AllAsync<SchemaRow>()).Single();
            var existing = await tx.ByIdAsync<CurrentFreshFeatureRow>("FeatureKey", FeatureKey);
            if (existing is not null) throw new InvalidDataException("Feature marker and base schema are inconsistent.");
            if (schema.Version != 2 || schema.TerminalId != configuration.TerminalId || schema.SchemaHash != AccessStore.SchemaDigest("AccessV2.sql") || (await tx.AllAsync<SlotOfferRow>()).Count != 0)
                throw new InvalidDataException("Unsupported current fresh activation state.");
            var initialized = 0;
            foreach (var slot in await tx.AllAsync<SlotRow>())
            {
                if (slot.ProductId.Length == 0) continue;
                var product = await tx.ByIdAsync<ProductRow>("ProductId", slot.ProductId) ?? throw new InvalidDataException("Allocated product is missing.");
                var price = product.Price > 0 && product.Price <= long.MaxValue && product.Price == decimal.Truncate(product.Price) ? product.Price : 0;
                await tx.InsertAsync(new SlotOfferRow { SlotId = slot.SlotId, ProductId = slot.ProductId, UnitPrice = price, Revision = 1 });
                var revision = slot.Revision; slot.Revision++; await tx.UpdateVersionedAsync(slot, "SlotId", revision);
                tx.Touch("slot", slot.SlotId, "PositionPriceInitialized"); initialized++;
            }
            await tx.InsertAsync(new CurrentFreshFeatureRow { FeatureKey = FeatureKey, Version = 1, DdlHash = AccessFeatureDigest, RemoteDigest = SqlExtendedDigest, BindingHash = Binding(configuration), AppliedUtc = Time.Format(DateTimeOffset.UtcNow) });
            await tx.InsertAsync(new OperationRow { OperationKey = "feature:" + FeatureKey, RequestHash = Hashing.Text(Binding(configuration) + "|" + AccessExtendedDigest), ResultId = ActivationId, Kind = "PositionOffersActivation" });
            AccessTransaction.RequireAffected(await tx.ExecuteAsync("UPDATE [SchemaRow] SET [SchemaHash]=@p1 WHERE [SchemaId]=1 AND [Version]=2 AND [SchemaHash]=@p2 AND [TerminalId]=@p3", AccessExtendedDigest, AccessStore.SchemaDigest("AccessV2.sql"), configuration.TerminalId));
            tx.Reason = "Activated current-fresh physical position offers; copied existing positive prices once; no stock or credit changes";
            tx.Touch("feature", ActivationId, "PositionOffersActivated"); return initialized;
        }, token);
        await ValidateOpenAsync(store, token); await ValidateReadyAsync(store, configuration, token); PreparationStage = PositionOfferPreparationStage.Ready; return count;
    }

    public static async Task<PositionOfferPreparation> PrepareAsync(string directory, CancellationToken token = default)
    {
        PreparationStage = PositionOfferPreparationStage.CurrentFreshBinding;
        directory = Path.GetFullPath(directory); var configuration = await FreshDemoProvisioner.LoadAsync(directory); ValidateConfiguration(configuration);
        var path = Path.Combine(directory, "marketplace.accdb");
        if (!File.Exists(path)) throw new IOException("Prepare requires an existing current fresh Access file.");
        PreparationStage = PositionOfferPreparationStage.LocalBaseOpen;
        await using var store = await AccessStore.OpenCurrentFreshAsync(path, configuration.TerminalId, token);
        var alreadyActive = store.PositionOffersEnabled;
        var backup = "";
        if (!alreadyActive)
        {
            PreparationStage = PositionOfferPreparationStage.ProtectedBackup;
            backup = Path.Combine(directory, "feature-preparation", FeatureKey + "-" + DateTimeOffset.UtcNow.ToString("yyyyMMddTHHmmssfff") + "-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(backup);
            var files = new List<object>();
            foreach (var name in new[] { "marketplace.accdb", "fresh-demo.dpapi", "identity.dpapi", "synthetic-account.dpapi" })
            {
                var source = Path.Combine(directory, name); if (!File.Exists(source)) { if (name == "synthetic-account.dpapi") continue; throw new IOException("Paired current fresh file is missing."); }
                var target = Path.Combine(backup, name); File.Copy(source, target);
                files.Add(new { Name = name, Sha256 = Hashing.Bytes(await File.ReadAllBytesAsync(target, token)) });
            }
            await File.WriteAllTextAsync(Path.Combine(backup, "preflight.json"), JsonSerializer.Serialize(new { configuration.TerminalId, configuration.DatabaseName, Files = files, Scope = "Protected current-fresh feature backup only; never automatically restored" }), token);
        }
        var secret = Environment.GetEnvironmentVariable("NEKOLIB_SQLSERVER_PASSWORD");
        if (string.IsNullOrEmpty(secret)) throw new InvalidOperationException("Authorized local SQL configuration route is unavailable.");
        var builder = new SqlConnectionStringBuilder(configuration.SqlConnection) { UserID = "sa", Password = secret, Pooling = false };
        await using var sql = new SqlConnection(builder.ConnectionString); await sql.OpenAsync(token);
        PreparationStage = PositionOfferPreparationStage.SqlOwnership;
        await using (var owner = new SqlCommand("SELECT CAST(value AS nvarchar(100)) FROM sys.extended_properties WHERE class=0 AND name=N'DungeonMarketplaceOwner'", sql))
            if (await owner.ExecuteScalarAsync(token) as string != "Fresh-install demo " + configuration.TerminalId[10..]) throw new InvalidDataException("Current fresh database ownership mismatch.");
        PreparationStage = PositionOfferPreparationStage.SqlFeaturePrepare;
        await PrepareSqlAsync(sql, new SqlConnectionStringBuilder(configuration.SqlConnection).UserID, token);
        var count = await ActivateLocalAsync(store, configuration, token);
        return new(directory, alreadyActive, count, backup, AccessExtendedDigest, SqlExtendedDigest);
    }
}
