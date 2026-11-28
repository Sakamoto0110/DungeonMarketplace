using NekoLib.Navigation.Metadata.Attributes;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

public sealed record IdleMediaObservation(DateTimeOffset Utc, int Pid, Guid PageInstance, string Event, double PositionMs, double? DurationMs, int Width, int Height, bool SourceAttached, bool Visible);

[PageMetadata(Role = PageRole.Idle)]
[PageReuse(PageReusePolicy.StrongSingleton)]
[PageTimeout(MainWindow.TerminalIdleTimeoutMs / 1000)]
public sealed class IdlePage : PageView
{
    private readonly Guid _instance = Guid.NewGuid();
    private readonly MediaElement _video = new() { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, Stretch = Stretch.Uniform, IsMuted = true, IsHitTestVisible = false };
    private readonly StackPanel _fallback = new() { MaxWidth = 680, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(32) };
    private readonly TextBlock _fallbackReason = Ui.Text("Toque para explorar o Marketplace.", 16);
    private readonly DispatcherTimer _progress = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Button _videoWake;
    private readonly Button _fallbackWake;
    private bool _active;
    private bool _opened;
    public bool PlaybackActive => _active && _opened && _video.Source is not null;
    public bool HasMediaSource => _video.Source is not null;
    public IdlePage()
    {
        var stage = new Grid { ClipToBounds = true, Background = new SolidColorBrush(Color.FromRgb(23, 18, 14)), Margin = new Thickness(8, 4, 8, 14) };
        stage.Children.Add(_video);
        _fallback.Children.Add(Ui.Heading("Sua próxima aventura espera por você"));
        var copy = Ui.Text("Poções, equipamentos e companheiros para o seu próximo capítulo.", 23); copy.TextAlignment = TextAlignment.Center; _fallback.Children.Add(copy);
        _fallbackReason.TextAlignment = TextAlignment.Center; _fallback.Children.Add(_fallbackReason); stage.Children.Add(_fallback);
        _fallbackWake = Ui.Button("Toque para começar", () => Ui.Model.NavigateAsync<HomePage>());
        _fallbackWake.MinWidth = 280; _fallbackWake.FontSize = 24; _fallbackWake.Padding = new Thickness(34, 16, 34, 16);
        _fallbackWake.HorizontalAlignment = HorizontalAlignment.Center; _fallbackWake.VerticalAlignment = VerticalAlignment.Bottom; _fallbackWake.Margin = new Thickness(24, 24, 24, 30);
        _fallbackWake.Background = new SolidColorBrush(Color.FromArgb(238, 32, 24, 15)); AutomationProperties.SetName(_fallbackWake, "Começar • abrir o Marketplace");
        // The supplied video already contains its visual start action. Keep its full
        // area operable without painting a second label over that image/footer.
        _videoWake = Ui.Button("", () => Ui.Model.NavigateAsync<HomePage>());
        _videoWake.Margin = new Thickness(0); _videoWake.Padding = new Thickness(0);
        _videoWake.HorizontalAlignment = HorizontalAlignment.Stretch; _videoWake.VerticalAlignment = VerticalAlignment.Stretch;
        _videoWake.Background = Brushes.Transparent; _videoWake.BorderThickness = new Thickness(0); _videoWake.Visibility = Visibility.Collapsed;
        var hit = new FrameworkElementFactory(typeof(Border)); hit.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        _videoWake.Template = new ControlTemplate(typeof(Button)) { VisualTree = hit };
        var focusBorder = new FrameworkElementFactory(typeof(Border)); focusBorder.SetValue(Border.BorderBrushProperty, Brushes.Goldenrod); focusBorder.SetValue(Border.BorderThicknessProperty, new Thickness(2)); focusBorder.SetValue(Border.MarginProperty, new Thickness(4));
        _videoWake.FocusVisualStyle = new Style(typeof(Control)); _videoWake.FocusVisualStyle.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Control)) { VisualTree = focusBorder }));
        AutomationProperties.SetName(_videoWake, "Começar • abrir o Marketplace");
        AutomationProperties.SetHelpText(_videoWake, "Toque no vídeo ou pressione Enter para abrir o Marketplace.");
        stage.Children.Add(_fallbackWake); stage.Children.Add(_videoWake); Content = stage;
        _video.MediaOpened += OnMediaOpened; _video.MediaEnded += OnMediaEnded; _video.MediaFailed += OnMediaFailed;
        _progress.Tick += OnProgress;
        Unloaded += OnUnloaded;
    }
    public override Task OnNavigatedToAsync(NavigationArgs args)
    {
        Ui.Model.EnterIdle(); _active = true; _opened = false;
        var app = (App)Application.Current;
        var path = app.QualificationMediaPath ?? Path.Combine(AppContext.BaseDirectory, "Assets", "Media", "neko-idle-amber-4k60.mp4");
        if (!File.Exists(path)) { Fallback("Vídeo indisponível. Toque para continuar.", "MissingMediaFallback"); return Task.CompletedTask; }
        try { _video.Source = new Uri(Path.GetFullPath(path)); _video.Play(); Observe("PlayRequested"); }
        catch { Fallback("Não foi possível reproduzir o vídeo. Toque para continuar.", "OpenExceptionFallback"); }
        return Task.CompletedTask;
    }
    private void OnMediaOpened(object? sender, RoutedEventArgs e)
    {
        if (!_active || IsDisposed) { StopPlayback("LateOpenedClosed"); return; }
        _opened = true; _fallback.Visibility = Visibility.Collapsed; _video.Visibility = Visibility.Visible;
        _fallbackWake.Visibility = Visibility.Collapsed; _videoWake.Visibility = Visibility.Visible;
        Observe("MediaOpened"); _progress.Start();
    }
    private void OnMediaEnded(object? sender, RoutedEventArgs e)
    {
        if (!_active || IsDisposed) return;
        Observe("MediaEnded"); _video.Position = TimeSpan.Zero; _video.Play(); Observe("LoopRestarted");
    }
    private void OnMediaFailed(object? sender, ExceptionRoutedEventArgs e)
        => Fallback("Vídeo indisponível. Toque para explorar o Marketplace.", "CorruptOrUnsupportedMediaFallback");
    private void OnProgress(object? sender, EventArgs e) { if (_active && _opened) Observe("PlaybackProgress"); }
    private void Fallback(string message, string reason)
    {
        StopPlayback(reason); _fallbackReason.Text = message; _fallback.Visibility = Visibility.Visible; _video.Visibility = Visibility.Collapsed;
        _videoWake.Visibility = Visibility.Collapsed; _fallbackWake.Visibility = Visibility.Visible;
    }
    internal void FocusWakeForQualification() => (_opened ? _videoWake : _fallbackWake).Focus();
    internal object WakeEvidence() => new { PlaybackActive, HasMediaSource, VideoHitTargetVisible = _videoWake.IsVisible, VideoHitTargetFocusable = _videoWake.Focusable, VideoHitTargetFocused = _videoWake.IsKeyboardFocused, PaintedVideoActionText = _videoWake.Content?.ToString(), FallbackActionVisible = _fallbackWake.IsVisible, FallbackActionFocused = _fallbackWake.IsKeyboardFocused, AccessibleName = AutomationProperties.GetName(_opened ? _videoWake : _fallbackWake) };
    private void Observe(string name)
    {
        double position = 0; double? duration = null;
        try { position = _video.Position.TotalMilliseconds; if (_video.NaturalDuration.HasTimeSpan) duration = _video.NaturalDuration.TimeSpan.TotalMilliseconds; } catch (InvalidOperationException) { }
        ((App)Application.Current).ObserveMedia(new(DateTimeOffset.UtcNow, Environment.ProcessId, _instance, name, position, duration, _video.NaturalVideoWidth, _video.NaturalVideoHeight, _video.Source is not null, IsVisible));
    }
    private void StopPlayback(string reason)
    {
        _progress.Stop(); _opened = false;
        try { _video.Stop(); _video.Close(); } catch (InvalidOperationException) { }
        _video.Source = null; Observe(reason);
    }
    private void OnUnloaded(object sender, RoutedEventArgs e) { _active = false; StopPlayback("UnloadedClosed"); }
    public override Task OnNavigatedFromAsync() { _active = false; StopPlayback("LeftIdleClosed"); return Task.CompletedTask; }
    public override void Dispose()
    {
        _active = false; StopPlayback("DisposedClosed");
        _video.MediaOpened -= OnMediaOpened; _video.MediaEnded -= OnMediaEnded; _video.MediaFailed -= OnMediaFailed;
        _progress.Tick -= OnProgress; Unloaded -= OnUnloaded; Content = null; base.Dispose();
    }
}
