using DungeonMarketplace.Core;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace
{
    /// <summary>Audited development-only fault admission. Reusing an operation never triggers again.</summary>
    public Task<Result<bool>> AdmitDevelopmentFaultAsync(CommandContext context, string faultKind, CancellationToken token = default)
        => ResultAsync(() => _store.WriteAsync("DevelopmentFault", context.OperationId, _clock.UtcNow, async tx =>
        {
            var actor = await AuthorizeAsync(tx, context.SessionId, Role.Superuser); ValidateContext(context);
            Require(_developmentFaultsEnabled, ResultCode.Forbidden);
            Require(faultKind is "DispatcherFatal" or "WorkerFatal" or "ForcedExit" or "DispatcherHang" or "BriefStall" or "ClientOffline" or "ClientOnline" or "IncidentOutputUnavailable" or "PendingNoSendGate" or "RejectBeforeSend" or "ReceiveNoReply" or "ReceiveIoFailure");
            var hash = Hashing.Text(actor.UserId + "|" + faultKind + "|" + context.Reason);
            Require(await OperationAsync(tx, "dev-fault:" + Id(context.OperationId), hash) is null, ResultCode.AlreadyResolved);
            await RememberAsync(tx, "dev-fault:" + Id(context.OperationId), hash, Id(context.OperationId), faultKind);
            tx.Reason = context.Reason; tx.Touch("audit", Id(context.OperationId), "DevelopmentFaultConsumed"); return true;
        }, token));

    /// <summary>One nonreplayable pulse on a proven empty slot. The slot stays disabled for inspection.</summary>
    public async Task<Result<ActuationEvidence>> TestEmptySlotAsync(CommandContext context, Guid slotId, long expectedRevision, CancellationToken token = default)
    {
        lock (_lifecycle) { if (_closing) return new(ResultCode.LocalStoreUnavailable, null); Interlocked.Increment(ref _activeAdmissions); }
        try
        {
            var admission = await ResultAsync(() => _store.WriteAsync("EmptyPhysicalTest", context.OperationId, _clock.UtcNow, async tx =>
            {
                var actor = await AuthorizeAsync(tx, context.SessionId, Role.Superuser); ValidateContext(context);
                var hash = Hashing.Text(actor.UserId + "|" + Id(slotId) + "|" + expectedRevision + "|" + context.Reason);
                Require(await OperationAsync(tx, "empty-test:" + Id(context.OperationId), hash) is null, ResultCode.AlreadyResolved);
                var slot = await tx.ByIdAsync<SlotRow>("SlotId", Id(slotId)); Require(slot is not null);
                var view = await SlotSnapshotAsync(tx, slot!);
                Require(slot!.Revision == expectedRevision, ResultCode.QuoteChanged);
                Require(slot.OnHand == 0 && view.Held == 0 && !view.Busy && !view.HasUnknown, ResultCode.SlotUnavailable);
                var revision = slot.Revision; slot.Revision++; slot.Enabled = 0; slot.PendingDisable = 0;
                slot.LastDurationMs = slot.Kind == 0 ? DispensingTiming.SpringMs : DispensingTiming.LockerMs; slot.BusyUntilUtc = Time.Format(_clock.UtcNow.AddMilliseconds(slot.LastDurationMs + 5000));
                await tx.UpdateVersionedAsync(slot, "SlotId", revision);
                await RememberAsync(tx, "empty-test:" + Id(context.OperationId), hash, Id(context.OperationId), "EmptyTestConsumed");
                tx.Reason = context.Reason; tx.Touch("slot", slot.SlotId, "EmptyTestConsumed");
                return new DispatchWorkItem(context.OperationId, context.OperationId, slot.BoardId, slot.Address, slot.LastDurationMs, slot.Kind == 0 ? "PCB-A/ASCII-1.1" : "PCB-B/1");
            }, token));
            if (admission.Value is null) return new(admission.Code, null);
            using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(token, _shutdown.Token); lifetime.CancelAfter(CommandTimeout);
            var gate = _boardGates.GetOrAdd(admission.Value.BoardId, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync(lifetime.Token);
            try
            {
                var board = await _board.ProbeAsync(admission.Value.BoardId, lifetime.Token);
                var evidence = board.Ready ? await _board.ActuateOnceAsync(admission.Value, lifetime.Token) : new ActuationEvidence(HardwareOutcome.NoEffectProven, context.OperationId, _clock.UtcNow, [], "ProbeRejectedBeforeSend");
                await _store.WriteAsync("EmptyPhysicalTestObserved", Guid.NewGuid(), _clock.UtcNow, tx => { tx.Reason = "Empty test outcome: " + evidence.Outcome; tx.Touch("audit", Id(context.OperationId), "EmptyTestObserved"); return Task.FromResult(true); }, _shutdown.Token);
                return new(ResultCode.Succeeded, evidence);
            }
            finally { gate.Release(); }
        }
        catch (OperationCanceledException) { return new(ResultCode.UnknownPhysicalOutcome, null); }
        finally { Interlocked.Decrement(ref _activeAdmissions); }
    }
}
