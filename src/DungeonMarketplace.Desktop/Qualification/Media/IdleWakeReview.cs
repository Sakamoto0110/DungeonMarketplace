using System.Diagnostics;
using System.IO;
using System.Text.Json;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

/// <summary>Read-only native wake qualification; no credential or business submission.</summary>
internal static class IdleWakeReview
{
    internal static async Task RunAsync(App app, string output, bool fallback)
    {
        var model = app.Model!; var before = await app.ReadLockerReviewFingerprintAsync();
        try
        {
            await model.WaitForIdleCleanupAsync(); var idle = (IdlePage)NavigationService.Current!;
            var wait = Stopwatch.StartNew();
            while (!(fallback ? !idle.HasMediaSource && app.MediaObservations.Any(row => row.Event.EndsWith("Fallback", StringComparison.Ordinal)) : idle.PlaybackActive && app.MediaObservations.Any(row => row.Event == "PlaybackProgress" && row.PositionMs > 1000)) && wait.Elapsed.TotalSeconds < 15) await Task.Delay(100);
            if (fallback ? idle.HasMediaSource : !idle.PlaybackActive) throw new InvalidOperationException("Expected Idle media state unavailable");
            idle.FocusWakeForQualification(); var window = (MainWindow)app.MainWindow; var input = window.InputObservations.Length;
            await Save("wake.ready.json", new { Pid = Environment.ProcessId, Fallback = fallback, Action = idle.WakeEvidence(), Native = window.Capture("IdleWakeReady"), Scope = "Focus placement is programmatic; the following Enter must come from documented native input. No credential or financial submission." });
            wait.Restart(); while (NavigationService.Current is IdlePage && wait.Elapsed.TotalSeconds < 60) await Task.Delay(100);
            await Task.Delay(1600);
            var keys = window.InputObservations.Skip(input).ToArray(); var after = await app.ReadLockerReviewFingerprintAsync();
            await Save("wake-result.json", new { Passed = NavigationService.Current is HomePage && !idle.HasMediaSource && !idle.PlaybackActive && keys.Any(row => row.Kind == "Key") && before == after, Pid = Environment.ProcessId, Fallback = fallback, Current = NavigationService.Current?.GetType().Name, MediaSourceAfter = idle.HasMediaSource, Input = keys, Before = before, After = after, Native = window.Capture("IdleWakeHomeStable"), Scope = "Actual native Enter after explicitly programmatic focus, normal wake command, source teardown and stable Home; read-only retained installation." });
        }
        catch (Exception exception) { await Save("wake-result.json", new { Passed = false, SafeError = exception.GetType().Name }); }
        finally { await app.StopAsync(); }
        Task Save(string name, object value) => File.WriteAllTextAsync(Path.Combine(output, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
    }
}
