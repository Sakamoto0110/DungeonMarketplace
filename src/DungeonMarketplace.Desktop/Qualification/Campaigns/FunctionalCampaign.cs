using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Integrations;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

/// <summary>Explicit synthetic fixture only. Exercises normal WPF identity and purchase actions;
/// confirmation is programmatic and never represented as native input.</summary>
internal sealed partial class FunctionalCampaign(App app, string output)
{
    private readonly List<object> _steps = [];
    private readonly ConcurrentQueue<SerialTraffic> _traffic = new();
    private MarketplaceViewModel Model => app.Model!;
    private DemoRuntime Runtime => app.Runtime!;
    private const string Username = "functional-adventurer";
    internal static async Task RunAsync(App app, string scenario, string output)
    {
        var campaign = new FunctionalCampaign(app, output); var clock = Stopwatch.StartNew();
        try
        {
            if (scenario != "functional-fault-gates-disabled" && !scenario.StartsWith("functional-operator-", StringComparison.Ordinal) && (!app.Runtime!.DevelopmentToolsEnabled || !File.Exists(Path.Combine(app.Runtime.DirectoryPath, "functional-fixture.json")))) throw new CheckFailure("Explicit marked functional fixture required");
            if (scenario.StartsWith("functional-operator-", StringComparison.Ordinal) && !File.Exists(Path.Combine(app.Runtime!.DirectoryPath, "functional-fixture.json"))) throw new CheckFailure("Marked new operator fixture required");
            if (scenario is "functional-operator-popup-setup" or "functional-operator-popup-setup-resume") await campaign.SystemPopupSetupAsync(scenario.EndsWith("resume", StringComparison.Ordinal));
            else if (scenario == "functional-operator-popup-accounts") await campaign.SystemPopupAccountsAsync();
            else if (scenario == "functional-operator-popup-scroll") await campaign.SystemPopupScrollProbeAsync();
            else if (scenario == "functional-operator-popup-reopen") await campaign.SystemPopupReopenAsync();
            else if (scenario == "functional-operator-validation") await campaign.OperatorValidationAsync();
            else if (scenario is "functional-operator-catalog-import-fence" or "functional-operator-catalog-import-valid") await campaign.CatalogImportFenceAsync(scenario.EndsWith("fence", StringComparison.Ordinal));
            else if (scenario is "functional-operator-catalog" or "functional-operator-catalog-reopen" or "functional-operator-catalog-captures") await campaign.CatalogPreparationAsync(scenario != "functional-operator-catalog", scenario.EndsWith("captures", StringComparison.Ordinal));
            else if (scenario == "functional-operator-stock-freshness") await campaign.OperatorStockFreshnessAsync();
            else if (scenario == "functional-operator-idle300") await campaign.OperatorIdle300Async();
            else if (scenario is "functional-operator-normal" or "functional-operator-reopen" or "functional-operator-logoff" or "functional-operator-captures") await campaign.OperatorFollowupAsync(scenario.EndsWith("reopen", StringComparison.Ordinal), scenario.EndsWith("logoff", StringComparison.Ordinal), scenario.EndsWith("captures", StringComparison.Ordinal));
            else if (scenario == "functional-business") await campaign.BusinessAsync();
            else if (scenario == "functional-offline-sell") await campaign.OfflineSaleAsync();
            else if (scenario == "functional-reopen-sync") await campaign.ReopenSyncAsync();
            else if (scenario == "functional-stocked-ui") await campaign.StockedUiAsync();
            else if (scenario == "functional-idle-native") await campaign.IdleNativeAsync();
            else if (scenario == "functional-late-purchase") await campaign.LatePurchaseAsync();
            else if (scenario == "functional-modal-negative") await campaign.ModalNegativeAsync();
            else if (scenario == "functional-ack-crash") await campaign.AckCrashAsync();
            else if (scenario is "functional-pending-ui-fatal" or "functional-pending-external-kill") await campaign.PendingCrashAsync(scenario.EndsWith("external-kill", StringComparison.Ordinal));
            else if (scenario == "functional-empty-test") await campaign.EmptyTestAsync();
            else if (scenario == "functional-observers") await campaign.ObserversAsync();
            else if (scenario == "functional-navigation-errors") await campaign.NavigationErrorsAsync();
            else if (scenario == "functional-surfaces") await campaign.SurfacesAsync();
            else if (scenario == "functional-report-failure") await campaign.ReportFailureAsync();
            else if (scenario == "functional-staff-operations") await campaign.StaffOperationsAsync();
            else if (scenario == "functional-auth-races") await campaign.AuthenticationRacesAsync();
            else if (scenario == "functional-pcb-visual") await campaign.PcbVisualAsync();
            else if (scenario is "functional-status-native" or "functional-status-native-absent") await campaign.StatusNativeAsync(scenario.EndsWith("absent",StringComparison.Ordinal));
            else if (scenario is "functional-receive-no-reply" or "functional-receive-io-error") await campaign.ReceiveClassificationAsync(scenario.EndsWith("no-reply",StringComparison.Ordinal));
            else if (scenario is "functional-fault-gates" or "functional-fault-gates-disabled") await campaign.FaultGatesAsync(scenario.EndsWith("disabled", StringComparison.Ordinal));
            else if (scenario == "functional-idle-staff-unknown") await campaign.IdleStaffUnknownAsync();
            else if (scenario == "functional-lease-wait") { await campaign.Save("lease-ready.json", new { Pid = Environment.ProcessId, campaign.Runtime.Configuration.TerminalId }); var waiting = Stopwatch.StartNew(); while (!File.Exists(Path.Combine(output, "lease-release")) && waiting.Elapsed < TimeSpan.FromSeconds(60)) await Task.Delay(100); }
            else throw new CheckFailure("Unknown functional scenario");
            await campaign.Save("scenario-results.json", new { Passed = true, Scenario = scenario, Pid = Environment.ProcessId, ElapsedMs = clock.ElapsedMilliseconds, Steps = campaign._steps, Mode = "In-process normal WPF actions with explicit synthetic confirmation; not native UI input" });
        }
        catch (Exception exception)
        { await campaign.Save("scenario-results.json", new { Passed = false, Scenario = scenario, Pid = Environment.ProcessId, ElapsedMs = clock.ElapsedMilliseconds, SafeError = exception.GetType().Name, Assertion = exception is CheckFailure ? exception.Message : null, ConsumerFrames = new System.Diagnostics.StackTrace(exception, false).GetFrames()?.Select(frame => frame.GetMethod()).Where(method => method?.DeclaringType?.Namespace?.StartsWith("DungeonMarketplace", StringComparison.Ordinal) == true).Take(8).Select(method => method!.DeclaringType!.Name + "." + method.Name).ToArray(), Steps = campaign._steps }); }
        finally
        { await campaign.Save("campaign-traffic.json", campaign._traffic.ToArray()); await campaign.Save("startup-and-serial.json", new { app.Runtime!.BoardReadiness, app.Runtime.Serial?.Counters, app.SerialObservations }); await app.StopAsync(); }
    }
    private async Task Check(string id, bool passed, object evidence)
    {
        var entry = new { Id = id, Passed = passed, Utc = DateTimeOffset.UtcNow, Evidence = evidence }; _steps.Add(entry);
        await Save(id + ".json", entry); await Save("scenario-progress.json", _steps);
        if (!passed) throw new CheckFailure(id);
    }
    private Task Save(string name, object value) => File.WriteAllTextAsync(Path.Combine(output, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
    private static T Value<T>(Result<T> result) => result.Code == ResultCode.Succeeded && result.Value is not null ? result.Value : throw new CheckFailure("Service result " + result.Code);
    private Task<WalletSnapshot> Wallet() => Model.Work(async token => Value(await Runtime.Market.GetOwnAsync(Model.Session!.SessionId, token)));
    private Task<IReadOnlyList<PurchaseSnapshot>> History() => Model.Work(token => Runtime.Market.GetOwnHistoryAsync(Model.Session!.SessionId, token));
    private Task<object> Snapshot() => Model.Work(async token => (object)new { Wallet = Value(await Runtime.Market.GetOwnAsync(Model.Session!.SessionId, token)), Slots = await Runtime.Market.GetSlotsAsync(token), History = await Runtime.Market.GetOwnHistoryAsync(Model.Session.SessionId, token), Sync = await Runtime.Sync.GetStatusAsync(token), Counters = Runtime.Serial?.Counters });
    private async Task Login(string username)
    {
        await Model.SignOutAsync(); var credential = username.StartsWith("neko-", StringComparison.Ordinal) ? "123456" : await DesktopCampaign.Credential(Runtime.DirectoryPath);
        var success = await Model.AuthenticateAsync(false, "", username, "", credential, Guid.NewGuid());
        await Check("login-" + username + "-" + _steps.Count, success, new { Model.LastAuthenticationResult, User = Model.Session is { } session ? new { session.UserId, session.Username, session.Role } : null });
    }
    private async Task BusinessAsync()
    {
        await Check("typed-startup-readiness", Runtime.Serial is not null && Runtime.BoardReadiness.Count == 2 && Runtime.BoardReadiness.All(board => board.Ready), new { Runtime.BoardReadiness, Runtime.Serial?.Counters, app.SerialObservations, Scope = "Actual COM identity probes before business admission; app transport record includes dispatcher/thread evidence" });
        var serial = Runtime.Serial!; var previous = serial.Observe; serial.Observe = traffic => { _traffic.Enqueue(traffic); previous?.Invoke(traffic); };
        var credential = await DesktopCampaign.Credential(Runtime.DirectoryPath);
        var registered = await Model.AuthenticateAsync(true, "Ana", Username, "functional-adventurer@example.com", credential, Guid.NewGuid());
        var authenticated = registered || Model.LastAuthenticationResult == ResultCode.DuplicateUsername && await Model.AuthenticateAsync(false, "", Username, "", credential, Guid.NewGuid());
        var welcome = authenticated ? await Wallet() : null;
        await Check(registered ? "registration-welcome" : "existing-account-welcome-not-repeated", authenticated && welcome?.PostedCredits == 1000 && welcome.HeldCredits == 0, new { RegisteredThisRun = registered, Model.LastAuthenticationResult, Wallet = welcome, User = Model.Session is { } session ? new { session.UserId, session.PersonalName, session.Username, session.Role } : null });
        var firstUser = Model.Session!; await Model.SignOutAsync();
        var repeatedName = await Model.AuthenticateAsync(true, "Ana", "functional-adventurer-two", "functional-adventurer-two@example.com", credential, Guid.NewGuid());
        var repeatedAuthenticated = repeatedName || Model.LastAuthenticationResult == ResultCode.DuplicateUsername && await Model.AuthenticateAsync(false, "", "functional-adventurer-two", "", credential, Guid.NewGuid());
        await Check(repeatedName ? "repeated-personal-name-password" : "repeated-name-account-reopened", repeatedAuthenticated && Model.Session?.PersonalName == "Ana", new { CreatedThisRun = repeatedName, Model.LastAuthenticationResult, Wallet = repeatedAuthenticated ? await Wallet() : null });
        var duplicateName = await Model.AuthenticateAsync(true, "Other", Username, "functional-duplicate@example.com", credential, Guid.NewGuid()); var duplicateCode = Model.LastAuthenticationResult;
        await Check("unique-username", !duplicateName && duplicateCode == ResultCode.DuplicateUsername, new { duplicateName, Result = duplicateCode });
        var duplicateEmail = await Model.AuthenticateAsync(true, "Other", "functional-another", "functional-adventurer@example.com", credential, Guid.NewGuid()); duplicateCode = Model.LastAuthenticationResult;
        await Check("unique-email", !duplicateEmail && duplicateCode == ResultCode.DuplicateEmail, new { duplicateEmail, Result = duplicateCode });
        await Login(Username); var history = await History();
        await Check("own-history-isolation", history.Count == 0 && (await Wallet()).PostedCredits == 1000, new { History = history, Wallet = await Wallet(), FirstUser = firstUser.UserId });
        await Save("before-spring.json", await Snapshot());
        await WaitForSlotAsync("S1");
        await Model.NavigateAsync<SpringPage>(); var springPage = (SpringPage)NavigationService.Current!; springPage.SelectForVisualReview("S1", 3);
        var springSlot = springPage.SelectedSlot!; var initialCommands = serial.Counters.Sum(board => board.ActuationCommands);
        await springPage.PurchaseForQualificationAsync(text => { _steps.Add(new { Id = "synthetic-spring-confirmation", Text = text, NativeInput = false }); return Task.FromResult(true); });
        history = await History(); var springPurchase = history.SingleOrDefault(purchase => purchase.SlotId == springSlot.SlotId);
        await Save("after-spring.json", await Snapshot());
        var sends = _traffic.Where(row => row.BoardId == "PCB-A" && row.Direction == "TX" && row.Purpose == "Actuation").ToArray();
        var intervals = sends.Skip(1).Select((row, index) => Stopwatch.GetElapsedTime(_traffic.Where(ack => ack.Direction == "RX" && ack.AttemptId == sends[index].AttemptId).Max(ack => ack.MonotonicTimestamp), row.MonotonicTimestamp).TotalMilliseconds).ToArray();
        await Check("spring-three-real-units", springPurchase?.State == PurchaseState.Fulfilled && springPurchase.Units.Count == 3 && springPurchase.Units.All(unit => unit.State == UnitState.Fulfilled && unit.UnitPriceCredits == 10) && serial.Counters.Sum(board => board.ActuationCommands) == initialCommands + 3 && intervals.Length == 2 && intervals.All(ms => ms >= DispensingTiming.SpringMs), new { Purchase = springPurchase, IntervalsAfterAckMs = intervals, Counters = serial.Counters, Wallet = await Wallet(), ProductionAction = "SpringPage.PurchaseCoreAsync" });
        var commands = serial.Counters.Sum(board => board.ActuationCommands); var deniedStock = await Model.Work(token => Runtime.Market.QuoteAsync(Model.Session!.SessionId, springSlot.SlotId, 4, token));
        await Check("four-from-three-zero-actuation", deniedStock.Code == ResultCode.InsufficientStock && serial.Counters.Sum(board => board.ActuationCommands) == commands, new { deniedStock.Code, Counters = serial.Counters, Stock = (await Model.Work(token => Runtime.Market.GetSlotsAsync(token))).Single(slot => slot.SlotId == springSlot.SlotId) });
        await Login("neko-su"); var product = (await Model.Work(token => Runtime.Market.GetProductsAsync(token))).Single(row => row.ProductId == springSlot.ProductId);
        Value(await Model.Work(token => Runtime.Market.SetPriceAsync(Model.Context("Synthetic insufficient-credit setup"), product.ProductId, 500, product.Revision, token)));
        await Login(Username); var quote = Value(await Model.Work(token => Runtime.Market.QuoteAsync(Model.Session!.SessionId, springSlot.SlotId, 3, token)));
        var insufficient = await Model.Work(token => Runtime.Market.PurchaseAsync(Model.Context("Synthetic insufficient-credit rejection"), quote, token));
        await Check("insufficient-credit-zero-actuation", insufficient.Code == ResultCode.InsufficientCredit && serial.Counters.Sum(board => board.ActuationCommands) == commands, new { insufficient.Code, Quote = quote, Wallet = await Wallet(), Counters = serial.Counters });
        await Login("neko-su"); product = (await Model.Work(token => Runtime.Market.GetProductsAsync(token))).Single(row => row.ProductId == springSlot.ProductId);
        Value(await Model.Work(token => Runtime.Market.SetPriceAsync(Model.Context("Restore functional fixture price"), product.ProductId, 10, product.Revision, token)));
        await Login(Username); await Model.NavigateAsync<LockerPage>(); var lockerPage = (LockerPage)NavigationService.Current!; var lockerSlot = lockerPage.SelectedSlot!;
        await Save("before-locker.json", await Snapshot());
        var lockerBuying = lockerPage.PurchaseForQualificationAsync(text => { _steps.Add(new { Id = "synthetic-locker-confirmation", Text = text, NativeInput = false }); return Task.FromResult(true); });
        var deadline = Stopwatch.StartNew(); PurchaseSnapshot? early = null; SlotSnapshot? busy = null;
        while (deadline.Elapsed < TimeSpan.FromSeconds(4)) { early = (await History()).FirstOrDefault(purchase => purchase.SlotId == lockerSlot.SlotId); busy = (await Model.Work(token => Runtime.Market.GetSlotsAsync(token))).Single(slot => slot.SlotId == lockerSlot.SlotId); if (early?.State == PurchaseState.Fulfilled && busy.Busy) break; await Task.Delay(25); }
        await Check("locker-opening-early-fulfilled-busy", early?.State == PurchaseState.Fulfilled && busy?.Busy == true && !lockerBuying.IsCompleted, new { Purchase = early, Slot = busy, ElapsedMs = deadline.ElapsedMilliseconds, Wallet = await Wallet(), ProductionAction = "LockerPage.PurchaseCoreAsync; no pickup sensor is assumed" });
        await lockerBuying; await Save("after-locker.json", await Snapshot()); var wallet = await Wallet();
        await Check("exact-original-price-effects", wallet.PostedCredits == 945 && wallet.HeldCredits == 0 && (await History()).Count == 2 && serial.Counters.Sum(board => board.ActuationCommands) == commands + 1, new { Wallet = wallet, History = await History(), Counters = serial.Counters });
        var forbidden = await Model.Work(token => Runtime.Market.AdjustAsync(Model.Context("Synthetic direct common authorization check"), Model.Session!.UserId, 1, token));
        await Check("persisted-common-role-enforced", forbidden.Code == ResultCode.Forbidden, new { forbidden.Code, Wallet = await Wallet() });
        await Converge(); await Save("final-business-state.json", await Snapshot());
        await Model.SignOutAsync(); await Check("both-sessions-cleared", Model.Session is null && !NavigationService.Session.IsAuthenticated, new { CoreSession = Model.Session is not null, NavigationSession = NavigationService.Session.IsAuthenticated });
    }
    private async Task OfflineSaleAsync()
    {
        await Login(Username); await Check("reopened-wallet-history", (await Wallet()).PostedCredits == 945 && (await History()).Count == 2, new { Wallet = await Wallet(), History = await History() });
        await Login("neko-su"); Value(await Model.Work(token => Runtime.Market.AdmitDevelopmentFaultAsync(Model.Context("Explicit marked fixture client SQL outage"), "ClientOffline", token))); Runtime.Offline = true;
        await Login(Username); await Save("before-offline-sale.json", await Snapshot()); var commands = Runtime.Serial!.Counters.Sum(board => board.ActuationCommands);
        await WaitForSlotAsync("S1");
        await Model.NavigateAsync<SpringPage>(); var page = (SpringPage)NavigationService.Current!; page.SelectForVisualReview("S1", 1); await page.PurchaseForQualificationAsync(_ => Task.FromResult(true));
        var pending = await Model.Work(token => Runtime.Sync.TickAsync(token)); var wallet = await Wallet();
        await Check("offline-sale-durable-backlog", wallet.PostedCredits == 935 && wallet.HeldCredits == 0 && pending.PendingCount > 0 && Runtime.Serial.Counters.Sum(board => board.ActuationCommands) == commands + 1, new { Wallet = wallet, Pending = pending, History = await History(), Counters = Runtime.Serial.Counters, RemoteBoundary = "Explicit audited client unavailable; shared SQL remains running" });
        await Save("offline-before-restart.json", await Snapshot());
    }
    private async Task WaitForSlotAsync(string label)
    {
        var deadline = Stopwatch.StartNew(); SlotSnapshot? slot = null;
        while (deadline.Elapsed < TimeSpan.FromSeconds(10)) { slot = (await Model.Work(token => Runtime.Market.GetSlotsAsync(token))).Single(row => row.Label == label); if (!slot.Busy) break; await Task.Delay(50); }
        await Check("conservative-reuse-deadline-" + label, slot?.Busy == false, new { Slot = slot, ElapsedMs = deadline.ElapsedMilliseconds, Scope = "Actual persisted recovery deadline honored; no clock acceleration or reset" });
    }
    private async Task ReopenSyncAsync()
    {
        await Login(Username); var before = await Model.Work(token => Runtime.Sync.GetStatusAsync(token)); var commands = Runtime.Serial!.Counters.Sum(board => board.ActuationCommands);
        await Check("backlog-survived-restart", (await Wallet()).PostedCredits == 935 && before.PendingCount > 0 && (await History()).Count == 3, new { Wallet = await Wallet(), History = await History(), Before = before });
        await Converge(); await Model.Work(token => Runtime.Sync.TickAsync(token));
        await Check("sync-no-extra-actuation", Runtime.Serial.Counters.Sum(board => board.ActuationCommands) == commands && (await Wallet()).PostedCredits == 935, new { Wallet = await Wallet(), Status = await Model.Work(token => Runtime.Sync.GetStatusAsync(token)), Counters = Runtime.Serial.Counters });
        await Save("reopened-converged-state.json", await Snapshot());
    }
    private async Task Converge()
    {
        var state = await Model.Work(token => Runtime.Sync.GetStatusAsync(token));
        for (var tick = 0; tick < 20 && state.PendingCount > 0; tick++) { state = await Model.Work(token => Runtime.Sync.TickAsync(token)); await Save("sync-progress.json", state); if (state.PendingCount > 0) await Task.Delay(2100); }
        await Check("real-sql-convergence", state.PendingCount == 0 && state.ConflictCount == 0, state);
    }
    private sealed class CheckFailure(string message) : Exception(message);
}

