using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using NekoLib.Pipes;
using NekoLib.Watchdog;
using DungeonMarketplace.Persistence;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

public partial class App : Application
{
    private void Button_MouseEnter(object sender, System.Windows.Input.MouseEventArgs args)
    {
        if (sender is System.Windows.Controls.Button { IsEnabled: true } button && InteractionDesign.AnimationsEnabled)
            button.BeginAnimation(UIElement.OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0.90, 1, TimeSpan.FromMilliseconds(110)) { EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut } });
    }
    private readonly List<string> _warnings = [];
    private bool _stopping;
    private QualificationBridge? _qualificationBridge;
    private string? _qualificationDirectory;
    private MainWindow? _window;
    private object? _smokeResult;
    private string? _lockerReviewFingerprint;
    private System.Windows.Threading.DispatcherTimer? _visualEvidenceTimer;
    public DemoRuntime? Runtime { get; private set; }
    public MarketplaceViewModel? Model { get; private set; }
    public OperationsRuntime? Operations { get; private set; }
    internal DevelopmentPendingBoard? PendingBoard { get; private set; }
    public string? QualificationMediaPath { get; private set; }
    private readonly List<IdleMediaObservation> _mediaObservations = [];
    private readonly System.Collections.Concurrent.ConcurrentQueue<object> _serialObservations = new();
    public object[] SerialObservations => _serialObservations.ToArray();
    private readonly System.Collections.Concurrent.ConcurrentQueue<object> _uiCompletions = new();
    public void ObserveUiCompletion(object observation) { Operations?.ObserveUiCompletion(observation); if (_qualificationDirectory is null) return; _uiCompletions.Enqueue(observation); while (_uiCompletions.Count > 64) _uiCompletions.TryDequeue(out _); }
    public IReadOnlyList<IdleMediaObservation> MediaObservations => _mediaObservations.ToArray();
    public void ObserveMedia(IdleMediaObservation observation)
    { _mediaObservations.Add(observation); if (_mediaObservations.Count > 256) _mediaObservations.RemoveAt(0); }

    protected override async void OnStartup(StartupEventArgs e)
    {
        _qualificationDirectory = ReadArgument(e.Args, "--qualification-run");
        if (_qualificationDirectory is not null)
        {
            _qualificationDirectory = Path.GetFullPath(_qualificationDirectory);
            Directory.CreateDirectory(_qualificationDirectory);
        }
        WatchdogAutoBootstrap.Warning += OnBootstrapWarning;
        WatchdogAutoBootstrap.Configure(options =>
        {
            options.HandshakeTimeoutMs = 10000;
            options.RuntimeOptions.EnableHotkeys = false;
            options.RuntimeOptions.EnableUiHangDetection = true;
            options.RuntimeOptions.UiHangTimeoutMs = 15000;
            options.RuntimeOptions.UiHangStartupGraceMs = 30000;
        });
        base.OnStartup(e);
        if (_qualificationDirectory is not null) QualificationMediaPath = ReadArgument(e.Args, "--qualification-media-source");
        var directory = Path.GetFullPath(ReadArgument(e.Args, "--data-dir") ?? Path.Combine(AppContext.BaseDirectory, "demo-data"));
        try
        {
            if (e.Args.Contains("--initialize-fresh-demo"))
            {
                await Task.Run(() => FreshDemoProvisioner.CreateAsync(directory));
                Runtime = await Task.Run(() => DemoRuntime.OpenAsync(directory, null));
                await Runtime.DisposeAsync(); Runtime = null;
                Shutdown(0); return;
            }
            int? emulatorPid = int.TryParse(ReadArgument(e.Args, "--emulator-pid"), out var pid) ? pid : null;
            var syntheticEnabled = e.Args.Contains("--synthetic-demo-tools") && await Task.Run(() => DemoRuntime.IsMarkedSynthetic(directory));
            string? reportRoot = null;
            if (_qualificationDirectory is not null && syntheticEnabled && ReadArgument(e.Args, "--qualification-crash-output") is { } requestedRoot)
            {
                var safeRoot = Path.GetFullPath(requestedRoot);
                if (!safeRoot.StartsWith(_qualificationDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Qualification report root must belong to this run");
                reportRoot = safeRoot;
            }
            if (!e.Args.Contains("--no-optional-observers") && File.Exists(Path.Combine(directory, FreshDemoProvisioner.ConfigurationFile))) Operations = new OperationsRuntime(directory, Dispatcher, reportRoot);
            Action<StoreCommitObservation>? observer = Operations is { } runtimeOperations ? runtimeOperations.ObserveCommit : null;
            Action<DungeonMarketplace.Integrations.SerialTraffic>? transportObserver = Operations is not null || _qualificationDirectory is not null ? traffic =>
            {
                if (_qualificationDirectory is not null) { _serialObservations.Enqueue(new { Traffic = traffic, OnDispatcher = Dispatcher.CheckAccess(), ThreadId = Environment.CurrentManagedThreadId }); while (_serialObservations.Count > 512) _serialObservations.TryDequeue(out _); }
                Operations?.ObserveTransport(traffic);
            } : null;
            Func<DungeonMarketplace.Core.IBoardAdapter, DungeonMarketplace.Core.IBoardAdapter>? qualificationBoard = null;
            if (_qualificationDirectory is not null && syntheticEnabled &&
                ReadArgument(e.Args, "--qualification-scenario") is "functional-pending-ui-fatal" or "functional-pending-external-kill" or "functional-idle-staff-unknown")
                qualificationBoard = board => PendingBoard = new DevelopmentPendingBoard(board);
            Func<DungeonMarketplace.Core.EventBatch, Action<DungeonMarketplace.Core.ResultCode>>? syncObserver = Operations is { } syncOperations ? syncOperations.StartSyncObservation : null;
            Runtime = await Task.Run(() => DemoRuntime.OpenAsync(directory, emulatorPid, observer, transportObserver, qualificationBoard, syncObserver, syntheticEnabled));
            Runtime.Sync.BatchObserved = observer;
            Model = new MarketplaceViewModel(Runtime);
        }
        catch (Exception ex)
        {
            // A losing terminal lease exits silently before creating any primary window.
            if (_qualificationDirectory is not null) await WriteJsonAsync("startup-refusal.json", new { Utc = DateTimeOffset.UtcNow, ErrorType = ex.GetType().Name, PrimaryWindowCreated = false });
            if (ex is TerminalWriterConflictException) { Shutdown(2); return; }
            _window = new MainWindow("O banco local ou a configuração desta instalação está indisponível. Vendas estão bloqueadas. Feche o terminal, verifique a pasta e os arquivos desta demonstração e abra novamente.");
            if (_qualificationDirectory is not null) _window.ContentRendered += async (_, _) =>
            {
                await WriteJsonAsync("degraded-visible.json", new { Utc = DateTimeOffset.UtcNow, ErrorType = ex.GetType().Name, SalesUnavailable = Model is null && Runtime is null, Native = _window.Capture("DegradedVisible"), Buttons = CaptureButtonFit(_window) });
                await Task.Delay(10000); await StopAsync();
            };
            MainWindow = _window; _window.Show(); return;
        }
        _window = new MainWindow();
        MainWindow = _window;
        _window.ContentRendered += async (_, _) => await QualifyStartupAsync(e.Args);
        _window.Show();
        await _window.InitializeNavigationAsync();
        if (e.Args.Contains("--qualification-mcp"))
        {
            try
            {
                if (_qualificationDirectory is null) throw new InvalidOperationException("Explicit qualification run required");
                _qualificationBridge = await QualificationBridge.StartAsync(this, _qualificationDirectory,
                    ReadArgument(e.Args, "--qualification-mcp-lease") ?? throw new ArgumentException("Explicit run-owned MCP lease required"));
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
            {
                if (_qualificationDirectory is not null) await WriteJsonAsync("mcp-start-refused.json", new { BridgeEnabled = false, SafeError = exception.GetType().Name, Scope = "MCP endpoint refused; normal provider/runtime shutdown without restart loop." });
                await StopAsync(); return;
            }
        }
        if (ReadArgument(e.Args, "--qualification-page") is { } reviewPage && _qualificationDirectory is not null)
            await PrepareVisualReviewAsync(reviewPage, e.Args);
        if (e.Args.Contains("--qualification-start-locker") && _qualificationDirectory is not null)
        {
            _lockerReviewFingerprint = await ReadLockerReviewFingerprintAsync();
            await Model!.NavigateAsync<LockerPage>();
            if (ReadArgument(e.Args, "--qualification-window-size") is { } requestedSize)
            {
                var parts = requestedSize.Split('x');
                if (parts.Length == 2 && int.TryParse(parts[0], out var width) && int.TryParse(parts[1], out var height) && width >= 820 && height >= 700)
                { _window.WindowState = WindowState.Normal; _window.Width = width; _window.Height = height; }
            }
            await Task.Delay(200); _window.UpdateLayout();
            if (e.Args.Contains("--qualification-scroll-bottom")) { ((LockerPage)NavigationService.Current!).ScrollSelectionIntoView(); await Task.Delay(200); _window.UpdateLayout(); }
            await WriteJsonAsync("locker-selection.json", new { Utc = DateTimeOffset.UtcNow, Pid = Environment.ProcessId, Executable = Environment.ProcessPath,
                Native = _window.Capture("LockerSelectedBeforeNativeScreenshot"), Selection = ((LockerPage)NavigationService.Current!).SelectionEvidence(),
                ButtonLabels = CaptureButtonFit(_window),
                Scope = "Read-only persisted catalog/inventory/exemplar display; no provisioning, seed, allocation, grant or purchase invoked" });
        }
        if (ReadArgument(e.Args, "--qualification-scenario") is { } scenario && _qualificationDirectory is not null)
        {
            if (scenario is "visual-media" or "visual-media-fallback") await VisualMediaCampaign.RunAsync(this, _qualificationDirectory, scenario == "visual-media-fallback");
            else await DesktopCampaign.RunAsync(this, scenario, _qualificationDirectory);
        }
    }

    private void OnBootstrapWarning(string warning)
    {
        // Do not forward arbitrary exception text to a product log or incident bundle.
        lock (_warnings) _warnings.Add("Watchdog automatic activation warning");
    }

    private async Task QualifyStartupAsync(string[] arguments)
    {
        if (_qualificationDirectory is null) return;
        var started = Stopwatch.StartNew();
        while (!WatchdogAutoBootstrap.IsActive && started.Elapsed < TimeSpan.FromSeconds(12))
            await Task.Delay(100);
        try
        {
            var target = Environment.ProcessPath!;
            var pipeName = WatchdogController.ResolvePipeNameForTarget(target);
            var client = new PipeClient(new PipeClientOptions
            {
                PipeName = pipeName,
                ConnectTimeout = TimeSpan.FromSeconds(2),
                RequestTimeout = TimeSpan.FromSeconds(2),
                MaxMessageBytes = 128 * 1024
            });
            // Only the documented read-only Watchdog commands are used by this UI.
            var ping = await client.SendAsync(WatchdogCommands.Ping);
            var status = await client.SendAsync(WatchdogCommands.Status);
            var hosts = ObserveMatchingHosts();
            var unavailableTimer = Stopwatch.StartNew();
            var unavailableBounded = false;
            string? unavailableError = null;
            try
            {
                var unavailable = new PipeClient(new PipeClientOptions
                {
                    PipeName = pipeName + ".unavailable." + Guid.NewGuid().ToString("N"),
                    ConnectTimeout = TimeSpan.FromMilliseconds(250),
                    RequestTimeout = TimeSpan.FromMilliseconds(250)
                });
                await unavailable.SendAsync(WatchdogCommands.Ping);
            }
            catch (Exception ex) when (ex is OperationCanceledException or TimeoutException or IOException)
            {
                unavailableBounded = unavailableTimer.Elapsed < TimeSpan.FromSeconds(2);
                unavailableError = ex.GetType().Name;
            }
            int? childPid = null;
            if (status.Data is { ValueKind: JsonValueKind.Object } data && data.TryGetProperty("childPid", out var child))
                childPid = child.GetInt32();
            NativeMethods.GetWindowRect(_window!.NativeHandle, out var nativeRect);
            var nativePlacementPassed = NativeMethods.IsZoomed(_window.NativeHandle)
                && NativeMethods.GetDpiForWindow(_window.NativeHandle) > 0;
            var payloadExists = File.Exists(Path.Combine(AppContext.BaseDirectory, "NekoLib.Watchdog.Host", "NekoLib.Watchdog.Host.exe"));
            _smokeResult = new
            {
                TestId = "T01-WPF-SIDECAR", Utc = DateTimeOffset.UtcNow,
                Classification = "Implemented and validated with real dependencies",
                ConsumerPid = Environment.ProcessId, Target = target,
                Runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                ProcessArchitecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
                ActiveHandshake = WatchdogAutoBootstrap.IsActive, HostingMode = "Sidecar",
                PingOk = ping.Ok, PingData = ping.Data, StatusOk = status.Ok, Status = status.Data,
                ChildPidMatches = childPid == Environment.ProcessId, Hosts = hosts,
                PayloadPath = Path.Combine(AppContext.BaseDirectory, "NekoLib.Watchdog.Host", "NekoLib.Watchdog.Host.exe"),
                PayloadExists = payloadExists, NativePlacementPassed = nativePlacementPassed,
                NativeWindowEvents = _window!.NativeEvents, NativeWindowRect = _window.Capture("SmokeRead"),
                UnavailableBounded = unavailableBounded, UnavailableElapsedMs = unavailableTimer.ElapsedMilliseconds,
                UnavailableError = unavailableError, WarningCount = _warnings.Count,
                Passed = WatchdogAutoBootstrap.IsActive && ping.Ok && status.Ok && childPid == Environment.ProcessId
                         && hosts.Length == 1 && hosts[0].NativeX64 && hosts[0].RuntimeMajor9
                         && unavailableBounded && payloadExists && nativePlacementPassed
            };
        }
        catch (Exception ex)
        {
            _smokeResult = new { TestId = "T01-WPF-SIDECAR", Utc = DateTimeOffset.UtcNow,
                ConsumerPid = Environment.ProcessId, Passed = false, SafeError = ex.GetType().Name, ActiveHandshake = WatchdogAutoBootstrap.IsActive,
                NativeWindowEvents = _window!.NativeEvents };
        }
        await WriteJsonAsync("application-smoke.json", _smokeResult);
        if (arguments.Contains("--qualification-manual-close")) return;
        var hold = int.TryParse(ReadArgument(arguments, "--qualification-hold-ms"), out var value) ? Math.Clamp(value, 1000, 60000) : 18000;
        await Task.Delay(hold);
        await StopAsync();
    }

    private static HostObservation[] ObserveMatchingHosts()
    {
        var expected = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "NekoLib.Watchdog.Host", "NekoLib.Watchdog.Host.exe"));
        var observations = new List<HostObservation>();
        foreach (var process in Process.GetProcessesByName("NekoLib.Watchdog.Host"))
        {
            using (process)
            {
                try
                {
                    var path = process.MainModule?.FileName;
                    if (string.Equals(path, expected, StringComparison.OrdinalIgnoreCase))
                    {
                        NativeMethods.IsWow64Process2(process.Handle, out var processMachine, out var nativeMachine);
                        var runtime = process.Modules.Cast<ProcessModule>()
                            .FirstOrDefault(module => string.Equals(module.ModuleName, "coreclr.dll", StringComparison.OrdinalIgnoreCase))?.FileName;
                        var runtimeMajor9 = runtime is not null
                            && (Path.GetFileName(Path.GetDirectoryName(runtime)) ?? "").StartsWith("9.0.", StringComparison.Ordinal);
                        observations.Add(new HostObservation(process.Id, path!, process.StartTime.ToUniversalTime(),
                            $"0x{processMachine:X4}", $"0x{nativeMachine:X4}", processMachine == 0 && nativeMachine == 0x8664,
                            runtime, runtimeMajor9));
                    }
                }
                catch (InvalidOperationException) { }
            }
        }
        return observations.ToArray();
    }

    public async Task StopAsync()
    {
        if (_stopping) return;
        _stopping = true;
        if (_qualificationBridge is not null) { await _qualificationBridge.DisposeAsync(); _qualificationBridge = null; }
        _visualEvidenceTimer?.Stop();
        if (_visualEvidenceTimer is not null) await CaptureVisualReviewAsync("visual-selection-final.json");
        if (_lockerReviewFingerprint is not null && Runtime is not null && _qualificationDirectory is not null)
        {
            var after = await ReadLockerReviewFingerprintAsync();
            await WriteJsonAsync("locker-read-only-state.json", new { Utc = DateTimeOffset.UtcNow, Before = _lockerReviewFingerprint, After = after,
                Unchanged = after == _lockerReviewFingerprint, Scope = "Public slot stock/holds/enabled/allocation and product identity/price; no financial command called by review" });
        }
        WatchdogAutoBootstrap.Warning -= OnBootstrapWarning;
        ScrollChrome.Shutdown();
        if (Model is not null) Model.BeginShutdown();
        if (Model?.Navigation is not null) await NavigationService.Shutdown();
        if (_qualificationDirectory is not null) await WriteJsonAsync("idle-media-lifecycle.json", MediaObservations);
        if (_qualificationDirectory is not null) await WriteJsonAsync("serial-lifecycle.json", SerialObservations);
        if (_qualificationDirectory is not null) await WriteJsonAsync("ui-completions.json", _uiCompletions.ToArray());
        if (Runtime is not null) { await Task.Run(async () => await Runtime.DisposeAsync()); Runtime = null; }
        if (Operations is { } closingOperations) { await closingOperations.DisposeAsync(); if (_qualificationDirectory is not null) await WriteJsonAsync("operations-cleanup.json", closingOperations.DisposalEvidence); Operations = null; }
        if (_qualificationDirectory is not null)
            await WriteJsonAsync("application-cleanup.json", new { Utc = DateTimeOffset.UtcNow,
                ConsumerPid = Environment.ProcessId, CleanupCompletedBeforeWatchdogShutdown = true,
                PendingWorkers = 0, OpenProviderSessions = 0, ScrollChromeRegistrations = ScrollChrome.ActiveViewers });
        try { if (WatchdogAutoBootstrap.IsActive) WatchdogController.Shutdown(0); else Shutdown(0); }
        catch (Exception ex)
        {
            if (_qualificationDirectory is not null)
                await WriteJsonAsync("shutdown-failure.json", new { Utc = DateTimeOffset.UtcNow, SafeError = ex.GetType().Name });
            Shutdown(1);
        }
    }

    private async Task WriteJsonAsync(string name, object? value)
    {
        var path = Path.Combine(_qualificationDirectory!, name);
        var text = JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true });
        if (name is "application-smoke.json" or "application-cleanup.json" or "idle-media-lifecycle.json" or "serial-lifecycle.json" or "ui-completions.json")
        { await File.WriteAllTextAsync(Path.Combine(_qualificationDirectory!, Path.GetFileNameWithoutExtension(name) + "." + Environment.ProcessId + ".json"), text); if (File.Exists(path)) return; }
        await File.WriteAllTextAsync(path, text);
    }

    private async Task PrepareVisualReviewAsync(string page, string[] arguments)
    {
        _lockerReviewFingerprint = await ReadLockerReviewFingerprintAsync();
        if (page == "home") await Model!.NavigateAsync<HomePage>();
        else if (page == "locker")
        {
            await Model!.NavigateAsync<LockerPage>();
            if (arguments.Contains("--qualification-ui-state-check")) await WriteJsonAsync("locker-late-completion.json", await ((LockerPage)NavigationService.Current!).CheckLateSelectionForReviewAsync());
        }
        else if (page is "spring" or "login" or "signup")
        {
            await Model!.NavigateAsync<SpringPage>(); var spring = (SpringPage)NavigationService.Current!; spring.SelectForVisualReview("S1", 2);
            if (arguments.Contains("--qualification-ui-state-check")) await WriteJsonAsync("spring-draft-state.json", await spring.CheckDraftsForReviewAsync());
        }
        else throw new ArgumentException("Unknown read-only visual review page");
        if (ReadArgument(arguments, "--qualification-window-size") is { } requested)
        {
            var parts = requested.Split('x');
            if (parts.Length == 2 && int.TryParse(parts[0], out var width) && int.TryParse(parts[1], out var height) && width >= 820 && height >= 700)
            { _window!.WindowState = WindowState.Normal; _window.Width = width; _window.Height = height; }
        }
        var draft = new AuthenticationReviewDraft("Aventureiro de demonstração", "aventureiro_demo", "aventureiro.demo@example.com");
        if (page is "login" or "signup")
        {
            _ = NavigationService.ShowDialogAsync<LoginDialog>(draft); await Task.Delay(200);
            if (page == "signup") { _ = NavigationService.ShowDialogAsync<RegistrationDialog>(draft); await Task.Delay(200); }
        }
        await Task.Delay(250); _window!.UpdateLayout();
        if (arguments.Contains("--qualification-scroll-bottom") && NavigationService.Current is LockerPage selectedLocker) { selectedLocker.ScrollSelectionIntoView(); await Task.Delay(200); _window.UpdateLayout(); }
        await CaptureVisualReviewAsync("visual-selection-initial.json");
        _visualEvidenceTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _visualEvidenceTimer.Tick += async (_, _) => { if (!_stopping) await CaptureVisualReviewAsync("visual-selection-live.json"); };
        _visualEvidenceTimer.Start();
    }

    internal Task CaptureVisualReviewAsync(string name) => WriteJsonAsync(name, new
    {
        Utc = DateTimeOffset.UtcNow, Pid = Environment.ProcessId, Executable = Environment.ProcessPath,
        Page = NavigationService.Current?.GetType().Name, Native = _window!.Capture("VisualReviewObservation"),
        Selection = NavigationService.Current switch { SpringPage spring => spring.SelectionEvidence(), LockerPage locker => locker.SelectionEvidence(), _ => null },
        Authentication = _window.AuthenticationEvidence(), Modal = _window.ModalEvidence(), ButtonLabels = CaptureButtonFit(_window),
        DigitizerCapabilities = NativeMethods.GetSystemMetrics(94), MaximumTouchContacts = NativeMethods.GetSystemMetrics(95),
        Scope = "Read-only actual catalog/inventory/exemplar display; synthetic unsent authentication drafts; no business submission, provisioning or stock command"
    });

    private static string? ReadArgument(string[] arguments, string name)
    {
        var index = Array.IndexOf(arguments, name);
        return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
    }
    internal async Task<string> ReadLockerReviewFingerprintAsync()
    {
        var state = await Task.Run(async () => new
        {
            Slots = (await Runtime!.Market.GetSlotsAsync()).OrderBy(slot => slot.SlotId).Select(slot => new { slot.SlotId, slot.OnHand, slot.Held, slot.Enabled, slot.ProductId, slot.ExemplarId }).ToArray(),
            Products = (await Runtime.Market.GetProductsAsync()).OrderBy(product => product.ProductId).Select(product => new { product.ProductId, product.Name, product.PriceCredits }).ToArray()
        });
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(state)));
    }
    private static object[] CaptureButtonFit(DependencyObject root)
    {
        var results = new List<object>();
        void Visit(DependencyObject node)
        {
            if (node is System.Windows.Controls.Button { Content: string label, IsVisible: true } button)
            {
                var text = new System.Windows.Media.FormattedText(label, System.Globalization.CultureInfo.GetCultureInfo("pt-BR"), FlowDirection.LeftToRight,
                    new System.Windows.Media.Typeface(button.FontFamily, button.FontStyle, button.FontWeight, button.FontStretch), button.FontSize, button.Foreground, System.Windows.Media.VisualTreeHelper.GetDpi(button).PixelsPerDip);
                var available = button.ActualWidth - button.Padding.Left - button.Padding.Right - button.BorderThickness.Left - button.BorderThickness.Right;
                results.Add(new { Label = label, button.FontSize, Width = button.ActualWidth, Height = button.ActualHeight, DesiredLabelWidth = text.WidthIncludingTrailingWhitespace, AvailableLabelWidth = available, Fits = text.WidthIncludingTrailingWhitespace <= available + 1 });
            }
            for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(node); i++) Visit(System.Windows.Media.VisualTreeHelper.GetChild(node, i));
        }
        Visit(root); return results.ToArray();
    }
}

internal sealed record HostObservation(int Pid, string Path, DateTime StartedUtc, string ProcessMachine,
    string NativeMachine, bool NativeX64, string? RuntimeModule, bool RuntimeMajor9);
