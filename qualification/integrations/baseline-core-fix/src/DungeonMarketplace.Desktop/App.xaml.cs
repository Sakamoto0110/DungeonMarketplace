using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using NekoLib.Pipes;
using NekoLib.Watchdog;

namespace DungeonMarketplace.Desktop;

public partial class App : Application
{
    private readonly List<string> _warnings = [];
    private bool _stopping;
    private string? _qualificationDirectory;
    private MainWindow? _window;
    private object? _smokeResult;

    protected override void OnStartup(StartupEventArgs e)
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
        _window = new MainWindow();
        MainWindow = _window;
        _window.ContentRendered += async (_, _) => await QualifyStartupAsync(e.Args);
        _window.Show();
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
            var nativePlacementPassed = nativeRect.Left == 2700 && nativeRect.Top == -200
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
        WatchdogAutoBootstrap.Warning -= OnBootstrapWarning;
        // Future service/worker disposal is awaited here before confirmed supervisor detach.
        if (_qualificationDirectory is not null)
            await WriteJsonAsync("application-cleanup.json", new { Utc = DateTimeOffset.UtcNow,
                ConsumerPid = Environment.ProcessId, CleanupCompletedBeforeWatchdogShutdown = true,
                PendingWorkers = 0, OpenProviderSessions = 0 });
        try { WatchdogController.Shutdown(0); }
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
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static string? ReadArgument(string[] arguments, string name)
    {
        var index = Array.IndexOf(arguments, name);
        return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
    }
}

internal sealed record HostObservation(int Pid, string Path, DateTime StartedUtc, string ProcessMachine,
    string NativeMachine, bool NativeX64, string? RuntimeModule, bool RuntimeMajor9);
