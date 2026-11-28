using System.Diagnostics;
using System.Text.Json;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task OperatorValidationAsync()
    {
        await Check("validation-normal-composition", !Runtime.DevelopmentToolsEnabled && MainWindow.TerminalIdleTimeoutMs == 300000, new { Runtime.DevelopmentToolsEnabled, MainWindow.TerminalIdleTimeoutMs, Scope = "Normal stock button handler, programmatic draft entry/submission; no native input claim" });
        await Login("neko-adm"); await Converge(); await Model.NavigateAsync<StaffStockPage>();
        var staff = (StaffStockPage)NavigationService.Current!; await staff.SelectSectionAsync("Estoque"); var editor = staff.StockEditor!;
        var before = await Model.Work(token => Runtime.Market.GetSlotsAsync(token)); var wallet = await Wallet();
        var products = await Model.Work(token => Runtime.Market.GetProductsAsync(token)); var goblin = products.Single(product => product.Source.Collection == "monsters"); var potion = products.Single(product => product.Source.Collection == "magic-items");
        editor.Select(DispensingKind.Spring, 14); editor.ChooseProduct(Guid.Empty); editor.SetDraft("capacity", ""); editor.SetDraft("reason", ""); await editor.SubmitAsync(true);
        await Check("allocation-all-required-fields-together", editor.Validation.Length == 2 && editor.Validation.Any(message => message.Contains("produto")) && editor.Validation.Any(message => message.Contains("capacidade")) && editor.ServiceSubmissions == 0, editor.Evidence());
        editor.SetDraft("capacity", "abc"); await editor.SubmitAsync(true);
        await Check("allocation-capacity-range-specific", editor.Validation.Any(message => message.StartsWith("A capacidade")) && !editor.Validation.Any(message => message.Contains("quantidade")) && editor.ServiceSubmissions == 0, editor.Evidence());
        editor.Select(DispensingKind.Spring, 0); editor.SetDraft("quantity", ""); await editor.SubmitAsync(false);
        await Check("replenish-missing-quantity", editor.Validation.Single().StartsWith("Informe a quantidade") && editor.ServiceSubmissions == 0, editor.Evidence());
        editor.SetDraft("quantity", "0"); await editor.SubmitAsync(false);
        await Check("replenish-invalid-quantity", editor.Validation.Single().StartsWith("A quantidade") && editor.ServiceSubmissions == 0, editor.Evidence());
        var afterInvalid = await Model.Work(token => Runtime.Market.GetSlotsAsync(token));
        await Check("invalid-drafts-zero-domain-effects", JsonSerializer.Serialize(before) == JsonSerializer.Serialize(afterInvalid) && await Wallet() == wallet && Runtime.Serial!.Counters.Sum(board => board.TotalLedCommands) == 0, new { Before = before, After = afterInvalid, BeforeWallet = wallet, AfterWallet = await Wallet(), Runtime.Serial!.Counters, Scope = "All validation returned before any domain command; no stock/configuration/financial/LED effect, preserved drafts/physical selection" });
        editor.Select(DispensingKind.Locker, 2); editor.ChooseProduct(goblin.ProductId); editor.SetDraft("name", ""); editor.SetDraft("reason", "");
        await Save("locker-pure-allocation-draft.json", editor.Evidence());
        if (editor.SelectedSlot!.ProductId is null)
        {
            await editor.SubmitAsync(true);
            await Check("locker-allocation-without-name-or-observation", staff.StockEditor!.SelectedSlot is { OnHand: 0, ExemplarId: null } slot && slot.ProductId == goblin.ProductId && editor.ServiceSubmissions == 1 && editor.Validation.Length == 0, new { SubmittedEditor = editor.Evidence(), Current = staff.StockEditor.Evidence(), Model.Status, Scope = "One explicit zero-stock A3 assignment in the retained synthetic operator fixture; no unit/exemplar/purchase was created" });
        }
        else await Check("existing-zero-stock-A3-reused", editor.SelectedSlot is { OnHand: 0, ExemplarId: null } existing && existing.ProductId == goblin.ProductId, editor.Evidence());
        editor = staff.StockEditor!; editor.SetDraft("name", ""); editor.SetDraft("hp", ""); editor.SetDraft("category", ""); editor.SetDraft("reason", "");
        var beforeName = await Model.Work(token => Runtime.Market.GetSlotsAsync(token)); var nameSubmissions = editor.ServiceSubmissions; await editor.SubmitAsync(false);
        await Check("locker-replenish-name-only-required", editor.Validation.Length == 1 && editor.Validation[0].Contains("nome do exemplar") && editor.ServiceSubmissions == nameSubmissions && JsonSerializer.Serialize(beforeName) == JsonSerializer.Serialize(await Model.Work(token => Runtime.Market.GetSlotsAsync(token))), editor.Evidence());
        await Converge(); await Save("validation-final-state.json", new { Slots = await Model.Work(token => Runtime.Market.GetSlotsAsync(token)), Wallet = await Wallet(), Runtime.Serial!.Counters });
    }

    private async Task OperatorIdle300Async()
    {
        await Check("idle300-configuration", Runtime.DevelopmentToolsEnabled && MainWindow.TerminalIdleTimeoutMs == 300000, new { MainWindow.TerminalIdleTimeoutMs, NativeInputMode = "InputOnly", SqlSyncIntervalMs = 120000, Scope = "Marked fixture development opt-in only for harmless focus helper; no fault/diagnostic/purchase command" });
        await Login("neko-su"); var sessionId = Model.Session!.SessionId;
        await Model.NavigateAsync<WalletPage>(); var account = (WalletPage)NavigationService.Current!;
        await Model.NavigateAsync<StaffStockPage>(); var staff = (StaffStockPage)NavigationService.Current!; await staff.SelectSectionAsync("Estoque"); staff.StockEditor!.Select(DispensingKind.Spring, 0); staff.StockEditor.SetDraft("reason", "Unsent synthetic optional observation; erase at Idle");
        var window = (MainWindow)app.MainWindow;
        var harmlessPrompt = NavigationService.ShowPromptAsync<ReasonPrompt, string>("Synthetic inactivity check only; never submitted"); await Task.Delay(100);
        await NativeInputGate("idle300-modal-input", "Modal", window);
        Model.Navigation!.Services.Get<NekoLib.Navigation.Contracts.Runtime.IDialogService>().CloseAll(); await harmlessPrompt;
        var draft = new AuthenticationReviewDraft("Unsent idle draft", "idle300_unsent", "idle300.unsent@example.com");
        _ = NavigationService.ShowDialogAsync<LoginDialog>(draft); await Task.Delay(100); _ = NavigationService.ShowDialogAsync<RegistrationDialog>(draft); await Task.Delay(100);
        var last = window.InputObservations.Last(); var generation = Model.Generation; var backgroundReads = 0; var at120 = false; var at290 = false;
        await Check("idle300-sensitive-setup", window.AuthenticationEvidence().Length == 2 && window.IsChromeBlocked && Model.Session is not null, new { Input = last, Model.Generation, Forms = window.AuthenticationEvidence(), StockDraft = staff.StockEditor.Evidence(), Chrome = window.ModalEvidence() });
        await Save("idle300-wait-start.json", new { Utc = DateTimeOffset.UtcNow, LastNativeInput = last, TimeoutMs = MainWindow.TerminalIdleTimeoutMs, Native = window.Capture("Idle300WaitStart") });
        var bound = Stopwatch.StartNew();
        while ((Model.Session is not null || NavigationService.Current is not IdlePage) && bound.Elapsed < TimeSpan.FromSeconds(335))
        {
            await Task.Delay(1500); await Model.Work(token => Runtime.Market.GetSlotsAsync(token)); backgroundReads++;
            var since = Stopwatch.GetElapsedTime(last.Timestamp).TotalMilliseconds;
            if (!at120 && since >= 120000) { at120 = true; await Check("idle300-not-at-old120", Model.Session is not null && NavigationService.Current is StaffStockPage && window.AuthenticationEvidence().Length == 2, new { SinceNativeMs = since, BackgroundReads = backgroundReads, Input = window.InputObservations, Model.Generation }); }
            if (!at290 && since >= 290000) { at290 = true; await Check("idle300-not-early290", Model.Session is not null && NavigationService.Current is StaffStockPage && window.AuthenticationEvidence().Length == 2, new { SinceNativeMs = since, BackgroundReads = backgroundReads, Model.Generation }); }
        }
        await Model.WaitForIdleCleanupAsync(); var latest = window.InputObservations.Last(); var elapsed = Stopwatch.GetElapsedTime(latest.Timestamp).TotalMilliseconds;
        await Check("actual300-input-only-sensitive-cleanup", at120 && at290 && elapsed is >= 300000 and < 330000 && Model.Session is null && !NavigationService.Session.IsAuthenticated && Runtime.Market.GetSession(sessionId) is null && NavigationService.Current is IdlePage && !NavigationService.History.CanGoBack && window.AuthenticationEvidence().Length == 0 && !window.IsChromeBlocked && staff.IsDisposed && account.IsDisposed && Model.Generation > generation && backgroundReads > 150 && Runtime.Serial!.Counters.Sum(board => board.TotalLedCommands) == 0, new { ElapsedSinceLatestNativeInputMs = elapsed, LastNativeInput = latest, AllInput = window.InputObservations, CoreAnonymous = Model.Session is null, NavigationAnonymous = !NavigationService.Session.IsAuthenticated, CoreSessionRemoved = Runtime.Market.GetSession(sessionId) is null, Current = NavigationService.Current?.GetType().Name, HistoryClear = !NavigationService.History.CanGoBack, StaffDisposed = staff.IsDisposed, AccountDisposed = account.IsDisposed, Forms = window.AuthenticationEvidence(), Chrome = window.ModalEvidence(), BackgroundReads = backgroundReads, Model.Generation, Runtime.Serial!.Counters, Native = window.Capture("Actual300Idle") });
        await Task.Delay(400); await Save("idle300-media.json", app.MediaObservations);
    }
}
