using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task ReceiveClassificationAsync(bool noReply)
    {
        await Check("receive-fixture-typed-ready",Runtime.Serial is{IsVerifiedEmulator:true}&&Runtime.BoardReadiness.All(row=>row.Ready),new{Runtime.BoardReadiness});
        var serial=Runtime.Serial!;var previous=serial.Observe;serial.Observe=traffic=>{_traffic.Enqueue(traffic);previous?.Invoke(traffic);};
        await Login("neko-su");var slot=(await Model.Work(token=>Runtime.Market.GetSlotsAsync(token))).Single(row=>row.Label=="S1");
        Value(await Model.Work(token=>Runtime.ArmReceiveQualificationAsync(Model.Context("Explicit single-use consumer receive boundary "+(noReply?"lost confirmation":"IO failure")),slot.SlotId,noReply,token)));
        await Login("adverse-adventurer");await WaitForSlotAsync("S1");var before=await Wallet();await Model.NavigateAsync<SpringPage>();var page=(SpringPage)NavigationService.Current!;page.SelectForVisualReview("S1",1);await Save("before-receive-fault.json",await Snapshot());
        var withdrawal=serial.Counters.Sum(row=>row.ActuationCommands);var status=serial.Counters.Sum(row=>row.StatusCommands);
        await page.PurchaseForQualificationAsync(_=>Task.FromResult(true));var purchase=(await History()).Last();var unit=purchase.Units.Single();var held=await Wallet();var expected=noReply?DiagnosticSeverity.CommunicationWarning:DiagnosticSeverity.ConfirmedError;
        await Check("reason-ui-unknown-hold-and-zero-status",unit.State==UnitState.Unknown&&unit.HardwareReasonCode==(noReply?"NoReplyTimeout":"TransportIoFailure")&&Model.FeedbackSeverity==expected&&held.PostedCredits==before.PostedCredits&&held.HeldCredits==unit.UnitPriceCredits&&serial.Counters.Sum(row=>row.ActuationCommands)==withdrawal+1&&serial.Counters.Sum(row=>row.StatusCommands)==status&&!Runtime.IsBoardReady("PCB-A"),new{Before=before,UnknownWallet=held,Purchase=purchase,UiSeverity=Model.FeedbackSeverity.ToString(),Model.Status,Runtime.HardwareStatus,WithdrawalTx=1,StatusTx=0,TotalLedTx=1,serial.Counters,Traffic=_traffic.ToArray(),Scope="Actual release emulator/COM and normal Spring action; explicitly injected receive-boundary loss/IO after raw ACK bytes, before normal decoder accepts them. This is not a claim the emulator suppressed its reply. Physical result stays Unknown; dirty link receives no recolor; last received green expires normally."});
        await GateAsync("classification");
        var common=await Model.Work(token=>Runtime.Market.ResolveAsync(Model.Context("Colour must not authorize settlement"),new ResolutionRequest(unit.AttemptId!.Value,ResolutionOutcome.NoEffect,[]),token));
        await Check("error-colour-is-not-refund-or-evidence",common.Code==ResultCode.Forbidden&&(await Wallet())==held,new{common.Code,Wallet=await Wallet()});
        await Login("neko-su");var current=(await Model.Work(token=>Runtime.Market.GetSlotsAsync(token))).Single(row=>row.SlotId==slot.SlotId);var now=DateTimeOffset.UtcNow;var request=new IndicatorSignalRequest(current.SlotId,current.Revision,IndicatorSignalKind.ConfirmedError,now,now.AddSeconds(5));
        var blocked=await Model.Work(token=>Runtime.Market.SignalIndicatorAsync(Model.Context("No signal bypass on uncertain link"),request,token));
        await Check("actual-quarantine-no-status-bypass",blocked.Code==ResultCode.SlotUnavailable&&serial.Counters.Sum(row=>row.StatusCommands)==status,new{blocked.Code,serial.Counters});
        await Login("neko-op");var missing=await Model.Work(token=>Runtime.Market.ResolveAsync(Model.Context("Error label alone is not physical evidence"),new ResolutionRequest(unit.AttemptId!.Value,ResolutionOutcome.NoEffect,[]),token));
        await Check("missing-evidence-still-denied",missing.Code==ResultCode.InsufficientEvidence,new{missing.Code});
        var ack=_traffic.Last(row=>row.Direction=="RX"&&row.Purpose=="Actuation"&&row.AttemptId==unit.AttemptId);
        var summary=JsonSerializer.Serialize(new{Source="Verified release emulator / actual COM",Attempt=unit.AttemptId,ActualAck=ack.Hex,ReceiveBoundaryFault=noReply?"Discarded confirmation before application decoder":"Injected IO failure before application decoder",PhysicalPcbHardware=false});
        var witness=Value(await Model.Work(token=>Runtime.Market.RecordWitnessAsync(Model.Context("Retained independent raw ACK witness for original uncertain attempt"),new WitnessRequest(unit.AttemptId!.Value,"RotationObserved",ack.Utc,summary),token)));
        var context=Model.Context("Resolve original hold using retained contract ACK, never colour");var resolution=new ResolutionRequest(unit.AttemptId!.Value,ResolutionOutcome.Fulfilled,[witness]);var first=Value(await Model.Work(token=>Runtime.Market.ResolveAsync(context,resolution,token)));var repeat=Value(await Model.Work(token=>Runtime.Market.ResolveAsync(context,resolution,token)));
        await Login("adverse-adventurer");var after=await Wallet();
        await Check("original-hold-d10-no-new-frame",after.PostedCredits==before.PostedCredits-unit.UnitPriceCredits&&after.HeldCredits==0&&first.ResolutionId==repeat.ResolutionId&&serial.Counters.Sum(row=>row.ActuationCommands)==withdrawal+1&&serial.Counters.Sum(row=>row.StatusCommands)==status,new{Before=before,After=after,Resolution=first,Replay=repeat,OriginalPrice=unit.UnitPriceCredits,WithdrawalTx=1,StatusTx=0,TotalLedTx=1,serial.Counters});
        await Converge();await Save("after-receive-reconciliation.json",await Snapshot());
    }
}
