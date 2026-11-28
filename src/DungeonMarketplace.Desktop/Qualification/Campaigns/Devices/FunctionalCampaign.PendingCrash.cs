using System.IO;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task PendingCrashAsync(bool externalKill)
    {
        var path = Path.Combine(output, "pending-dispatch-ready.json");
        var password = await DesktopCampaign.Credential(Runtime.DirectoryPath);
        if (!File.Exists(path))
        {
            await Login("neko-su"); var operation = Guid.NewGuid();
            Value(await Model.Work(token => Runtime.Market.AdmitDevelopmentFaultAsync(Model.Context("Synthetic durable pending dispatch " + (externalKill ? "external termination" : "fatal dispatcher")) with { OperationId = operation }, externalKill ? "ForcedExit" : "DispatcherFatal", token)));
            await Save("fault-admission.json", new { OperationId = operation, Actor = Model.Session!.UserId, Model.Session.Role, ExplicitFunctionalFixture = true, ActualMechanism = externalKill ? "External Stop-Process after exact PID/path verification" : "Genuine unhandled Dispatcher exception" });
            await Model.SignOutAsync(); await Check("pending-buyer-login", await Model.AuthenticateAsync(false, "", "adverse-adventurer", "", password, Guid.NewGuid()), new { Model.LastAuthenticationResult });
            await WaitForSlotAsync("S1"); await Model.NavigateAsync<SpringPage>(); var page = (SpringPage)NavigationService.Current!; page.SelectForVisualReview("S1", 1);
            await Save("before-pending-fault.json", await Snapshot());
            app.PendingBoard!.Armed = true;
            _ = page.PurchaseForQualificationAsync(_ => Task.FromResult(true));
            var work = await app.PendingBoard.Arrived.Task.WaitAsync(TimeSpan.FromSeconds(8));
            using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
            {
                await JsonSerializer.SerializeAsync(file, new { Utc = DateTimeOffset.UtcNow, OldPid = Environment.ProcessId, Executable = Environment.ProcessPath, Work = work, OperationId = operation, Wallet = await Wallet(), Runtime.Serial!.Counters, Boundary = "Durable dispatch marker committed. Explicit board decorator has not forwarded any actuation call/byte." });
                await file.FlushAsync(); file.Flush(true);
            }
            if (!externalKill) DevelopmentFaults.Trigger("DispatcherFatal");
            await Task.Delay(Timeout.Infinite); return;
        }
        using var saved = JsonDocument.Parse(await File.ReadAllTextAsync(path)); var attempt = saved.RootElement.GetProperty("Work").GetProperty("AttemptId").GetGuid();
        var originalPosted = saved.RootElement.GetProperty("Wallet").GetProperty("PostedCredits").GetInt64();
        await Check("pending-replacement-anonymous-no-resend", Model.Session is null && Runtime.Serial!.Counters.Sum(board => board.ActuationCommands) == 0, new { Pid = Environment.ProcessId, OldPid = saved.RootElement.GetProperty("OldPid").GetInt32(), Runtime.Serial!.Counters });
        await Model.AuthenticateAsync(false, "", "adverse-adventurer", "", password, Guid.NewGuid()); var wallet = await Wallet(); var purchase = (await History()).Single(row => row.Units.Any(unit => unit.AttemptId == attempt));
        await Check("pending-original-hold-recovered", wallet.PostedCredits == originalPosted && wallet.HeldCredits == 99 && purchase.Units.Single().State == UnitState.Unknown, new { Wallet = wallet, Purchase = purchase });
        await Task.Delay(150); if (app.Operations is { } operations) await Save("actual-recovered-unknown-telemetry.json", operations.EvidenceSnapshot());
        await Login("neko-op"); var witness = Value(await Model.Work(token => Runtime.Market.RecordWitnessAsync(Model.Context("Proven zero-send qualification gate before forwarding transport"), new WitnessRequest(attempt, "NoSend", DateTimeOffset.UtcNow, "Explicit marked-fixture board gate stopped before forwarding ActuateOnceAsync. Retained dispatch marker and serial counters prove zero command bytes. See pending-dispatch-ready.json."), token)));
        var resolved = Value(await Model.Work(token => Runtime.Market.ResolveAsync(Model.Context("Release original hold using retained pre-forward no-send proof"), new ResolutionRequest(attempt, ResolutionOutcome.NoEffect, [witness]), token)));
        await Model.SignOutAsync(); await Model.AuthenticateAsync(false, "", "adverse-adventurer", "", password, Guid.NewGuid()); wallet = await Wallet();
        await Check("pending-resolution-preserves-balance-zero-tx", wallet.PostedCredits == originalPosted && wallet.HeldCredits == 0 && Runtime.Serial!.Counters.Sum(board => board.ActuationCommands) == 0, new { Wallet = wallet, Resolution = resolved, Runtime.Serial!.Counters, History = await History() });
        await Converge(); await Save("after-pending-recovery.json", await Snapshot());
    }
}

