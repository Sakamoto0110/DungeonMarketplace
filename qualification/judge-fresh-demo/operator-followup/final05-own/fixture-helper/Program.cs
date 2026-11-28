using System.Data.OleDb;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

// Explicit pristine synthetic topology setup, before first catalog/stock population.
// This is not a production configuration action, migration or prior-store repair.
var directory = @"C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\functional-judge-operator-20261125-01";
var evidence = @"C:\Users\Nekovih\dev\DungeonMarketplace\qualification\judge-fresh-demo\operator-followup\final05-own\sparse-initial-setup.json";
if (File.Exists(evidence)) return 2;
try
{
    using var installation = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(directory, "installation.json")));
    var created = installation.RootElement.GetProperty("CreatedUtc").GetDateTimeOffset();
    if (DateTimeOffset.UtcNow - created > TimeSpan.FromMinutes(30)) throw new InvalidOperationException("New pristine fixture required");
    var keysBefore = new[] { "fresh-demo.dpapi", "identity.dpapi" }.ToDictionary(name => name, name => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(directory, name)))));
    var builder = new OleDbConnectionStringBuilder { Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = Path.Combine(directory, "marketplace.accdb") };
    await using var connection = new OleDbConnection(builder.ConnectionString);
    await connection.OpenAsync();
    using var transaction = connection.BeginTransaction();
    long Count(string table) { using var command = new OleDbCommand("SELECT COUNT(*) FROM [" + table + "]", connection, transaction); return Convert.ToInt64(command.ExecuteScalar()); }
    var counts = new[] { "ProductRow", "PurchaseRow", "UnitRow", "AttemptRow", "MovementRow", "LedgerRow", "HoldRow" }.ToDictionary(table => table, Count);
    if (counts.Any(pair => pair.Value != 0)) throw new InvalidOperationException("Unpopulated current-schema fixture required");
    using (var command = new OleDbCommand("SELECT COUNT(*) FROM [AccountRow] WHERE [Role]=0", connection, transaction))
        if (Convert.ToInt64(command.ExecuteScalar()) != 0) throw new InvalidOperationException("No customer accounts permitted before setup");
    if (Count("AccountRow") != 3 || Count("OutboxRow") != 3) throw new InvalidOperationException("Only three normal staff bootstrap accounts/events allowed");
    using (var command = new OleDbCommand("SELECT COUNT(*) FROM [OutboxRow] WHERE [EventType]<>'AccountRegistered'", connection, transaction))
        if (Convert.ToInt64(command.ExecuteScalar()) != 0) throw new InvalidOperationException("Only normal staff bootstrap events allowed");
    async Task<List<object>> Slots()
    {
        using var command = new OleDbCommand("SELECT [SlotId],[Kind],[BoardId],[Address],[Label],[ProductId],[ExemplarId],[Capacity],[OnHand],[Enabled],[Revision] FROM [SlotRow] ORDER BY [Kind],[Address]", connection, transaction);
        await using var reader = await command.ExecuteReaderAsync(); var rows = new List<object>();
        while (await reader.ReadAsync()) { var row = new Dictionary<string, object?>(); for (var i = 0; i < reader.FieldCount; i++) row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i); rows.Add(row); }
        return rows;
    }
    var before = await Slots();
    if (before.Count != 41) throw new InvalidOperationException("Expected new default41 bootstrap positions");
    int removed;
    using (var command = new OleDbCommand("DELETE FROM [SlotRow] WHERE [Kind]=0 AND [BoardId]='PCB-A' AND [Address]>=3 AND [Address]<=15 AND [OnHand]=0 AND [ProductId]='' AND [ExemplarId]=''", connection, transaction))
        removed = await command.ExecuteNonQueryAsync();
    if (removed != 13) throw new InvalidOperationException("Exactly13unused bootstrap omissions required");
    var after = await Slots(); if (after.Count != 28) throw new InvalidOperationException("Expected sparse3plus25 fixture");
    transaction.Commit();
    var keysAfter = keysBefore.Keys.ToDictionary(name => name, name => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(directory, name)))));
    var unchanged = keysBefore.All(pair => keysAfter[pair.Key] == pair.Value);
    await File.WriteAllTextAsync(evidence, JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow, Passed = unchanged, Directory = directory, Terminal = installation.RootElement.GetProperty("TerminalId").GetString(), CreatedUtc = created, PristineCounts = counts, Before = before, After = after, RemovedUnusedBootstrapRows = removed, KeysBefore = keysBefore, KeysAfter = keysAfter, KeysUnchanged = unchanged, Scope = "Deliberately sparse NEW current-schema synthetic fixture setup before first population. No accepted/protected fixture, existing stock/user effects, schema/DDL, reseed, migration or production service claim. Later selected-position allocation is tested separately through the normal UI/service." }, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine("PRISTINE_SPARSE_FIXTURE_SETUP_PASS"); return unchanged ? 0 : 1;
}
catch (Exception exception)
{
    await File.WriteAllTextAsync(evidence, JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow, Passed = false, SafeError = exception.GetType().Name, Scope = "Pristine setup failed/transaction rolls back; no raw exception or credentials persisted." }));
    Console.WriteLine("PRISTINE_SPARSE_FIXTURE_SETUP_FAILED_" + exception.GetType().Name); return 1;
}
