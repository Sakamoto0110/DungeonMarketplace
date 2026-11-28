using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using NekoLib.Navigation;
using NekoLib.Navigation.Contracts.Runtime;

namespace DungeonMarketplace.Desktop;

/// <summary>Read-only visual/media observations on an existing installation. No seed, identity or purchase calls.</summary>
internal static class VisualMediaCampaign
{
    internal static async Task RunAsync(App app, string output, bool fallback)
    {
        Directory.CreateDirectory(output); var model = app.Model!; var watch = Stopwatch.StartNew();
        var observations = new List<object>();
        try
        {
            await model.WaitForIdleCleanupAsync();
            var before = await BusinessFingerprint(model);
            var idle = NavigationService.Current as IdlePage ?? throw new InvalidOperationException("Expected Idle page");
            if (!fallback)
            {
                await Wait(() => app.MediaObservations.Any(row => row.Event == "MediaOpened"), 15000);
                await Wait(() => app.MediaObservations.Any(row => row.Event == "PlaybackProgress" && row.PositionMs > 1500), 10000);
                observations.Add(new { Check = "ActualMediaOpenedAndProgress", Passed = true });
                await Wait(() => app.MediaObservations.Any(row => row.Event == "LoopRestarted"), 75000);
                observations.Add(new { Check = "ActualMediaEndedAndLoop", Passed = true });
            }
            else
            {
                await Wait(() => app.MediaObservations.Any(row => row.Event is "MissingMediaFallback" or "CorruptOrUnsupportedMediaFallback" or "OpenExceptionFallback"), 15000);
                Require(!idle.HasMediaSource && !idle.PlaybackActive, "Fallback releases source");
                observations.Add(new { Check = "FallbackVisibleWithWakeAndNoSource", Passed = true });
            }
            await model.NavigateAsync<HomePage>(); await Task.Delay(200);
            Require(NavigationService.Current is HomePage && !idle.HasMediaSource && !idle.PlaybackActive, "Leaving Idle closes source");
            await Task.Delay(1500); Require(NavigationService.Current is HomePage, "Queued idle cleanup cannot overwrite Home");
            observations.Add(new { Check = "HomeStableAndMediaClosed", Passed = true });
            await model.NavigateAsync<SpringPage>(); await Task.Delay(250);
            observations.Add(Layout(app, "Spring"));
            await model.NavigateAsync<LockerPage>(); await Task.Delay(500);
            observations.Add(Layout(app, "Locker"));
            var window = (MainWindow)app.MainWindow;
            var login = NavigationService.ShowDialogAsync<LoginDialog>(); await Task.Delay(100);
            Require(window.IsChromeBlocked, "First modal blocks chrome");
            var registration = NavigationService.ShowDialogAsync<RegistrationDialog>(); await Task.Delay(100);
            Require(window.IsChromeBlocked, "Nested modal retains chrome block");
            model.Navigation!.Services.Get<IDialogService>().CloseAll(); await Task.WhenAll(login, registration);
            Require(!window.IsChromeBlocked, "Closing modals restores chrome");
            observations.Add(new { Check = "NestedChromeLease", Passed = true, Scope = "Programmatic surface lifecycle; no credentials submitted or native input claimed" });
            await model.SignOutAsync(); await model.WaitForIdleCleanupAsync();
            if (!fallback) await Wait(() => app.MediaObservations.Count(row => row.Event == "MediaOpened") >= 2, 15000);
            Require(NavigationService.Current is IdlePage, "Reentry returns Idle");
            observations.Add(new { Check = "MediaReentry", Passed = true });
            var after = await BusinessFingerprint(model); Require(before == after, "Public inventory/catalog state unchanged by read-only pass");
            await File.WriteAllTextAsync(Path.Combine(output, "visual-media-results.json"), JsonSerializer.Serialize(new { Passed = true, Utc = DateTimeOffset.UtcNow, Pid = Environment.ProcessId, ElapsedMs = watch.ElapsedMilliseconds, FingerprintBefore = before, FingerprintAfter = after, ReducedMotionPreference = !InteractionDesign.AnimationsEnabled, Checks = observations }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception exception)
        {
            await File.WriteAllTextAsync(Path.Combine(output, "visual-media-results.json"), JsonSerializer.Serialize(new { Passed = false, Utc = DateTimeOffset.UtcNow, Pid = Environment.ProcessId, ElapsedMs = watch.ElapsedMilliseconds, SafeError = exception.GetType().Name, Assertion = exception is VisualAssertion ? exception.Message : null, Checks = observations }, new JsonSerializerOptions { WriteIndented = true }));
        }
        await app.StopAsync();
    }
    private static async Task<string> BusinessFingerprint(MarketplaceViewModel model)
    {
        var data = await model.Work(async token => new { Slots = (await model.Runtime.Market.GetSlotsAsync(token)).OrderBy(slot => slot.SlotId).ToArray(), Products = (await model.Runtime.Market.GetProductsAsync(token)).OrderBy(product => product.ProductId).ToArray() });
        return Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(data)));
    }
    private static object Layout(App app, string page)
    {
        var window = (MainWindow)app.MainWindow; var host = window.Content as FrameworkElement;
        return new { Page = page, Width = window.ActualWidth, Height = window.ActualHeight, Current = NavigationService.Current?.GetType().Name, Native = window.Capture("VisualMedia" + page), RootWidth = host?.ActualWidth };
    }
    private static async Task Wait(Func<bool> condition, int milliseconds)
    { var watch = Stopwatch.StartNew(); while (!condition() && watch.ElapsedMilliseconds < milliseconds) await Task.Delay(100); Require(condition(), "Expected media event within bounded observation"); }
    private static void Require(bool condition, string assertion) { if (!condition) throw new VisualAssertion(assertion); }
    private sealed class VisualAssertion(string message) : Exception(message);
}
