using System.Data.OleDb;
using System.Security.Cryptography;
using System.Text.Json;

var data = @"C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\functional-judge-catalog-20261125-01";
var evidence = @"C:\Users\Nekovih\dev\DungeonMarketplace\qualification\judge-fresh-demo\catalog-followup\final11-own\local-s4-assignment-selectonly.json";
if (File.Exists(evidence) || !File.Exists(Path.Combine(data,"functional-fixture.json"))) throw new InvalidOperationException("New evidence/own-fixture guard");
var sql = "SELECT SlotId,Kind,BoardId,Address,Label,ProductId,ExemplarId,Capacity,OnHand,Enabled,PendingDisable,Revision,BusyUntilUtc FROM [SlotRow] WHERE [Label]=?";
var rows = new List<Dictionary<string, object?>>();
var builder = new OleDbConnectionStringBuilder { Provider="Microsoft.ACE.OLEDB.16.0",DataSource=Path.Combine(data,"marketplace.accdb") };
builder["Mode"]="Read";
await using (var connection = new OleDbConnection(builder.ConnectionString))
{
    await connection.OpenAsync();
    await using var command = new OleDbCommand(sql,connection);
    command.Parameters.AddWithValue("@label","S4");
    await using var reader = await command.ExecuteReaderAsync();
    while(await reader.ReadAsync())
    {
        var row=new Dictionary<string,object?>();
        for(var index=0;index<reader.FieldCount;index++) row[reader.GetName(index)] = reader.IsDBNull(index)?null:reader.GetValue(index);
        rows.Add(row);
    }
}
if(rows.Count!=1) throw new InvalidOperationException("Expected exactly one local S4 row");
var assembly=typeof(OleDbConnection).Assembly.Location;
await File.WriteAllTextAsync(evidence,JsonSerializer.Serialize(new {Utc=DateTimeOffset.UtcNow,Scope="Independent SELECT-only actual local ACE SlotRow supplement; no AccessStore open/recovery/command; connection and reader closed before evidence write",DataDirectory=data,Sql=sql,Parameter="S4",Rows=rows,ConnectionClosed=true,OleDbAssembly=assembly,OleDbAssemblySha256=Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(assembly)))},new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine("LOCAL_S4_READ_ONLY_SUPPLEMENT_WRITTEN");
