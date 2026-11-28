using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task ModalNegativeAsync()
    {
        await Model.NavigateAsync<HomePage>();
        await Task.Delay(35000); // Exercise the nested message pump after the real startup grace.
        var owner = (MainWindow)app.MainWindow;
        var dialog = new Window { Owner = owner, Title = "Verificação modal não financeira", Width = 460, Height = 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, ResizeMode = ResizeMode.NoResize,
            Content = new TextBlock { Text = "Verificação de resposta. Esta janela fecha automaticamente.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(24), FontSize = 18 } };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
        timer.Tick += (_, _) => { timer.Stop(); dialog.Close(); };
        dialog.ContentRendered += (_, _) =>
        {
            Save("nested-modal-open.json", new { Utc = DateTimeOffset.UtcNow, Pid = Environment.ProcessId,
                OwnerHwnd = new WindowInteropHelper(owner).Handle.ToInt64(), ModalHwnd = new WindowInteropHelper(dialog).Handle.ToInt64(),
                Owner = owner.Capture("DuringOwnedShowDialog"), Scope = "Owned nonfinancial WPF Window.ShowDialog nested native message loop; automatic bounded close; no input/authentication" }).GetAwaiter().GetResult();
            timer.Start();
        };
        var watch = Stopwatch.StartNew();
        try { dialog.ShowDialog(); }
        finally { timer.Stop(); if (dialog.IsVisible) dialog.Close(); }
        await Task.Delay(3000);
        await Check("ordinary-modal-loop-does-not-restart", watch.Elapsed >= TimeSpan.FromSeconds(20), new { Pid = Environment.ProcessId, ElapsedMs = watch.ElapsedMilliseconds, Owner = owner.Capture("AfterOwnedShowDialog"), Scope = "Same process survived actual nested ShowDialog; correlate separate Host Status timeline" });
    }
}
