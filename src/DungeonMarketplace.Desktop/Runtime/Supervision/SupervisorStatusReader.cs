using System.Diagnostics;
using System.IO;
using System.Text.Json;
using NekoLib.Pipes;
using NekoLib.Watchdog;

namespace DungeonMarketplace.Desktop;

public sealed record SupervisorStatus(bool Available, int ConsumerPid, int? HostPid, int? ChildPid, int RestartCount, string State, long ElapsedMs, string? SafeError);
internal static class SupervisorStatusReader
{
    internal static async Task<SupervisorStatus> ReadAsync(bool unavailable, CancellationToken token)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            var target = Environment.ProcessPath!; var pipe = WatchdogController.ResolvePipeNameForTarget(target);
            if (unavailable) pipe += ".unavailable." + Guid.NewGuid().ToString("N");
            var client = new PipeClient(new PipeClientOptions { PipeName = pipe, ConnectTimeout = TimeSpan.FromMilliseconds(unavailable ? 250 : 2000), RequestTimeout = TimeSpan.FromMilliseconds(2000), MaxMessageBytes = 128 * 1024 });
            var ping = await client.SendAsync(WatchdogCommands.Ping, cancellationToken: token); var reply = await client.SendAsync(WatchdogCommands.Status, cancellationToken: token);
            var data = reply.Data; var child = data is { ValueKind: JsonValueKind.Object } json && json.TryGetProperty("childPid", out var pid) && pid.ValueKind == JsonValueKind.Number ? pid.GetInt32() : (int?)null;
            var restart = data is { } status && status.TryGetProperty("restartCount", out var count) ? count.GetInt32() : 0;
            var expected = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "NekoLib.Watchdog.Host", "NekoLib.Watchdog.Host.exe")); int? host = null;
            foreach (var process in Process.GetProcessesByName("NekoLib.Watchdog.Host")) using (process) { try { if (string.Equals(process.MainModule?.FileName, expected, StringComparison.OrdinalIgnoreCase)) host = process.Id; } catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception) { } }
            return new(ping.Ok && reply.Ok && child == Environment.ProcessId && host is not null, Environment.ProcessId, host, child, restart, reply.Ok ? "Responding" : "Unavailable", watch.ElapsedMilliseconds, null);
        }
        catch (Exception exception) when (exception is IOException or TimeoutException or OperationCanceledException or InvalidOperationException)
        { return new(false, Environment.ProcessId, null, null, 0, "Unavailable", watch.ElapsedMilliseconds, exception.GetType().Name); }
    }
}
