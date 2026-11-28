using System.Diagnostics;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace DungeonMarketplace.FoundationProbe;

internal static class WpfSmokeRunner
{
    internal static async Task<int> RunAsync(string executable, string directory)
    {
        if (Directory.Exists(directory) && Directory.EnumerateFileSystemEntries(directory).Any())
            throw new InvalidOperationException("Qualification run directory must be new or empty; prior evidence was preserved.");
        try { return await RunCoreAsync(executable, directory); }
        catch (Exception exception)
        {
            await Program.WriteAsync(Path.Combine(directory, "runner-failure.json"), new
            {
                Utc = DateTimeOffset.UtcNow, TestId = "T01-WPF-EXTERNAL-OBSERVER", Passed = false,
                SafeError = exception.GetType().Name, exception.HResult,
                NativeErrorCode = exception is Win32Exception native ? native.NativeErrorCode : (int?)null
            });
            throw;
        }
    }

    private static async Task<int> RunCoreAsync(string executable, string directory)
    {
        executable = Path.GetFullPath(executable);
        directory = Path.GetFullPath(directory);
        if (Directory.Exists(directory) && Directory.EnumerateFileSystemEntries(directory).Any())
            throw new InvalidOperationException("Qualification run directory must be new or empty; prior evidence was preserved.");
        Directory.CreateDirectory(directory);
        var expectedHostPath = Path.Combine(Path.GetDirectoryName(executable)!, "NekoLib.Watchdog.Host", "NekoLib.Watchdog.Host.exe");
        if (FindProcesses(executable).Length != 0 || FindProcesses(expectedHostPath).Length != 0)
            throw new InvalidOperationException("A process from this output already exists; no second window was launched.");
        using var observer = new NativeWindowObserver();
        var startInfo = new ProcessStartInfo(executable) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(executable)! };
        startInfo.Environment.Remove("NEKOLIB_SQLSERVER_PASSWORD");
        startInfo.Environment.Remove("SQLCMDPASSWORD");
        startInfo.ArgumentList.Add("--qualification-run");
        startInfo.ArgumentList.Add(directory);
        startInfo.ArgumentList.Add("--qualification-hold-ms");
        startInfo.ArgumentList.Add("24000");
        using var consumer = Process.Start(startInfo) ?? throw new InvalidOperationException("Consumer launch failed.");
        observer.TargetPid = consumer.Id;
        var stopwatch = Stopwatch.StartNew();
        var maximumWindows = 0;
        var sawOneWindow = false;
        while (!consumer.HasExited && stopwatch.Elapsed < TimeSpan.FromSeconds(65))
        {
            var count = observer.CountVisiblePrimaryWindows();
            maximumWindows = Math.Max(maximumWindows, count);
            sawOneWindow |= count == 1;
            await Task.Delay(30);
        }
        var timedOut = !consumer.HasExited;
        if (timedOut) consumer.Kill(entireProcessTree: true);
        await consumer.WaitForExitAsync();
        // A detached owned Host must finish its cleanup before another launch/build.
        var hostWait = Stopwatch.StartNew();
        while (FindProcesses(expectedHostPath).Length != 0 && hostWait.Elapsed < TimeSpan.FromSeconds(8))
            await Task.Delay(100);
        var hostsRemaining = FindProcesses(expectedHostPath);
        var consumersRemaining = FindProcesses(executable);
        var cleanupPassed = hostsRemaining.Length == 0 && consumersRemaining.Length == 0;
        // On a failed smoke, stop only processes from this output created by this run.
        if (!cleanupPassed)
        {
            foreach (var id in hostsRemaining.Concat(consumersRemaining))
            {
                using var remaining = Process.GetProcessById(id);
                if (remaining.StartTime.ToUniversalTime() >= consumer.StartTime.ToUniversalTime().AddSeconds(-1))
                    remaining.Kill(entireProcessTree: true);
            }
        }
        var showEvents = observer.GetShowEvents();
        var first = showEvents.FirstOrDefault();
        var placementPassed = first is { Left: 2700, Top: -200, Dpi: > 0 }
            && showEvents.All(item => item.Left == 2700 && item.Top == -200);
        var appPath = Path.Combine(directory, "application-smoke.json");
        var appPassed = false;
        var payloadExists = false;
        if (File.Exists(appPath))
        {
            using var app = JsonDocument.Parse(await File.ReadAllTextAsync(appPath));
            appPassed = app.RootElement.GetProperty("Passed").GetBoolean()
                && app.RootElement.TryGetProperty("ConsumerPid", out var appPid) && appPid.GetInt32() == consumer.Id;
            payloadExists = app.RootElement.TryGetProperty("PayloadExists", out var payload) && payload.GetBoolean();
        }
        var cleanupPath = Path.Combine(directory, "application-cleanup.json");
        var gracefulCleanup = false;
        if (File.Exists(cleanupPath))
        {
            using var cleanup = JsonDocument.Parse(await File.ReadAllTextAsync(cleanupPath));
            gracefulCleanup = cleanup.RootElement.GetProperty("CleanupCompletedBeforeWatchdogShutdown").GetBoolean()
                && cleanup.RootElement.GetProperty("ConsumerPid").GetInt32() == consumer.Id;
        }
        var passed = !timedOut && consumer.ExitCode == 0 && appPassed && payloadExists && placementPassed
            && sawOneWindow && maximumWindows == 1 && cleanupPassed && gracefulCleanup;
        await Program.WriteAsync(Path.Combine(directory, "external-window-and-cleanup.json"), new
        {
            TestId = "T01-WPF-EXTERNAL-OBSERVER", Utc = DateTimeOffset.UtcNow, ObserverPid = Environment.ProcessId,
            ConsumerPid = consumer.Id, ConsumerExitCode = consumer.ExitCode, TimedOut = timedOut,
            FirstAppearanceMethod = "External EVENT_OBJECT_SHOW WinEvent hook registered before launch, target PID filtered",
            FirstShow = first, ShowEvents = showEvents, PlacementPassed = placementPassed,
            MaximumVisiblePrimaryWindows = maximumWindows, SawOneWindow = sawOneWindow,
            PayloadExists = payloadExists, ApplicationSmokePassed = appPassed,
            ConsumerCleanupBeforeDetach = gracefulCleanup, ConsumerAndHostExited = cleanupPassed,
            RemainingConsumerPids = consumersRemaining, RemainingHostPids = hostsRemaining,
            ExecutableSha256 = Hash(executable), HostSha256 = File.Exists(expectedHostPath) ? Hash(expectedHostPath) : null,
            InfrastructureCredentialEnvironmentRemoved = true,
            Passed = passed, Scope = "Real WPF/automatic Sidecar/Pipes/placement/clean shutdown; no recovery campaign or business acceptance"
        });
        Console.WriteLine($"T01 WPF smoke: {(passed ? "PASS" : "FAIL")}; consumer PID {consumer.Id}, first placement {first?.Left},{first?.Top}, maximum windows {maximumWindows}, clean stop {cleanupPassed}.");
        return passed ? 0 : 1;
    }

    private static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static int[] FindProcesses(string path)
    {
        var found = new List<int>();
        foreach (var candidate in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path)))
        {
            using (candidate)
            {
                try
                {
                    if (string.Equals(candidate.MainModule?.FileName, path, StringComparison.OrdinalIgnoreCase)) found.Add(candidate.Id);
                }
                catch (InvalidOperationException) { }
                catch (Win32Exception) when (candidate.HasExited) { }
            }
        }
        return found.ToArray();
    }
}

internal sealed class NativeWindowObserver : IDisposable
{
    private readonly Thread _thread;
    private readonly ManualResetEventSlim _ready = new();
    private readonly List<WindowObservation> _shows = [];
    private readonly Native.WinEventDelegate _callback;
    private volatile bool _stop;
    private int _targetPid;
    internal int TargetPid { get => Volatile.Read(ref _targetPid); set => Volatile.Write(ref _targetPid, value); }

    internal NativeWindowObserver()
    {
        _callback = OnWindowShow;
        _thread = new Thread(Observe) { IsBackground = true, Name = "Marketplace native visibility observer" };
        _thread.Start();
        if (!_ready.Wait(TimeSpan.FromSeconds(3))) throw new InvalidOperationException("Native observer did not start.");
    }

    private void Observe()
    {
        var hook = Native.SetWinEventHook(0x8002, 0x8002, 0, _callback, 0, 0, 0x0002);
        if (hook == 0) { _ready.Set(); return; }
        _ready.Set();
        try
        {
            while (!_stop)
            {
                while (Native.PeekMessage(out var message, 0, 0, 0, 1))
                {
                    Native.TranslateMessage(ref message);
                    Native.DispatchMessage(ref message);
                }
                Thread.Sleep(5);
            }
        }
        finally { Native.UnhookWinEvent(hook); }
    }

    private void OnWindowShow(nint hook, uint eventId, nint hwnd, int objectId, int childId, uint thread, uint eventTime)
    {
        if (objectId != 0 || childId != 0 || hwnd == 0) return;
        Native.GetWindowThreadProcessId(hwnd, out var pid);
        if (pid != TargetPid || Native.GetWindow(hwnd, 4) != 0) return;
        if (!Native.GetWindowRect(hwnd, out var rect)) return;
        var observation = new WindowObservation(DateTimeOffset.UtcNow, (int)pid, hwnd.ToInt64(), rect.Left, rect.Top, rect.Right, rect.Bottom, Native.GetDpiForWindow(hwnd));
        lock (_shows) _shows.Add(observation);
    }

    internal WindowObservation[] GetShowEvents() { lock (_shows) return _shows.ToArray(); }
    internal int CountVisiblePrimaryWindows()
    {
        var count = 0;
        Native.EnumWindows((hwnd, _) =>
        {
            Native.GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == TargetPid && Native.IsWindowVisible(hwnd) && Native.GetWindow(hwnd, 4) == 0) count++;
            return true;
        }, 0);
        return count;
    }

    public void Dispose()
    {
        _stop = true;
        if (!_thread.Join(TimeSpan.FromSeconds(3))) throw new InvalidOperationException("Native observer did not stop.");
        _ready.Dispose();
    }
}

internal sealed record WindowObservation(DateTimeOffset Utc, int Pid, long Hwnd, int Left, int Top, int Right, int Bottom, uint Dpi);

internal static class Native
{
    internal delegate void WinEventDelegate(nint hook, uint eventId, nint hwnd, int objectId, int childId, uint thread, uint time);
    internal delegate bool EnumWindowDelegate(nint hwnd, nint parameter);
    [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] internal struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] internal struct Message { public nint Hwnd; public uint Id; public nuint WParam; public nint LParam; public uint Time; public Point Point; public uint Private; }
    [DllImport("user32.dll")] internal static extern nint SetWinEventHook(uint minimum, uint maximum, nint module, WinEventDelegate callback, uint process, uint thread, uint flags);
    [DllImport("user32.dll")] internal static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32.dll")] internal static extern bool PeekMessage(out Message message, nint hwnd, uint minimum, uint maximum, uint remove);
    [DllImport("user32.dll")] internal static extern bool TranslateMessage(ref Message message);
    [DllImport("user32.dll")] internal static extern nint DispatchMessage(ref Message message);
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(nint hwnd, out uint process);
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(nint hwnd, out Rect rect);
    [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] internal static extern nint GetWindow(nint hwnd, uint command);
    [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumWindowDelegate callback, nint parameter);
}
