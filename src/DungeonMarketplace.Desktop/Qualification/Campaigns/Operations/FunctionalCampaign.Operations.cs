using System.Diagnostics;
using System.IO;
using System.Text.Json;
using DungeonMarketplace.Core;
using NekoLib.Core.Logging;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task ReportFailureAsync()
    {
        await Login("neko-su"); var context = Model.Context("Explicit synthetic unavailable incident output");
        Value(await Model.Work(token => Runtime.Market.AdmitDevelopmentFaultAsync(context, "IncidentOutputUnavailable", token)));
        var operations = app.Operations!; var before = operations.BundlesFailed;
        var watch = Stopwatch.StartNew(); var accepted = await Task.Run(operations.ReportForQualification);
        await Check("failed-incident-output-observed-safely", accepted && operations.BundlesFailed == before + 1 && operations.BundlesWritten == 0 && watch.Elapsed < TimeSpan.FromSeconds(3), new { Pid = Environment.ProcessId, context.OperationId, ElapsedMs = watch.ElapsedMilliseconds, operations.BundlesFailed, operations.BundlesWritten, Events = operations.BundleEvents, Scope = "Existing single configured CrashHandler; public nonterminating ReportExternalCrash with root occupied by a file. Actual fatal-worker incident is separately qualified." });
    }
    private async Task EmptyTestAsync()
    {
        var slot = (await Model.Work(token => Runtime.Market.GetSlotsAsync(token))).Single(item => item.Label == "S2");
        var commands = Runtime.Serial!.Counters.Sum(board => board.ActuationCommands);
        foreach (var username in new[] { "adverse-adventurer", "neko-op", "neko-adm" })
        {
            await Login(username); var denied = await Model.Work(token => Runtime.Market.TestEmptySlotAsync(Model.Context("Denied physical empty test"), slot.SlotId, slot.Revision, token));
            await Check("empty-test-denied-" + username, denied.Code == ResultCode.Forbidden && Runtime.Serial.Counters.Sum(board => board.ActuationCommands) == commands, new { denied.Code, Runtime.Serial.Counters });
        }
        await Login("neko-su"); var context = Model.Context("Explicit functional-fixture empty Spring inspection test");
        var accepted = await Model.Work(token => Runtime.Market.TestEmptySlotAsync(context, slot.SlotId, slot.Revision, token));
        var repeated = await Model.Work(token => Runtime.Market.TestEmptySlotAsync(context, slot.SlotId, slot.Revision, token));
        var after = (await Model.Work(token => Runtime.Market.GetSlotsAsync(token))).Single(item => item.SlotId == slot.SlotId);
        await Check("empty-test-one-pulse-durable-disable", accepted.Value?.Outcome == HardwareOutcome.Accepted && repeated.Code == ResultCode.AlreadyResolved && !after.Enabled && after.OnHand == 0 && after.Held == 0 && Runtime.Serial.Counters.Sum(board => board.ActuationCommands) == commands + 1, new { Before = slot, After = after, Accepted = accepted, Replay = repeated, context.OperationId, Runtime.Serial.Counters, app.SerialObservations });
        await Converge();
    }

    private async Task ObserversAsync()
    {
        await Login("adverse-adventurer"); await WaitForSlotAsync("S1");
        var before = await Snapshot(); var wallet = await Wallet(); var historyCount = (await History()).Count; var count = Runtime.Serial!.Counters.Sum(board => board.ActuationCommands);
        if (app.Operations is { } operations)
        {
            var clock = Stopwatch.StartNew(); var passive = await Task.Run(operations.Snapshot);
            var stable = JsonSerializer.Serialize(before) == JsonSerializer.Serialize(await Snapshot());
            await Check("passive-snapshot-no-business-effects", stable && Runtime.Serial.Counters.Sum(board => board.ActuationCommands) == count, new { ElapsedMs = clock.ElapsedMilliseconds, Snapshot = passive, Before = before, After = await Snapshot() });
            using (operations.Inspection.RegisterStateProvider("SyntheticQualification", "slow", () => { Thread.Sleep(700); return new { Safe = true }; }))
            using (operations.Inspection.RegisterStateProvider("SyntheticQualification", "failed", () => throw new InvalidOperationException("Synthetic unavailable provider")))
            {
                clock.Restart(); var partial = await Task.Run(operations.Snapshot);
                await Check("bounded-partial-inspection", clock.ElapsedMilliseconds < 650, new { ElapsedMs = clock.ElapsedMilliseconds, Snapshot = partial, Scope = "Explicit slow700ms and throwing provider; snapshot budget200ms" });
            }
            await Task.Delay(750);
        }
        await Model.NavigateAsync<SpringPage>(); var page = (SpringPage)NavigationService.Current!; page.SelectForVisualReview("S1", 1); var price = page.SelectedSlot!.ProductId;
        await page.PurchaseForQualificationAsync(_ => Task.FromResult(true));
        var afterWallet = await Wallet(); var latest = (await History()).LastOrDefault();
        var expectedPrice = (await Model.Work(token => Runtime.Market.GetProductsAsync(token))).Single(product => product.ProductId == price).PriceCredits;
        await Check("observer-independent-normal-sale", afterWallet.PostedCredits == wallet.PostedCredits - expectedPrice && afterWallet.HeldCredits == 0 && (await History()).Count == historyCount + 1 && Runtime.Serial.Counters.Sum(board => board.ActuationCommands) == count + 1, new { OptionalObserversPresent = app.Operations is not null, BeforeWallet = wallet, AfterWallet = afterWallet, Price = expectedPrice, History = await History(), Runtime.Serial.Counters });
        await Converge(); await Task.Delay(300);
        if (app.Operations is { } enabled)
        {
            await Save("real-correlated-observability.json", enabled.EvidenceSnapshot());
            await Task.Run(() => { for (var index = 0; index < 6500; index++) enabled.Logger.Log(LogLevel.Info, "Synthetic bounded rotation " + index + " " + new string('x', 240), category: "SyntheticQualification"); });
            var clock = Stopwatch.StartNew(); var flushed = await Task.Run(enabled.FlushForQualification);
            await Save("bounded-logging.json", new { FlushSucceeded = flushed, ElapsedMs = clock.ElapsedMilliseconds, Files = Directory.GetFiles(Path.Combine(Runtime.DirectoryPath, "operations"), "marketplace*").Select(file => new { Name = Path.GetFileName(file), Bytes = new FileInfo(file).Length }).ToArray(), Recent = enabled.EvidenceSnapshot() });
        }
    }
}
