using System.Diagnostics;
using System.Text.Json;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task OperatorStockFreshnessAsync()
    {
        await Check("stock-freshness-normal-composition", !Runtime.DevelopmentToolsEnabled && Runtime.Serial is { IsVerifiedEmulator: true }, new { Runtime.DevelopmentToolsEnabled, Runtime.BoardReadiness, Scope = "Normal WPF route/action paths with programmatic selection and one real owned-emulator Spring diagnostic; no replenishment/purchase repeated" });
        await Login("neko-su"); await Model.NavigateAsync<StaffStockPage>(); var staff = (StaffStockPage)NavigationService.Current!;
        await staff.SelectSectionAsync("Estoque"); var editor = staff.StockEditor!; editor.Select(DispensingKind.Spring, 0); editor.SetDraft("quantity", "2"); editor.SetDraft("reason", "Unsent freshness review note");
        var before = await Model.Work(token => Runtime.Market.GetSlotsAsync(token)); var wallet = await Wallet(); var oldRevision = editor.SelectedSlot!.Revision;
        await Save("stock-freshness-before.json", new { Slots = before, Wallet = wallet, Editor = editor.Evidence() });
        await staff.SelectSectionAsync("Testes do emulador"); var diagnostics = staff.Diagnostics!;
        var recoveryWait = Stopwatch.StartNew(); await Task.Delay(DispensingTiming.LockerMs + 250);
        await Check("stock-freshness-real-startup-cooldown", recoveryWait.ElapsedMilliseconds >= DispensingTiming.LockerMs, new { ElapsedMs = recoveryWait.ElapsedMilliseconds, Scope = "Honor the retained transport journal's conservative per-address reopen interval; no reset, clock acceleration or denied-command retry" });
        var result = await diagnostics.RunAsync([new(DispensingKind.Spring, 0)]);
        var summary = JsonSerializer.Serialize(diagnostics.Evidence());
        await Check("stock-freshness-one-diagnostic", result.Value is { Completion: EmulatorDiagnosticCompletion.Completed, Pulses.Count: 1 } && Runtime.Serial!.Counters.Sum(board => board.DiagnosticCommands) == 1, new { Result = result, Runtime.Serial!.Counters, Summary = diagnostics.Evidence() });
        var denied = await diagnostics.RunAsync([new(DispensingKind.Spring, 0)]);
        await Check("busy-rejection-retains-existing-phase-deadline", denied.Code is ResultCode.Busy or ResultCode.SlotUnavailable && Runtime.Serial!.Counters.Sum(board => board.DiagnosticCommands) == 1, new { Code = denied.Code.ToString(), Runtime.Serial!.Counters, Scope = "Existing adapter capability can deny an active finite phase as SlotUnavailable before the durable Busy guard. A second denied request must not cancel the first admitted pulse's scheduled stock-expiry refresh." });
        summary = JsonSerializer.Serialize(diagnostics.Evidence());
        await staff.SelectSectionAsync("Estoque"); editor = staff.StockEditor!;
        editor.SetDraft("quantity", "3"); editor.SetDraft("reason", "Latest unsent edit on current stock route");
        await Check("direct-tab-refresh-preserves-latest-drafts", editor.SelectedSlot is { Busy: true } updated && updated.Revision > oldRevision && !editor.CanReplenish && JsonSerializer.Serialize(editor.Evidence()).Contains("Latest unsent edit") && JsonSerializer.Serialize(editor.Evidence()).Contains("7 de 10"), new { OldRevision = oldRevision, Editor = editor.Evidence(), DiagnosticSummaryPreserved = staff.Diagnostics is null && summary == JsonSerializer.Serialize(diagnostics.Evidence()), Mode = "Actual transient Stock route entry reloads authoritative rows; the diagnostic page is disposed and current route drafts remain editable" });
        var expiryWait = Stopwatch.StartNew(); while (editor.SelectedSlot!.Busy && expiryWait.Elapsed < TimeSpan.FromSeconds(12)) await Task.Delay(50);
        await staff.WaitForStockRefreshAsync();
        await Check("finite-phase-expiry-refreshes-controls", !editor.SelectedSlot!.Busy && editor.CanReplenish && staff.Diagnostics is null && summary == JsonSerializer.Serialize(diagnostics.Evidence()), new { WaitMs = expiryWait.ElapsedMilliseconds, ResultBusyUntilUtc = result.Value!.BusyUntilUtc, Editor = editor.Evidence(), Diagnostics = diagnostics.Evidence() });
        editor.SetDraft("quantity", "2"); editor.SetDraft("reason", "Retained optional note after safe conflict");
        var current = await Model.Work(token => Runtime.Market.GetSlotsAsync(token)); var products = await Model.Work(token => Runtime.Market.GetProductsAsync(token));
        // Deliberately present the genuine pre-diagnostic view revision once. This
        // qualification-only view substitution tests the real external-change guard;
        // it never changes store rows, lease clocks, services or transport behavior.
        editor.ApplySnapshots(before, products); var submitted = editor.ServiceSubmissions; await editor.SubmitAsync(false); await Task.Delay(100);
        await Check("quote-changed-refresh-no-auto-retry", editor.LastResultCode == ResultCode.QuoteChanged && editor.ServiceSubmissions == submitted + 1 && editor.SelectedSlot!.Revision == current.Single(slot => slot.Label == "S1").Revision && editor.CanReplenish && JsonSerializer.Serialize(editor.Evidence()).Contains("Confira os dados") && JsonSerializer.Serialize(editor.Evidence()).Contains("Retained optional note"), editor.Evidence());
        var after = await Model.Work(token => Runtime.Market.GetSlotsAsync(token));
        string Facts(IReadOnlyList<SlotSnapshot> slots) => JsonSerializer.Serialize(slots.OrderBy(slot => slot.SlotId).Select(slot => new { slot.SlotId, slot.ProductId, slot.ExemplarId, slot.Capacity, slot.OnHand, slot.Enabled, slot.Held, slot.HasUnknown }));
        await Check("stock-freshness-no-business-effect", Facts(before) == Facts(after) && await Wallet() == wallet && Runtime.Serial!.Counters.Sum(board => board.ActuationCommands + board.StatusCommands) == 0 && Runtime.Serial.Counters.Sum(board => board.DiagnosticCommands) == 1, new { Before = before, After = after, WalletBefore = wallet, WalletAfter = await Wallet(), Runtime.Serial.Counters, Scope = "Exactly one explicit diagnostic LED frame, zero withdrawal/status frames and zero replenishment/purchase/stock/financial effect. Safe QuoteChanged was deliberately induced from the genuine old revision and not retried." });
        await OperatorCaptureGate("stock-freshness-current", new { Editor = editor.Evidence(), Diagnostics = diagnostics.Evidence() });
    }
}
