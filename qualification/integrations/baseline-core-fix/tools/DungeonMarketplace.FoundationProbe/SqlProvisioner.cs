using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace DungeonMarketplace.FoundationProbe;

internal static class SqlProvisioner
{
    internal const string DatabaseName = "DungeonMarketplace_Foundation_20261124";
    internal const string LoginName = "dmp_foundation_20261124";
    private const string OwnerMarker = "DungeonMarketplace.Foundation.T01.20261124";

    internal static async Task<ProvisionedSql> OpenAsync(string fixtureDirectory)
    {
        var infrastructurePassword = Environment.GetEnvironmentVariable("NEKOLIB_SQLSERVER_PASSWORD");
        if (string.IsNullOrEmpty(infrastructurePassword)) throw new InvalidOperationException("Authorized SQL credential route is missing.");
        var credentialDirectory = Path.Combine(Path.GetFullPath(fixtureDirectory), "private");
        Directory.CreateDirectory(credentialDirectory);
        var credentialPath = Path.Combine(credentialDirectory, "foundation-sql-credential.dpapi");
        var infrastructure = new SqlConnectionStringBuilder
        {
            DataSource = "127.0.0.1,1433", InitialCatalog = "master", UserID = "sa", Password = infrastructurePassword,
            Encrypt = true, TrustServerCertificate = true, ConnectTimeout = 5, Pooling = false,
            ApplicationName = "DungeonMarketplace Foundation Provisioner"
        };
        await using var master = new SqlConnection(infrastructure.ConnectionString);
        await master.OpenAsync();
        var exists = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name = @name", master);
        exists.Parameters.AddWithValue("@name", DatabaseName);
        var databaseExists = Convert.ToInt32(await exists.ExecuteScalarAsync()) == 1;
        if (!databaseExists)
            await ExecuteAsync(master, "CREATE DATABASE [DungeonMarketplace_Foundation_20261124]");

        var databaseAdmin = new SqlConnectionStringBuilder(infrastructure.ConnectionString) { InitialCatalog = DatabaseName };
        await using var admin = new SqlConnection(databaseAdmin.ConnectionString);
        await admin.OpenAsync();
        using (var marker = new SqlCommand("SELECT CAST(value AS nvarchar(200)) FROM sys.extended_properties WHERE class = 0 AND name = N'DungeonMarketplaceOwner'", admin))
        {
            var current = await marker.ExecuteScalarAsync() as string;
            if (databaseExists && current != OwnerMarker)
                throw new InvalidOperationException("Existing database ownership marker does not match the dedicated fixture.");
            if (!databaseExists)
            {
                using var set = new SqlCommand("EXEC sys.sp_addextendedproperty @name=N'DungeonMarketplaceOwner', @value=@owner", admin);
                set.Parameters.AddWithValue("@owner", OwnerMarker);
                await set.ExecuteNonQueryAsync();
            }
        }

        using var loginCheck = new SqlCommand("SELECT COUNT(*) FROM sys.sql_logins WHERE name=@name", master);
        loginCheck.Parameters.AddWithValue("@name", LoginName);
        var loginExists = Convert.ToInt32(await loginCheck.ExecuteScalarAsync()) == 1;
        if (loginExists && !File.Exists(credentialPath))
            throw new InvalidOperationException("Existing scoped login has no protected fixture credential; no password reset was attempted.");
        string applicationPassword;
        if (File.Exists(credentialPath))
        {
            var plaintext = ProtectedData.Unprotect(await File.ReadAllBytesAsync(credentialPath), null, DataProtectionScope.CurrentUser);
            try { applicationPassword = Encoding.UTF8.GetString(plaintext); }
            finally { CryptographicOperations.ZeroMemory(plaintext); }
        }
        else
        {
            applicationPassword = "Dmp!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var plaintext = Encoding.UTF8.GetBytes(applicationPassword);
            try { await File.WriteAllBytesAsync(credentialPath, ProtectedData.Protect(plaintext, null, DataProtectionScope.CurrentUser)); }
            finally { CryptographicOperations.ZeroMemory(plaintext); }
        }
        if (!loginExists)
        {
            using var create = new SqlCommand("DECLARE @statement nvarchar(max) = N'CREATE LOGIN [dmp_foundation_20261124] WITH PASSWORD = ' + QUOTENAME(@password, '''') + N', CHECK_POLICY = ON, DEFAULT_DATABASE = [DungeonMarketplace_Foundation_20261124]'; EXEC(@statement);", master);
            create.Parameters.AddWithValue("@password", applicationPassword);
            await create.ExecuteNonQueryAsync();
        }
        await ExecuteAsync(admin, "IF USER_ID(N'dmp_foundation_20261124') IS NULL CREATE USER [dmp_foundation_20261124] FOR LOGIN [dmp_foundation_20261124]");
        await ExecuteAsync(admin, "IF OBJECT_ID(N'dbo.FoundationProbe', N'U') IS NULL CREATE TABLE dbo.FoundationProbe (ProbeKey nvarchar(40) NOT NULL CONSTRAINT PK_FoundationProbe PRIMARY KEY, LeftValue int NOT NULL, RightValue int NOT NULL)");
        await ExecuteAsync(admin, "GRANT CONNECT TO [dmp_foundation_20261124]; GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.FoundationProbe TO [dmp_foundation_20261124]");

        var application = new SqlConnectionStringBuilder
        {
            DataSource = "127.0.0.1,1433", InitialCatalog = DatabaseName, UserID = LoginName, Password = applicationPassword,
            Encrypt = true, TrustServerCertificate = true, ConnectTimeout = 5, Pooling = false,
            ApplicationName = "DungeonMarketplace Foundation Probe"
        };
        return new ProvisionedSql(application.ConnectionString);
    }

    private static async Task ExecuteAsync(SqlConnection connection, string statement)
    {
        using var command = new SqlCommand(statement, connection) { CommandTimeout = 15 };
        await command.ExecuteNonQueryAsync();
    }
}

internal sealed record ProvisionedSql(string ConnectionString);
