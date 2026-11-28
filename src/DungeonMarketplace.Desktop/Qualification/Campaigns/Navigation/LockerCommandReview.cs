using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

/// <summary>Read-only check of the real page's command targets; no authentication or device command.</summary>
internal static class LockerCommandReview
{
    internal static async Task RunWaveAsync(App app, string output)
    {
        var before = await app.ReadLockerReviewFingerprintAsync();
        try
        {
            if (app.Runtime!.DevelopmentToolsEnabled) throw new InvalidOperationException("Normal DevOFF review required.");
            await app.Model!.NavigateAsync<LockerPage>();
            ((MainWindow)app.MainWindow).UpdateLayout(); await Task.Delay(200);
            var result = await RunAsync(app);
            await app.CaptureVisualReviewAsync("adoption-locker-native-metadata.json");
            await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(output, "adoption-ready.json"), System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            var deadline = DateTime.UtcNow.AddSeconds(60);
            while (!System.IO.File.Exists(System.IO.Path.Combine(output, "capture-complete.request")) && DateTime.UtcNow < deadline) await Task.Delay(100);
            var after = await app.ReadLockerReviewFingerprintAsync();
            await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(output, "adoption-readonly-result.json"), System.Text.Json.JsonSerializer.Serialize(new { Passed = before == after, Before = before, After = after, Result = result, DevelopmentTools = app.Runtime.DevelopmentToolsEnabled, ActuationTx = app.Runtime.Serial?.Counters.Sum(board => board.ActuationCommands) ?? 0, Scope = "Normal DevOFF application, existing separate functional fixture, actual WPF command/Back/reentry paths; programmatic selection, native screenshot separately attributed." }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception exception)
        { await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(output, "adoption-readonly-failure.json"), System.Text.Json.JsonSerializer.Serialize(new { SafeError = exception.GetType().Name })); }
        finally { await app.StopAsync(); }
    }
    internal static async Task<object> RunAsync(App app)
    {
        var model = app.Model!; var page = (LockerPage)NavigationService.Current!;
        var buttons = Descendants(page).OfType<Button>().Where(button => button.CommandParameter is SlotSnapshot).ToArray();
        if (buttons.Length != 25 || buttons.Select(button => button.Command).Distinct().Count() != 1) throw new InvalidOperationException("Expected25 cells using one typed command.");
        var command = buttons[0].Command!; var slot = (SlotSnapshot)buttons.First(button => ((SlotSnapshot)button.CommandParameter).ExemplarId is not null).CommandParameter;
        long Request(LockerPage target) => (long)typeof(LockerPage).GetField("_selectionRequest", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(target)!;
        var before = model.SelectedSlot; var beforeRequest = Request(page);
        command.Execute(null); command.Execute("wrong type"); command.Execute(slot with { Revision = slot.Revision + 1 });
        var invalidNoEffect = model.SelectedSlot == before && Request(page) == beforeRequest;
        command.Execute(slot); await Task.Delay(400);
        var validTarget = model.SelectedSlot == slot.SlotId && page.SelectedExemplar?.ExemplarId == slot.ExemplarId;
        await model.NavigateAsync<HomePage>(); var afterLeave = model.SelectedSlot; beforeRequest = Request(page); command.Execute(slot);
        var inactiveNoEffect = model.SelectedSlot == afterLeave && NavigationService.Current is HomePage && Request(page) == beforeRequest;
        await model.NavigateAsync<LockerPage>(); page = (LockerPage)NavigationService.Current!; before = model.SelectedSlot;
        beforeRequest = Request(page); command.Execute(slot); var previousSnapshotNoEffect = model.SelectedSlot == before && Request(page) == beforeRequest;
        var freshButtons = Descendants(page).OfType<Button>().Where(button => button.CommandParameter is SlotSnapshot).ToArray();
        var current = freshButtons.First(button => ((SlotSnapshot)button.CommandParameter).SlotId == slot.SlotId);
        current.Command!.Execute(current.CommandParameter); await Task.Delay(400);
        var restoredValid = page.SelectedSlot?.SlotId == slot.SlotId && page.SelectedExemplar?.ExemplarId == slot.ExemplarId;
        var passed = invalidNoEffect && validTarget && inactiveNoEffect && previousSnapshotNoEffect && restoredValid;
        if (!passed) throw new InvalidOperationException("Typed Locker command lifecycle check failed.");
        return new { Passed = passed, Cells = buttons.Length, SharedCommandInstances = buttons.Select(button => button.Command).Distinct().Count(), RuntimeParameterType = slot.GetType().FullName,
            NullWrongTypeAndClonedStaleNoEffect = invalidNoEffect, ValidSelectedIdentity = new { slot.SlotId, slot.Label, slot.ProductId, slot.ExemplarId }, ValidTarget = validTarget, InactiveNoEffect = inactiveNoEffect,
            PreviousLoadSnapshotNoEffect = previousSnapshotNoEffect, ReenteredCurrentTarget = restoredValid, Input = "Programmatic actual WPF ICommand.Execute; native capture is separate", BusinessCommands = 0 };
    }
    private static IEnumerable<System.Windows.DependencyObject> Descendants(System.Windows.DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        { var child = VisualTreeHelper.GetChild(parent, index); yield return child; foreach (var descendant in Descendants(child)) yield return descendant; }
    }
}
