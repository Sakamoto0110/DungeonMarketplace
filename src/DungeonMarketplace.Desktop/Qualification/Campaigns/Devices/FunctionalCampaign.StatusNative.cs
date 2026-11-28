using System.Diagnostics;
using System.IO;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task GateAsync(string name)
    {
        await Save(name+"-ready.json",new{Utc=DateTimeOffset.UtcNow,Pid=Environment.ProcessId,Runtime.BoardReadiness,Runtime.Serial!.Counters});
        var wait=Stopwatch.StartNew();while(!File.Exists(Path.Combine(output,name+".go"))&&wait.Elapsed<TimeSpan.FromSeconds(90))await Task.Delay(50);
        if(!File.Exists(Path.Combine(output,name+".go")))throw new CheckFailure("Native capture gate not released: "+name);
        await Task.Delay(150);
    }
    private async Task ExpiredCaptureAsync(string name,DateTimeOffset expires)
    {
        var delay=expires-DateTimeOffset.UtcNow+TimeSpan.FromMilliseconds(250);if(delay>TimeSpan.Zero)await Task.Delay(delay);
        await Save(name+"-expired.ready.json",new{Utc=DateTimeOffset.UtcNow,ExpectedExpiry=expires});var wait=Stopwatch.StartNew();
        while(!File.Exists(Path.Combine(output,name+".captured"))&&wait.Elapsed<TimeSpan.FromSeconds(60))await Task.Delay(50);
        if(!File.Exists(Path.Combine(output,name+".captured")))throw new CheckFailure("Native expired capture not acknowledged: "+name);
    }
    private async Task StatusNativeAsync(bool absent)
    {
        await Check("verified-emulator-composition",Runtime.Serial is{IsVerifiedEmulator:true}&&Runtime.BoardReadiness.All(board=>board.Ready)&&(app.Operations is null)==absent,new{Runtime.BoardReadiness,OptionalObserversPresent=app.Operations is not null,Runtime.DevelopmentToolsEnabled,Scope="Actual owned verified release emulator and COM; normal automatic handler independent of optional observers"});
        var serial=Runtime.Serial!;var previous=serial.Observe;serial.Observe=traffic=>{_traffic.Enqueue(traffic);previous?.Invoke(traffic);};
        await Login("neko-su");await WaitForSlotAsync("S1");var slot=(await Model.Work(token=>Runtime.Market.GetSlotsAsync(token))).Single(row=>row.Label=="S1");
        if(!absent&&slot.OnHand<6)slot=Value(await Model.Work(token=>Runtime.Market.ReplenishAsync(Model.Context("Explicit current5s functional stock for retained fixture"),slot.SlotId,slot.ProductId!.Value,6-slot.OnHand,null,slot.Revision,token)));
        await Login("adverse-adventurer");await WaitForSlotAsync("S1");await Model.NavigateAsync<SpringPage>();var spring=(SpringPage)NavigationService.Current!;spring.SelectForVisualReview("S1",3);
        var expectedPrice=spring.SelectedProduct!.PriceCredits;var before=await Wallet();var beforeHistory=(await History()).Count;var baseStatus=serial.Counters.Sum(board=>board.StatusCommands);var baseWithdrawal=serial.Counters.Sum(board=>board.ActuationCommands);
        await Save("before-auto-error.json",await Snapshot());await GateAsync("auto-red");
        // Arm only after native capture preparation: the one-use fault has a finite60s lifetime.
        await Login("neko-su");Value(await Model.Work(token=>Runtime.ArmNoSendQualificationAsync(Model.Context("Authorized one-time zero-byte validation fault; normal auto error indication"),slot.SlotId,token)));
        await Login("adverse-adventurer");await Model.NavigateAsync<SpringPage>();spring=(SpringPage)NavigationService.Current!;spring.SelectForVisualReview("S1",3);
        await spring.PurchaseForQualificationAsync(_=>Task.FromResult(true));var failed=(await History()).Last();var signal=Runtime.Market.LastIndicatorSignal;
        await Check("normal-zero-byte-automatic-red5000",failed.Units[0].State==UnitState.FailedNoEffect&&failed.Units.Skip(1).All(unit=>unit.State==UnitState.ReleasedUnattempted)&&failed.Units.All(unit=>unit.UnitPriceCredits==expectedPrice)&&signal?.Value is{Delivery:IndicatorDelivery.Accepted,Kind:IndicatorSignalKind.ConfirmedError}&&signal.Value.OriginalAttemptId==failed.Units[0].AttemptId&&serial.Counters.Sum(board=>board.ActuationCommands)==baseWithdrawal&&serial.Counters.Sum(board=>board.StatusCommands)==baseStatus+1&&(await Wallet())==before&&Model.FeedbackSeverity==DiagnosticSeverity.ConfirmedError,new{Before=before,After=await Wallet(),Purchase=failed,Indicator=signal,UiSeverity=Model.FeedbackSeverity.ToString(),Model.Status,WithdrawalTx=0,StatusTx=1,TotalLedTx=1,serial.Counters,Scope="Actual normal SpringPage action and deterministic recorded-error handler; explicit SU-admitted ZERO-BYTE fault before transport, then one extra supported status LED frame. No financial withdrawal frame."});
        await ExpiredCaptureAsync("auto-red",signal!.Value!.ExpiresUtc);await Save("after-auto-error.json",await Snapshot());
        if(absent){await Converge();return;}
        await WaitForSlotAsync("S1");await Model.NavigateAsync<SpringPage>();spring=(SpringPage)NavigationService.Current!;spring.SelectForVisualReview("S1",3);var normalBefore=await Wallet();var trafficStart=_traffic.Count;var beforeSlot=spring.SelectedSlot!;
        await GateAsync("spring-green5000");var buying=spring.PurchaseForQualificationAsync(_=>Task.FromResult(true));await buying;
        var delivered=(await History()).Last();var wire=_traffic.Skip(trafficStart).ToArray();var sends=wire.Where(row=>row.Direction=="TX"&&row.Purpose=="Actuation").ToArray();var intervals=sends.Skip(1).Select((row,index)=>Stopwatch.GetElapsedTime(wire.Where(ack=>ack.Direction=="RX"&&ack.AttemptId==sends[index].AttemptId).Max(ack=>ack.MonotonicTimestamp),row.MonotonicTimestamp).TotalMilliseconds).ToArray();var normalAfter=await Wallet();
        await Check("actual-three-unit-five-second-pacing",delivered.State==PurchaseState.Fulfilled&&delivered.Units.Count==3&&sends.Length==3&&intervals.Length==2&&intervals.All(ms=>ms>=5000)&&normalAfter.PostedCredits==normalBefore.PostedCredits-delivered.Units.Sum(unit=>unit.UnitPriceCredits)&&normalAfter.HeldCredits==0,new{Before=normalBefore,After=normalAfter,Purchase=delivered,BeforeSlot=beforeSlot,IntervalsAfterAckMs=intervals,WithdrawalTx=3,StatusTx=0,TotalLedTx=3,serial.Counters,Wire=wire});
        await ExpiredCaptureAsync("spring-green5000",DateTimeOffset.UtcNow);
        await Login("neko-su");await Model.NavigateAsync<StaffStockPage>();var staff=(StaffStockPage)NavigationService.Current!;var empty=(await Model.Work(token=>Runtime.Market.GetSlotsAsync(token))).Single(row=>row.Label=="A3");
        var requestTime=DateTimeOffset.UtcNow;var expires=new IndicatorSignalRequest(empty.SlotId,empty.Revision,IndicatorSignalKind.ConfirmedError,requestTime,requestTime.AddSeconds(5));var fired=0;
        Runtime.Market.Store.BeforeCommit=kind=>{if(kind=="IndicatorSignalAdmission"&&Interlocked.Exchange(ref fired,1)==0)Thread.Sleep(5500);};
        var beforeExpired=serial.Counters.Sum(board=>board.StatusCommands);var expired=await Model.Work(token=>Runtime.Market.SignalIndicatorAsync(Model.Context("Real admitted request expires before adapter wire gate"),expires,token));Runtime.Market.Store.BeforeCommit=null;
        await Check("actual-admitted-expired-zero-status-tx",expired.Value is{Delivery:IndicatorDelivery.RefusedBeforeSend,ReasonCode:"SignalExpired"}&&serial.Counters.Sum(board=>board.StatusCommands)==beforeExpired,new{Result=expired,serial.Counters,Scope="Actual ACE commit delayed5.5s off dispatcher, verified-emulator adapter refuses expired request under its wire gate"});
        empty=(await Model.Work(token=>Runtime.Market.GetSlotsAsync(token))).Single(row=>row.Label=="A3");await GateAsync("b-amber");
        var amber=Value(await staff.SignalIndicatorAsync(empty,IndicatorSignalKind.Waiting,"Explicit eligible empty-slot waiting indication5000"));var amberState=await Model.Work(token=>serial.ReadLockerIndicatorAsync(empty.Address,token));
        await Check("eligible-amber5000",amber.Delivery==IndicatorDelivery.Accepted&&amberState is{On:true,Rgba:0xffb84dff,RemainingMs:>0 and <=5000},new{Signal=amber,Readback=amberState,serial.Counters,Scope="SU explicit empty-slot waiting diagnostic on a known clean ready link, not a claim that no-reply/uncertain links can receive amber"});
        empty=(await Model.Work(token=>Runtime.Market.GetSlotsAsync(token))).Single(row=>row.Label=="A3");await GateAsync("b-red");
        var red=Value(await staff.SignalIndicatorAsync(empty,IndicatorSignalKind.ConfirmedError,"Explicit eligible empty-slot error indication5000"));var redState=await Model.Work(token=>serial.ReadLockerIndicatorAsync(empty.Address,token));
        await Check("explicit-new-red-phase5000",red.Delivery==IndicatorDelivery.Accepted&&red.ObservedUtc<amber.ExpiresUtc&&redState is{On:true,Rgba:0xff0000ff,RemainingMs:>0 and <=5000},new{PreviousAmber=amber,NewRed=red,Readback=redState,serial.Counters,Scope="Second supported status LED frame starts a NEW5s phase and REPLACES old emulated LED expiry; no unit, debit or stock effect"});
        var untilOldExpiry=amber.ExpiresUtc-DateTimeOffset.UtcNow+TimeSpan.FromMilliseconds(80);if(untilOldExpiry>TimeSpan.Zero)await Task.Delay(untilOldExpiry);var afterOld=await Model.Work(token=>serial.ReadLockerIndicatorAsync(empty.Address,token));
        await Check("red-new-expiry-is-not-old-expiry",afterOld is{On:true,Rgba:0xff0000ff,RemainingMs:>0},new{AfterPreviousExpiry=afterOld,PreviousExpiry=amber.ExpiresUtc,NewExpiry=red.ExpiresUtc});
        await ExpiredCaptureAsync("b-red",red.ExpiresUtc);var off=await Model.Work(token=>serial.ReadLockerIndicatorAsync(empty.Address,token));
        await Check("status-expiry-off-no-finance",off is{On:false,Rgba:0,RemainingMs:0},new{ExpiredState=off,serial.Counters});await Converge();
    }
}


