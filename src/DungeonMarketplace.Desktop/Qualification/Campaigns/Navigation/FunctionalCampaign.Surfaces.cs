using System.Windows;
using System.Windows.Media;
using NekoLib.Navigation;
using NekoLib.Navigation.Contracts.Runtime;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task SurfacesAsync()
    {
        await Model.NavigateAsync<HomePage>(); var window = (MainWindow)app.MainWindow;
        var dialog = NavigationService.ShowDialogAsync<ConfirmDialog>("Verificação não financeira de superfícies"); await Task.Delay(100);
        var prompt = NavigationService.ShowPromptAsync<ReasonPrompt, string>("Synthetic nonfinancial qualification reason"); await Task.Delay(100);
        var prompts = Descendants(window).OfType<ReasonPrompt>().ToArray(); var dialogs = Descendants(window).OfType<ConfirmDialog>().ToArray();
        await Check("nested-prompt-top-only-chrome-inert", prompts.Length == 1 && prompts[0].IsEnabled && dialogs.Length == 1 && !dialogs[0].IsEnabled && window.IsChromeBlocked, new { PromptEnabled = prompts.FirstOrDefault()?.IsEnabled, EarlierDialogEnabled = dialogs.FirstOrDefault()?.IsEnabled, Chrome = window.ModalEvidence() });
        prompts.Single().Finish(); await prompt; Model.Navigation!.Services.Get<IDialogService>().CloseAll(); await dialog;
        await Check("nested-prompt-disposed-chrome-restored", prompts[0].IsDisposed && dialogs[0].IsDisposed && !window.IsChromeBlocked, new { Chrome = window.ModalEvidence() });
        var pop = NavigationService.ShowPopoverAsync<StaffHelpPopover>(); await Task.Delay(120); var first = Descendants(window).OfType<StaffHelpPopover>().Single(); first.Focus();
        window.FocusForQualification("Header"); await Task.Delay(200);
        await Check("popover-focus-loss-dismissal", pop.IsCompleted && first.IsDisposed, new { IsCompleted = pop.IsCompleted, first.IsDisposed, Mode = "Actual WPF focus transition, programmatic, not native keyboard" });
        pop = NavigationService.ShowPopoverAsync<StaffHelpPopover>(); await Task.Delay(120); var second = Descendants(window).OfType<StaffHelpPopover>().Single(); second.Finish(); await pop;
        await Check("popover-explicit-close", second.IsDisposed, new { second.IsDisposed });
        NavigationService.ShowToast<OperationToast>(durationMs: 4000); await Task.Delay(100); var toast = Descendants(window).OfType<OperationToast>().Single(); toast.Finish(); await Task.Delay(100);
        await Check("toast-explicit-close-disposes", toast.IsDisposed, new { toast.IsDisposed });
        await Model.NavigateAsync<SpringPage>(); var spring = (SpringPage)NavigationService.Current!; await Model.NavigateAsync<HomePage>();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        spring.ReviewRefreshCompletionGate = async () => { entered.TrySetResult(); await release.Task; throw new InvalidOperationException("Synthetic actual Spring pre-show load failure"); };
        var switching = Model.NavigateAsync<SpringPage>(); await entered.Task;
        var during = Descendants(window).Where(view => view is FrameworkElement { IsVisible: true } && view.GetType().Name.Contains("LoadingMask", StringComparison.Ordinal)).Select(view => view.GetType().FullName).ToArray();
        await Save("actual-product-loading-mask-during.json", new { VisibleMaskTypes = during, Current = NavigationService.Current?.GetType().Name });
        release.SetResult(); try { await switching; } catch (Exception exception) { await Save("actual-product-load-failure.json", new { SafeError = exception.GetType().Name }); }
        spring.ReviewRefreshCompletionGate = null; await Model.NavigateAsync<HomePage>();
        var after = Descendants(window).Where(view => view is FrameworkElement { IsVisible: true } && view.GetType().Name.Contains("LoadingMask", StringComparison.Ordinal)).ToArray();
        await Check("actual-product-failed-load-mask-clears-next-navigation", during.Length > 0 && after.Length == 0 && NavigationService.Current is HomePage, new { During = during, Remaining = after.Length, Current = NavigationService.Current?.GetType().Name });
    }
    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        yield return root;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++) foreach (var child in Descendants(VisualTreeHelper.GetChild(root, i))) yield return child;
    }
}

