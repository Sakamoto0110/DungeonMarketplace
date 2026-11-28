using System.Diagnostics;
using System.IO;
using System.Windows;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task IdleStaffUnknownAsync()
    {
        await Login("neko-su"); Value(await Model.Work(token => Runtime.Market.AdmitDevelopmentFaultAsync(Model.Context("Explicit synthetic pending pre-forward inactivity case"), "PendingNoSendGate", token)));
        await Model.SignOutAsync(); var password = await DesktopCampaign.Credential(Runtime.DirectoryPath); await Model.AuthenticateAsync(false, "", "adverse-adventurer", "", password, Guid.NewGuid());
        var before = await Wallet(); await WaitForSlotAsync("S1"); await Model.NavigateAsync<SpringPage>(); var spring = (SpringPage)NavigationService.Current!; spring.SelectForVisualReview("S1", 1); app.PendingBoard!.Armed = true;
        var pending = spring.PurchaseForQualificationAsync(_ => Task.FromResult(true)); var work = await app.PendingBoard.Arrived.Task.WaitAsync(TimeSpan.FromSeconds(8));
        await Login("neko-adm"); await Model.NavigateAsync<StaffStockPage>(); var staff = (StaffStockPage)NavigationService.Current!;
        _ = NavigationService.ShowPromptAsync<ReasonPrompt, string>("Synthetic sensitive staff draft • never submitted"); await Task.Delay(150); var window = (MainWindow)app.MainWindow;
        await NativeInputGate("staff-unknown-modal-input", "Modal", window);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        spring.ReviewRefreshCompletionGate = async () => { entered.TrySetResult(); await release.Task; throw new InvalidOperationException("Synthetic late product load after staff idle"); };
        var lateLoad = spring.RefreshAsync(); await entered.Task; var last = window.InputObservations.Last(); var generation = Model.Generation; var updates = 0; var watch = Stopwatch.StartNew();
        await Save("staff-unknown-idle-wait-start.json", new { Utc = DateTimeOffset.UtcNow, Work = work, BeforeWallet = before, Model.Generation, Input = last, Chrome = window.ModalEvidence(), Scope = "Actual unknown/pending purchase plus real StaffStockPage and unsent actual reason prompt; blocked prior product refresh. Native Shift only, no financial submission." });
        while ((Model.Session is not null || NavigationService.Current is not IdlePage) && watch.Elapsed < TimeSpan.FromSeconds(145)) { await Task.Delay(1500); await Model.Work(token => Runtime.Market.GetSlotsAsync(token)); updates++; }
        await Model.WaitForIdleCleanupAsync(); var idle = NavigationService.Current; var status = Model.Status; release.SetResult(); await lateLoad; await pending;
        await Check("actual-120-staff-unknown-late-load-cleanup", Model.Session is null && !NavigationService.Session.IsAuthenticated && idle is IdlePage && ReferenceEquals(idle, NavigationService.Current) && status == Model.Status && !NavigationService.History.CanGoBack && !window.IsChromeBlocked && staff.IsDisposed && spring.IsDisposed && Model.Generation > generation && Stopwatch.GetElapsedTime(last.Timestamp).TotalMilliseconds is >= 119000 and < 142000, new { ElapsedSinceNativeInputMs = Stopwatch.GetElapsedTime(last.Timestamp).TotalMilliseconds, CoreAnonymous = Model.Session is null, NavigationAnonymous = !NavigationService.Session.IsAuthenticated, Current = NavigationService.Current?.GetType().Name, HistoryCleared = !NavigationService.History.CanGoBack, StaffDisposed = staff.IsDisposed, SpringDisposed = spring.IsDisposed, Chrome = window.ModalEvidence(), BackgroundUpdates = updates, Model.Generation, Runtime.Serial!.Counters });
        await Login("neko-op"); var unknown = (await Model.Work(token => Runtime.Market.GetUnknownAsync(Model.Session!.SessionId, token))).Single(row => row.Units.Any(unit => unit.AttemptId == work.AttemptId));
        await Check("idle-does-not-release-unknown-hold-or-resend", unknown.Units.Any(unit => unit.AttemptId == work.AttemptId && unit.State == UnitState.Unknown) && Runtime.Serial!.Counters.Sum(board => board.ActuationCommands) == 0, new { Unknown = unknown, Runtime.Serial!.Counters });
        var witness = Value(await Model.Work(token => Runtime.Market.RecordWitnessAsync(Model.Context("Retained synthetic pre-forward gate no-send proof after idle"), new WitnessRequest(work.AttemptId, "NoSend", DateTimeOffset.UtcNow, "Explicit synthetic board gate did not forward any transport actuation. Actual serial counters remain zero through idle and sync."), token)));
        Value(await Model.Work(token => Runtime.Market.ResolveAsync(Model.Context("Release original hold after actual idle using no-send evidence"), new ResolutionRequest(work.AttemptId, ResolutionOutcome.NoEffect, [witness]), token)));
        await Converge();
    }
}
