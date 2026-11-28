using System.Text.Json;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task NavigationErrorsAsync()
    {
        await Login("adverse-adventurer"); await Model.NavigateAsync<SpringPage>(); var page = (SpringPage)NavigationService.Current!;
        var before = JsonSerializer.Serialize(await Snapshot()); var commands = Runtime.Serial!.Counters.Sum(board => board.ActuationCommands);
        var stable = JsonSerializer.Serialize(page.SelectionEvidence());
        page.ReviewRefreshCompletionGate = () => throw new InvalidOperationException("Synthetic explicitly recoverable refresh");
        await page.RefreshAsync();
        await Check("recoverable-refresh-visible-retains-data", Model.Status.StartsWith("Não foi possível atualizar", StringComparison.Ordinal) && JsonSerializer.Serialize(page.SelectionEvidence()) == stable && NavigationService.Current == page, new { Pid = Environment.ProcessId, Model.Status, State = page.SelectionEvidence() });
        page.ReviewRefreshCompletionGate = null; await page.RefreshAsync();
        await Check("next-refresh-succeeds-same-process", NavigationService.Current == page && Model.Status == "Estoque atualizado." && JsonSerializer.Serialize(await Snapshot()) == before && Runtime.Serial.Counters.Sum(board => board.ActuationCommands) == commands, new { Pid = Environment.ProcessId, Model.Status, State = page.SelectionEvidence(), Runtime.Serial.Counters });
        await Model.NavigateAsync<StaffStockPage>();
        await Check("actual-guard-denial-visible-preserves-page", NavigationService.Current == page && Model.Status.StartsWith("Acesso restrito", StringComparison.Ordinal), new { Current = NavigationService.Current?.GetType().Name, Model.Status, NavigationService.History.CanGoBack });
        await Model.NavigateAsync<HomePage>();
        await Check("next-navigation-after-denial-succeeds", NavigationService.Current is HomePage, new { Current = NavigationService.Current?.GetType().Name });
        foreach (var throws in new[] { false, true })
        {
            await Model.NavigateAsync<SpringPage>(); page = (SpringPage)NavigationService.Current!;
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            page.ReviewRefreshCompletionGate = async () => { entered.TrySetResult(); await release.Task; if (throws) throw new InvalidOperationException("Synthetic late refresh failure"); };
            var pending = page.RefreshAsync(); await entered.Task; await Model.NavigateAsync<HomePage>(); var destination = NavigationService.Current; var status = Model.Status;
            release.SetResult(); await pending; page.ReviewRefreshCompletionGate = null;
            await Check("late-refresh-" + (throws ? "error" : "success") + "-cannot-publish-after-leave", ReferenceEquals(destination, NavigationService.Current) && status == Model.Status, new { Current = NavigationService.Current?.GetType().Name, StatusUnchanged = status == Model.Status, Runtime.Serial.Counters });
        }
        await Model.NavigateAsync<SpringPage>(); page = (SpringPage)NavigationService.Current!;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        page.ReviewRefreshCompletionGate = async () => { started.TrySetResult(); await finish.Task; throw new InvalidOperationException("Synthetic previous-session late refresh error"); };
        var loading = page.RefreshAsync(); await started.Task; await Model.SignOutAsync(); await Login("neko-op"); await Model.NavigateAsync<HomePage>(); var current = NavigationService.Current; var safeStatus = Model.Status;
        finish.SetResult(); await loading;
        await Check("previous-session-refresh-error-suppressed", ReferenceEquals(current, NavigationService.Current) && safeStatus == Model.Status && page.IsDisposed && Runtime.Serial.Counters.Sum(board => board.ActuationCommands) == commands, new { Model.Generation, Current = NavigationService.Current?.GetType().Name, OldPageDisposed = page.IsDisposed, Model.Status, Runtime.Serial.Counters });
    }
}
