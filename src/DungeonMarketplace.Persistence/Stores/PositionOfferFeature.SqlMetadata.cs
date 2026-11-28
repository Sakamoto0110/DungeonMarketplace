using Microsoft.Data.SqlClient;

namespace DungeonMarketplace.Persistence;

internal sealed class FeatureSqlColumn
{
    public string TableName { get; set; } = "";
    public string ColumnName { get; set; } = "";
    public int Ordinal { get; set; }
    public string TypeName { get; set; } = "";
    public int MaxLength { get; set; }
    public int NumericPrecision { get; set; }
    public int NumericScale { get; set; }
    public int Nullable { get; set; }
}
internal sealed class FeatureSqlKey
{
    public string TableName { get; set; } = "";
    public string ColumnName { get; set; } = "";
    public int Ordinal { get; set; }
}
public static partial class PositionOfferFeature
{
    internal const string SqlFeatureColumns = "SELECT t.name AS TableName,c.name AS ColumnName,c.column_id AS Ordinal,y.name AS TypeName,CAST(c.max_length AS int) AS MaxLength,CAST(c.precision AS int) AS NumericPrecision,CAST(c.scale AS int) AS NumericScale,CAST(c.is_nullable AS int) AS Nullable FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id JOIN sys.columns c ON c.object_id=t.object_id JOIN sys.types y ON y.user_type_id=c.user_type_id WHERE s.name=N'dbo' AND t.name IN(N'DmpCurrentFreshFeature',N'DmpSlotOfferRow') ORDER BY t.name,c.column_id";
    internal const string SqlFeatureKeys = "SELECT t.name AS TableName,c.name AS ColumnName,CAST(k.key_ordinal AS int) AS Ordinal FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id JOIN sys.indexes i ON i.object_id=t.object_id AND i.is_primary_key=1 JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id WHERE s.name=N'dbo' AND t.name IN(N'DmpCurrentFreshFeature',N'DmpSlotOfferRow') ORDER BY t.name,k.key_ordinal";
    internal static void ValidateSqlMetadata(IReadOnlyList<FeatureSqlColumn> columns, IReadOnlyList<FeatureSqlKey> keys)
    {
        var expected = new Dictionary<string, (string Name, string Type, int Length, int Precision)[]>
        {
            ["DmpCurrentFreshFeature"] = [("FeatureKey", "nvarchar", 200, 0), ("Version", "int", 4, 10), ("DdlHash", "nvarchar", 128, 0), ("AppliedUtc", "nvarchar", 80, 0)],
            ["DmpSlotOfferRow"] = [("TerminalId", "nvarchar", 128, 0), ("SlotId", "nvarchar", 72, 0), ("ProductId", "nvarchar", 72, 0), ("UnitPrice", "bigint", 8, 19), ("Revision", "bigint", 8, 19)]
        };
        if (columns.Count != 9 || keys.Count != 3) throw new InvalidDataException("Unexpected SQL feature layout.");
        foreach (var pair in expected)
        {
            var actual = columns.Where(column => column.TableName == pair.Key).OrderBy(column => column.Ordinal).ToArray();
            if (actual.Length != pair.Value.Length) throw new InvalidDataException("Unexpected SQL feature columns.");
            for (var index = 0; index < actual.Length; index++)
            {
                var column = actual[index]; var spec = pair.Value[index];
                if (column.Ordinal != index + 1 || column.ColumnName != spec.Name || column.TypeName != spec.Type || column.MaxLength != spec.Length || column.NumericPrecision != spec.Precision || column.NumericScale != 0 || column.Nullable != 0)
                    throw new InvalidDataException("Unsupported SQL feature column storage.");
            }
            var expectedKey = pair.Key == "DmpSlotOfferRow" ? new[] { "TerminalId", "SlotId" } : ["FeatureKey"];
            var primary = keys.Where(key => key.TableName == pair.Key).OrderBy(key => key.Ordinal).ToArray();
            if (!primary.Select(key => key.ColumnName).SequenceEqual(expectedKey) || !primary.Select(key => key.Ordinal).SequenceEqual(Enumerable.Range(1, expectedKey.Length))) throw new InvalidDataException("Unsupported SQL feature primary key.");
        }
    }
    private static async Task ValidateSqlLayoutAsync(SqlConnection connection, SqlTransaction? transaction, CancellationToken token)
    {
        var columns = new List<FeatureSqlColumn>(); var keys = new List<FeatureSqlKey>();
        await using (var command = new SqlCommand(SqlFeatureColumns, connection, transaction))
        await using (var reader = await command.ExecuteReaderAsync(token))
            while (await reader.ReadAsync(token)) columns.Add(new() { TableName = reader.GetString(0), ColumnName = reader.GetString(1), Ordinal = reader.GetInt32(2), TypeName = reader.GetString(3), MaxLength = reader.GetInt32(4), NumericPrecision = reader.GetInt32(5), NumericScale = reader.GetInt32(6), Nullable = reader.GetInt32(7) });
        await using (var command = new SqlCommand(SqlFeatureKeys, connection, transaction))
        await using (var reader = await command.ExecuteReaderAsync(token))
            while (await reader.ReadAsync(token)) keys.Add(new() { TableName = reader.GetString(0), ColumnName = reader.GetString(1), Ordinal = reader.GetInt32(2) });
        ValidateSqlMetadata(columns, keys);
    }
}
