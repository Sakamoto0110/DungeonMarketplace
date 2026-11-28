using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

/// <summary>Explicit synthetic development harness. It runs the same WPF action/model paths;
/// programmatic calls are labeled and never presented as native input evidence.</summary>
internal static class DesktopCampaign
{
    internal static async Task RunAsync(App app, string scenario, string output)
    {
        if (scenario == "adoption-readonly") { await LockerCommandReview.RunWaveAsync(app, output); return; }
        if (scenario == "final-readonly-views") { await ReadOnlyFinalViews.RunAsync(app, output); return; }
        if (scenario is "idle-wake-review" or "idle-wake-fallback-review") { await IdleWakeReview.RunAsync(app, output, scenario == "idle-wake-fallback-review"); return; }
        if (scenario.StartsWith("functional-", StringComparison.Ordinal)) { await FunctionalCampaign.RunAsync(app, scenario, output); return; }
        var cases = new List<object>(); var timer = Stopwatch.StartNew();
        try
        {
            Require(app.Runtime?.DevelopmentToolsEnabled == true, "Synthetic development tools must be explicitly enabled");
            await Task.Delay(250); var model = app.Model!; var runtime = app.Runtime!;
            Require(model.Session is null, "Startup is anonymous");
            Directory.CreateDirectory(output);
            if (scenario.StartsWith("fault-", StringComparison.Ordinal))
            {
                Require(File.Exists(Path.Combine(runtime.DirectoryPath, "functional-fixture.json")), "Faults require an explicit marked functional fixture");
                var marker = Path.Combine(output, "fault-consumed.json");
                var prepared = Path.Combine(output, "fault-prepared.json");
                if (File.Exists(marker) || File.Exists(prepared))
                {
                    Require(model.Session is null, "Replacement is anonymous");
                    await Save(output, "replacement.json", new { Pid = Environment.ProcessId, Utc = DateTimeOffset.UtcNow, Anonymous = true, RuntimeReadiness = runtime.BoardReadiness, Serial = app.SerialObservations, Counters = runtime.Serial?.Counters, FirstShow = ((MainWindow)app.MainWindow).NativeEvents, FaultReplayed = false });
                    await Task.Delay(10000); await app.StopAsync(); return;
                }
                Require(await model.AuthenticateAsync(false, "", "neko-su", "", "123456", Guid.NewGuid()), "Persisted superuser login");
                var kind = scenario[6..];
                if (kind is "DispatcherHang" or "BriefStall") await Task.Delay(35000);
                var operation = Guid.NewGuid(); var context = model.Context("Explicit synthetic fault campaign " + scenario) with { OperationId = operation };
                await using (var intent = new FileStream(prepared, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { await JsonSerializer.SerializeAsync(intent, new { OldPid = Environment.ProcessId, Kind = kind, OperationId = operation, Utc = DateTimeOffset.UtcNow, State = "Prepared; replacement must not trigger again" }); await intent.FlushAsync(); intent.Flush(true); }
                var admitted = await model.Work(token => runtime.Market.AdmitDevelopmentFaultAsync(context, kind, token)); Success(admitted, "Audited single-use fault admission");
                await using (var file = new FileStream(marker, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { await JsonSerializer.SerializeAsync(file, new { OldPid = Environment.ProcessId, Kind = kind, OperationId = operation, Utc = DateTimeOffset.UtcNow }); await file.FlushAsync(); file.Flush(true); }
                var seeds = new[] { Convert.ToHexString(RandomNumberGenerator.GetBytes(24)), Convert.ToHexString(RandomNumberGenerator.GetBytes(24)), "synthetic." + Guid.NewGuid().ToString("N") + "@example.com" };
                var seedBytes = JsonSerializer.SerializeToUtf8Bytes(seeds);
                try { await File.WriteAllBytesAsync(Path.Combine(output, "redaction-seeds.dpapi"), ProtectedData.Protect(seedBytes, null, DataProtectionScope.CurrentUser)); }
                finally { CryptographicOperations.ZeroMemory(seedBytes); }
                await Save(output, "old-runtime-before-fault.json", new { Pid = Environment.ProcessId, Kind = kind, OperationId = operation, Readiness = runtime.BoardReadiness, Counters = runtime.Serial?.Counters, Serial = app.SerialObservations, Native = ((MainWindow)app.MainWindow).Capture("BeforeScopedFault"), Seeds = "Random synthetic values protected with CurrentUser DPAPI; never credentials" });
                model.ClearSession(); DevelopmentFaults.Trigger(kind, "Synthetic qualification fault password=" + seeds[0] + " token=" + seeds[1] + " contact=" + seeds[2]);
                if (kind == "BriefStall") { await Task.Delay(20000); await Save(output, "brief-stall.json", new { Pid = Environment.ProcessId, Survived = true, Anonymous = model.Session is null }); await app.StopAsync(); }
                return;
            }
            if (scenario == "populate")
            {
                Require(await model.AuthenticateAsync(false, "", "neko-su", "", "123456", Guid.NewGuid()), "Superuser logged in through real identity model");
                await NavigationService.SwitchPage<StaffStockPage>(); var staff = (StaffStockPage)NavigationService.Current!;
                var initial = await model.Work(token => runtime.Market.GetSlotsAsync(token)); Require(initial.Sum(slot => slot.OnHand) == 0, "Fresh stock is zero");
                var potions = Success(await staff.DiscoverCatalogAsync(new("equipment-categories", "potion"), "pt-BR"), "WPF potion category discovery");
                var potionKey = potions.First(member => member.Resource.Collection == "magic-items").Resource;
                var potion = Success(await staff.ImportCatalogResourceAsync(potionKey, "pt-BR"), "WPF potion member import");
                potion = Success(await staff.ImportCatalogResourceAsync(potionKey, "en"), "WPF repeated potion locale import");
                var spells = Success(await staff.DiscoverCatalogAsync(new("spells", null, 1), "pt-BR"), "WPF level-one spell discovery");
                var spell = Success(await staff.ImportCatalogResourceAsync(spells.First(member => member.Resource.Index == "alarm").Resource, "pt-BR"), "WPF level-one spell import");
                var goblin = Success(await staff.ImportCatalogResourceAsync(new("dnd5eapi", "2014", "monsters", "goblin"), "pt-BR"), "WPF goblin import");
                goblin = Success(await staff.ImportCatalogResourceAsync(goblin.Source, "en"), "WPF repeated goblin locale import");
                var importedStock = await model.Work(token => runtime.Market.GetSlotsAsync(token)); Require(importedStock.Sum(slot => slot.OnHand) == 0, "All WPF imports add zero stock");
                Require(goblin.CatalogVariants.SelectMany(v => v.Attributes).Any(a => a.Name == "hit_points" && a.Value == "7"), "Persisted imported goblin base HP7");
                await Save(output, "catalog-observation.json", new { Path = "Running WPF StaffStockPage public action methods also used by its commands; programmatic, not native input", Potion = potion, Spell = spell, Goblin = goblin, ZeroStock = true });
                cases.Add(new { Id = "WPF-IMPORT", Passed = true, RealHttp = true, RealSqlMaster = true, RealAccessCache = true });
                potion = await ApprovePrice(model, potion, 10); goblin = await ApprovePrice(model, goblin, 25); spell = await ApprovePrice(model, spell, 5);
                var spring = initial.First(slot => slot.Kind == DispensingKind.Spring); var locker = initial.First(slot => slot.Kind == DispensingKind.Locker);
                var spellAttempt = await model.Work(token => runtime.Market.AllocateAsync(model.Context("Synthetic spell allocation rejection"), spring.SlotId, spell.ProductId, 10, spring.Revision, token));
                Require(spellAttempt.Code == ResultCode.UnsupportedConfiguration, "Unconfigured physical spell rejected");
                spring = Success(await model.Work(token => runtime.Market.AllocateAsync(model.Context("Synthetic demo allocation"), spring.SlotId, potion.ProductId, 10, spring.Revision, token)), "Spring allocation");
                spring = Success(await model.Work(token => runtime.Market.ReplenishAsync(model.Context("Synthetic demo stock6"), spring.SlotId, potion.ProductId, 6, null, spring.Revision, token)), "Spring stock6");
                locker = Success(await model.Work(token => runtime.Market.AllocateAsync(model.Context("Synthetic demo allocation"), locker.SlotId, goblin.ProductId, 1, locker.Revision, token)), "Locker allocation");
                goblin = (await model.Work(token => runtime.Market.GetProductsAsync(token))).Single(product => product.ProductId == goblin.ProductId);
                var abilities = JsonSerializer.Serialize(goblin.CatalogVariants.First().Attributes.Where(a => new[] { "strength", "dexterity", "constitution", "intelligence", "wisdom", "charisma" }.Contains(a.Name)).ToDictionary(a => a.Name, a => int.Parse(a.Value)));
                var exemplar = new ExemplarSnapshot(Guid.NewGuid(), goblin.ProductId, "Grik", "Goblin", 7, abilities, "Exemplar sintético de demonstração");
                locker = Success(await model.Work(token => runtime.Market.ReplenishAsync(model.Context("Synthetic demo exemplar"), locker.SlotId, goblin.ProductId, 1, exemplar, locker.Revision, token)), "Locker stock1");
                await model.SignOutAsync(); await NavigationService.SwitchPage<HomePage>(); await Screenshot(app, output, "home.png");
                await NavigationService.SwitchPage<SpringPage>(); await Screenshot(app, output, "spring.png");
                await NavigationService.SwitchPage<LockerPage>(); await Task.Delay(500); await Screenshot(app, output, "locker.png");
                await Save(output, "population.json", new { SpringSlot = spring.SlotId, LockerSlot = locker.SlotId, SpringStock = 6, LockerStock = 1, Fixture = "Clearly synthetic retail price/stock/exemplar; live imported public source attributes" });
                cases.Add(new { Id = "WPF-SCREENS", Passed = true, SyntheticStock = true, ThreeScreensRendered = true });
            }
            else if (scenario == "complete-populate")
            {
                Require(await model.AuthenticateAsync(false, "", "neko-su", "", "123456", Guid.NewGuid()), "Superuser continuation login");
                var slots = await model.Work(token => runtime.Market.GetSlotsAsync(token)); var locker = slots.First(slot => slot.Kind == DispensingKind.Locker);
                Require(slots.Where(slot => slot.Kind == DispensingKind.Spring).Sum(slot => slot.OnHand) == 6 && locker.OnHand == 0, "Preserved partial fixture has Spring6 and empty allocated Locker");
                var goblin = (await model.Work(token => runtime.Market.GetProductsAsync(token))).Single(product => product.Source.Index == "goblin");
                var abilities = JsonSerializer.Serialize(goblin.CatalogVariants.First().Attributes.Where(a => new[] { "strength", "dexterity", "constitution", "intelligence", "wisdom", "charisma" }.Contains(a.Name)).ToDictionary(a => a.Name, a => int.Parse(a.Value)));
                var exemplar = new ExemplarSnapshot(Guid.NewGuid(), goblin.ProductId, "Grik", "Goblin", 7, abilities, "Exemplar sintético de demonstração");
                locker = Success(await model.Work(token => runtime.Market.ReplenishAsync(model.Context("Continue preserved demonstration seed"), locker.SlotId, goblin.ProductId, 1, exemplar, locker.Revision, token)), "Continue Locker stock1");
                await model.SignOutAsync(); await NavigationService.SwitchPage<HomePage>(); await Screenshot(app, output, "home.png");
                await NavigationService.SwitchPage<SpringPage>(); await Screenshot(app, output, "spring.png");
                await NavigationService.SwitchPage<LockerPage>(); await Task.Delay(500); await Screenshot(app, output, "locker.png");
                cases.Add(new { Id = "WPF-SCREENS", Passed = true, PreservedPartialFixture = true, SpringStock = 6, LockerStock = 1 });
            }
            else if (scenario == "purchase")
            {
                Require(runtime.Serial is not null, "Real release emulator required");
                var credential = await Credential(runtime.DirectoryPath); var username = "demo-adventurer";
                Require(await model.AuthenticateAsync(true, "Ana", username, "demo-adventurer@example.com", credential, Guid.NewGuid()), "Four-field registration via WPF identity action");
                var wallet = Success(await model.Work(token => runtime.Market.GetOwnAsync(model.Session!.SessionId, token)), "Welcome wallet"); Require(wallet.PostedCredits == 1000, "1000 welcome exactly once");
                await model.SignOutAsync();
                Require(await model.AuthenticateAsync(true, "Ana", "demo-adventurer-two", "demo-adventurer-two@example.com", credential, Guid.NewGuid()), "Repeated personal name and password accepted");
                Require(!await model.AuthenticateAsync(true, "Other", username, "duplicate-user@example.com", credential, Guid.NewGuid()), "Unique username rejected");
                Require(!await model.AuthenticateAsync(true, "Other", "another-user", "demo-adventurer@example.com", credential, Guid.NewGuid()), "Unique email rejected");
                await model.SignOutAsync(); Require(await model.AuthenticateAsync(false, "", username, "", credential, Guid.NewGuid()), "Username login");
                var user = model.Session!; var slots = await model.Work(token => runtime.Market.GetSlotsAsync(token)); var spring = slots.First(slot => slot.Kind == DispensingKind.Spring && slot.OnHand == 6); var locker = slots.First(slot => slot.Kind == DispensingKind.Locker && slot.OnHand == 1);
                var beforeCommands = runtime.Serial!.Counters.Sum(row => row.ActuationCommands); var before = Success(await model.Work(token => runtime.Market.GetOwnAsync(user.SessionId, token)), "Before wallet");
                var quantityDenied = await model.Work(token => runtime.Market.QuoteAsync(user.SessionId, spring.SlotId, 7, token)); Require(quantityDenied.Code == ResultCode.InsufficientStock, "Over-stock quantity rejected");
                var quote = Success(await model.Work(token => runtime.Market.QuoteAsync(user.SessionId, spring.SlotId, 3, token)), "Three-unit quote"); Require(quote.TotalCredits == 30, "Integer quantity total");
                var purchase = Success(await model.Work(token => runtime.Market.PurchaseAsync(model.Context("Synthetic WPF three-unit purchase"), quote, token)), "Three-unit purchase"); Require(purchase.State == PurchaseState.Fulfilled, "Three Spring units fulfilled");
                Require(runtime.Serial.Counters.Sum(row => row.ActuationCommands) == beforeCommands + 3, "One real command per Spring unit");
                var lockerQuote = Success(await model.Work(token => runtime.Market.QuoteAsync(user.SessionId, locker.SlotId, 1, token)), "Locker quote");
                var lockerTask = model.Work(token => runtime.Market.PurchaseAsync(model.Context("Synthetic WPF Locker purchase"), lockerQuote, token));
                await Task.Delay(1200);
                var early = (await model.Work(token => runtime.Market.GetOwnHistoryAsync(user.SessionId, token))).First(row => row.SlotId == locker.SlotId);
                Require(early.State == PurchaseState.Fulfilled && (await model.Work(token => runtime.Market.GetSlotsAsync(token))).Single(row => row.SlotId == locker.SlotId).Busy, "Locker opening fulfills while still busy before7500ms");
                var lockerPurchase = Success(await lockerTask, "Locker completion");
                var after = Success(await model.Work(token => runtime.Market.GetOwnAsync(user.SessionId, token)), "After wallet"); Require(after.PostedCredits == 945 && after.HeldCredits == 0, "Exact55 debit; no remaining holds");
                await NavigationService.SwitchPage<WalletPage>(); await Screenshot(app, output, "account.png");
                var permissionDenied = await model.Work(token => runtime.Market.AdjustAsync(model.Context("Denied common credit adjustment"), user.UserId, 1, token)); Require(permissionDenied.Code == ResultCode.Forbidden, "Direct common service bypass rejected");
                await model.SignOutAsync(); Require(model.Session is null && !NavigationService.Session.IsAuthenticated, "Both sessions clear");
                await Save(output, "purchase-observation.json", new { Before = before, After = after, Spring = purchase, Locker = lockerPurchase, EarlyLocker = early, Counters = runtime.Serial.Counters, BeforeCommands = beforeCommands, Source = "Real WPF process/model composition; actual ACE/SQL/COM/release emulator; synthetic account and stock" });
                cases.Add(new { Id = "WPF-PURCHASE", Passed = true, SpringCommands = 3, LockerCommands = 1, Posted = 945 });
            }
            else if (scenario == "reopen-offline")
            {
                Require(runtime.Serial is not null, "Actual release emulator required");
                var credential = await Credential(runtime.DirectoryPath); Require(await model.AuthenticateAsync(false, "", "demo-adventurer", "", credential, Guid.NewGuid()), "Persisted username login after reopen");
                var user = model.Session!; var before = Success(await model.Work(token => runtime.Market.GetOwnAsync(user.SessionId, token)), "Persisted wallet"); Require(before.PostedCredits == 945, "Welcome not repeated after restart");
                Require((await model.Work(token => runtime.Market.GetOwnHistoryAsync(user.SessionId, token))).Count == 2, "Same-store history persisted");
                await model.SignOutAsync(); Require(await model.AuthenticateAsync(false, "", "neko-su", "", "123456", Guid.NewGuid()), "Superuser offline fixture authorization");
                Success(await model.Work(token => runtime.Market.AdmitDevelopmentFaultAsync(model.Context("Synthetic client SQL outage"), "ClientOffline", token)), "Audited client fault"); runtime.Offline = true;
                await model.SignOutAsync(); Require(await model.AuthenticateAsync(false, "", "demo-adventurer", "", credential, Guid.NewGuid()), "Local login while SQL boundary unavailable");
                user = model.Session!; var spring = (await model.Work(token => runtime.Market.GetSlotsAsync(token))).First(slot => slot.Kind == DispensingKind.Spring && slot.OnHand == 3);
                var quote = Success(await model.Work(token => runtime.Market.QuoteAsync(user.SessionId, spring.SlotId, 1, token)), "Offline quote"); var commandsBefore = runtime.Serial!.Counters.Sum(row => row.ActuationCommands);
                var purchase = Success(await model.Work(token => runtime.Market.PurchaseAsync(model.Context("Synthetic offline purchase"), quote, token)), "Real Access offline sale"); Require(purchase.State == PurchaseState.Fulfilled, "Offline sale fulfilled");
                var offline = await model.Work(token => runtime.Sync.TickAsync(token)); Require(offline.PendingCount > 0, "Durable offline backlog retained");
                runtime.Offline = false; await Task.Delay(4500);
                SyncSnapshot status = offline; for (var tick = 0; tick < 10 && status.PendingCount > 0; tick++) { status = await model.Work(token => runtime.Sync.TickAsync(token)); if (status.PendingCount > 0) await Task.Delay(2000); }
                Require(status.PendingCount == 0 && status.ConflictCount == 0, "Backlog converged to real SQL");
                await model.Work(token => runtime.Sync.TickAsync(token)); Require(runtime.Serial.Counters.Sum(row => row.ActuationCommands) == commandsBefore + 1, "Sync/repeated tick emits no actuation");
                var after = Success(await model.Work(token => runtime.Market.GetOwnAsync(user.SessionId, token)), "Offline after wallet"); Require(after.PostedCredits == 935 && after.HeldCredits == 0, "One offline debit");
                await NavigationService.SwitchPage<WalletPage>(); await Screenshot(app, output, "account-after-offline.png");
                await Save(output, "offline-observation.json", new { Before = before, After = after, Offline = offline, Converged = status, Purchase = purchase, Counters = runtime.Serial.Counters, Scope = "Real ACE+COM+emulator+SQL; deliberately injected client remote boundary; shared server never stopped" });
                cases.Add(new { Id = "WPF-OFFLINE", Passed = true, Posted = 935, DuplicateActuation = false });
            }
            else if (scenario == "idle")
            {
                var credential = await Credential(runtime.DirectoryPath); Require(await model.AuthenticateAsync(false, "", "demo-adventurer", "", credential, Guid.NewGuid()), "Idle fixture login");
                await NavigationService.SwitchPage<WalletPage>();
                await Save(output, "idle-start.json", new { Utc = DateTimeOffset.UtcNow, Pid = Environment.ProcessId, SessionGeneration = model.Generation, NativeInput = "Separate external keyboard/mouse evidence required; this setup is programmatic" });
                var began = Stopwatch.StartNew();
                while (model.Session is not null && began.Elapsed < TimeSpan.FromSeconds(145)) await Task.Delay(250);
                Require(model.Session is null && NavigationService.Current is IdlePage && !NavigationService.Session.IsAuthenticated, "Actual120s inactivity clears both sessions and returns Idle");
                await Task.Delay(500); Require(!NavigationService.History.CanGoBack, "Automatic idle clears Back history and caches");
                await Screenshot(app, output, "idle-after.png"); cases.Add(new { Id = "WPF-IDLE", Passed = true, ElapsedMs = began.ElapsedMilliseconds, RealTimeoutMs = 120000, NativeInput = "Not established by programmatic setup" });
            }
            else throw new InvalidOperationException("Unknown synthetic scenario");
            if (app.Operations is { } operations) await Save(output, "inspection.json", operations.Snapshot());
            await Save(output, "scenario-results.json", new { Scenario = scenario, Passed = true, Utc = DateTimeOffset.UtcNow, ElapsedMs = timer.ElapsedMilliseconds, Pid = Environment.ProcessId, runtime.Configuration.TerminalId, runtime.Configuration.DatabaseName, Cases = cases });
        }
        catch (Exception exception)
        {
            await Save(output, "scenario-results.json", new { Scenario = scenario, Passed = false, Utc = DateTimeOffset.UtcNow, ElapsedMs = timer.ElapsedMilliseconds, Pid = Environment.ProcessId, SafeError = exception.GetType().Name, Assertion = exception is CampaignAssertion ? exception.Message : null, ConsumerFrames = new StackTrace(exception, false).GetFrames()?.Select(frame => frame.GetMethod()).Where(method => method?.DeclaringType?.Namespace?.StartsWith("DungeonMarketplace", StringComparison.Ordinal) == true).Take(8).Select(method => method!.DeclaringType!.Name + "." + method.Name).ToArray(), Cases = cases });
        }
        await app.StopAsync();
    }
    private static async Task<ProductSnapshot> ApprovePrice(MarketplaceViewModel model, ProductSnapshot product, long price)
    { product = Success(await model.Work(token => model.Runtime.Market.ApproveAsync(model.Context("Synthetic admin approval"), product.ProductId, token)), "Approval"); return Success(await model.Work(token => model.Runtime.Market.SetPriceAsync(model.Context("Synthetic retail price"), product.ProductId, price, product.Revision, token)), "Price"); }
    private static T Success<T>(Result<T> result, string assertion) { Require(result.Code == ResultCode.Succeeded && result.Value is not null, assertion + ": " + result.Code); return result.Value!; }
    private static void Require(bool condition, string assertion) { if (!condition) throw new CampaignAssertion(assertion); }
    private sealed class CampaignAssertion(string message) : Exception(message);
    internal static async Task<string> Credential(string directory)
    {
        var path = Path.Combine(directory, "synthetic-account.dpapi");
        if (!File.Exists(path)) { var value = Encoding.UTF8.GetBytes("Demo!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24))); try { await File.WriteAllBytesAsync(path, ProtectedData.Protect(value, null, DataProtectionScope.CurrentUser)); } finally { CryptographicOperations.ZeroMemory(value); } }
        var plaintext = ProtectedData.Unprotect(await File.ReadAllBytesAsync(path), null, DataProtectionScope.CurrentUser); try { return Encoding.UTF8.GetString(plaintext); } finally { CryptographicOperations.ZeroMemory(plaintext); }
    }
    private static Task Save(string output, string name, object value) => File.WriteAllTextAsync(Path.Combine(output, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
    private static async Task Screenshot(App app, string output, string name)
    {
        await Task.Delay(100); var element = (FrameworkElement)app.MainWindow; element.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)element.ActualWidth, (int)element.ActualHeight, 96, 96, PixelFormats.Pbgra32); bitmap.Render(element);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); using var file = File.Create(Path.Combine(output, name)); encoder.Save(file);
    }
}
