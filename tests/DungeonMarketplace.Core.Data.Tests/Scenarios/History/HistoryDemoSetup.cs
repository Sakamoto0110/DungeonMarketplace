using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Persistence;
using Microsoft.Data.SqlClient;

namespace DungeonMarketplace.Core.Data.Tests;

/// <summary>One explicit new demo fixture, through existing services. No old-installation maintenance or raw business-row seeding.</summary>
internal static class HistoryDemoSetup
{
    internal static async Task<int> RunAsync(string requestedDirectory, string requestedOutput)
    {
        var directory = Path.GetFullPath(requestedDirectory); var output = Path.GetFullPath(requestedOutput);
        const string root = "C:\\Users\\Nekovih\\dev\\DungeonMarketplace";
        if (!directory.StartsWith(root + "\\work\\fresh-demo\\functional-history-", StringComparison.OrdinalIgnoreCase)
            || !output.StartsWith(root + "\\qualification\\desktop\\mcp-navigation-history-20261128-01\\", StringComparison.OrdinalIgnoreCase)
            || Directory.Exists(directory) || Directory.Exists(output)) return 2;
        Directory.CreateDirectory(output);
        try
        {
            var config = await FreshDemoProvisioner.CreateAsync(directory);
            await File.WriteAllTextAsync(Path.Combine(directory, "functional-fixture.json"), JsonSerializer.Serialize(new { AuthorizedSyntheticDevelopment = true, OwnerPreparedInstallation = false,
                Scope = "Dedicated delivery15 history fixture. Real ACE/SQL, substituted catalog/board and accelerated clock only during explicit setup. Normal WPF reopen uses no substituted board." }));
            var clock = new AcceleratedClock(); var board = new ScriptedBoard(clock); var source = new CatalogSource();
            source.Projection = (resource, language) => new ProductSnapshot(Guid.NewGuid(), resource, resource.Collection == "monsters" ? "Goblin • qualificação de histórico" : "Poção • qualificação de histórico",
                "Explicit synthetic catalog fixture; no live HTTP", language, "pt-BR", false, 0, 1);
            using var sink = new SqlEventSink(config.SqlConnection);
            var store = await AccessStore.OpenAsync(Path.Combine(directory, "marketplace.accdb"), config.TerminalId);
            var keys = await IdentityKeys.OpenAsync(Path.Combine(directory, "identity.dpapi"), store.CreatedNew);
            await using var market = new Marketplace(store, keys, clock, board, source, sink);
            board.OutsideTransaction = () => store.ActiveTransactions == 0; source.OutsideTransaction = () => store.ActiveTransactions == 0;
            await market.RecoverAsync(); await market.ProvisionDemoStaffAsync();
            var administrator = Check.Success(await market.LoginAsync("neko-adm", "123456"), "Administrator setup login");
            var superuser = Check.Success(await market.LoginAsync("neko-su", "123456"), "Superuser setup login");
            var op = Check.Success(await market.LoginAsync("neko-op", "123456"), "Operator setup login");
            var passwordBytes = Encoding.UTF8.GetBytes("History!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)));
            await File.WriteAllBytesAsync(Path.Combine(directory, "synthetic-account.dpapi"), ProtectedData.Protect(passwordBytes, null, DataProtectionScope.CurrentUser));
            var password = Encoding.UTF8.GetString(passwordBytes); CryptographicOperations.ZeroMemory(passwordBytes);
            var customer = Check.Success(await market.RegisterAsync(Guid.NewGuid(), "Aventureiro do histórico", "history-customer", "history-customer@qualification.example.com", password), "One public Welcome");
            var initial = Check.Success(await market.CreateAccountAsync(Context(administrator, "Explicit initial37 history fixture"),
                new AccountRegistrationRequest { PersonalName = "Aventureiro do histórico", Username = "history-initial", Email = "history-initial@qualification.example.com", Password = password, Role = Role.Common, InitialCredits = 37 }), "One separate InitialCredit37");
            var zero = Check.Success(await market.CreateAccountAsync(Context(superuser, "Explicit zero-credit staff history fixture"),
                new AccountRegistrationRequest { PersonalName = "Equipe do histórico", Username = "history-zero-super", Email = "history-zero-super@qualification.example.com", Password = password, Role = Role.Superuser, InitialCredits = 0 }), "Zero-credit staff has no ledger effect");
            password = "";
            async Task<(ProductSnapshot Product, SlotSnapshot Slot)> Stock(DispensingKind kind, int address, int quantity, long price)
            {
                var resource = new ExternalResourceKey("dnd5eapi", "2014", kind == DispensingKind.Spring ? "magic-items" : "monsters", kind == DispensingKind.Spring ? "potion-of-healing-common" : "goblin");
                var product = Check.Success(await market.ImportAsync(Context(administrator, "Synthetic history catalog setup"), resource, "pt-BR"), "History import");
                product = Check.Success(await market.ApproveAsync(Context(administrator, "Synthetic history approval"), product.ProductId), "History approval");
                product = Check.Success(await market.SetPriceAsync(Context(administrator, "Synthetic original history price"), product.ProductId, price, product.Revision), "History original price");
                var slot = (await market.GetSlotsAsync()).Single(row => row.Kind == kind && row.Address == address);
                slot = Check.Success(await market.AllocateAsync(Context(administrator, "Synthetic history allocation"), slot.SlotId, product.ProductId, kind == DispensingKind.Spring ? 5 : 1, slot.Revision), "History allocate");
                var exemplar = kind == DispensingKind.Locker ? new ExemplarSnapshot(Guid.NewGuid(), product.ProductId, "Grik • histórico", "Goblin", 7, "{\"str\":8,\"dex\":14}", "Explicit synthetic exemplar") : null;
                slot = Check.Success(await market.ReplenishAsync(Context(op, "Synthetic physical fixture contents"), slot.SlotId, product.ProductId, quantity, exemplar, slot.Revision), "History replenish");
                return (product, slot);
            }
            async Task<PurchaseSnapshot> Buy(SlotSnapshot slot, int quantity, params HardwareOutcome[] outcomes)
            {
                foreach (var outcome in outcomes) board.Outcomes.Enqueue(outcome);
                var quote = Check.Success(await market.QuoteAsync(customer.SessionId, slot.SlotId, quantity), "History original quote");
                return Check.Success(await market.PurchaseAsync(Context(customer, "Explicit substituted history withdrawal"), quote), "History purchase");
            }
            var fulfilledStock = await Stock(DispensingKind.Spring, 0, 3, 10);
            var fulfilled = await Buy(fulfilledStock.Slot, 2, HardwareOutcome.Accepted, HardwareOutcome.Accepted);
            var failedStock = await Stock(DispensingKind.Spring, 1, 1, 10);
            var failed = await Buy(failedStock.Slot, 1, HardwareOutcome.NoEffectProven);
            var unknownStock = await Stock(DispensingKind.Spring, 2, 2, 10);
            var unknown = await Buy(unknownStock.Slot, 2, HardwareOutcome.Unknown);
            var lockerStock = await Stock(DispensingKind.Locker, 0, 1, 80);
            var locker = await Buy(lockerStock.Slot, 1, HardwareOutcome.Accepted);
            var credits = Check.Success(await market.GetCreditFlowAsync(administrator.SessionId, new(null, clock.UtcNow.AddDays(-1), clock.UtcNow.AddDays(1), 200)), "Original charges");
            var originalCharge = credits.First(row => row.Kind == "Charge" && row.Amount == -10);
            Check.Success(await market.RefundAsync(Context(administrator, "Estorno parcial de qualificação"), originalCharge.EntryId, 4), "Original charge partial refund");
            var currentProduct = (await market.GetProductsAsync()).Single(row => row.ProductId == unknownStock.Product.ProductId);
            Check.Success(await market.SetPriceAsync(Context(administrator, "Later price must not rewrite historical terms"), currentProduct.ProductId, 29, currentProduct.Revision), "Later catalog price29");
            var query = new HistoryQuery(clock.UtcNow.AddYears(-1), clock.UtcNow.AddYears(1), PageSize: 2);
            var first = Check.Success(await market.BrowseHistoryAsync(administrator.SessionId, query), "Initial history batch");
            Check.Success(await market.AdjustAsync(Context(administrator, "Correção sintética de histórico"), customer.UserId, 25), "One explicit manual adjustment25");
            var stale = Check.Success(await market.BrowseHistoryAsync(administrator.SessionId, query with { Offset = 2, Revision = first.Revision }), "Changed revision detected");
            Check.True(stale.ResetRequired && stale.Entries.Count == 0, "Append invalidates offsets without publishing stale rows");
            var entries = new List<HistoryEntrySnapshot>(); string? revision = null; var offset = 0;
            while (true)
            {
                var page = Check.Success(await market.BrowseHistoryAsync(administrator.SessionId, query with { Offset = offset, Revision = revision }), "Complete history batch");
                Check.True(!page.ResetRequired, "Stable complete history"); entries.AddRange(page.Entries); revision = page.Revision; offset += page.Entries.Count; if (!page.HasMore) break;
            }
            Check.Equal(11, entries.Count, "Seven ledger movements plus four distinct withdrawal summaries");
            Check.Equal(entries.Count, entries.Select(row => (row.Kind, row.Id)).Distinct().Count(), "No duplicate paged records");
            foreach (var actor in new SessionSnapshot?[] { null, customer, op })
                Check.Equal(actor is null ? ResultCode.Unauthenticated : ResultCode.Forbidden, (await market.BrowseHistoryAsync(actor?.SessionId ?? Guid.Empty, query)).Code, "Financial history role boundary");
            var summaries = entries.Where(row => row.Withdrawal is not null).Select(row => row.Withdrawal!).ToArray();
            Check.True(entries.Where(row => row.Kind == "Withdrawal").All(row => row.Amount == 0), "Summary never adds a duplicate ledger debit");
            var historyFulfilled = summaries.Single(row => row.PurchaseId == fulfilled.PurchaseId); var historyFailed = summaries.Single(row => row.PurchaseId == failed.PurchaseId);
            var historyUnknown = summaries.Single(row => row.PurchaseId == unknown.PurchaseId); var historyLocker = summaries.Single(row => row.PurchaseId == locker.PurchaseId);
            Check.True(historyFulfilled.ChargedCredits == 20 && historyFulfilled.Quantity == 2 && historyFulfilled.Units.All(row => row.OriginalUnitPrice == 10), "Two frozen10 unit charges after current price29");
            Check.True(historyFailed.ChargedCredits == 0 && historyFailed.HeldCredits == 0 && historyFailed.Units.Single().State == UnitState.FailedNoEffect, "NoEffect has no debit/reserve");
            Check.True(historyUnknown.ChargedCredits == 0 && historyUnknown.HeldCredits == 10 && historyUnknown.Units.Any(row => row.State == UnitState.Unknown && row.HeldCredits == 10), "Unknown retains original10 despite current29");
            Check.True(historyLocker.Position == "A1" && historyLocker.ExemplarName == "Grik • histórico" && historyLocker.ChargedCredits == 80, "Locker identity and original charge");
            Check.True(entries.Any(row => row.Kind == "Adjustment" && row.Amount == 25 && row.ActorUsername == "neko-adm" && row.Reason == "Correção sintética de histórico")
                && entries.Any(row => row.Kind == "Refund" && row.Amount == 4 && row.OriginalChargeId == originalCharge.EntryId), "Manual actor/reason/ref preserved");
            var sync = new SyncService(store, sink, clock); var status = await sync.TickAsync();
            for (var attempt = 0; status.PendingCount > 0 && attempt < 10; attempt++) status = await sync.TickAsync();
            Check.True(status.PendingCount == 0 && status.ConflictCount == 0, "Real SQL convergence");
            var wallet = Check.Success(await market.GetOwnAsync(customer.SessionId), "History wallet");
            Check.True(wallet.PostedCredits == 929 && wallet.HeldCredits == 10 && wallet.AvailableCredits == 919, "Exact authorized fixture wallet, no double-counted summary");
            await using var sql = new SqlConnection(config.SqlConnection); await sql.OpenAsync();
            using var receiptCommand = new SqlCommand("SELECT COUNT(*) FROM DmpInbox", sql); var receipts = Convert.ToInt32(await receiptCommand.ExecuteScalarAsync());
            var result = new { Passed = true, Scope = "One-time marked fixture setup and focused read-service assertions. Actual ACE16/SQL; substituted catalog, board and accelerated clock. No serial/emulator/physical actuation; normal WPF reopen uses actual stored data with no substitute board.", config.TerminalId, config.DatabaseName,
                Fixture = directory, Accounts = 6, LedgerEntries = 7, HistoryRows = entries.Count, SqlReceipts = receipts, Wallet = wallet,
                Purchases = new[] { fulfilled.PurchaseId, failed.PurchaseId, unknown.PurchaseId, locker.PurchaseId }, OriginalSpringPrice = 10, CurrentSpringPrice = 29,
                Welcome = 1000, InitialCredit = 37, Adjustment = 25, Refund = 4, SpringCharges = 20, LockerCharge = 80, UnknownHold = 10,
                AppendResetPassed = true, CompletePagingPassed = true, RoleBoundariesPassed = true, SummaryDoubleCountingPrevented = true, BoardSubstituteHandoffs = board.HandoffCount,
                ProtectedCredentialRoute = "synthetic-account.dpapi; never output/decrypt except in memory" };
            await File.WriteAllTextAsync(Path.Combine(output, "setup-results.json"), JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine("HISTORY_FIXTURE_SETUP_PASS"); return 0;
        }
        catch (Exception exception)
        {
            await File.WriteAllTextAsync(Path.Combine(output, "setup-results.json"), JsonSerializer.Serialize(new { Passed = false, SafeError = exception.GetType().Name, Assertion = exception is AssertionFailure ? exception.Message : null, Scope = "Partial new fixture retained; never blindly replay setup." }));
            Console.WriteLine("HISTORY_FIXTURE_SETUP_FAIL " + exception.GetType().Name); return 1;
        }
    }
    private static CommandContext Context(SessionSnapshot actor, string reason) => new(Guid.NewGuid(), actor.SessionId, reason);
}
