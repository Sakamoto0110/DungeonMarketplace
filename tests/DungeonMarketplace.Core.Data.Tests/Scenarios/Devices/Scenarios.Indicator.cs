using System.Globalization;
using DungeonMarketplace.Core;
using DungeonMarketplace.Persistence;

namespace DungeonMarketplace.Core.Data.Tests;

internal sealed class IndicatorBoard(IClock clock):IBoardAdapter,IIndicatorSignalAdapter
{
    internal bool Ready=true;
    internal readonly Queue<(HardwareOutcome Outcome,string Reason)> Outcomes=[];
    internal readonly List<DispatchWorkItem> WithdrawalFrames=[];
    internal readonly List<IndicatorSignalWork> StatusFrames=[];
    internal Func<CancellationToken,Task>? ActuationBoundary;
    public bool IsVerifiedEmulator=>true; // Explicit substitute capability, never real-emulator evidence.
    public bool CanSignal(string boardId)=>Ready;
    public Task<BoardStatus> ProbeAsync(string board,CancellationToken token=default)=>Task.FromResult(new BoardStatus(board,true,Ready,"Explicit substitute",16,null));
    public async Task<ActuationEvidence> ActuateOnceAsync(DispatchWorkItem work,CancellationToken token=default)
    {
        if(ActuationBoundary is { } boundary)await boundary(token);
        var next=Outcomes.Count==0?(HardwareOutcome.Accepted,"ContractAck"):Outcomes.Dequeue();
        if(next.Item1!=HardwareOutcome.NoEffectProven)WithdrawalFrames.Add(work);
        if(next.Item1==HardwareOutcome.Unknown)Ready=false;
        var reference="substitute:"+work.AttemptId;
        return new(next.Item1,work.AttemptId,clock.UtcNow,next.Item1==HardwareOutcome.Unknown?[]:[new(next.Item1==HardwareOutcome.Accepted?"SubstituteAck":"NoSendProof",reference,Hashing.Text(reference),"Explicit substitute")],next.Item2);
    }
    public Task<IndicatorSignalEvidence> SignalOnceAsync(IndicatorSignalWork work,CancellationToken token=default)
    {
        if(!Ready||clock.UtcNow>=work.NotAfterUtc)return Task.FromResult(new IndicatorSignalEvidence(work.SignalId,IndicatorDelivery.RefusedBeforeSend,clock.UtcNow,clock.UtcNow>=work.NotAfterUtc?"SignalExpired":"SignalLinkUnavailable"));
        StatusFrames.Add(work);return Task.FromResult(new IndicatorSignalEvidence(work.SignalId,IndicatorDelivery.Accepted,clock.UtcNow,"SignalContractAck"));
    }
}
internal static partial class Scenarios
{
    private static IndicatorSignalRequest SignalRequest(Fixture fixture,SlotSnapshot slot,IndicatorSignalKind kind=IndicatorSignalKind.ConfirmedError,int windowMs=5000)
        =>new(slot.SlotId,slot.Revision,kind,(fixture.ActualClock??fixture.Clock).UtcNow,(fixture.ActualClock??fixture.Clock).UtcNow.AddMilliseconds(windowMs));
    private static async Task<object> IndicatorSignalsAsync(string root,SqlFixture sql)
    {
        var cases=new List<object>();
        foreach(var observers in new[]{false,true})
        {
            var clock=new AcceleratedClock();var board=new IndicatorBoard(clock);board.Outcomes.Enqueue((HardwareOutcome.NoEffectProven,"RejectedBeforeSend"));
            await using var fixture=await Fixture.CreateAsync(root,"indicator-auto-"+observers,sql,actualBoard:board,actualClock:clock);var observed=0;if(observers)fixture.Market.Store.CommitObserved=_=>Interlocked.Increment(ref observed);
            var stock=await fixture.StockAsync();var before=await fixture.WalletAsync();var purchase=await fixture.BuyAsync(stock.Slot,3);var after=await fixture.WalletAsync();
            Check.True(purchase.Units[0].State==UnitState.FailedNoEffect&&purchase.Units.Skip(1).All(unit=>unit.State==UnitState.ReleasedUnattempted),"Known zero-send failure preserves unit outcomes");
            Check.True(after==before&&board.WithdrawalFrames.Count==0&&board.StatusFrames.Count==1,"Zero WITHDRAWAL frames plus one extra STATUS frame, unchanged money");
            var signal=board.StatusFrames.Single();Check.True(signal.Kind==IndicatorSignalKind.ConfirmedError&&signal.DurationMs==5000&&signal.OriginalAttemptId==purchase.Units[0].AttemptId,"Automatic recorded-error binding and separate5000 phase");
            var current=(await fixture.Market.GetSlotsAsync()).Single(row=>row.SlotId==stock.Slot.SlotId);Check.Equal(3,current.OnHand,"Indicator does not consume stock");
            Check.Equal(ResultCode.Forbidden,(await fixture.Market.SignalIndicatorAsync(fixture.Context(fixture.Superuser),SignalRequest(fixture,current))).Code,"Normal constructor still forbids manual synthetic command");
            cases.Add(new{Name="normal-auto-observers-"+observers,Before=before,After=after,Purchase=purchase,WithdrawalTx=0,StatusTx=1,TotalLedTx=1,Signal=signal,ObserverCallbacks=observed,DevelopmentTools=false});
        }
        foreach(var reason in new[]{"NoReplyTimeout","ResponseDeadlineElapsed","TransportIoFailure","UncorrelatedBinaryBatch","ProtocolFormatFailure"})
        {
            var clock=new AcceleratedClock();var board=new IndicatorBoard(clock);board.Outcomes.Enqueue((HardwareOutcome.Unknown,reason));
            await using var fixture=await Fixture.CreateAsync(root,"indicator-unknown-"+reason,sql,actualBoard:board,actualClock:clock,developmentTools:true);var stock=await fixture.StockAsync();var purchase=await fixture.BuyAsync(stock.Slot);var wallet=await fixture.WalletAsync();
            var expected=reason is "NoReplyTimeout" or "ResponseDeadlineElapsed"?DiagnosticSeverity.CommunicationWarning:DiagnosticSeverity.ConfirmedError;
            Check.Equal(expected,HardwareDiagnostics.Classify(purchase.Units.Single().HardwareReasonCode),"Reason drives severity independently of Unknown");
            Check.True(wallet.PostedCredits==1000&&wallet.HeldCredits==10&&purchase.Units.Single().State==UnitState.Unknown&&board.StatusFrames.Count==0,"Unknown retains original hold and emits no status");
            var current=(await fixture.Market.GetSlotsAsync()).Single(row=>row.SlotId==stock.Slot.SlotId);
            Check.Equal(ResultCode.SlotUnavailable,(await fixture.Market.SignalIndicatorAsync(fixture.Context(fixture.Superuser),SignalRequest(fixture,current))).Code,"No quarantined-link status bypass");
            Check.Equal(0,board.StatusFrames.Count,"No red/amber physical write on uncertain link");
            cases.Add(new{Name=reason,Severity=expected.ToString(),Wallet=wallet,Purchase=purchase,WithdrawalTx=1,StatusTx=0,TotalLedTx=1});
        }
        {
            var clock=new AcceleratedClock();var board=new IndicatorBoard(clock);await using var fixture=await Fixture.CreateAsync(root,"indicator-manual",sql,actualBoard:board,actualClock:clock,developmentTools:true);
            var slot=(await fixture.Market.GetSlotsAsync()).First(row=>row.Kind==DispensingKind.Spring);var request=SignalRequest(fixture,slot);var wallet=await fixture.WalletAsync();
            foreach(var actor in new[]{fixture.User,fixture.Operator,fixture.Administrator})Check.Equal(ResultCode.Forbidden,(await fixture.Market.SignalIndicatorAsync(fixture.Context(actor),request)).Code,"Manual signal persisted role denial");
            var context=fixture.Context(fixture.Superuser,"Explicit substitute status test");var first=Check.Success(await fixture.Market.SignalIndicatorAsync(context,request),"Superuser status");
            var oldCulture=CultureInfo.CurrentCulture;try{CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("pt-BR");Check.Equal(ResultCode.AlreadyResolved,(await fixture.Market.SignalIndicatorAsync(context,request)).Code,"Replay does not renew timer across locale");}finally{CultureInfo.CurrentCulture=oldCulture;}
            Check.True(board.StatusFrames.Count==1&&(await fixture.WalletAsync())==wallet,"No duplicated frame or financial effect");
            clock.Advance(TimeSpan.FromSeconds(6));var current=(await fixture.Market.GetSlotsAsync()).Single(row=>row.SlotId==slot.SlotId);
            var expired=request with{RequestedUtc=clock.UtcNow.AddSeconds(-6),NotAfterUtc=clock.UtcNow.AddSeconds(-1),ExpectedRevision=current.Revision};Check.Equal(ResultCode.Expired,(await fixture.Market.SignalIndicatorAsync(fixture.Context(fixture.Superuser),expired)).Code,"Expired at entry sends nothing");
            var live=SignalRequest(fixture,current);fixture.Market.Store.BeforeCommit=kind=>{if(kind=="IndicatorSignalAdmission")clock.Advance(TimeSpan.FromSeconds(6));};var lateContext=fixture.Context(fixture.Superuser,"Expire after admission before wire");
            var late=Check.Success(await fixture.Market.SignalIndicatorAsync(lateContext,live),"Recorded refused expired signal");fixture.Market.Store.BeforeCommit=null;
            Check.True(late.Delivery==IndicatorDelivery.RefusedBeforeSend&&late.ReasonCode=="SignalExpired"&&board.StatusFrames.Count==1,"Under-wire deadline prevents delayed status");
            Check.Equal(ResultCode.AlreadyResolved,(await fixture.Market.SignalIndicatorAsync(lateContext,live)).Code,"Consumed expired request cannot replay");
            cases.Add(new{Name="authority-idempotency-expired",First=first,ExpiredAfterAdmission=late,StatusTx=board.StatusFrames.Count,Wallet=await fixture.WalletAsync()});
        }
        {
            var clock=new AcceleratedClock();var board=new IndicatorBoard(clock);await using var fixture=await Fixture.CreateAsync(root,"indicator-queued",sql,actualBoard:board,actualClock:clock,developmentTools:true);var stock=await fixture.StockAsync();var before=stock.Slot;
            var entered=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);var release=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);board.ActuationBoundary=async token=>{entered.TrySetResult();await release.Task.WaitAsync(token);};
            var buying=fixture.BuyAsync(stock.Slot);await entered.Task;var empty=(await fixture.Market.GetSlotsAsync()).First(row=>row.Kind==DispensingKind.Spring&&row.ProductId is null);
            var queued=await fixture.Market.SignalIndicatorAsync(fixture.Context(fixture.Superuser),SignalRequest(fixture,empty,windowMs:100));Check.Equal(ResultCode.Expired,queued.Code,"Queued signal expires rather than firing after newer activity");release.SetResult();await buying;board.ActuationBoundary=null;
            var stale=new IndicatorSignalRequest(before.SlotId,before.Revision,IndicatorSignalKind.ConfirmedError,clock.UtcNow,clock.UtcNow.AddSeconds(5));Check.Equal(ResultCode.QuoteChanged,(await fixture.Market.SignalIndicatorAsync(fixture.Context(fixture.Superuser),stale)).Code,"Old revision cannot recolor a newer unit");
            Check.Equal(0,board.StatusFrames.Count,"Queued/stale signals add zero status frames");cases.Add(new{Name="queued-and-newer-unit",Queued=queued.Code,StatusTx=0,WithdrawalTx=board.WithdrawalFrames.Count,Wallet=await fixture.WalletAsync()});
        }
        return new{Cases=cases,Classification="Real ACE/scoped SQL fixtures; explicit substitute indicator capability and accelerated clock, no COM/emulator/native LED claim. Normal constructor/dev-off automatic path and passive-observer equivalence are exercised."};
    }
}

