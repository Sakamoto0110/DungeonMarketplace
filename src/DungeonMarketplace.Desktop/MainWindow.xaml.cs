using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using NekoLib.Navigation;
using NekoLib.Navigation.Bootstrap;
using NekoLib.Navigation.Contracts.Runtime;
using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Wpf.Adapters;
using DungeonMarketplace.Core;
using System.Windows.Data;

namespace DungeonMarketplace.Desktop;

public partial class MainWindow : Window
{
    internal const int TerminalIdleTimeoutMs = 300000;
    private readonly List<object> _nativeEvents = [];
    public IReadOnlyList<object> NativeEvents => _nativeEvents;
    public nint NativeHandle { get; private set; }
    private int _modalChromeDepth;
    private readonly Dictionary<UIElement, bool> _chromeEnabled = [];
    private readonly List<FrameworkElement> _modalViews = [];
    private readonly Dictionary<UIElement, int> _surfaceZ = [];
    private string? _lastStatus;
    private readonly System.Windows.Threading.DispatcherTimer _feedbackTimer = new() { Interval = TimeSpan.FromSeconds(10) };
    private readonly System.Windows.Controls.Border _pageScrim = new() { Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(176, 0, 0, 0)) };
    public bool IsChromeBlocked => _modalChromeDepth > 0;
    public Size ModalViewport => new(PageHost.ActualWidth, PageHost.ActualHeight);
    public sealed record SafeInputObservation(DateTimeOffset Utc, long Timestamp, string Kind, string Region, int ModalDepth);
    private readonly List<SafeInputObservation> _safeInput = [];
    public SafeInputObservation[] InputObservations => _safeInput.ToArray();
    private void ObserveInput(string kind, DependencyObject? source)
    {
        bool Under(DependencyObject root) { for (var item = source; item is not null; item = item is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(item) : LogicalTreeHelper.GetParent(item)) if (ReferenceEquals(item, root)) return true; return false; }
        var region = Under(HeaderChrome) ? "Header" : Under(FooterChrome) ? "Footer" : Under(NavigationChrome) ? "Navigation" : Under(PageHost) && IsChromeBlocked ? "Modal" : "Page";
        _safeInput.Add(new(DateTimeOffset.UtcNow, System.Diagnostics.Stopwatch.GetTimestamp(), kind, region, _modalChromeDepth)); if (_safeInput.Count > 128) _safeInput.RemoveAt(0);
    }
    internal void FocusForQualification(string region)
    {
        if (((App)Application.Current).Runtime?.DevelopmentToolsEnabled != true) throw new InvalidOperationException("Explicit development fixture required");
        if (region == "Header") AccountButton.Focus();
        else if (region == "Footer") FooterChrome.Children.OfType<System.Windows.Controls.Button>().First().Focus();
        else if (region == "Modal" && _modalViews.Count > 0) _modalViews[^1].MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.First));
    }
    public object[] AuthenticationEvidence() => _modalViews.OfType<AuthenticationDialog>().Select(dialog => dialog.ReviewEvidence()).ToArray();
    internal StaffAccountDialog? AccountDialog => _modalViews.OfType<StaffAccountDialog>().LastOrDefault(dialog => dialog.IsLoaded && dialog.IsVisible);
    internal StockNotePrompt? StockNoteDialog => _modalViews.OfType<StockNotePrompt>().LastOrDefault(prompt => prompt.IsLoaded && prompt.IsVisible);
    internal ConfirmDialog? ConfirmationDialog => _modalViews.OfType<ConfirmDialog>().LastOrDefault(dialog => dialog.IsLoaded && dialog.IsVisible);
    public object ModalEvidence() => new { Depth = _modalChromeDepth, ChromeBlocked = IsChromeBlocked, HeaderEnabled = HeaderChrome.IsEnabled, ModesEnabled = ModeChrome.IsEnabled, NavigationEnabled = NavigationChrome.IsEnabled, FooterEnabled = FooterChrome.IsEnabled, ScrimZ = System.Windows.Controls.Panel.GetZIndex(_pageScrim), Surfaces = _modalViews.Select(view => new { Type = view.GetType().Name, Z = System.Windows.Controls.Panel.GetZIndex(view), HostedDirectly = PageHost.Children.Contains(view) }).ToArray() };

    public MainWindow(string? startupError = null)
    {
        ScrollChrome.Initialize();
        InitializeComponent();
        InitializeSystemMenu();
        ShellRoot.LayoutUpdated += (_, _) => ScrollChrome.ObservePresentationTrees(ShellRoot);
        ShellRoot.PreviewKeyDown += (_, args) => ObserveInput("Key", args.OriginalSource as DependencyObject);
        ShellRoot.PreviewMouseDown += (_, args) => ObserveInput("Mouse", args.OriginalSource as DependencyObject);
        ShellRoot.PreviewTouchDown += (_, args) => ObserveInput("Touch", args.OriginalSource as DependencyObject);
        SourceInitialized += OnSourceInitialized;
        ContentRendered += (_, _) => Capture("ContentRendered");
        PageHost.LayoutUpdated += (_, _) => RefreshModeChrome();
        _feedbackTimer.Tick += (_, _) => { _feedbackTimer.Stop(); FeedbackNotice.Visibility = Visibility.Collapsed; };
        Closing += OnClosing;
        if (((App)Application.Current).Model is { } model) model.Updated += RefreshHeader;
        else
        {
            var failure = new System.Windows.Controls.StackPanel();
            failure.Children.Add(Ui.Heading("Terminal indisponível")); failure.Children.Add(Ui.Text(startupError ?? "Não foi possível abrir a instalação."));
            var close = new System.Windows.Controls.Button { Content = "Fechar terminal", Margin = new Thickness(0, 20, 0, 0) }; close.Click += async (_, _) => await ((App)Application.Current).StopAsync(); failure.Children.Add(close);
            PageHost.Children.Add(Ui.Card(failure)); AccountButton.IsEnabled = false;
            HeaderChrome.IsEnabled = false; NavigationChrome.IsEnabled = false; FooterChrome.IsEnabled = false; ModeChrome.Visibility = Visibility.Collapsed; ShellRoot.RowDefinitions[1].Height = new GridLength(0);
            StatusLine.Text = "Vendas bloqueadas • verifique os dados locais e reinicie.";
        }
    }
    public IDisposable AcquireModalChrome(FrameworkElement modal)
    {
        CloseSystemMenu(false);
        if (_modalChromeDepth++ == 0)
        {
            foreach (var element in new UIElement[] { HeaderChrome, ModeChrome, NavigationChrome, FooterChrome })
            { _chromeEnabled[element] = element.IsEnabled; element.SetCurrentValue(IsEnabledProperty, false); }
        }
        _modalViews.Add(modal); PositionModalScrim();
        return new ChromeLease(this, modal);
    }
    private void PositionModalScrim()
    {
        PageHost.Children.Remove(_pageScrim);
        if (_modalViews.Count == 0) { foreach (var item in _surfaceZ) System.Windows.Controls.Panel.SetZIndex(item.Key, item.Value); _surfaceZ.Clear(); ModalChromeScrim.Visibility = Visibility.Collapsed; System.Windows.Controls.Panel.SetZIndex(PageHost, 0); return; }
        ModalChromeScrim.Visibility = Visibility.Visible; System.Windows.Controls.Panel.SetZIndex(PageHost, 21);
        var active = _modalViews[^1];
        foreach (UIElement child in PageHost.Children) if (!_surfaceZ.ContainsKey(child)) _surfaceZ[child] = System.Windows.Controls.Panel.GetZIndex(child);
        var top = PageHost.Children.Cast<UIElement>().Select(System.Windows.Controls.Panel.GetZIndex).DefaultIfEmpty(0).Max();
        System.Windows.Controls.Panel.SetZIndex(_pageScrim, top + 1); System.Windows.Controls.Panel.SetZIndex(active, top + 2);
        PageHost.Children.Add(_pageScrim);
    }
    private void ReleaseModalChrome(FrameworkElement modal)
    {
        _modalViews.Remove(modal); PositionModalScrim();
        if (_modalChromeDepth <= 0 || --_modalChromeDepth != 0) return;
        foreach (var pair in _chromeEnabled)
        {
            var binding = BindingOperations.GetBindingExpression(pair.Key, IsEnabledProperty);
            if (binding is not null) binding.UpdateTarget(); else pair.Key.SetCurrentValue(IsEnabledProperty, pair.Value);
        }
        _chromeEnabled.Clear();
    }
    private sealed class ChromeLease(MainWindow owner, FrameworkElement modal) : IDisposable
    {
        private MainWindow? _owner = owner;
        public void Dispose() { var window = Interlocked.Exchange(ref _owner, null); window?.ReleaseModalChrome(modal); }
    }

    public async Task InitializeNavigationAsync()
    {
        var model = ((App)Application.Current).Model!;
        var bootstrap = PageNavBootstrap.Use<WpfPlatformAdapter>(PageHost);
        if (((App)Application.Current).Operations is { } operations) bootstrap.UseLogging(operations.Logger).UseTelemetry(operations.Telemetry).UseInspection(operations.Inspection);
        model.Navigation = bootstrap
            .RegisterPagesFromAssembly(typeof(IdlePage).Assembly)
            .UseInteractionObserver(() => new WpfInteractionObserver(ShellRoot, InteractionObservationMode.InputOnly))
            .Start();
        NavigationService.Events.GuardDenied += denied => model.Status = "Acesso restrito. Entre com uma conta autorizada para continuar.";
        await NavigationService.GoIdleAsync(); RefreshHeader();
        await model.WaitForIdleCleanupAsync();
    }
    private void RefreshHeader()
    {
        var model = ((App)Application.Current).Model!;
        AccountButton.Content = model.Session is null ? "♙ Entrar" : model.Session.Username;
        SignOutButton.Visibility = model.Session is null ? Visibility.Collapsed : Visibility.Visible;
        var mayOpenSystem = model.Session?.Role >= Role.Operator;
        StaffButton.IsEnabled = mayOpenSystem;
        if (!mayOpenSystem || NavigationService.Current is IdlePage) { CloseSystemMenu(false); _systemMenuWorkspace = null; _systemMenuSession = null; ++_systemMenuEpoch; }
        else if (IsChromeBlocked) CloseSystemMenu(false);
        StatusLine.Text = model.Status;
        FeedbackText.Foreground=model.FeedbackSeverity==DiagnosticSeverity.ConfirmedError?System.Windows.Media.Brushes.OrangeRed:model.FeedbackSeverity==DiagnosticSeverity.Working?System.Windows.Media.Brushes.LightGreen:System.Windows.Media.Brushes.Orange;
        if (_lastStatus is not null && _lastStatus != model.Status && NavigationService.Current is not IdlePage)
        { FeedbackText.Text = model.Status; FeedbackNotice.Visibility = Visibility.Visible; _feedbackTimer.Stop(); _feedbackTimer.Start(); }
        _lastStatus = model.Status;
        ConnectionLine.Text = model.Runtime.HardwareStatus + " • " + (model.Runtime.Offline ? "SQL offline (teste local)" : "Sincronização a cada 2 minutos");
    }
    private Type? _chromePage;
    private void RefreshModeChrome()
    {
        if (((App)Application.Current).Model?.Navigation is null) return;
        if (SystemMenuOpen) { if (!CurrentSystemMenu()) CloseSystemMenu(false); else PositionSystemMenu(); }
        var page = NavigationService.Current?.GetType(); if (page == _chromePage) return; _chromePage = page;
        var idle = page == typeof(IdlePage); var home = page == typeof(HomePage); var showModes = !idle && !home;
        if (idle) { _feedbackTimer.Stop(); FeedbackNotice.Visibility = Visibility.Collapsed; }
        ModeChrome.Visibility = showModes ? Visibility.Visible : Visibility.Collapsed;
        ShellRoot.RowDefinitions[1].Height = showModes ? GridLength.Auto : new GridLength(0);
        BackButton.Visibility = home || idle ? Visibility.Collapsed : Visibility.Visible; BottomNavigationItems.Columns = home || idle ? 2 : 3;
        var selected = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(76, 44, 14));
        var normal = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(47, 29, 15));
        SpringModeButton.Background = page == typeof(SpringPage) ? selected : normal;
        LockerModeButton.Background = page == typeof(LockerPage) ? selected : normal;
        SpringModeButton.BorderBrush = page == typeof(SpringPage) ? System.Windows.Media.Brushes.Goldenrod : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(137, 99, 52));
        LockerModeButton.BorderBrush = page == typeof(LockerPage) ? System.Windows.Media.Brushes.Goldenrod : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(137, 99, 52));
    }
    private async void Back_Click(object sender, RoutedEventArgs e) => await ((App)Application.Current).Model!.Run(GoBackFromChromeAsync);
    internal async Task GoBackFromChromeAsync()
    {
        await ((App)Application.Current).Model!.WaitForIdleCleanupAsync();
        if (IsChromeBlocked) return;
        var leavingStaff = NavigationService.Current is StaffAreaPage;
        CloseSystemMenu(false);
        if (NavigationService.History.CanGoBack) await NavigationService.GoBackAsync();
        else await ((App)Application.Current).Model!.NavigateAsync<HomePage>();
        if (leavingStaff && NavigationService.Current is not (StaffAreaPage or IdlePage)) OpenSystemMenu(false);
    }
    private async void Idle_Click(object sender, RoutedEventArgs e) => await ((App)Application.Current).Model!.Run(() => ((App)Application.Current).Model!.SignOutAsync());
    private async void Home_Click(object sender, RoutedEventArgs e) => await ((App)Application.Current).Model!.Run(() => ((App)Application.Current).Model!.NavigateAsync<HomePage>());
    private async void Spring_Click(object sender, RoutedEventArgs e) => await ((App)Application.Current).Model!.Run(() => ((App)Application.Current).Model!.NavigateAsync<SpringPage>());
    private async void Locker_Click(object sender, RoutedEventArgs e) => await ((App)Application.Current).Model!.Run(() => ((App)Application.Current).Model!.NavigateAsync<LockerPage>());
    private async void Account_Click(object sender, RoutedEventArgs e) => await ((App)Application.Current).Model!.Run(async () => { if (((App)Application.Current).Model!.Session is null) await ((App)Application.Current).Model!.EnsureLoginAsync(); else await ((App)Application.Current).Model!.NavigateAsync<WalletPage>(); });
    private async void Wallet_Click(object sender, RoutedEventArgs e) => await ((App)Application.Current).Model!.Run(async () => { if (await ((App)Application.Current).Model!.EnsureLoginAsync()) await ((App)Application.Current).Model!.NavigateAsync<WalletPage>(); });
    private async void Staff_Click(object sender, RoutedEventArgs e) => await ((App)Application.Current).Model!.Run(() => { ToggleSystemMenu(); return Task.CompletedTask; });
    private async void SignOut_Click(object sender, RoutedEventArgs e) => await ((App)Application.Current).Model!.Run(() => ((App)Application.Current).Model!.SignOutAsync());

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        NativeHandle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(NativeHandle).AddHook(WindowHook);
        NativeMethods.SetWindowPos(NativeHandle, 0, 2700, -200, 0, 0, 0x0015);
        WindowState = WindowState.Maximized;
        Capture("SourceInitializedBeforeShow");
    }

    private nint WindowHook(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == 0x0018 && wParam != 0) Capture("WM_SHOWWINDOW");
        return 0;
    }

    public object Capture(string stage)
    {
        NativeMethods.GetWindowRect(NativeHandle, out var rect);
        NativeMethods.GetClientRect(NativeHandle, out var client);
        var monitor = NativeMethods.MonitorFromPoint(new NativeMethods.Point { X = 2700, Y = -200 }, 2);
        var information = new NativeMethods.MonitorInformation { Size = Marshal.SizeOf<NativeMethods.MonitorInformation>() };
        NativeMethods.GetMonitorInfo(monitor, ref information);
        var capture = new { Stage = stage, Utc = DateTimeOffset.UtcNow, Pid = Environment.ProcessId,
            Hwnd = NativeHandle.ToInt64(), rect.Left, rect.Top, rect.Right, rect.Bottom,
            ClientWidth = client.Right - client.Left, ClientHeight = client.Bottom - client.Top,
            Dpi = NativeMethods.GetDpiForWindow(NativeHandle), Visible = NativeMethods.IsWindowVisible(NativeHandle),
            IsZoomed = NativeMethods.IsZoomed(NativeHandle),
            Monitor = new { information.Monitor.Left, information.Monitor.Top, information.Monitor.Right, information.Monitor.Bottom },
            WorkArea = new { information.WorkArea.Left, information.WorkArea.Top, information.WorkArea.Right, information.WorkArea.Bottom },
            RestoreLeft = RestoreBounds.Left, RestoreTop = RestoreBounds.Top };
        _nativeEvents.Add(capture);
        return capture;
    }

    private async void Exit_Click(object sender, RoutedEventArgs e) => await ((App)Application.Current).StopAsync();
    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        await ((App)Application.Current).StopAsync();
    }
}

internal static class NativeMethods
{
    [StructLayout(LayoutKind.Sequential)] internal struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] internal struct MonitorInformation { public int Size; public Rect Monitor, WorkArea; public uint Flags; }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    internal struct WindowPosition { public nint Hwnd, InsertAfter; public int X, Y, Width, Height; public uint Flags; }
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(nint hwnd, out Rect rect);
    [DllImport("user32.dll")] internal static extern bool GetClientRect(nint hwnd, out Rect rect);
    [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] internal static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] internal static extern bool IsZoomed(nint hwnd);
    [DllImport("user32.dll")] internal static extern nint MonitorFromPoint(Point point, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] internal static extern bool GetMonitorInfo(nint monitor, ref MonitorInformation information);
    [DllImport("kernel32.dll", SetLastError = true)] internal static extern bool IsWow64Process2(nint process, out ushort processMachine, out ushort nativeMachine);
}
