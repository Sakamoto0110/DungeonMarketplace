using DungeonMarketplace.Core;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task FaultGatesAsync(bool disabled)
    {
        var kinds = new[] { "IncidentOutputUnavailable", "PendingNoSendGate", "RejectBeforeSend", "ReceiveNoReply", "ReceiveIoFailure" };
        foreach (var user in new[] { "adverse-adventurer", "neko-op", "neko-adm" })
        {
            await Login(user); var wallet = await Wallet(); var commands = Runtime.Serial?.Counters.Sum(board => board.ActuationCommands) ?? 0;
            foreach (var kind in kinds)
            {
                var result = await Model.Work(token => Runtime.Market.AdmitDevelopmentFaultAsync(Model.Context("Denied scoped development admission"), kind, token));
                await Check("fault-gate-denied-" + user + "-" + kind, result.Code == ResultCode.Forbidden && (await Wallet()) == wallet && (Runtime.Serial?.Counters.Sum(board => board.ActuationCommands) ?? 0) == commands, new { result.Code, Wallet = await Wallet(), Runtime.DevelopmentToolsEnabled, Scope = "Admission only; no trigger or unauthorized durable consumption" });
            }
        }
        await Login("neko-su");
        foreach (var kind in kinds)
        {
            var context = Model.Context("Scoped admission/idempotency qualification; no trigger executed");
            var first = await Model.Work(token => Runtime.Market.AdmitDevelopmentFaultAsync(context, kind, token));
            var repeated = await Model.Work(token => Runtime.Market.AdmitDevelopmentFaultAsync(context, kind, token));
            await Check("superuser-fault-gate-" + kind, disabled ? first.Code == ResultCode.Forbidden && repeated.Code == ResultCode.Forbidden && !Runtime.DevelopmentToolsEnabled : first.Code == ResultCode.Succeeded && repeated.Code == ResultCode.AlreadyResolved, new { context.OperationId, First = first.Code, Replay = repeated.Code, Runtime.DevelopmentToolsEnabled, ExpectedDisabled = disabled, Scope = "Persisted role checked by service; immutable constructor fault scope; explicit flag and validated synthetic fixture required; no trigger" });
        }
    }
}
