using System.Security.Cryptography;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Persistence;
using Microsoft.Data.SqlClient;

namespace DungeonMarketplace.Core.Data.Tests;

/// <summary>Reopen the already prepared new fixture; SELECT-only business verification, no recovery, seeds or grants.</summary>
internal static class HistoryDemoRead
{
    internal static async Task<int> RunAsync(string requestedDirectory, string requestedOutput)
    {
        var directory = Path.GetFullPath(requestedDirectory); var output = Path.GetFullPath(requestedOutput);
        const string root = "C:\\Users\\Nekovih\\dev\\DungeonMarketplace";
        if (!directory.StartsWith(root + "\\work\\fresh-demo\\functional-history-", StringComparison.OrdinalIgnoreCase)
            || !output.StartsWith(root + "\\qualification\\desktop\\mcp-navigation-history-20261128-01\\", StringComparison.OrdinalIgnoreCase)
            || !File.Exists(Path.Combine(directory, "functional-fixture.json")) || Directory.Exists(output)) return 2;
        Directory.CreateDirectory(output);
        try
        {
            var config = await FreshDemoProvisioner.LoadAsync(directory); var clock = new AcceleratedClock(); var board = new ScriptedBoard(clock); var source = new CatalogSource();
            var store = await AccessStore.OpenAsync(Path.Combine(directory, "marketplace.accdb"), config.TerminalId);
            var keys = await IdentityKeys.OpenAsync(Path.Combine(directory, "identity.dpapi"), false);
            using var sink = new SqlEventSink(config.SqlConnection); await using var market = new Marketplace(store, keys, clock, board, source, sink);
            var actor = Check.Success(await market.LoginAsync("neko-adm", "123456"), "Read-only existing actor login");
            var query = new HistoryQuery(new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero), new(2100, 1, 1, 0, 0, 0, TimeSpan.Zero), PageSize: 100);
            var page = Check.Success(await market.BrowseHistoryAsync(actor.SessionId, query), "Final linked history projection");
            Check.Equal(11, page.TotalCount, "One-time fixture history retained");
            var ledger = page.Entries.Where(row => row.Withdrawal is null).ToDictionary(row => row.Id);
            var units = page.Entries.Where(row => row.Withdrawal is not null).SelectMany(row => row.Withdrawal!.Units).ToDictionary(row => row.UnitId);
            Check.Equal(7, ledger.Count, "Seven actual ledger movements");
            Check.Equal(966L, ledger.Values.Sum(row => row.Amount), "Ledger-only sum excludes four withdrawal summaries");
            Check.True(page.Entries.Where(row => row.Withdrawal is not null).All(row => row.Amount == 0), "No duplicated summary debit");
            Check.True(ledger.Values.Count(row => row.RelatedItem is not null) == 4, "Three charges and one refund have readable persisted item links");
            await using var sql = new SqlConnection(config.SqlConnection); await sql.OpenAsync();
            var sqlLedger = new List<object>();
            using (var command = new SqlCommand("""
                SELECT L.EntryId,L.UserId,L.Amount,L.Kind,L.ActorId,L.Reason,L.OperationId,L.OriginalChargeId,
                       U.UnitId,U.UnitIndex,U.UnitPrice,P.PurchaseId,S.Label,R.Name,E.Name
                FROM DmpLedgerRow L
                LEFT JOIN DmpLedgerRow O ON O.TerminalId=L.TerminalId AND O.EntryId=L.OriginalChargeId
                LEFT JOIN DmpUnitRow U ON U.TerminalId=L.TerminalId AND U.UnitId=CASE WHEN L.Kind=N'Refund' THEN O.UnitId ELSE L.UnitId END
                LEFT JOIN DmpPurchaseRow P ON P.TerminalId=U.TerminalId AND P.PurchaseId=U.PurchaseId
                LEFT JOIN DmpSlotRow S ON S.TerminalId=P.TerminalId AND S.SlotId=P.SlotId
                LEFT JOIN DmpProductRow R ON R.TerminalId=P.TerminalId AND R.ProductId=P.ProductId
                LEFT JOIN DmpExemplarRow E ON E.TerminalId=P.TerminalId AND E.ExemplarId=P.ExemplarId
                WHERE L.TerminalId=@terminal
                """, sql))
            {
                command.Parameters.AddWithValue("@terminal", config.TerminalId); await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var id = Guid.Parse(reader.GetString(0)); var local = ledger[id];
                    Check.True(local.UserId == Guid.Parse(reader.GetString(1)) && local.Amount == reader.GetInt64(2) && local.Kind == reader.GetString(3)
                        && local.ActorId == Guid.Parse(reader.GetString(4)) && local.Reason == reader.GetString(5) && local.OperationId == Guid.Parse(reader.GetString(6)), "Actual SQL ledger identity/amount/actor/reason/operation");
                    var original = reader.GetString(7); Check.Equal(string.IsNullOrEmpty(original) ? null : (Guid?)Guid.Parse(original), local.OriginalChargeId, "SQL original refund reference");
                    if (local.RelatedItem is { } item)
                        Check.True(item.UnitId == Guid.Parse(reader.GetString(8)) && item.UnitIndex == reader.GetInt32(9) && item.OriginalUnitPrice == reader.GetInt64(10)
                            && item.PurchaseId == Guid.Parse(reader.GetString(11)) && item.Position == reader.GetString(12) && item.ProductName == reader.GetString(13)
                            && item.ExemplarName == (reader.IsDBNull(14) ? null : reader.GetString(14)), "Actual SQL human item/position/unit link");
                    sqlLedger.Add(new { local.Id, local.Kind, local.Amount, local.ActorUsername, local.Reason, local.OriginalChargeId, local.RelatedItem });
                }
            }
            Check.Equal(7, sqlLedger.Count, "SQL complete ledger count");
            using (var command = new SqlCommand("SELECT U.UnitId,U.State,U.UnitPrice,H.Credits,H.Status FROM DmpUnitRow U JOIN DmpHoldRow H ON H.TerminalId=U.TerminalId AND H.UnitId=U.UnitId WHERE U.TerminalId=@terminal", sql))
            {
                command.Parameters.AddWithValue("@terminal", config.TerminalId); await using var reader = await command.ExecuteReaderAsync(); var count = 0;
                while (await reader.ReadAsync())
                {
                    var unit = units[Guid.Parse(reader.GetString(0))]; count++;
                    Check.True((int)unit.State == reader.GetInt32(1) && unit.OriginalUnitPrice == reader.GetInt64(2)
                        && unit.HeldCredits == (reader.GetInt32(4) == 0 ? reader.GetInt64(3) : 0), "Actual SQL disposition/original price/active hold");
                }
                Check.Equal(6, count, "All original units checked");
            }
            using var receiptsCommand = new SqlCommand("SELECT COUNT(*) FROM DmpInbox WHERE TerminalId=@terminal", sql); receiptsCommand.Parameters.AddWithValue("@terminal", config.TerminalId);
            var receipts = Convert.ToInt32(await receiptsCommand.ExecuteScalarAsync()); Check.Equal(76, receipts, "No new business/sync effects after setup and WPF reads");
            var again = Check.Success(await market.BrowseHistoryAsync(actor.SessionId, query), "Stable SELECT-only repeat");
            Check.Equal(page.Revision, again.Revision, "History projection unchanged by reads");
            Check.True(board.HandoffCount == 0 && board.ProbeCount == 0 && source.Calls == 0, "No board/catalog dependency exercised during reopen verification");
            var hashes = new List<object>();
            foreach (var assembly in new[] { typeof(HistoryDemoRead).Assembly, typeof(HistoryQuery).Assembly, typeof(Marketplace).Assembly })
            { await using var file = File.OpenRead(assembly.Location); hashes.Add(new { assembly.Location, Sha256 = Convert.ToHexString(await SHA256.HashDataAsync(file)), Mvid = assembly.ManifestModule.ModuleVersionId }); }
            await File.WriteAllTextAsync(Path.Combine(output, "results.json"), JsonSerializer.Serialize(new { Passed = true, Scope = "Existing marked fixture read-only business verification with actual ACE and SQL projections. Normal existing-credential login only creates an in-memory session; no recovery/provisioning/setup/grant/write commands.",
                config.TerminalId, config.DatabaseName, History = page, SqlLedger = sqlLedger, SqlReceipts = receipts, Assemblies = hashes, CatalogCalls = source.Calls, BoardHandoffs = board.HandoffCount }, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine("HISTORY_READ_ONLY_REOPEN_PASS"); return 0;
        }
        catch (Exception exception)
        {
            await File.WriteAllTextAsync(Path.Combine(output, "results.json"), JsonSerializer.Serialize(new { Passed = false, SafeError = exception.GetType().Name, Assertion = exception is AssertionFailure ? exception.Message : null }));
            Console.WriteLine("HISTORY_READ_ONLY_REOPEN_FAIL " + exception.GetType().Name); return 1;
        }
    }
}
