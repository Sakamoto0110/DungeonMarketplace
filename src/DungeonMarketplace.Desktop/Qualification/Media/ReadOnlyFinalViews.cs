using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using NekoLib.Navigation;
using NekoLib.Navigation.Contracts.Runtime;

namespace DungeonMarketplace.Desktop;

/// <summary>Bounded read-only capture route. No account or financial command is submitted.</summary>
internal static class ReadOnlyFinalViews
{
    internal static async Task RunAsync(App app, string output)
    {
        var before = await app.ReadLockerReviewFingerprintAsync(); var model = app.Model!;
        try
        {
            if (model.Session is not null) throw new InvalidOperationException("Read-only review must start anonymously");
            foreach (var scene in new[] { "home", "spring", "locker", "login", "signup", "idle" })
            {
                model.Navigation!.Services.Get<IDialogService>().CloseAll();
                if (scene == "home") await model.NavigateAsync<HomePage>();
                else if (scene == "locker") await model.NavigateAsync<LockerPage>();
                else if (scene == "idle") { await model.SignOutAsync(); await Task.Delay(1800); }
                else
                {
                    await model.NavigateAsync<SpringPage>(); ((SpringPage)NavigationService.Current!).SelectForVisualReview("S1", 2);
                    var draft = new AuthenticationReviewDraft("Aventureiro de demonstração", "aventureiro_demo", "aventureiro.demo@example.com");
                    if (scene is "login" or "signup") { _ = NavigationService.ShowDialogAsync<LoginDialog>(draft); await Task.Delay(120); }
                    if (scene == "signup") { _ = NavigationService.ShowDialogAsync<RegistrationDialog>(draft); await Task.Delay(120); }
                }
                await Task.Delay(500); ((MainWindow)app.MainWindow).UpdateLayout(); await app.CaptureVisualReviewAsync("scene-" + scene + ".ready.json");
                var wait = Stopwatch.StartNew(); while (!File.Exists(Path.Combine(output, "scene-" + scene + ".captured")) && wait.Elapsed < TimeSpan.FromSeconds(60)) await Task.Delay(100);
                if (!File.Exists(Path.Combine(output, "scene-" + scene + ".captured"))) throw new TimeoutException("Read-only native capture not acknowledged: " + scene);
            }
            var after = await app.ReadLockerReviewFingerprintAsync();
            await File.WriteAllTextAsync(Path.Combine(output, "readonly-final-result.json"), JsonSerializer.Serialize(new { Passed = before == after, Pid = Environment.ProcessId, Before = before, After = after, app.Runtime!.Configuration.TerminalId, ActuationCommands = app.Runtime.Serial?.Counters.Sum(board => board.ActuationCommands) ?? 0, Scope = "Same exact running publication, actual public browsing services/cache; unsent synthetic authentication drafts, no registration/login/purchase/stock/credit submission; passive native screenshots exported externally." }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception exception) { await File.WriteAllTextAsync(Path.Combine(output, "readonly-final-failure.json"), JsonSerializer.Serialize(new { SafeError = exception.GetType().Name, Pid = Environment.ProcessId })); }
        finally { await app.StopAsync(); }
    }
}
