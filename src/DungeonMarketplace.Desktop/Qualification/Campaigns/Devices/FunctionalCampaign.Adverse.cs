using System.IO;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;
using DungeonMarketplace.Integrations;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task AckCrashAsync()
    {
        var cutPath = Path.Combine(output, "actual-ack-before-local-commit.json");
        if (File.Exists(cutPath)) { await ReconcileCrashAsync(cutPath); return; }
        await Login("neko-su");
        var operation = Guid.NewGuid();
        Value(await Model.Work(token => Runtime.Market.AdmitDevelopmentFaultAsync(Model.Context("Synthetic second-unit ACK/local-commit process cut") with { OperationId = operation }, "ForcedExit", token)));
        await Save("fault-admission.json", new { Utc = DateTimeOffset.UtcNow, OperationId = operation, Actor = Model.Session!.UserId, Role = Model.Session.Role, FunctionalFixture = true, Fault = "ForcedExit", Boundary = "Second Disposition precommit after real release-emulator ACK" });
        await Model.SignOutAsync();
        var password = await DesktopCampaign.Credential(Runtime.DirectoryPath);
        await Check("adverse-account-registration", await Model.AuthenticateAsync(true, "Ana", "adverse-adventurer", "adverse-adventurer@example.com", password, Guid.NewGuid()), new { Model.LastAuthenticationResult });
        var serial = Runtime.Serial!; var previous = serial.Observe;
        serial.Observe = traffic => { _traffic.Enqueue(traffic); previous?.Invoke(traffic); };
        await WaitForSlotAsync("S1"); await Model.NavigateAsync<SpringPage>(); var page = (SpringPage)NavigationService.Current!; page.SelectForVisualReview("S1", 3);
        await Save("before-partial-crash.json", await Snapshot());
        var dispositions = 0;
        Runtime.Market.Store.BeforeCommit = kind =>
        {
            if (kind != "Disposition" || Interlocked.Increment(ref dispositions) != 2) return;
            var sent = _traffic.Where(item => item.Purpose == "Actuation" && item.Direction == "TX").ToArray();
            var last = sent.Last(); var ack = _traffic.Last(item => item.Direction == "RX" && item.AttemptId == last.AttemptId);
            if (sent.Length != 2 || !ack.Hex.StartsWith("4F4B3B", StringComparison.Ordinal)) throw new InvalidOperationException("Real second positive ACK required before cut");
            using (var file = new FileStream(cutPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(file, new { Utc = DateTimeOffset.UtcNow, OldPid = Environment.ProcessId, OperationId = operation, AttemptId = last.AttemptId, ObservedUtc = ack.Utc, ActualAckHex = ack.Hex, Serial = _traffic.ToArray(), Counters = serial.Counters, Boundary = "Actual second ACK consumed and parsed; Disposition transaction not yet committed. First unit committed. Third has no dispatch." });
                file.Flush(true);
            }
            Environment.FailFast("Synthetic authorized ACK local-commit cut");
        };
        await page.PurchaseForQualificationAsync(_ => Task.FromResult(true));
        throw new CheckFailure("Expected actual ACK process cut was not reached");
    }

    private async Task ReconcileCrashAsync(string path)
    {
        using var cut = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        var attempt = cut.RootElement.GetProperty("AttemptId").GetGuid();
        await Check("replacement-anonymous-no-actuation", Model.Session is null && Runtime.Serial!.Counters.Sum(item => item.ActuationCommands) == 0, new { Pid = Environment.ProcessId, CutPid = cut.RootElement.GetProperty("OldPid").GetInt32(), Runtime.BoardReadiness, Runtime.Serial!.Counters, Scope = "Same fixture and owned release emulator across actual process replacement" });
        await Model.SignOutAsync(); var password = await DesktopCampaign.Credential(Runtime.DirectoryPath);
        await Check("adverse-account-reopen", await Model.AuthenticateAsync(false, "", "adverse-adventurer", "", password, Guid.NewGuid()), new { Model.LastAuthenticationResult });
        var history = await History(); var purchase = history.Single(); var before = await Wallet(); var slots = await Model.Work(token => Runtime.Market.GetSlotsAsync(token));
        await Check("crash-partial-original-hold", before.PostedCredits == 990 && before.HeldCredits == 10 && purchase.Units[0].State == UnitState.Fulfilled && purchase.Units[1].State == UnitState.Unknown && purchase.Units[1].AttemptId == attempt && purchase.Units[2].State == UnitState.ReleasedUnattempted && slots.Single(item => item.SlotId == purchase.SlotId).OnHand == 5, new { Wallet = before, Purchase = purchase, Slots = slots, Runtime.Serial!.Counters });
        var denied = await Model.Work(token => Runtime.Market.ResolveAsync(Model.Context("Common-user reconciliation denial"), new ResolutionRequest(attempt, ResolutionOutcome.Fulfilled, []), token));
        await Check("common-d10-denied-zero-tx", denied.Code == ResultCode.Forbidden && Runtime.Serial!.Counters.Sum(item => item.ActuationCommands) == 0, new { denied.Code, Runtime.Serial!.Counters });
        await Login("neko-su");
        var product = (await Model.Work(token => Runtime.Market.GetProductsAsync(token))).Single(item => item.ProductId == slots.Single(slot => slot.SlotId == purchase.SlotId).ProductId);
        Value(await Model.Work(token => Runtime.Market.SetPriceAsync(Model.Context("Synthetic later price must not replace original hold"), product.ProductId, 99, product.Revision, token)));
        await Login("neko-op");
        var insufficient = await Model.Work(token => Runtime.Market.ResolveAsync(Model.Context("Missing evidence must not settle original hold"), new ResolutionRequest(attempt, ResolutionOutcome.Fulfilled, []), token));
        await Check("missing-d10-evidence-rejected", insufficient.Code == ResultCode.InsufficientEvidence, new { insufficient.Code });
        var summary = JsonSerializer.Serialize(new { Source = "Verified release emulator, real COM6/COM5", Event = "ContractAck confirms configured Spring rotation", AttemptId = attempt, ActualAckHex = cut.RootElement.GetProperty("ActualAckHex").GetString(), CutRecord = Path.GetFileName(path), PhysicalPcbHardware = false });
        var witness = Value(await Model.Work(token => Runtime.Market.RecordWitnessAsync(Model.Context("Witness retained actual release-emulator positive ACK"), new WitnessRequest(attempt, "RotationObserved", cut.RootElement.GetProperty("ObservedUtc").GetDateTimeOffset(), summary), token)));
        var context = Model.Context("Reconcile original10-credit hold from retained actual ACK");
        var request = new ResolutionRequest(attempt, ResolutionOutcome.Fulfilled, [witness]);
        var resolved = Value(await Model.Work(token => Runtime.Market.ResolveAsync(context, request, token)));
        var repeated = Value(await Model.Work(token => Runtime.Market.ResolveAsync(context, request, token)));
        await Model.SignOutAsync(); await Model.AuthenticateAsync(false, "", "adverse-adventurer", "", password, Guid.NewGuid());
        var after = await Wallet(); var final = (await History()).Single(); var slot = (await Model.Work(token => Runtime.Market.GetSlotsAsync(token))).Single(item => item.SlotId == purchase.SlotId);
        await Check("original-price-d10-idempotent-no-resend", after.PostedCredits == 980 && after.HeldCredits == 0 && slot.OnHand == 4 && resolved.ResolutionId == repeated.ResolutionId && final.Units[2].State == UnitState.ReleasedUnattempted && Runtime.Serial!.Counters.Sum(item => item.ActuationCommands) == 0, new { Wallet = after, Purchase = final, Slot = slot, Resolution = resolved, Replay = repeated, LaterPrice = 99, OriginalPrice = 10, Runtime.Serial!.Counters });
        await Converge(); await Save("after-crash-reconciliation.json", await Snapshot());
    }
}

