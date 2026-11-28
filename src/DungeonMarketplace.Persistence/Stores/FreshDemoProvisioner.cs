using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace DungeonMarketplace.Persistence;

public sealed record FreshDemoConfiguration(int Version, string TerminalId, string DatabaseName, string SqlConnection, string FixtureLabel);

/// <summary>Explicit new-installation provisioning. Normal opening never runs DDL or seed resets.</summary>
public static class FreshDemoProvisioner
{
    public const string ConfigurationFile = "fresh-demo.dpapi";
    public static async Task<FreshDemoConfiguration> LoadAsync(string directory)
    {
        var bytes = ProtectedData.Unprotect(await File.ReadAllBytesAsync(Path.Combine(directory, ConfigurationFile)), null, DataProtectionScope.CurrentUser);
        try
        {
            var config = JsonSerializer.Deserialize<FreshDemoConfiguration>(bytes) ?? throw new InvalidDataException();
            if (config.Version != 1 || !config.TerminalId.StartsWith("DMP-FRESH-", StringComparison.Ordinal)) throw new InvalidDataException();
            return config;
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    public static async Task<FreshDemoConfiguration> CreateAsync(string directory)
    {
        directory = Path.GetFullPath(directory);
        if (Directory.Exists(directory) && Directory.EnumerateFileSystemEntries(directory).Any()) throw new IOException("Provisioning requires a new empty demo directory.");
        Directory.CreateDirectory(directory);
        var secret = Environment.GetEnvironmentVariable("NEKOLIB_SQLSERVER_PASSWORD");
        if (string.IsNullOrEmpty(secret)) throw new InvalidOperationException("Authorized SQL credential route is unavailable.");
        var suffix = Guid.NewGuid().ToString("N")[..16];
        var database = "DungeonMarketplace_FreshDemo_" + suffix;
        var login = "dmp_demo_" + suffix;
        var masterBuilder = new SqlConnectionStringBuilder { DataSource = "127.0.0.1,1433", InitialCatalog = "master", UserID = "sa", Password = secret, Encrypt = true, TrustServerCertificate = true, ConnectTimeout = 5, Pooling = false };
        await using var master = new SqlConnection(masterBuilder.ConnectionString); await master.OpenAsync();
        await ExecuteAsync(master, "CREATE DATABASE [" + database + "]");
        await using var admin = new SqlConnection(new SqlConnectionStringBuilder(masterBuilder.ConnectionString) { InitialCatalog = database }.ConnectionString); await admin.OpenAsync();
        foreach (var statement in AccessStore.ReadSchema("SqlV2.sql")) await ExecuteAsync(admin, statement);
        await ExecuteAsync(admin, "INSERT INTO DmpSchema(Marker,Version,SchemaHash) VALUES(N'DungeonMarketplace.CoreData.v2',2,N'" + AccessStore.SchemaDigest("SqlV2.sql") + "')");
        await PositionOfferFeature.PrepareSqlAsync(admin, null, CancellationToken.None);
        await ExecuteAsync(admin, "EXEC sys.sp_addextendedproperty @name=N'DungeonMarketplaceOwner',@value=N'Fresh-install demo " + suffix + "'");
        var appSecret = "Dmp!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        using (var command = new SqlCommand("DECLARE @s nvarchar(max)=N'CREATE LOGIN [" + login + "] WITH PASSWORD='+QUOTENAME(@password,'''')+N', CHECK_POLICY=ON, DEFAULT_DATABASE=[" + database + "]';EXEC(@s)", master))
        { command.Parameters.AddWithValue("@password", appSecret); await command.ExecuteNonQueryAsync(); }
        await ExecuteAsync(admin, "CREATE USER [" + login + "] FOR LOGIN [" + login + "]");
        var immutable = new HashSet<string> { "DmpInbox", "DmpLedgerRow", "DmpMovementRow", "DmpResolutionRow", "DmpAuditRow", "DmpRemoteConflict", "DmpExemplarRow" };
        var tables = new List<string>();
        using (var command = new SqlCommand("SELECT name FROM sys.tables", admin))
        { using var reader = await command.ExecuteReaderAsync(); while (await reader.ReadAsync()) tables.Add(reader.GetString(0)); }
        foreach (var table in tables) await ExecuteAsync(admin, "GRANT " + (table is "DmpSchema" or "DmpCurrentFreshFeature" ? "SELECT" : table == "DmpCatalogAttributeRow" ? "SELECT,INSERT,UPDATE,DELETE" : immutable.Contains(table) ? "SELECT,INSERT" : "SELECT,INSERT,UPDATE") + " ON OBJECT::dbo.[" + table + "] TO [" + login + "]");
        var connection = new SqlConnectionStringBuilder { DataSource = "127.0.0.1,1433", InitialCatalog = database, UserID = login, Password = appSecret, Encrypt = true, TrustServerCertificate = true, ConnectTimeout = 3, Pooling = false, ApplicationName = "DungeonMarketplace Fresh Demo" }.ConnectionString;
        var config = new FreshDemoConfiguration(1, "DMP-FRESH-" + suffix, database, connection, "Synthetic demonstration installation; live SRD catalog; no production data");
        var plaintext = JsonSerializer.SerializeToUtf8Bytes(config);
        try { await File.WriteAllBytesAsync(Path.Combine(directory, ConfigurationFile), ProtectedData.Protect(plaintext, null, DataProtectionScope.CurrentUser)); }
        finally { CryptographicOperations.ZeroMemory(plaintext); }
        await File.WriteAllTextAsync(Path.Combine(directory, "installation.json"), JsonSerializer.Serialize(new { config.Version, config.TerminalId, config.DatabaseName, config.FixtureLabel, CreatedUtc = DateTimeOffset.UtcNow }, new JsonSerializerOptions { WriteIndented = true }));
        return config;
    }
    private static async Task ExecuteAsync(SqlConnection connection, string sql)
    { using var command = new SqlCommand(sql, connection) { CommandTimeout = 20 }; await command.ExecuteNonQueryAsync(); }
}
