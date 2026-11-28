using Microsoft.Data.SqlClient;
using System.Data;

namespace DungeonMarketplace.Persistence;

public static class SqlSchemaMaintenance
{
    internal static Action? BeforeUpgradeCommit;
    public static async Task UpgradeVersion1Async(string ownMaintenanceConnection,string runtimeDatabaseUser,CancellationToken token=default)
    {
        var builder=new SqlConnectionStringBuilder(ownMaintenanceConnection);
        if(!builder.InitialCatalog.StartsWith("DungeonMarketplace_",StringComparison.Ordinal))throw new InvalidOperationException("Only namespaced Marketplace maintenance is supported.");
        if(runtimeDatabaseUser.Length is <1 or >128 || !runtimeDatabaseUser.All(character=>char.IsAsciiLetterOrDigit(character)||character=='_'))throw new ArgumentException("Invalid own runtime database principal.");
        await using var connection=new SqlConnection(builder.ConnectionString);await connection.OpenAsync(token);
        using var transaction=connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            using(var read=new SqlCommand("SELECT Marker,Version,SchemaHash FROM DmpSchema WITH(UPDLOCK,HOLDLOCK)",connection,transaction))
            using(var rows=await read.ExecuteReaderAsync(token))
            {
                if(!await rows.ReadAsync(token))throw new InvalidOperationException("Missing Marketplace schema marker.");
                var marker=rows.GetString(0);var version=rows.GetInt32(1);var hash=rows.GetString(2);
                if(version==2&&marker=="DungeonMarketplace.CoreData.v2"&&hash==AccessStore.SchemaDigest("SqlV2.sql")){await rows.DisposeAsync();transaction.Commit();return;}
                if(version!=1||marker!="DungeonMarketplace.CoreData.v1"||hash!=AccessStore.SchemaDigest("SqlV1.sql")||await rows.ReadAsync(token))throw new InvalidOperationException("Incompatible Marketplace upgrade source.");
            }
            foreach(var statement in AccessStore.ReadSchema("SqlUpgradeV2.sql")){using var command=new SqlCommand(statement,connection,transaction);await command.ExecuteNonQueryAsync(token);}
            foreach(var grant in new[]{"GRANT SELECT,INSERT,UPDATE ON OBJECT::dbo.DmpCatalogVariantRow TO ["+runtimeDatabaseUser+"]","GRANT SELECT,INSERT,UPDATE,DELETE ON OBJECT::dbo.DmpCatalogAttributeRow TO ["+runtimeDatabaseUser+"]"})
            {using var command=new SqlCommand(grant,connection,transaction);await command.ExecuteNonQueryAsync(token);}
            using(var update=new SqlCommand("UPDATE DmpSchema SET Marker=N'DungeonMarketplace.CoreData.v2',Version=2,SchemaHash=@hash WHERE Version=1",connection,transaction))
            {update.Parameters.AddWithValue("@hash",AccessStore.SchemaDigest("SqlV2.sql"));if(await update.ExecuteNonQueryAsync(token)!=1)throw new InvalidOperationException("Schema maintenance lost authority.");}
            BeforeUpgradeCommit?.Invoke();token.ThrowIfCancellationRequested();transaction.Commit();
        }
        catch{try{transaction.Rollback();}catch{}throw;}
    }
}
