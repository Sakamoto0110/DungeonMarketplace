using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, Task> _diagnosticWorkers = new();
    private long _diagnosticPhaseUntilTicks;

    /// <summary>Verified-emulator lights only, including stocked or unmapped physical addresses.
    /// Never calls the withdrawal adapter or changes inventory/financial effects.</summary>
    public async Task<Result<EmulatorDiagnosticSnapshot>> DiagnoseEmulatorAsync(CommandContext context, IReadOnlyList<EmulatorDiagnosticTarget> targets, Action<EmulatorDiagnosticPulse>? progress = null, CancellationToken stop = default)
    {
        lock (_lifecycle) { if (_closing) return new(ResultCode.LocalStoreUnavailable, null); Interlocked.Increment(ref _activeAdmissions); }
        var gates = new List<SemaphoreSlim>();
        try
        {
            var selected = targets.ToArray();
            var check = await ResultAsync(() => _store.ReadAsync(async tx =>
            {
                var actor = await AuthorizeAsync(tx, context.SessionId, Role.Superuser); ValidateContext(context);
                Require(selected.Length is > 0 and <= 41 && selected.Distinct().Count() == selected.Length);
                Require(selected.All(item => Enum.IsDefined(item.Kind) && item.Address >= 0 && item.Address < (item.Kind == DispensingKind.Spring ? 16 : 25)));
                var hash = Hashing.Text(JsonSerializer.Serialize(new { Actor = actor.UserId, Targets = selected, context.Reason }));
                Require(await OperationAsync(tx, "emulator-diagnostic:" + Id(context.OperationId), hash) is null, ResultCode.AlreadyResolved);
                return hash;
            }, stop));
            if (check.Code != ResultCode.Succeeded) return new(check.Code, null);
            if (_board is not IEmulatorDiagnosticAdapter { IsVerifiedEmulator: true } adapter) return new(ResultCode.UnsupportedConfiguration, null);
            var boards = selected.Select(item => item.BoardId).Distinct().OrderBy(item => item, StringComparer.Ordinal).ToArray();
            foreach (var board in boards)
            {
                var gate = _boardGates.GetOrAdd(board, _ => new SemaphoreSlim(1, 1));
                if (!await gate.WaitAsync(0, stop)) return new(ResultCode.Busy, null);
                gates.Add(gate); if (!adapter.CanDiagnose(board)) return new(ResultCode.SlotUnavailable, null);
            }
            var deadline = _clock.UtcNow.AddSeconds(30);
            var admitted = await ResultAsync(() => _store.WriteAsync("EmulatorDiagnosticAdmission", context.OperationId, _clock.UtcNow, async tx =>
            {
                await AuthorizeAsync(tx, context.SessionId, Role.Superuser); ValidateContext(context);
                Require(await OperationAsync(tx, "emulator-diagnostic:" + Id(context.OperationId), check.Value!) is null, ResultCode.AlreadyResolved);
                var rows = (await tx.AllAsync<SlotRow>()).Where(row => boards.Contains(row.BoardId)).ToArray();
                foreach (var board in boards)
                {
                    Require(rows.Any(row => row.BoardId == board), ResultCode.UnsupportedConfiguration);
                    var lease = await tx.ByIdAsync<OperationRow>("OperationKey", "emulator-lease:" + board);
                    Require(lease is null || Time.Parse(lease.ResultId) <= _clock.UtcNow, ResultCode.Busy);
                    foreach (var slot in rows.Where(row => row.BoardId == board))
                    { var view = await SlotSnapshotAsync(tx, slot); Require(!view.Busy && view.Held == 0 && !view.HasUnknown, ResultCode.Busy); }
                    await SetDiagnosticLeaseAsync(tx, board, context.OperationId, deadline.AddMilliseconds(DispensingTiming.LockerMs));
                }
                foreach (var slot in rows)
                { var revision = slot.Revision; slot.Revision++; slot.BusyUntilUtc = Time.Format(deadline.AddMilliseconds(DispensingTiming.LockerMs)); await tx.UpdateVersionedAsync(slot, "SlotId", revision); tx.Touch("slot", slot.SlotId, "EmulatorDiagnosticBusy"); }
                await RememberAsync(tx, "emulator-diagnostic:" + Id(context.OperationId), check.Value!, Id(context.OperationId), "EmulatorDiagnosticConsumed");
                tx.Reason = context.Reason + " | Emulator-only green lights; target count=" + selected.Length;
                tx.Touch("audit", Id(context.OperationId), "EmulatorDiagnosticConsumed"); return true;
            }, stop));
            if (admitted.Code != ResultCode.Succeeded) return new(admitted.Code, null);
            var ownedGates = gates.ToArray(); gates.Clear();
            var worker = RunEmulatorDiagnosticAsync(adapter, context, selected, boards, deadline, ownedGates, progress, stop);
            _diagnosticWorkers[context.OperationId] = worker;
            _ = worker.ContinueWith(completed => { _ = completed.Exception; _diagnosticWorkers.TryRemove(context.OperationId, out _); }, TaskScheduler.Default);
            return await worker;
        }
        finally { foreach (var gate in gates) gate.Release(); Interlocked.Decrement(ref _activeAdmissions); }
    }
    private async Task<Result<EmulatorDiagnosticSnapshot>> RunEmulatorDiagnosticAsync(IEmulatorDiagnosticAdapter adapter, CommandContext context, EmulatorDiagnosticTarget[] selected, string[] boards, DateTimeOffset deadline, SemaphoreSlim[] gates, Action<EmulatorDiagnosticPulse>? progress, CancellationToken stop)
    {
        var pulses = new List<EmulatorDiagnosticPulse>(); var busyUntil = _clock.UtcNow; var authorityCode = ResultCode.Succeeded;
        try
        {
            foreach (var target in selected)
            {
                if (stop.IsCancellationRequested || _shutdown.IsCancellationRequested || _clock.UtcNow >= deadline) break;
                var pulseId = Guid.NewGuid();
                var permission = await ResultAsync(() => _store.WriteAsync("EmulatorDiagnosticPulseStarted", pulseId, _clock.UtcNow, async tx => { await AuthorizeAsync(tx, context.SessionId, Role.Superuser); tx.Reason = "Emulator-only " + target.Label + " duration=" + target.DurationMs + " batch=" + context.OperationId; tx.Touch("audit", Id(pulseId), "EmulatorDiagnosticPulseStarted"); return true; }, CancellationToken.None));
                if (permission.Code != ResultCode.Succeeded) { authorityCode = permission.Code; break; }
                if (stop.IsCancellationRequested || _shutdown.IsCancellationRequested || _clock.UtcNow >= deadline) break;
                // Cancellation suppresses future commands. Once a write starts, finish its
                // bounded ACK read instead of cancelling transport and inventing a retry.
                using var wireBudget = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                EmulatorDiagnosticPulse pulse;
                using var stopBeforeSend = CancellationTokenSource.CreateLinkedTokenSource(stop, _shutdown.Token);
                try { pulse = await adapter.DiagnoseOnceAsync(new(context.OperationId, pulseId, target, deadline), stopBeforeSend.Token, wireBudget.Token); }
                catch (OperationCanceledException) when (stopBeforeSend.IsCancellationRequested) { pulse = new(pulseId, target, IndicatorDelivery.RefusedBeforeSend, _clock.UtcNow, "DiagnosticCancelledBeforeSend"); }
                catch { pulse = new(pulseId, target, IndicatorDelivery.Uncertain, _clock.UtcNow, "DiagnosticTransportFailure"); }
                if (pulse.PulseId != pulseId || pulse.Target != target) pulse = new(pulseId, target, IndicatorDelivery.Uncertain, _clock.UtcNow, "DiagnosticCorrelationFailure");
                pulses.Add(pulse);
                if (pulse.Delivery != IndicatorDelivery.RefusedBeforeSend && pulse.ObservedUtc.AddMilliseconds(target.DurationMs) > busyUntil)
                {
                    busyUntil = pulse.ObservedUtc.AddMilliseconds(target.DurationMs);
                    var previous = Interlocked.Read(ref _diagnosticPhaseUntilTicks);
                    while (busyUntil.UtcTicks > previous) { var observed = Interlocked.CompareExchange(ref _diagnosticPhaseUntilTicks, busyUntil.UtcTicks, previous); if (observed == previous) break; previous = observed; }
                }
                await _store.WriteAsync("EmulatorDiagnosticPulse", pulseId, _clock.UtcNow, tx => { tx.Reason = "Emulator-only " + target.Label + " " + pulse.Delivery + " duration=" + target.DurationMs + " batch=" + context.OperationId; tx.Touch("audit", Id(pulseId), "EmulatorDiagnosticPulseObserved"); return Task.FromResult(true); }, CancellationToken.None);
                try { progress?.Invoke(pulse); } catch { /* UI/evidence observers are passive. */ }
                if (pulse.Delivery != IndicatorDelivery.Accepted) break;
            }
            await _store.WriteAsync("EmulatorDiagnosticComplete", context.OperationId, _clock.UtcNow, async tx =>
            {
                foreach (var board in boards) await SetDiagnosticLeaseAsync(tx, board, context.OperationId, busyUntil);
                foreach (var row in (await tx.AllAsync<SlotRow>()).Where(row => boards.Contains(row.BoardId)))
                { var revision = row.Revision; row.Revision++; row.BusyUntilUtc = Time.Format(busyUntil); await tx.UpdateVersionedAsync(row, "SlotId", revision); tx.Touch("slot", row.SlotId, "EmulatorDiagnosticCompleted"); }
                tx.Reason = "Emulator-only diagnostic completed; requested=" + selected.Length + " observed=" + pulses.Count + " cancelled=" + (stop.IsCancellationRequested || _shutdown.IsCancellationRequested); tx.Touch("audit", Id(context.OperationId), "EmulatorDiagnosticCompleted"); return true;
            }, CancellationToken.None);
            var completion = stop.IsCancellationRequested || _shutdown.IsCancellationRequested ? EmulatorDiagnosticCompletion.Cancelled : pulses.Count == selected.Length && pulses.All(pulse => pulse.Delivery == IndicatorDelivery.Accepted) ? EmulatorDiagnosticCompletion.Completed : _clock.UtcNow >= deadline ? EmulatorDiagnosticCompletion.Expired : EmulatorDiagnosticCompletion.StoppedFailure;
            var code = authorityCode != ResultCode.Succeeded ? authorityCode : completion == EmulatorDiagnosticCompletion.Completed ? ResultCode.Succeeded : completion == EmulatorDiagnosticCompletion.Cancelled ? ResultCode.Cancelled : completion == EmulatorDiagnosticCompletion.Expired ? ResultCode.Expired : pulses.Any(pulse => pulse.Delivery == IndicatorDelivery.Uncertain) ? ResultCode.UnknownPhysicalOutcome : ResultCode.SlotUnavailable;
            return new(code, new(context.OperationId, Array.AsReadOnly(pulses.ToArray()), selected.Length, completion, busyUntil));
        }
        catch (LocalStoreException) { return new(ResultCode.LocalStoreUnavailable, new(context.OperationId, Array.AsReadOnly(pulses.ToArray()), selected.Length, EmulatorDiagnosticCompletion.StoppedFailure, busyUntil)); }
        finally { foreach (var gate in gates) gate.Release(); }
    }
    private static async Task SetDiagnosticLeaseAsync(AccessTransaction tx, string board, Guid operation, DateTimeOffset until)
    {
        var key = "emulator-lease:" + board; var row = await tx.ByIdAsync<OperationRow>("OperationKey", key);
        var added = row is null; row ??= new OperationRow { OperationKey = key };
        row.RequestHash = Id(operation); row.ResultId = Time.Format(until); row.Kind = "EmulatorDiagnosticBoardLease";
        if (added) await tx.InsertAsync(row); else await tx.UpdateAsync(row, "OperationKey");
    }
}
