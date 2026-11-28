using System.Text.Json;
using System.Windows;
using DungeonMarketplace.Core;
using NekoLib.Navigation;
using NekoLib.Navigation.Contracts.Runtime;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task OperatorCaptureGate(string name, object facts)
    {
        await Save(name + ".ready.json", new { Utc = DateTimeOffset.UtcNow, Pid = Environment.ProcessId, Native = ((MainWindow)app.MainWindow).Capture(name), Facts = facts });
        var wait = System.Diagnostics.Stopwatch.StartNew(); while (!System.IO.File.Exists(System.IO.Path.Combine(output, name + ".go")) && wait.Elapsed.TotalSeconds < 90) await Task.Delay(50);
        if (!System.IO.File.Exists(System.IO.Path.Combine(output, name + ".go"))) throw new CheckFailure("Native capture gate not released: " + name);
    }
    private async Task OperatorFollowupAsync(bool reopen, bool logoffOnly = false, bool captureOnly = false)
    {
        await Check("operator-normal-composition", Runtime.DevelopmentToolsEnabled == logoffOnly && Runtime.Serial is { IsVerifiedEmulator: true } && Runtime.BoardReadiness.All(row => row.Ready), new { Runtime.DevelopmentToolsEnabled, Runtime.BoardReadiness, Scope = logoffOnly ? "Marked fixture opt-in only for the existing UI-result completion gate; native logoff uses normal visible button, no fault trigger" : "Actual new marked fixture; normal consumer diagnostics with development fault tools OFF" });
        var serial = Runtime.Serial!; var previous = serial.Observe; serial.Observe = row => { _traffic.Enqueue(row); previous?.Invoke(row); };
        await Login("neko-su");
        if (logoffOnly) { await OperatorLogoffAsync(); return; }
        if (captureOnly)
        {
            var before = await Model.Work(token => Runtime.Market.GetSlotsAsync(token));
            await Login("operator-adventurer"); await Model.NavigateAsync<WalletPage>();
            await OperatorCaptureGate("operator-account", new { Wallet = await Wallet(), Role = Model.Session!.Role.ToString() });
            await Login("neko-su"); await Model.NavigateAsync<StaffStockPage>(); var view = (StaffStockPage)NavigationService.Current!; await view.SelectSectionAsync("Testes do emulador");
            await OperatorCaptureGate("operator-system", new { DiagnosticButtons = 41, Runtime.DevelopmentToolsEnabled, Diagnostic = view.Diagnostics!.Evidence() });
            await Login("neko-op"); await Model.NavigateAsync<StaffStockPage>(); view = (StaffStockPage)NavigationService.Current!; await view.SelectSectionAsync("Estoque");
            view.StockEditor!.Select(DispensingKind.Spring, 0); view.StockEditor.SetDraft("quantity", "2");
            await OperatorCaptureGate("stock-spring-clean", view.StockEditor.Evidence());
            await Login("neko-adm"); await Model.NavigateAsync<StaffStockPage>(); view = (StaffStockPage)NavigationService.Current!; await view.SelectSectionAsync("Estoque");
            var catalog = await Model.Work(token => Runtime.Market.GetProductsAsync(token));
            view.StockEditor!.Select(DispensingKind.Spring, 14); view.StockEditor.ChooseProduct(catalog.Single(product => product.Source.Collection == "magic-items").ProductId);
            await OperatorCaptureGate("stock-unmapped-eligible", view.StockEditor.Evidence());
            view.StockEditor.Select(DispensingKind.Locker, 1); await Task.Delay(200);
            await OperatorCaptureGate("stock-locker-identity", view.StockEditor.Evidence());
            view.StockEditor.Select(DispensingKind.Locker, 2); view.StockEditor.ChooseProduct(catalog.Single(product => product.Source.Collection == "monsters").ProductId);
            await Task.Delay(150); view.StockEditor.ScrollDetailsForQualification(); await Task.Delay(400);
            await OperatorCaptureGate("stock-locker-scrolled", new { Editor = view.StockEditor.Evidence(), Scroll = "Programmatic ScrollToEnd; original native screenshot externally captured, not a full-page composite" });
            var after = await Model.Work(token => Runtime.Market.GetSlotsAsync(token));
            await Check("operator-final-views-readonly", JsonSerializer.Serialize(before) == JsonSerializer.Serialize(after) && Runtime.Serial!.Counters.Sum(row => row.TotalLedCommands) == 0, new { Before = before, After = after, Runtime.Serial!.Counters, Scope = "Same retained operator fixture; real username authentication, unsent stock drafts, no assignment/replenish/diagnostic/credit/purchase action in this capture pass" });
            return;
        }
        if (reopen)
        {
            var reopened = await Model.Work(token => Runtime.Market.GetSlotsAsync(token));
            await Check("operator-stock-same-store-reopen", reopened.Single(slot => slot.Label == "S1").OnHand == 7 && reopened.Single(slot => slot.Label == "S16").OnHand == 4 && reopened.Single(slot => slot.Label == "A2").OnHand == 1 && reopened.Single(slot => slot.Label == "A1").OnHand == 1, new { Slots = reopened, Scope = "Same new operator fixture; S1 had8 after replenish then one actual10credit purchase; no seeding/reset" });
            await Converge(); return;
        }
        await Model.NavigateAsync<StaffStockPage>(); var staff = (StaffStockPage)NavigationService.Current!; await staff.SelectSectionAsync("Testes do emulador");
        var beforeSlots = await Model.Work(token => Runtime.Market.GetSlotsAsync(token)); var beforeWallet = await Wallet();
        await OperatorCaptureGate("diagnostic-buttons", new { Buttons = 41, Spring = 16, Locker = 25, BeforeSlots = beforeSlots, BeforeWallet = beforeWallet, Scope = "Buttons only; physical lamp visualization is in release emulator" });
        var all = EmulatorDiagnosticPanel.Targets(DispensingKind.Spring).Concat(EmulatorDiagnosticPanel.Targets(DispensingKind.Locker)).ToArray();
        await OperatorCaptureGate("diagnostic-all", new { Requested = all });
        var result = await staff.Diagnostics!.RunAsync(all); var afterSlots = await Model.Work(token => Runtime.Market.GetSlotsAsync(token));
        string Facts(IReadOnlyList<SlotSnapshot> slots) => JsonSerializer.Serialize(slots.OrderBy(slot => slot.SlotId).Select(slot => new { slot.SlotId, slot.ProductId, slot.ExemplarId, slot.OnHand, slot.Capacity, slot.Enabled, slot.Held, slot.HasUnknown }));
        await Check("actual-all41-diagnostic-no-effects", result.Value is { Completion: EmulatorDiagnosticCompletion.Completed } completed && completed.Pulses.Count == 41 && serial.Counters.Sum(row => row.DiagnosticCommands) == 41 && serial.Counters.Sum(row => row.ActuationCommands + row.StatusCommands) == 0 && Facts(beforeSlots) == Facts(afterSlots) && (await Wallet()) == beforeWallet, new { Result = result, BeforeSlots = beforeSlots, AfterSlots = afterSlots, BeforeWallet = beforeWallet, AfterWallet = await Wallet(), serial.Counters, Traffic = _traffic.ToArray(), Ui = staff.Diagnostics.Evidence() });
        await Save("diagnostic-lamps-on.ready.json", new { Utc = DateTimeOffset.UtcNow, Result = result, serial.Counters });
        var remaining = result.Value!.BusyUntilUtc - DateTimeOffset.UtcNow + TimeSpan.FromMilliseconds(350); if (remaining > TimeSpan.Zero) await Task.Delay(remaining);
        var off = await Model.Work(token => serial.ReadLockerIndicatorAsync(24, token));
        await Check("actual-diagnostic-expiry", off is { On: false, Rgba: 0, RemainingMs: 0 }, new { B25 = off, serial.Counters });
        await OperatorCaptureGate("diagnostic-lamps-off", new { Off = off });
        await Login("neko-op"); await Model.NavigateAsync<StaffStockPage>(); staff = (StaffStockPage)NavigationService.Current!; await staff.SelectSectionAsync("Estoque"); var editor = staff.StockEditor!;
        editor.Select(DispensingKind.Spring, 0); editor.SetDraft("quantity", "2"); editor.SetDraft("reason", "Operator added two actual synthetic fixture units");
        await OperatorCaptureGate("stock-spring-preview", editor.Evidence()); await editor.SubmitAsync(false);
        await Check("operator-replenish-current-assignment", (await Model.Work(token => Runtime.Market.GetSlotsAsync(token))).Single(slot => slot.Label == "S1").OnHand == 8, new { Editor = staff.StockEditor!.Evidence(), Model.Status });
        await Login("neko-adm"); await Model.NavigateAsync<StaffStockPage>(); staff = (StaffStockPage)NavigationService.Current!; await staff.SelectSectionAsync("Estoque"); editor = staff.StockEditor!;
        var products = await Model.Work(token => Runtime.Market.GetProductsAsync(token)); var potion = products.Single(product => product.Source.Collection == "magic-items"); var goblin = products.Single(product => product.Source.Collection == "monsters");
        editor.Select(DispensingKind.Spring, 15); editor.ChooseProduct(potion.ProductId); editor.SetDraft("capacity", "10"); editor.SetDraft("reason", "Explicit administrator assignment of previously unmapped S16"); await editor.SubmitAsync(true);
        editor = staff.StockEditor!; editor.SetDraft("quantity", "4"); editor.SetDraft("reason", "Four actual synthetic fixture units placed in S16"); await editor.SubmitAsync(false);
        await Check("actual-ui-new-S16-assignment-and-stock", staff.StockEditor!.SelectedSlot is { Label: "S16", OnHand: 4, Capacity: 10 }, new { Editor = staff.StockEditor.Evidence(), Model.Status, Scope = "Normal chosen-position action, existing S1/S2/S3 preserved; no automatic expansion" });
        editor = staff.StockEditor!; editor.Select(DispensingKind.Locker, 1); editor.ChooseProduct(goblin.ProductId); editor.SetDraft("reason", "Administrator allocated empty A2 to imported goblin"); await editor.SubmitAsync(true);
        editor = staff.StockEditor!; editor.SetDraft("name", "Vink"); editor.SetDraft("reason", "Synthetic named exemplar placed in A2 for operator qualification");
        await OperatorCaptureGate("stock-locker-fields", editor.Evidence()); await editor.SubmitAsync(false);
        var a2 = staff.StockEditor!.SelectedSlot!; var exemplar = Value(await Model.Work(token => Runtime.Market.GetExemplarAsync(a2.ExemplarId!.Value, token)));
        await Check("actual-ui-Locker-numeric-identity", a2.OnHand == 1 && exemplar.Name == "Vink" && exemplar.HitPoints == 7 && JsonSerializer.Deserialize<Dictionary<string, int>>(exemplar.AttributesJson)!.Count == 6, new { A2 = a2, Exemplar = exemplar, Editor = staff.StockEditor.Evidence(), Scope = "Values prefilled from actual imported goblin attributes; no rawJSON entry" });
        await Converge();
        await OperatorLogoffAsync();
    }
    private async Task OperatorLogoffAsync()
    {
        var serial = Runtime.Serial!;
        await Model.SignOutAsync(); var password = await DesktopCampaign.Credential(Runtime.DirectoryPath);
        var loggedIn = await Model.AuthenticateAsync(false, "", "operator-adventurer", "", password, Guid.NewGuid());
        if (!loggedIn) loggedIn = await Model.AuthenticateAsync(true, "Ana", "operator-adventurer", "operator.adventurer@example.com", password, Guid.NewGuid());
        await Check("operator-buyer-authentication", loggedIn, new { Model.LastAuthenticationResult, Scope = "Reuse existing fixture account if present; never reset welcome/history" });
        await Model.NavigateAsync<WalletPage>();
        var draft = new AuthenticationReviewDraft("Synthetic unsent draft", "unsent_operator", "unsent.operator@example.com");
        _ = NavigationService.ShowDialogAsync<LoginDialog>(draft); await Task.Delay(80); _ = NavigationService.ShowDialogAsync<RegistrationDialog>(draft); await Task.Delay(80);
        var chromeBefore = ((MainWindow)app.MainWindow).ModalEvidence(); var formsBefore = ((MainWindow)app.MainWindow).AuthenticationEvidence();
        await Model.SignOutAsync(); await Model.WaitForIdleCleanupAsync();
        await Check("logoff-clears-nested-drafts-and-chrome", Model.Session is null && !NavigationService.Session.IsAuthenticated && !NavigationService.History.CanGoBack && formsBefore.Length == 2 && ((MainWindow)app.MainWindow).AuthenticationEvidence().Length == 0, new { FormsBefore = formsBefore, ChromeBefore = chromeBefore, Scope = "Programmatic existing SignOutAsync on unsent nested drafts; native visible action tested separately below" });
        await Login("operator-adventurer");
        await WaitForSlotAsync("S1"); await Model.NavigateAsync<SpringPage>(); var spring = (SpringPage)NavigationService.Current!; spring.SelectForVisualReview("S1", 1);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        spring.QualificationPurchaseCompletionGate = () => { entered.TrySetResult(); return release.Task; }; var buying = spring.PurchaseForQualificationAsync(_ => Task.FromResult(true)); await entered.Task.WaitAsync(TimeSpan.FromSeconds(15));
        await Model.NavigateAsync<WalletPage>(); var session = Model.Session!; var generation = Model.Generation; var window = (MainWindow)app.MainWindow;
        await OperatorCaptureGate("account-logoff", new { Wallet = await Wallet(), session.Username, NativeAction = "Click visible Sair da conta only; purchase result UI publication is held, durable service already settled" });
        var wait = System.Diagnostics.Stopwatch.StartNew(); while (Model.Session is not null && wait.Elapsed.TotalSeconds < 60) await Task.Delay(50);
        release.TrySetResult(); await buying; await Model.WaitForIdleCleanupAsync();
        await Check("native-logoff-fences-late-purchase", Model.Session is null && !NavigationService.Session.IsAuthenticated && !NavigationService.History.CanGoBack && window.AuthenticationEvidence().Length == 0 && Model.Generation > generation && NavigationService.Current is IdlePage && Runtime.Market.GetSession(session.SessionId) is null, new { Model.Generation, PreviousGeneration = generation, Current = NavigationService.Current?.GetType().Name, Forms = window.AuthenticationEvidence(), Chrome = window.ModalEvidence(), Input = window.InputObservations, serial.Counters, Scope = "Native explicit logoff after real purchase; old completion cannot reopen account/session; durable worker was not cancelled/resubmitted" });
        await Save("operator-final.json", new { Slots = await Model.Work(token => Runtime.Market.GetSlotsAsync(token)), serial.Counters });
    }
}
