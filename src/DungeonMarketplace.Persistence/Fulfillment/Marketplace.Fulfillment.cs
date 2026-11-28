using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace : IFulfillmentService, IReconciliationEvidenceService
{
    public Task<Result<QuoteSnapshot>> QuoteAsync(Guid sessionId, Guid slotId, int quantity, CancellationToken cancellationToken = default)
        => ResultAsync(() => _store.ReadAsync(async tx =>
        {
            if (sessionId != Guid.Empty) await AuthorizeAsync(tx, sessionId);
            var slot = await tx.ByIdAsync<SlotRow>("SlotId", Id(slotId)); Require(slot is not null && quantity > 0);
            var product = await tx.ByIdAsync<ProductRow>("ProductId", slot!.ProductId); Require(product is { Approved: 1 }, ResultCode.SlotUnavailable);
            var unitPrice = await OfferPriceAsync(tx, slot);
            var view = await SlotSnapshotAsync(tx, slot); Require(view.Enabled && !view.Busy && !view.HasUnknown, ResultCode.SlotUnavailable);
            Require(quantity <= slot.OnHand - view.Held && (slot.Kind == 0 || quantity == 1), ResultCode.InsufficientStock);
            var total = checked(unitPrice * quantity);
            return new QuoteSnapshot(Guid.NewGuid(), slotId, GuidOf(product.ProductId), string.IsNullOrEmpty(slot.ExemplarId) ? null : GuidOf(slot.ExemplarId), quantity,
                unitPrice, total, checked((long)slot.Revision), checked((long)product.Revision));
        }, cancellationToken));

    public async Task<Result<PurchaseSnapshot>> PurchaseAsync(CommandContext context, QuoteSnapshot acknowledgedQuote, CancellationToken cancellationToken = default)
    {
        lock(_lifecycle){if(_closing)return new(ResultCode.LocalStoreUnavailable,null);Interlocked.Increment(ref _activeAdmissions);}
        try{return await PurchaseCoreAsync(context,acknowledgedQuote,cancellationToken);}
        finally{Interlocked.Decrement(ref _activeAdmissions);}
    }
    private async Task<Result<PurchaseSnapshot>> PurchaseCoreAsync(CommandContext context, QuoteSnapshot acknowledgedQuote, CancellationToken cancellationToken)
    {
        if (Volatile.Read(ref _recoveryState) != 2) return new(ResultCode.LocalStoreUnavailable, null, "Startup recovery is required.");
        var admitted = await ResultAsync(() => _store.WriteAsync("Admit", context.OperationId, _clock.UtcNow, async tx =>
        {
            var user = await AuthorizeAsync(tx, context.SessionId); ValidateContext(context);
            var hash = Hashing.Text(JsonSerializer.Serialize(new { User = user.UserId, Quote = acknowledgedQuote, context.Reason }));
            var replay = await OperationAsync(tx, "purchase:" + Id(context.OperationId), hash);
            if (replay is not null) return (Purchase: GuidOf(replay.ResultId), Fresh: false);
            var commit = new AdmissionCommit(context, GuidOf(user.UserId), acknowledgedQuote, hash, Guid.NewGuid(), _clock.UtcNow);
            await CommitAdmissionAsync(tx, commit); return (Purchase: commit.PurchaseId, Fresh: true);
        }, cancellationToken));
        if (admitted.Code != ResultCode.Succeeded) return new Result<PurchaseSnapshot>(admitted.Code, null);
        var id = admitted.Value.Purchase;
        Task? worker;
        if (admitted.Value.Fresh)
        {
            worker = RunPurchaseAsync(id); _workers[id] = worker;
            _=worker.ContinueWith(completed=>{_ = completed.Exception;_workers.TryRemove(id,out var ignored);},TaskScheduler.Default);
        }
        else _workers.TryGetValue(id, out worker);
        try { if (worker is not null) await worker.WaitAsync(cancellationToken); }
        catch (OperationCanceledException)
        {
            return new Result<PurchaseSnapshot>(ResultCode.Pending, await _store.ReadAsync(tx => PurchaseSnapshotAsync(tx, Id(id))));
        }
        if (worker?.IsCompleted == true) _workers.TryRemove(id, out _);
        if (_closing) return new Result<PurchaseSnapshot>(ResultCode.Pending,null,"Application shutdown preserves durable work.");
        var result = await ResultAsync(() => _store.ReadAsync(tx => PurchaseSnapshotAsync(tx, Id(id))));
        return _store.IsDegraded ? result with { Code = ResultCode.LocalStoreUnavailable } : result;
    }

    private async Task CommitAdmissionAsync(AccessTransaction tx, AdmissionCommit commit)
    {
        var quote = commit.Quote; Require(quote.Quantity is > 0 and <= 1000);
        var slot = await tx.ByIdAsync<SlotRow>("SlotId", Id(quote.SlotId)); Require(slot is not null, ResultCode.SlotUnavailable);
        var product = await tx.ByIdAsync<ProductRow>("ProductId", slot!.ProductId); Require(product is { Approved: 1 }, ResultCode.SlotUnavailable);
        var unitPrice = await OfferPriceAsync(tx, slot);
        var view = await SlotSnapshotAsync(tx, slot);
        var diagnosticLease = await tx.ByIdAsync<OperationRow>("OperationKey", "emulator-lease:" + slot.BoardId);
        Require(diagnosticLease is null || Time.Parse(diagnosticLease.ResultId) <= _clock.UtcNow, ResultCode.Busy);
        Require(view.Enabled && !view.HasUnknown && !view.Busy, ResultCode.SlotUnavailable);
        Require(quote.Quantity <= slot.OnHand - view.Held && (slot.Kind == 0 || quote.Quantity == 1), ResultCode.InsufficientStock);
        var total = checked(unitPrice * quote.Quantity);
        Require(quote.ProductId == GuidOf(slot.ProductId) && quote.ExemplarId == (string.IsNullOrEmpty(slot.ExemplarId) ? null : GuidOf(slot.ExemplarId))
            && quote.UnitPriceCredits == unitPrice && quote.TotalCredits == total && quote.SlotRevision == slot.Revision && quote.ProductRevision == product.Revision, ResultCode.QuoteChanged);
        Require((await WalletAsync(tx, Id(commit.UserId))).AvailableCredits >= total, ResultCode.InsufficientCredit);
        var row = new PurchaseRow { PurchaseId = Id(commit.PurchaseId), UserId = Id(commit.UserId), SlotId = slot.SlotId,
            OperationId = Id(commit.Context.OperationId), RequestHash = commit.RequestHash, RequestedQuantity = quote.Quantity, UnitPrice = quote.UnitPriceCredits,
            ProductId = slot.ProductId, ExemplarId = slot.ExemplarId, QuoteId = Id(quote.QuoteId), SlotRevision = quote.SlotRevision, ProductRevision = quote.ProductRevision,
            CreatedUtc = Time.Format(commit.CreatedUtc), UpdatedUtc = Time.Format(commit.CreatedUtc), State = (int)PurchaseState.Reserved };
        await tx.InsertAsync(row); await tx.InsertAsync(new SlotClaimRow { SlotId = slot.SlotId, PurchaseId = row.PurchaseId });
        for (var index = 1; index <= quote.Quantity; index++)
        {
            var unit = new UnitRow { UnitId = Id(Guid.NewGuid()), PurchaseId = row.PurchaseId, UnitIndex = index, State = (int)UnitState.Reserved, UnitPrice = quote.UnitPriceCredits };
            await tx.InsertAsync(unit);
            await tx.InsertAsync(new HoldRow { UnitId = unit.UnitId, UserId = row.UserId, SlotId = slot.SlotId, Credits = quote.UnitPriceCredits, Quantity = 1, Status = 0 });
        }
        var revision = slot.Revision; slot.Revision++; await tx.UpdateVersionedAsync(slot, "SlotId", revision);
        await RememberAsync(tx, "purchase:" + Id(commit.Context.OperationId), commit.RequestHash, row.PurchaseId, "Purchase");
        tx.Reason = commit.Context.Reason; TouchPurchase(tx, row, "PurchaseReserved");
    }

    private static void TouchPurchase(AccessTransaction tx, PurchaseRow purchase, string eventType)
    {
        tx.Touch("purchase", purchase.PurchaseId, eventType); tx.Touch("wallet", purchase.UserId, eventType); tx.Touch("slot", purchase.SlotId, eventType);
    }

    private async Task RunPurchaseAsync(Guid purchaseId)
    {
        var purchase = await _store.ReadAsync(tx => tx.ByIdAsync<PurchaseRow>("PurchaseId", Id(purchaseId)));
        var slot = await _store.ReadAsync(tx => tx.ByIdAsync<SlotRow>("SlotId", purchase!.SlotId));
        IndicatorFailureCause? indicatorFailure=null;
        var gate = _boardGates.GetOrAdd(slot!.BoardId, _ => new SemaphoreSlim(1, 1)); await gate.WaitAsync();
        try
        {
            var units = await _store.ReadAsync(tx => tx.QueryAsync<UnitRow>("SELECT * FROM [UnitRow] WHERE [PurchaseId]=@p1 ORDER BY [UnitIndex]", Id(purchaseId)));
            foreach (var unit in units)
            {
                if (_shutdown.IsCancellationRequested) { await ReleaseReservedAsync(purchase!); break; }
                if (unit.State != (int)UnitState.Reserved) continue;
                DispatchWorkItem work;
                try
                {
                    work = await _store.WriteAsync("MarkDispatch", GuidOf(purchase!.OperationId), _clock.UtcNow, async tx =>
                    {
                        var current = await tx.ByIdAsync<UnitRow>("UnitId", unit.UnitId); Require(current?.State == (int)UnitState.Reserved, ResultCode.Busy);
                        var currentSlot = (await tx.ByIdAsync<SlotRow>("SlotId", purchase.SlotId))!;
                        Require(currentSlot.Enabled == 1 && currentSlot.PendingDisable == 0, ResultCode.SlotUnavailable);
                        var duration = currentSlot.Kind == 0 ? DispensingTiming.SpringMs : DispensingTiming.LockerMs;
                        var commit = new DispatchCommit(GuidOf(unit.UnitId), Guid.NewGuid(), currentSlot.BoardId, currentSlot.Address, duration,
                            currentSlot.Kind == 0 ? "PCB-A/ASCII-1.1" : "PCB-B/1", _clock.UtcNow);
                        var attempt = new AttemptRow { AttemptId = Id(commit.AttemptId), UnitId = unit.UnitId, BoardId = commit.BoardId, Address = commit.Address,
                            DurationMs = commit.DurationMs, ProfileVersion = commit.ProfileVersion, StartedUtc = Time.Format(commit.StartedUtc), Outcome = -1 };
                        await tx.InsertAsync(attempt);
                        AccessTransaction.RequireAffected(await tx.ExecuteAsync("UPDATE [UnitRow] SET [State]=@p1,[AttemptId]=@p2 WHERE [UnitId]=@p3 AND [State]=@p4", (int)UnitState.DispatchStarted, attempt.AttemptId, unit.UnitId, (int)UnitState.Reserved));
                        var revision = currentSlot.Revision; currentSlot.Revision++; currentSlot.LastDurationMs = duration; currentSlot.BusyUntilUtc = Time.Format(_clock.UtcNow.AddMilliseconds(duration));
                        await tx.UpdateVersionedAsync(currentSlot, "SlotId", revision); await UpdatePurchaseStateAsync(tx, purchase.PurchaseId); TouchPurchase(tx, purchase, "UnitDispatchStarted");
                        return new DispatchWorkItem(commit.UnitId, commit.AttemptId, commit.BoardId, commit.Address, commit.DurationMs, commit.ProfileVersion);
                    });
                }
                catch (BusinessFailure) { await ReleaseReservedAsync(purchase!); break; }
                catch (LocalStoreException) { break; }
                ActuationEvidence evidence;
                using var attemptDeadline=CancellationTokenSource.CreateLinkedTokenSource(_shutdown.Token);attemptDeadline.CancelAfter(CommandTimeout);
                try { evidence = await _board.ActuateOnceAsync(work, attemptDeadline.Token).WaitAsync(CommandTimeout, _shutdown.Token); }
                catch(Exception exception) { evidence = new ActuationEvidence(HardwareOutcome.Unknown, work.AttemptId, _clock.UtcNow, [], exception is TimeoutException or OperationCanceledException?"ResponseDeadlineElapsed":"TransportException"); }
                finally{attemptDeadline.Cancel();}
                var acknowledgedAt = _clock.Timestamp;
                var outcome = ValidateAdapterEvidence(work, evidence);
                try
                {
                    var settledRevision=await _store.WriteAsync("Disposition", GuidOf(purchase!.OperationId), _clock.UtcNow, async tx =>
                    {
                        var commit = new DispositionCommit(work.UnitId, work.AttemptId, outcome, evidence.ObservedUtc,
                            Hashing.Text(JsonSerializer.Serialize(evidence.Evidence)), SafeReason(evidence.ReasonCode));
                        await ApplyDispositionAsync(tx, commit, false);return checked((long)(await tx.ByIdAsync<SlotRow>("SlotId",purchase.SlotId))!.Revision);
                    });
                    if(outcome==HardwareOutcome.NoEffectProven&&HardwareDiagnostics.Classify(evidence.ReasonCode)==DiagnosticSeverity.ConfirmedError)indicatorFailure=new(GuidOf(purchase.SlotId),settledRevision,work.AttemptId,evidence.ObservedUtc);
                    if (outcome != HardwareOutcome.Accepted) { await ReleaseReservedAsync(purchase!); break; }
                    var remaining = TimeSpan.FromMilliseconds(work.DurationMs) - _clock.GetElapsed(acknowledgedAt);
                    if (remaining > TimeSpan.Zero) await _clock.DelayAsync(remaining, _shutdown.Token);
                }
                catch (OperationCanceledException) when (_shutdown.IsCancellationRequested) { await ReleaseReservedAsync(purchase!); break; }
                catch (LocalStoreException) { break; }
            }
            if (!_store.IsDegraded) await FinishSlotAsync(purchase!);
        }
        finally { gate.Release(); }
        if(indicatorFailure is not null)await SignalRecordedFailureAsync(indicatorFailure);
    }

    private static HardwareOutcome ValidateAdapterEvidence(DispatchWorkItem work, ActuationEvidence evidence)
    {
        if (evidence.AttemptId != work.AttemptId) return HardwareOutcome.Unknown;
        if (evidence.Outcome == HardwareOutcome.Unknown) return HardwareOutcome.Unknown;
        var permitted = evidence.Outcome == HardwareOutcome.Accepted ? new[] { "AcceptedResponse", "SubstituteAck" } : new[] { "NoSendProof", "RejectedNoEffect" };
        return evidence.Evidence.Any(item => permitted.Contains(item.Kind) && item.Reference.Contains(Id(work.AttemptId), StringComparison.OrdinalIgnoreCase)
            && item.Sha256.Length == 64 && item.Sha256.All(Uri.IsHexDigit)) ? evidence.Outcome : HardwareOutcome.Unknown;
    }
    private static string SafeReason(string reason) => reason.Length is > 0 and <= 64 && reason.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_') ? reason : "AdapterOutcome";

    private async Task ApplyDispositionAsync(AccessTransaction tx, DispositionCommit commit, bool manual)
    {
        var unit = (await tx.ByIdAsync<UnitRow>("UnitId", Id(commit.UnitId)))!;
        Require(unit.AttemptId == Id(commit.AttemptId) && unit.State == (int)(manual ? UnitState.Unknown : UnitState.DispatchStarted), ResultCode.AlreadyResolved);
        var purchase = (await tx.ByIdAsync<PurchaseRow>("PurchaseId", unit.PurchaseId))!;
        var slot = (await tx.ByIdAsync<SlotRow>("SlotId", purchase.SlotId))!;
        var hold = (await tx.ByIdAsync<HoldRow>("UnitId", unit.UnitId))!; Require(hold.Status == 0);
        if (!manual)
        {
            var attempt = (await tx.ByIdAsync<AttemptRow>("AttemptId", unit.AttemptId))!;
            attempt.Outcome = (int)commit.Outcome; attempt.EvidenceDigest = commit.EvidenceDigest; attempt.ReasonCode = commit.ReasonCode; attempt.ObservedUtc = Time.Format(commit.ObservedUtc);
            await tx.UpdateAsync(attempt, "AttemptId");
            var deadline = commit.ObservedUtc.AddMilliseconds(attempt.DurationMs);
            if (slot.BusyUntilUtc.Length == 0 || Time.Parse(slot.BusyUntilUtc) < deadline) slot.BusyUntilUtc = Time.Format(deadline);
        }
        if (commit.Outcome == HardwareOutcome.Accepted)
        {
            Require(slot.OnHand >= 1 && hold.Credits == unit.UnitPrice && hold.Quantity == 1);
            unit.State = (int)UnitState.Fulfilled; hold.Status = 1; slot.OnHand--;
            var effect = purchase.PurchaseId + ":" + unit.UnitIndex;
            await tx.InsertAsync(new LedgerRow { EntryId = Id(Guid.NewGuid()), UserId = purchase.UserId, Amount = -unit.UnitPrice, Kind = "Charge", EffectKey = "charge:" + effect,
                ActorId = tx.ActorId == Guid.Empty ? purchase.UserId : Id(tx.ActorId), Reason = manual ? tx.Reason : "Established simulated fulfillment", OperationId = purchase.OperationId, UnitId = unit.UnitId, PostedUtc = Time.Format(_clock.UtcNow) });
            await tx.InsertAsync(new MovementRow { MovementId = Id(Guid.NewGuid()), SlotId = slot.SlotId, ProductId = purchase.ProductId, ExemplarId = purchase.ExemplarId,
                Delta = -1, EffectKey = "dispense:" + effect, ActorId = tx.ActorId == Guid.Empty ? purchase.UserId : Id(tx.ActorId), Reason = manual ? tx.Reason : "Established simulated fulfillment",
                OperationId = purchase.OperationId, UnitId = unit.UnitId, OccurredUtc = Time.Format(_clock.UtcNow) });
            if (slot.Kind == 1) { AccessTransaction.RequireAffected(await tx.ExecuteAsync("DELETE FROM [PlacementRow] WHERE [SlotId]=@p1 AND [ExemplarId]=@p2", slot.SlotId, purchase.ExemplarId)); slot.ExemplarId = ""; }
        }
        else if (commit.Outcome == HardwareOutcome.NoEffectProven) { unit.State = (int)UnitState.FailedNoEffect; hold.Status = 2; }
        else unit.State = (int)UnitState.Unknown;
        await tx.UpdateAsync(unit, "UnitId"); await tx.UpdateAsync(hold, "UnitId");
        var revision = slot.Revision; slot.Revision++; await tx.UpdateVersionedAsync(slot, "SlotId", revision);
        await UpdatePurchaseStateAsync(tx, purchase.PurchaseId); TouchPurchase(tx, purchase, manual ? "UnitResolved" : commit.Outcome == HardwareOutcome.Accepted ? "UnitFulfilled" : commit.Outcome == HardwareOutcome.NoEffectProven ? "UnitFailedNoEffect" : "UnitUnknown");
    }

    private async Task ReleaseReservedAsync(PurchaseRow purchase)
    {
        await _store.WriteAsync("ReleaseUnattempted", GuidOf(purchase.OperationId), _clock.UtcNow, async tx =>
        {
            var units = await tx.QueryAsync<UnitRow>("SELECT * FROM [UnitRow] WHERE [PurchaseId]=@p1 AND [State]=@p2", purchase.PurchaseId, (int)UnitState.Reserved);
            foreach (var unit in units)
            {
                unit.State = (int)UnitState.ReleasedUnattempted; await tx.UpdateAsync(unit, "UnitId");
                var hold = (await tx.ByIdAsync<HoldRow>("UnitId", unit.UnitId))!; Require(hold.Status == 0); hold.Status = 2; await tx.UpdateAsync(hold, "UnitId");
            }
            if (units.Count > 0) { await UpdatePurchaseStateAsync(tx, purchase.PurchaseId); TouchPurchase(tx, purchase, "UnitReleasedUnattempted"); }
            return true;
        });
    }
    private async Task FinishSlotAsync(PurchaseRow purchase)
    {
        await _store.WriteAsync("FinishCycle", GuidOf(purchase.OperationId), _clock.UtcNow, async tx =>
        {
            var active = await tx.QueryAsync<HoldRow>("SELECT * FROM [HoldRow] WHERE [SlotId]=@p1 AND [Status]=0", purchase.SlotId);
            if (active.Count == 0)
            {
                await tx.ExecuteAsync("DELETE FROM [SlotClaimRow] WHERE [SlotId]=@p1 AND [PurchaseId]=@p2", purchase.SlotId, purchase.PurchaseId);
                var slot = (await tx.ByIdAsync<SlotRow>("SlotId", purchase.SlotId))!;
                if (!IsCycleBusy(slot))
                {
                    var revision = slot.Revision; slot.Revision++; slot.BusyUntilUtc = "";
                    if (slot.PendingDisable == 1) { slot.Enabled = 0; slot.PendingDisable = 0; }
                    await tx.UpdateVersionedAsync(slot, "SlotId", revision); tx.Touch("slot", slot.SlotId, "CycleCompleted");
                }
            }
            return true;
        });
    }
    private async Task UpdatePurchaseStateAsync(AccessTransaction tx, string purchaseId)
    {
        var purchase = (await tx.ByIdAsync<PurchaseRow>("PurchaseId", purchaseId))!;
        var units = await tx.QueryAsync<UnitRow>("SELECT * FROM [UnitRow] WHERE [PurchaseId]=@p1", purchaseId);
        purchase.State = (int)(units.Any(unit => unit.State == (int)UnitState.Unknown) ? PurchaseState.RequiresAttention
            : units.Any(unit => unit.State is (int)UnitState.Reserved or (int)UnitState.DispatchStarted) ? PurchaseState.InProgress
            : units.All(unit => unit.State == (int)UnitState.Fulfilled) ? PurchaseState.Fulfilled
            : units.Any(unit => unit.State == (int)UnitState.Fulfilled) ? PurchaseState.PartiallyFulfilled
            : units.All(unit => unit.State == (int)UnitState.ReleasedUnattempted) ? PurchaseState.Cancelled : PurchaseState.Failed);
        purchase.UpdatedUtc = Time.Format(_clock.UtcNow); await tx.UpdateAsync(purchase, "PurchaseId");
    }
    private static async Task<PurchaseSnapshot> PurchaseSnapshotAsync(AccessTransaction tx, string purchaseId)
    {
        var row = (await tx.ByIdAsync<PurchaseRow>("PurchaseId", purchaseId))!;
        var units = await tx.QueryAsync<UnitRow>("SELECT * FROM [UnitRow] WHERE [PurchaseId]=@p1 ORDER BY [UnitIndex]", purchaseId);
        var held = 0L;var snapshots=new List<UnitSnapshot>();
        foreach (var unit in units) { var hold = (await tx.ByIdAsync<HoldRow>("UnitId", unit.UnitId))!; if (hold.Status == 0) held = checked(held + (long)hold.Credits);var attempt=string.IsNullOrEmpty(unit.AttemptId)?null:await tx.ByIdAsync<AttemptRow>("AttemptId",unit.AttemptId);snapshots.Add(new UnitSnapshot(GuidOf(unit.UnitId),unit.UnitIndex,string.IsNullOrEmpty(unit.AttemptId)?null:GuidOf(unit.AttemptId),(UnitState)unit.State,checked((long)unit.UnitPrice)){HardwareReasonCode=attempt?.ReasonCode}); }
        return new PurchaseSnapshot(GuidOf(row.PurchaseId), GuidOf(row.UserId), GuidOf(row.SlotId), row.RequestedQuantity, (PurchaseState)row.State,
            snapshots.AsReadOnly())
        { CreatedUtc = Time.Parse(row.CreatedUtc), UpdatedUtc = Time.Parse(row.UpdatedUtc), AuthorizedTotalCredits = checked((long)row.UnitPrice * row.RequestedQuantity),
            PostedTotalCredits = checked((long)units.Where(unit => unit.State == (int)UnitState.Fulfilled).Sum(unit => unit.UnitPrice)), HeldTotalCredits = held };
    }
    public async Task<IReadOnlyList<PurchaseSnapshot>> GetOwnHistoryAsync(Guid sessionId, CancellationToken cancellationToken = default)
        => await _store.ReadAsync<IReadOnlyList<PurchaseSnapshot>>(async tx =>
        {
            var account = await AuthorizeAsync(tx, sessionId); var list = new List<PurchaseSnapshot>();
            foreach (var purchase in await tx.QueryAsync<PurchaseRow>("SELECT * FROM [PurchaseRow] WHERE [UserId]=@p1 ORDER BY [CreatedUtc]", account.UserId)) list.Add(await PurchaseSnapshotAsync(tx, purchase.PurchaseId));
            return list.AsReadOnly();
        }, cancellationToken);
    public async Task<IReadOnlyList<PurchaseSnapshot>> GetUnknownAsync(Guid sessionId, CancellationToken cancellationToken = default)
        => await _store.ReadAsync<IReadOnlyList<PurchaseSnapshot>>(async tx =>
        {
            await AuthorizeAsync(tx, sessionId, Role.Operator); var list = new List<PurchaseSnapshot>();
            foreach (var purchase in await tx.QueryAsync<PurchaseRow>("SELECT * FROM [PurchaseRow] WHERE [State]=@p1", (int)PurchaseState.RequiresAttention)) list.Add(await PurchaseSnapshotAsync(tx, purchase.PurchaseId));
            return list.AsReadOnly();
        }, cancellationToken);

    public async Task RecoverAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.CompareExchange(ref _recoveryState, 1, 0) != 0)
            throw new InvalidOperationException("Recovery is permitted once before operational admission on a fresh service instance.");
        _sessions.Clear();
        var commit=new RecoveryCommit(_clock.UtcNow);
        try { await _store.WriteAsync("Recover", Guid.NewGuid(), commit.RecoveredUtc, async tx =>
        {
            await ValidateDurableStateAsync(tx);
            foreach (var purchase in await tx.AllAsync<PurchaseRow>())
            {
                var changed = false;
                foreach (var unit in await tx.QueryAsync<UnitRow>("SELECT * FROM [UnitRow] WHERE [PurchaseId]=@p1", purchase.PurchaseId))
                {
                    if (unit.State == (int)UnitState.DispatchStarted) { unit.State = (int)UnitState.Unknown; changed = true; await tx.UpdateAsync(unit, "UnitId"); }
                    else if (unit.State == (int)UnitState.Reserved)
                    {
                        unit.State = (int)UnitState.ReleasedUnattempted; changed = true; await tx.UpdateAsync(unit, "UnitId");
                        var hold = (await tx.ByIdAsync<HoldRow>("UnitId", unit.UnitId))!; Require(hold.Status == 0); hold.Status = 2; await tx.UpdateAsync(hold, "UnitId");
                    }
                }
                if (changed) { await UpdatePurchaseStateAsync(tx, purchase.PurchaseId); TouchPurchase(tx, purchase, "RecoveryRecorded"); }
                var active = await tx.QueryAsync<HoldRow>("SELECT * FROM [HoldRow] WHERE [SlotId]=@p1 AND [Status]=0", purchase.SlotId);
                if (active.Count == 0) await tx.ExecuteAsync("DELETE FROM [SlotClaimRow] WHERE [SlotId]=@p1 AND [PurchaseId]=@p2", purchase.SlotId, purchase.PurchaseId);
            }
            foreach (var slot in await tx.AllAsync<SlotRow>())
            {
                if (slot.LastDurationMs <= 0 || slot.BusyUntilUtc.Length == 0) continue;
                var revision = slot.Revision; slot.Revision++; slot.BusyUntilUtc = Time.Format(_clock.UtcNow.AddMilliseconds(slot.LastDurationMs));
                await tx.UpdateVersionedAsync(slot, "SlotId", revision); tx.Touch("slot", slot.SlotId, "ConservativeReuseDeadline");
            }
            return true;
        }, cancellationToken); Volatile.Write(ref _recoveryState, 2); }
        catch { Volatile.Write(ref _recoveryState, 0); throw; }
    }

    public Task<Result<EvidenceReference>> RecordWitnessAsync(CommandContext context, WitnessRequest witness, CancellationToken cancellationToken = default)
        => ResultAsync(() => _store.WriteAsync("RecordWitness", context.OperationId, _clock.UtcNow, async tx =>
        {
            var actor = await AuthorizeAsync(tx, context.SessionId, Role.Operator); ValidateContext(context);
            var attempt = await tx.ByIdAsync<AttemptRow>("AttemptId", Id(witness.AttemptId)); Require(attempt is not null);
            Require(new[] { "OpeningObserved", "RotationObserved", "OpeningFailed", "NoRotation", "NoSend", "ContentsPresent" }.Contains(witness.EventKind)
                && witness.Summary.Length is > 0 and <= 1000 && witness.ObservedUtc >= Time.Parse(attempt!.StartedUtc) && witness.ObservedUtc <= _clock.UtcNow.AddSeconds(30), ResultCode.InsufficientEvidence);
            var hash = WitnessHash(witness.AttemptId,witness.EventKind,Time.Format(witness.ObservedUtc),witness.Summary,actor.UserId,actor.Role);
            var replay = await OperationAsync(tx, "evidence:" + Id(context.OperationId), hash);
            if (replay is not null) { var previous = (await tx.ByIdAsync<EvidenceRow>("EvidenceId", replay.ResultId))!; return new EvidenceReference("OperatorWitness", previous.Reference, previous.Hash, "Persisted contractual-event witness"); }
            var id = Guid.NewGuid(); var row = new EvidenceRow { EvidenceId = Id(id), AttemptId = Id(witness.AttemptId), EventKind = witness.EventKind,
                WitnessId = actor.UserId, WitnessRole=actor.Role, ObservedUtc = Time.Format(witness.ObservedUtc), Summary = witness.Summary, Reference = "evidence:" + Id(id), Hash = hash };
            await tx.InsertAsync(row); await RememberAsync(tx, "evidence:" + Id(context.OperationId), hash, row.EvidenceId, "Evidence");
            tx.Reason = context.Reason; tx.Touch("audit", row.EvidenceId, "EvidenceRecorded"); return new EvidenceReference("OperatorWitness", row.Reference, row.Hash, "Persisted contractual-event witness");
        }, cancellationToken));

    public Task<Result<ResolutionSnapshot>> ResolveAsync(CommandContext context, ResolutionRequest request, CancellationToken cancellationToken = default)
        => ResultAsync(() => _store.WriteAsync("Resolve", context.OperationId, _clock.UtcNow, async tx =>
        {
            var actor = await AuthorizeAsync(tx, context.SessionId, Role.Operator); ValidateContext(context);
            Require(Enum.IsDefined(request.Outcome), ResultCode.Validation);
            Require(request.Evidence is { Count: > 0 and <= 10 }, ResultCode.InsufficientEvidence);
            var hash = Hashing.Text(JsonSerializer.Serialize(new { Actor = actor.UserId, request.AttemptId, request.Outcome, Evidence = request.Evidence.OrderBy(item => item.Reference).ToArray(), Reason = context.Reason.Trim() }));
            var replay = await OperationAsync(tx, "resolve:" + Id(context.OperationId), hash);
            if (replay is not null) return ResolutionSnapshotOf((await tx.ByIdAsync<ResolutionRow>("ResolutionId", replay.ResultId))!);
            var existing = await tx.ByIdAsync<ResolutionRow>("AttemptId", Id(request.AttemptId));
            if (existing is not null) { Require(existing.RequestHash == hash, ResultCode.AlreadyResolved); return ResolutionSnapshotOf(existing); }
            var attempt = await tx.ByIdAsync<AttemptRow>("AttemptId", Id(request.AttemptId)); Require(attempt is not null, ResultCode.InsufficientEvidence);
            var unit = (await tx.ByIdAsync<UnitRow>("UnitId", attempt!.UnitId))!; Require(unit.State == (int)UnitState.Unknown, ResultCode.AlreadyResolved);
            var purchase = (await tx.ByIdAsync<PurchaseRow>("PurchaseId", unit.PurchaseId))!;
            var slot = (await tx.ByIdAsync<SlotRow>("SlotId", purchase.SlotId))!;
            var documents=await tx.QueryAsync<EvidenceRow>("SELECT * FROM [EvidenceRow] WHERE [AttemptId]=@p1",attempt.AttemptId);
            var positive=slot.Kind==0?"RotationObserved":"OpeningObserved";var negative=slot.Kind==0?"NoRotation":"OpeningFailed";
            Require(!(documents.Any(document=>document.EventKind==positive)&&documents.Any(document=>document.EventKind==negative||document.EventKind=="NoSend")),ResultCode.InsufficientEvidence);
            var adequate = false;
            foreach (var reference in request.Evidence)
            {
                Require(reference.Kind == "OperatorWitness" && reference.Reference.StartsWith("evidence:", StringComparison.Ordinal) && reference.Sha256.Length == 64 && reference.Sha256.All(Uri.IsHexDigit), ResultCode.InsufficientEvidence);
                var document = await tx.ByIdAsync<EvidenceRow>("Reference", reference.Reference);
                Require(document is not null && document.AttemptId == attempt.AttemptId && document.Hash == reference.Sha256 && document.WitnessRole is >=1 and <=3
                    && document.Hash==WitnessHash(GuidOf(document.AttemptId),document.EventKind,document.ObservedUtc,document.Summary,document.WitnessId,document.WitnessRole), ResultCode.InsufficientEvidence);
                var supported = request.Outcome == ResolutionOutcome.Fulfilled
                    ? document!.EventKind == (slot.Kind == 0 ? "RotationObserved" : "OpeningObserved")
                    : document!.EventKind == "NoSend" || document.EventKind == (slot.Kind == 0 ? "NoRotation" : "OpeningFailed");
                Require(supported, ResultCode.InsufficientEvidence); adequate = true;
            }
            Require(adequate, ResultCode.InsufficientEvidence);
            var digest = Hashing.Text(string.Join('|', request.Evidence.OrderBy(item => item.Reference).Select(item => item.Sha256)));
            var commit=new ResolutionCommit(context,GuidOf(actor.UserId),(Role)actor.Role,request,hash,Guid.NewGuid(),_clock.UtcNow);
            var row = new ResolutionRow { ResolutionId = Id(commit.ResolutionId), AttemptId = attempt.AttemptId, Outcome = (int)request.Outcome,
                ActorId = actor.UserId, ActorRole=(int)commit.ActorRole, Reason = context.Reason.Trim(), EvidenceDigest = digest, RequestHash = hash, OperationId = Id(context.OperationId), ResolvedUtc = Time.Format(_clock.UtcNow) };
            await tx.InsertAsync(row); tx.Reason = context.Reason.Trim();
            await ApplyDispositionAsync(tx, new DispositionCommit(GuidOf(unit.UnitId), request.AttemptId,
                request.Outcome == ResolutionOutcome.Fulfilled ? HardwareOutcome.Accepted : HardwareOutcome.NoEffectProven, _clock.UtcNow, digest, "ManualResolution"), true);
            await RememberAsync(tx, "resolve:" + Id(context.OperationId), hash, row.ResolutionId, "Resolve");
            if (!(await tx.QueryAsync<HoldRow>("SELECT * FROM [HoldRow] WHERE [SlotId]=@p1 AND [Status]=0", slot.SlotId)).Any())
                await tx.ExecuteAsync("DELETE FROM [SlotClaimRow] WHERE [SlotId]=@p1 AND [PurchaseId]=@p2", slot.SlotId, purchase.PurchaseId);
            return ResolutionSnapshotOf(row);
        }, cancellationToken));
    private static ResolutionSnapshot ResolutionSnapshotOf(ResolutionRow row) => new(GuidOf(row.ResolutionId), GuidOf(row.AttemptId), (ResolutionOutcome)row.Outcome,
        GuidOf(row.ActorId), row.Reason, Time.Parse(row.ResolvedUtc));
    private static string WitnessHash(Guid attempt,string eventKind,string observed,string summary,string actor,int role)
        =>Hashing.Text(JsonSerializer.Serialize(new{AttemptId=attempt,EventKind=eventKind,ObservedUtc=observed,Summary=summary,Actor=actor,ActorRole=role}));
}
