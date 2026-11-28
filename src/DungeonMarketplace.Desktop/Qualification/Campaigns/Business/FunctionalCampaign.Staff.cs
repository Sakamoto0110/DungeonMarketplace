using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task StaffOperationsAsync()
    {
        await Login("adverse-adventurer"); var buyer = Model.Session!.UserId; var before = await Wallet();
        await Login("neko-op"); await Model.NavigateAsync<StaffStockPage>(); var staff = (StaffStockPage)NavigationService.Current!;
        var commands = Runtime.Serial!.Counters.Sum(board => board.ActuationCommands);
        var supervisor = await staff.ReadSupervisorAsync(); var unavailable = await staff.ReadSupervisorAsync(true);
        await Check("actual-wpf-staff-supervisor-readonly", supervisor.Available && supervisor.HostPid != Environment.ProcessId && supervisor.ChildPid == Environment.ProcessId && !unavailable.Available && unavailable.ElapsedMs < 2000, new { Supervisor = supervisor, Unavailable = unavailable, Scope = "Actual normal StaffStockPage.ReadSupervisorAsync method used by visible button; separate matching Host, Ping/Status only. Missing endpoint is explicit synthetic parameter." });
        var forbidden = await staff.AdjustCreditsAsync(buyer, 17, "Operator must not adjust credit");
        await Check("operator-credit-bypass-denied", forbidden.Code == ResultCode.Forbidden, new { forbidden.Code });
        await Login("neko-adm"); await Model.NavigateAsync<StaffStockPage>(); staff = (StaffStockPage)NavigationService.Current!;
        var grantResult = await staff.AdjustCreditsAsync(buyer, 17, "Explicit functional WPF admin adjustment17"); await Save("admin-grant-result.json", grantResult); var grant = Value(grantResult);
        var flowResult = await Model.Work(token => Runtime.Market.GetCreditFlowAsync(Model.Session!.SessionId, new CreditFlowQuery(buyer, DateTimeOffset.UtcNow.AddDays(-30), DateTimeOffset.UtcNow.AddMinutes(1), 200), token)); await Save("credit-flow-result.json", flowResult); var flow = Value(flowResult);
        var charge = flow.First(item => item.Amount < 0);
        var refundResult = await staff.RefundCreditAsync(charge.EntryId, 5, "Explicit functional WPF partial refund5 of original debit"); await Save("admin-refund-result.json", refundResult); var refund = Value(refundResult);
        var excessive = await staff.RefundCreditAsync(charge.EntryId, 1000, "Reject excessive refund against original debit");
        await Check("wpf-admin-adjust-refund-service-paths", grant.Amount == 17 && refund.Amount == 5 && excessive.Code != ResultCode.Succeeded && Runtime.Serial.Counters.Sum(board => board.ActuationCommands) == commands, new { Grant = grant, Refund = refund, ExcessiveResult = excessive.Code, OriginalCharge = charge, Runtime.Serial.Counters, Scope = "Normal WPF StaffStockPage methods also called by its commands; programmatic service action with explicit synthetic reason, not native transaction submission" });
        await Model.SignOutAsync(); var password = await DesktopCampaign.Credential(Runtime.DirectoryPath); await Model.AuthenticateAsync(false, "", "adverse-adventurer", "", password, Guid.NewGuid());
        var after = await Wallet(); await Check("staff-effects-exact-wallet-zero-tx", after.PostedCredits == before.PostedCredits + 22 && after.HeldCredits == 0 && Runtime.Serial.Counters.Sum(board => board.ActuationCommands) == commands, new { Before = before, After = after, Runtime.Serial.Counters });
        await Converge(); await Task.Delay(150); if (app.Operations is { } operations) await Save("actual-sync-telemetry.json", operations.EvidenceSnapshot());
    }
}

