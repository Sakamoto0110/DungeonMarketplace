using System.Diagnostics;
using System.IO;
using System.Windows;
using DungeonMarketplace.Core;
using NekoLib.Navigation;
using NekoLib.Navigation.Contracts.Runtime;
using NekoLib.Navigation.Runtime.Core;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task IdleNativeAsync()
    {
        await Login(Username); await Model.NavigateAsync<WalletPage>(); var accountPage = (PageView)NavigationService.Current!;
        var window = (MainWindow)app.MainWindow; var generation = Model.Generation;
        await NativeInputGate("header-input", "Header", window);
        await NativeInputGate("footer-input", "Footer", window);
        var prompt = NavigationService.ShowDialogAsync<ConfirmDialog>("Verificação sintética de inatividade. Nenhuma compra será realizada."); await Task.Delay(200);
        await NativeInputGate("modal-input", "Modal", window);
        Model.Navigation!.Services.Get<IDialogService>().CloseAll(); await prompt;
        var draft = new AuthenticationReviewDraft("Idle synthetic draft", "idle_synthetic_draft", "idle.synthetic@example.com");
        _ = NavigationService.ShowDialogAsync<LoginDialog>(draft); await Task.Delay(150); _ = NavigationService.ShowDialogAsync<RegistrationDialog>(draft); await Task.Delay(150);
        var forms = window.AuthenticationEvidence();
        await Check("idle-sensitive-setup", Model.Session is not null && forms.Length == 2 && window.IsChromeBlocked, new { Generation = generation, Forms = forms, Modal = window.ModalEvidence(), Wallet = await Wallet(), Input = window.InputObservations });
        var lastInput = window.InputObservations.Last(); var backgroundUpdates = 0; var stop = new CancellationTokenSource();
        var updating = UpdateWithoutInput();
        await Save("idle-wait-start.json", new { Utc = DateTimeOffset.UtcNow, LastInput = lastInput, TimeoutMs = 120000, Native = window.Capture("BeforeActualIdleWait"), Forms = forms });
        var deadline = Stopwatch.StartNew();
        while ((Model.Session is not null || NavigationService.Current is not IdlePage) && deadline.Elapsed < TimeSpan.FromSeconds(145)) await Task.Delay(200);
        stop.Cancel(); try { await updating; } catch (OperationCanceledException) { } stop.Dispose();
        await Model.WaitForIdleCleanupAsync(); await Task.Delay(250);
        var elapsed = Stopwatch.GetElapsedTime(lastInput.Timestamp).TotalMilliseconds;
        await Check("actual-120-second-input-only-cleanup", Model.Session is null && !NavigationService.Session.IsAuthenticated && NavigationService.Current is IdlePage && !NavigationService.History.CanGoBack && Model.Generation > generation && window.AuthenticationEvidence().Length == 0 && !window.IsChromeBlocked && accountPage.IsDisposed && backgroundUpdates > 10 && elapsed is >= 119000 and < 140000, new { ElapsedSinceLastNativeInputMs = elapsed, CoreAnonymous = Model.Session is null, NavigationAnonymous = !NavigationService.Session.IsAuthenticated, Current = NavigationService.Current?.GetType().Name, Model.Generation, HistoryCleared = !NavigationService.History.CanGoBack, SensitiveAccountPageDisposed = accountPage.IsDisposed, FormsRemaining = window.AuthenticationEvidence(), Chrome = window.ModalEvidence(), BackgroundUpdates = backgroundUpdates, Input = window.InputObservations, Native = window.Capture("ActualIdleAfterNativeInput"), Scope = "Native keyboard gates precede unsent nested forms; subsequent service reads/status/media animation are programmatic and do not renew InputOnly" });
        async Task UpdateWithoutInput()
        {
            while (!stop.IsCancellationRequested)
            {
                await Task.Delay(1500, stop.Token);
                await Model.Work(token => Runtime.Market.GetSlotsAsync(token));
                if (Model.Session is not null) { Model.Status = "Atualização de disponibilidade concluída."; backgroundUpdates++; }
            }
        }
    }
    private async Task NativeInputGate(string name, string region, MainWindow window)
    {
        var before = window.InputObservations.Length; window.FocusForQualification(region); await Task.Delay(150);
        await Save(name + ".ready.json", new { Ready = true, ExpectedRegion = region, Pid = Environment.ProcessId, Native = window.Capture(name), Scope = "Send only a harmless native Shift key; no authentication or transaction submission" });
        var timer = Stopwatch.StartNew(); while (!File.Exists(Path.Combine(output, name + ".continue")) && timer.Elapsed < TimeSpan.FromSeconds(65)) await Task.Delay(100);
        var observed = window.InputObservations.Skip(before).ToArray();
        await Check(name + "-observed", observed.Any(item => item.Kind == "Key" && item.Region == region), new { ExpectedRegion = region, Input = observed, Native = window.Capture(name + "AfterInput"), Mode = "Input source must be documented external native tool; consumer never raises a synthetic routed input event" });
    }
}
