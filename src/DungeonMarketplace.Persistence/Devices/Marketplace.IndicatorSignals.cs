using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace
{
    private Result<IndicatorSignalSnapshot>? _lastIndicatorSignal;
    public Result<IndicatorSignalSnapshot>? LastIndicatorSignal => Volatile.Read(ref _lastIndicatorSignal);
    /// <summary>One separate, audited emulator status phase. Manual use is an empty-slot
    /// Superuser diagnostic, not permission for stocked-content testing or a withdrawal.</summary>
    public Task<Result<IndicatorSignalSnapshot>> SignalIndicatorAsync(CommandContext context,IndicatorSignalRequest request,CancellationToken token=default)
        => SignalIndicatorCoreAsync(context,request,null,token);

    private async Task<Result<IndicatorSignalSnapshot>> SignalIndicatorCoreAsync(CommandContext context,IndicatorSignalRequest request,Guid? automaticAttempt,CancellationToken token)
    {
        lock(_lifecycle){if(_closing)return new(ResultCode.LocalStoreUnavailable,null);Interlocked.Increment(ref _activeAdmissions);}
        SemaphoreSlim? gate=null;var ownsGate=false;
        try
        {
            var slotId=request.SlotId;var expectedRevision=request.ExpectedRevision;var kind=request.Kind;
            var authority=await ResultAsync(()=>_store.ReadAsync(async tx=>{ValidateContext(context);Require(Enum.IsDefined(kind));var actor="SystemAttempt";if(automaticAttempt is null){actor=(await AuthorizeAsync(tx,context.SessionId,Role.Superuser)).UserId;Require(_developmentFaultsEnabled,ResultCode.Forbidden);}return actor;},token));
            if(authority.Code!=ResultCode.Succeeded)return new(authority.Code,null);
            var hash=Hashing.Text(JsonSerializer.Serialize(new{Actor=authority.Value,Request=request,OriginalAttempt=automaticAttempt,context.Reason}));
            var replay=await ResultAsync(()=>_store.ReadAsync(tx=>OperationAsync(tx,"indicator:"+Id(context.OperationId),hash),token));
            if(replay.Code!=ResultCode.Succeeded)return new(replay.Code,null);
            if(replay.Value is not null)return new(ResultCode.AlreadyResolved,null);
            if(request.RequestedUtc==default||request.NotAfterUtc<=request.RequestedUtc||request.NotAfterUtc-request.RequestedUtc>TimeSpan.FromMilliseconds(DispensingTiming.ErrorSignalMs)||request.RequestedUtc>_clock.UtcNow)return new(ResultCode.Validation,null);
            if(_clock.UtcNow>=request.NotAfterUtc)return new(ResultCode.Expired,null);
            if(_board is not IIndicatorSignalAdapter signal||!signal.IsVerifiedEmulator)return new(ResultCode.UnsupportedConfiguration,null);
            var boardId=await _store.ReadAsync(async tx=>(await tx.ByIdAsync<SlotRow>("SlotId",Id(slotId)))?.BoardId,token);
            if(boardId is null)return new(ResultCode.SlotUnavailable,null);
            gate=_boardGates.GetOrAdd(boardId,_=>new SemaphoreSlim(1,1));
            var budget=request.NotAfterUtc-_clock.UtcNow;if(budget<=TimeSpan.Zero)return new(ResultCode.Expired,null);
            if(!await gate.WaitAsync(budget,token))return new(ResultCode.Expired,null);
            ownsGate=true;if(_clock.UtcNow>=request.NotAfterUtc)return new(ResultCode.Expired,null);
            // This check is outside the Access transaction; the adapter revalidates under
            // its own wire gate immediately before writing. A status cannot rearm a link.
            if(!signal.CanSignal(boardId))return new(ResultCode.SlotUnavailable,null,"SignalLinkUnavailable");
            var admitted=await ResultAsync(()=>_store.WriteAsync("IndicatorSignalAdmission",context.OperationId,_clock.UtcNow,async tx=>
            {
                AccountRow? actor=null;if(automaticAttempt is null){actor=await AuthorizeAsync(tx,context.SessionId,Role.Superuser);Require(_developmentFaultsEnabled,ResultCode.Forbidden);}
                ValidateContext(context);Require(Enum.IsDefined(kind));
                Require(_clock.UtcNow<request.NotAfterUtc,ResultCode.Expired);
                Require(await OperationAsync(tx,"indicator:"+Id(context.OperationId),hash) is null,ResultCode.AlreadyResolved);
                var slot=await tx.ByIdAsync<SlotRow>("SlotId",Id(slotId));Require(slot is not null,ResultCode.SlotUnavailable);
                var view=await SlotSnapshotAsync(tx,slot!);Require(slot!.Revision==expectedRevision,ResultCode.QuoteChanged);
                var diagnosticLease=await tx.ByIdAsync<OperationRow>("OperationKey","emulator-lease:"+slot.BoardId);
                Require(diagnosticLease is null||Time.Parse(diagnosticLease.ResultId)<=_clock.UtcNow,ResultCode.Busy);
                Require(view.Held==0&&!view.HasUnknown,ResultCode.SlotUnavailable);
                Require(!(await tx.QueryAsync<SlotClaimRow>("SELECT * FROM [SlotClaimRow] WHERE [SlotId]=@p1",slot.SlotId)).Any(),ResultCode.Busy);
                if(automaticAttempt is null)Require(slot.OnHand==0,ResultCode.SlotUnavailable);
                else
                {
                    var attempt=await tx.ByIdAsync<AttemptRow>("AttemptId",Id(automaticAttempt.Value));Require(attempt is not null);
                    var unit=await tx.ByIdAsync<UnitRow>("UnitId",attempt!.UnitId);var purchase=await tx.ByIdAsync<PurchaseRow>("PurchaseId",unit!.PurchaseId);
                    Require(purchase!.SlotId==slot.SlotId&&unit.State==(int)UnitState.FailedNoEffect&&attempt.Outcome==(int)HardwareOutcome.NoEffectProven&&HardwareDiagnostics.Classify(attempt.ReasonCode)==DiagnosticSeverity.ConfirmedError&&kind==IndicatorSignalKind.ConfirmedError,ResultCode.Forbidden);
                }
                var revision=slot.Revision;slot.Revision++;slot.LastDurationMs=DispensingTiming.ErrorSignalMs;slot.BusyUntilUtc=Time.Format(_clock.UtcNow.AddMilliseconds(DispensingTiming.ErrorSignalMs));await tx.UpdateVersionedAsync(slot,"SlotId",revision);
                await RememberAsync(tx,"indicator:"+Id(context.OperationId),hash,slot.SlotId,"IndicatorSignalConsumed");
                tx.Reason=context.Reason+" | SignalKind="+kind+" DurationMs="+DispensingTiming.ErrorSignalMs+" OriginalAttempt="+automaticAttempt;tx.Touch("slot",slot.SlotId,"IndicatorPhaseAdmitted");
                return new IndicatorSignalWork(context.OperationId,automaticAttempt,slot.BoardId,slot.Address,kind,DispensingTiming.ErrorSignalMs,request.RequestedUtc,request.NotAfterUtc);
            },token));
            if(admitted.Value is null)return new(admitted.Code,null);
            var worker=RunIndicatorSignalAsync(signal,admitted.Value,slotId,gate);ownsGate=false;_signalWorkers[context.OperationId]=worker;
            _=worker.ContinueWith(completed=>{_ = completed.Exception;_signalWorkers.TryRemove(context.OperationId,out var ignored);},TaskScheduler.Default);
            try{return await worker.WaitAsync(token);}catch(OperationCanceledException){return new(ResultCode.Pending,null);}
        }
        finally{if(ownsGate)gate!.Release();Interlocked.Decrement(ref _activeAdmissions);}
    }

    private async Task<Result<IndicatorSignalSnapshot>> RunIndicatorSignalAsync(IIndicatorSignalAdapter signal,IndicatorSignalWork work,Guid slotId,SemaphoreSlim gate)
    {
        try
        {
            using var deadline=CancellationTokenSource.CreateLinkedTokenSource(_shutdown.Token);deadline.CancelAfter(CommandTimeout);
            IndicatorSignalEvidence observed;
            try{observed=await signal.SignalOnceAsync(work,deadline.Token);}
            catch{observed=new(work.SignalId,IndicatorDelivery.Uncertain,_clock.UtcNow,"SignalTransportException");}
            if(observed.SignalId!=work.SignalId)observed=new(work.SignalId,IndicatorDelivery.Uncertain,_clock.UtcNow,"SignalIdMismatch");
            var expires=observed.Delivery==IndicatorDelivery.RefusedBeforeSend?observed.ObservedUtc:observed.ObservedUtc.AddMilliseconds(work.DurationMs);
            var snapshot=new IndicatorSignalSnapshot(work.SignalId,slotId,work.Kind,observed.Delivery,observed.ObservedUtc,expires,observed.ReasonCode){OriginalAttemptId=work.OriginalAttemptId,RequestedUtc=work.RequestedUtc,NotAfterUtc=work.NotAfterUtc};
            var result=await ResultAsync(()=>_store.WriteAsync("IndicatorSignalObserved",work.SignalId,_clock.UtcNow,async tx=>
            {
                var slot=(await tx.ByIdAsync<SlotRow>("SlotId",Id(slotId)))!;
                if(observed.Delivery==IndicatorDelivery.Accepted&&(slot.BusyUntilUtc.Length==0||Time.Parse(slot.BusyUntilUtc)<expires))
                {var revision=slot.Revision;slot.Revision++;slot.BusyUntilUtc=Time.Format(expires);await tx.UpdateVersionedAsync(slot,"SlotId",revision);}
                tx.Reason="Emulator indicator only: "+work.Kind+" / "+observed.Delivery+" OriginalAttempt="+work.OriginalAttemptId+" SignalId="+work.SignalId+" DurationMs="+work.DurationMs;tx.Touch("slot",slot.SlotId,"Indicator"+observed.Delivery);return snapshot;
            },_shutdown.Token));
            Volatile.Write(ref _lastIndicatorSignal,result);return result;
        }
        finally{gate.Release();}
    }

    private sealed record IndicatorFailureCause(Guid SlotId,long Revision,Guid AttemptId,DateTimeOffset ObservedUtc);
    private async Task SignalRecordedFailureAsync(IndicatorFailureCause cause)
    {
        if(_board is not IIndicatorSignalAdapter{IsVerifiedEmulator:true}||_store.IsDegraded||_shutdown.IsCancellationRequested)return;
        try
        {
        var digest=SHA256.HashData(Encoding.UTF8.GetBytes("confirmed-error-indicator:"+cause.AttemptId));var signalId=new Guid(digest.AsSpan(0,16));
        var request=new IndicatorSignalRequest(cause.SlotId,cause.Revision,IndicatorSignalKind.ConfirmedError,cause.ObservedUtc,cause.ObservedUtc.AddMilliseconds(DispensingTiming.ErrorSignalMs));
        var result=await SignalIndicatorCoreAsync(new(signalId,Guid.Empty,"Confirmed failed attempt emulator error phase"),request,cause.AttemptId,_shutdown.Token);Volatile.Write(ref _lastIndicatorSignal,result);
        }
        catch(OperationCanceledException)when(_shutdown.IsCancellationRequested){}
        catch(Exception){Volatile.Write(ref _lastIndicatorSignal,new(ResultCode.UnknownPhysicalOutcome,null,"IndicatorSignalUnavailable"));}
    }
}
