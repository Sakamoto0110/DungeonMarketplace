using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;
using DungeonMarketplace.Persistence;

namespace DungeonMarketplace.Core.Data.Tests;

internal sealed class DiagnosticBoard(AcceleratedClock clock) : IBoardAdapter, IIndicatorSignalAdapter, IEmulatorDiagnosticAdapter
{
    internal bool Verified = true, Ready = true;
    internal IndicatorDelivery Delivery = IndicatorDelivery.Accepted;
    internal readonly List<EmulatorDiagnosticWork> Frames = [];
    internal int Withdrawals, Status;
    internal bool UnknownWithdrawal;
    internal Func<CancellationToken, Task>? AckBoundary;
    public bool IsVerifiedEmulator => Verified; // Explicit test substitute, not an actual emulator claim.
    public bool CanDiagnose(string boardId) => Ready;
    public bool CanSignal(string boardId) => Ready;
    public Task<BoardStatus> ProbeAsync(string board, CancellationToken token = default) => Task.FromResult(new BoardStatus(board, true, Ready, "Explicit substitute", 25, null));
    public Task<ActuationEvidence> ActuateOnceAsync(DispatchWorkItem work, CancellationToken token = default) { Withdrawals++; return Task.FromResult(new ActuationEvidence(UnknownWithdrawal ? HardwareOutcome.Unknown : HardwareOutcome.Accepted, work.AttemptId, clock.UtcNow, [], UnknownWithdrawal ? "NoReplyTimeout" : "ContractAck")); }
    public Task<IndicatorSignalEvidence> SignalOnceAsync(IndicatorSignalWork work, CancellationToken token = default) { Status++; return Task.FromResult(new IndicatorSignalEvidence(work.SignalId, IndicatorDelivery.Accepted, clock.UtcNow, "SignalContractAck")); }
    public async Task<EmulatorDiagnosticPulse> DiagnoseOnceAsync(EmulatorDiagnosticWork work, CancellationToken stop = default, CancellationToken lifetime = default)
    { stop.ThrowIfCancellationRequested(); Frames.Add(work); if (AckBoundary is { } boundary) await boundary(lifetime); if (Delivery == IndicatorDelivery.Uncertain) Ready = false; return new(work.PulseId, work.Target, Delivery, clock.UtcNow, Delivery == IndicatorDelivery.Accepted ? "DiagnosticContractAck" : "DiagnosticNoReply"); }
}
internal static partial class Scenarios
{
    private static async Task<object> EmulatorDiagnosticsAsync(string root, SqlFixture sql)
    {
        var cases = new List<object>();
        var all = Enumerable.Range(0, 16).Select(index => new EmulatorDiagnosticTarget(DispensingKind.Spring, index)).Concat(Enumerable.Range(0, 25).Select(index => new EmulatorDiagnosticTarget(DispensingKind.Locker, index))).ToArray();
        var clock = new AcceleratedClock(); var board = new DiagnosticBoard(clock);
        await using (var f = await Fixture.CreateAsync(root, "diagnostic-all", sql, actualBoard: board, actualClock: clock))
        {
            var stocked = await f.StockAsync(); await f.StockAsync(DispensingKind.Locker, 1); var before = await DiagnosticInvariant(f);
            var quote = Check.Success(await f.Market.QuoteAsync(f.User.SessionId, stocked.Slot.SlotId, 1), "Quote before diagnostic");
            foreach (var role in new[] { f.User, f.Operator, f.Administrator }) Check.Equal(ResultCode.Forbidden, (await f.Market.DiagnoseEmulatorAsync(f.Context(role), all)).Code, "Persisted non-SU denied");
            board.Verified = false; Check.Equal(ResultCode.UnsupportedConfiguration, (await f.Market.DiagnoseEmulatorAsync(f.Context(f.Superuser), all)).Code, "Wrong capability denied"); board.Verified = true;
            board.Ready = false; Check.Equal(ResultCode.SlotUnavailable, (await f.Market.DiagnoseEmulatorAsync(f.Context(f.Superuser), all)).Code, "Unready denied"); board.Ready = true;
            Check.Equal(0, board.Frames.Count, "Authority/capability/readiness denials send zero frames");
            var context = f.Context(f.Superuser); var result = Check.Success(await f.Market.DiagnoseEmulatorAsync(context, all), "Normal development-OFF diagnostic");
            Check.True(result.Completion == EmulatorDiagnosticCompletion.Completed && result.Pulses.Count == 41 && board.Frames.Select(frame => frame.Target).SequenceEqual(all), "All41 exact physical addresses once");
            Check.Equal(ResultCode.AlreadyResolved, (await f.Market.DiagnoseEmulatorAsync(context, all)).Code, "Consumed batch never replays");
            Check.Equal(ResultCode.Busy, (await f.Market.PurchaseAsync(f.Context(f.User), quote)).Code, "Previously quoted purchase cannot bypass durable diagnostic board lease");
            var current = (await f.Market.GetSlotsAsync()).Single(slot => slot.SlotId == stocked.Slot.SlotId);
            var empty = (await f.Market.GetSlotsAsync()).First(slot => slot.Kind == DispensingKind.Spring && slot.OnHand == 0);
            Check.Equal(ResultCode.SlotUnavailable, (await f.Market.TestEmptySlotAsync(f.Context(f.Superuser), empty.SlotId, empty.Revision)).Code, "Physical empty test cannot bypass diagnostic busy metadata");
            // Manual status remains independently dev-scoped. Use a development-enabled
            // fixture below for the diagnostic-lease-specific signal denial.
            Check.Equal(before, await DiagnosticInvariant(f), "All financial/inventory/Enabled/exemplar facts unchanged");
            Check.True(board.Withdrawals == 0 && board.Status == 0 && board.Frames.Count == 41, "Diagnostic accounting separate from withdrawals/status");
            var leases = await f.Market.Store.ReadAsync(tx => tx.QueryAsync<OperationRow>("SELECT * FROM [OperationRow] WHERE [Kind]=@p1", "EmulatorDiagnosticBoardLease"));
            Check.True(leases.Count == 2 && leases.All(lease => DateTimeOffset.Parse(lease.ResultId) > clock.UtcNow), "Both board leases are durable future-expiry rows");
            clock.Advance(TimeSpan.FromSeconds(8)); Check.Success(await f.Market.DiagnoseEmulatorAsync(f.Context(f.Superuser), [all[15]]), "Upperchannel16 after finite expiry");
            await f.ReopenAsync(); Check.Equal(before, await DiagnosticInvariant(f), "Same store reopen changes no diagnostic financial facts"); Check.Equal(42, board.Frames.Count, "Restart has no diagnostic replay");
            await File.WriteAllTextAsync(Path.Combine(f.DirectoryPath, "before-sync-checkpoint.json"), JsonSerializer.Serialize(new { Result = result, DiagnosticFrames = board.Frames.Count, InvariantUnchanged = before == await DiagnosticInvariant(f) }));
            var sync = await f.Sync.TickAsync(); for (var tick = 0; sync.PendingCount > 0 && tick < 20; tick++) sync = await f.Sync.TickAsync();
            Check.True(sync.PendingCount == 0 && sync.ConflictCount == 0, "Bounded repeated SQL ticks converge diagnostic audit/lease metadata");
            cases.Add(new { Name = "all41-role-capability-lease-replay-reopen", DiagnosticFrames = board.Frames.Count, Withdrawals = 0, Status = 0, Before = before, After = await DiagnosticInvariant(f), Leases = leases.Count, DevelopmentTools = false });
        }
        foreach (var mode in new[] { "cancel-after-first", "cancel-during-intent", "expire-during-intent", "uncertain", "logout" })
        {
            clock = new AcceleratedClock(); board = new DiagnosticBoard(clock); using var stop = new CancellationTokenSource();
            await using var f = await Fixture.CreateAsync(root, "diagnostic-" + mode, sql, actualBoard: board, actualClock: clock, developmentTools: true);
            var stock = await f.StockAsync(); var before = await DiagnosticInvariant(f); var first = 0;
            if (mode == "uncertain") board.Delivery = IndicatorDelivery.Uncertain;
            if (mode is "cancel-during-intent" or "expire-during-intent") f.Market.Store.BeforeCommit = kind => { if (kind == "EmulatorDiagnosticPulseStarted") { if (mode == "cancel-during-intent") stop.Cancel(); else clock.Advance(TimeSpan.FromSeconds(31)); } };
            var result = await f.Market.DiagnoseEmulatorAsync(f.Context(f.Superuser), all, _ => { if (Interlocked.Increment(ref first) == 1) { if (mode == "cancel-after-first") stop.Cancel(); if (mode == "logout") f.Market.Logout(f.Superuser.SessionId); } }, stop.Token);
            f.Market.Store.BeforeCommit = null;
            Check.True(result.Code != ResultCode.Succeeded && result.Value!.Completion != EmulatorDiagnosticCompletion.Completed, "Partial stop cannot report completed/all-tested");
            Check.Equal(mode.Contains("during-intent", StringComparison.Ordinal) ? 0 : 1, board.Frames.Count, "Stop forbids future commands");
            if (mode == "expire-during-intent") Check.Equal(EmulatorDiagnosticCompletion.Expired, result.Value!.Completion, "Deadline is explicit");
            if (mode == "cancel-after-first")
            {
                var current = (await f.Market.GetSlotsAsync()).Single(slot => slot.SlotId == stock.Slot.SlotId); var now = clock.UtcNow;
                Check.Equal(ResultCode.Busy, (await f.Market.SignalIndicatorAsync(f.Context(f.Superuser), new(current.SlotId, current.Revision, IndicatorSignalKind.ConfirmedError, now, now.AddSeconds(5)))).Code, "Manual error phase cannot recolor a diagnostic pulse");
                Check.Equal(0, board.Status, "No status write after cancellation during active finite diagnostic");
            }
            Check.Equal(before, await DiagnosticInvariant(f), "Cancel/failure/logout never changes stock or finances"); cases.Add(new { Name = mode, result.Code, Snapshot = result.Value, DiagnosticFrames = board.Frames.Count, Before = before, After = await DiagnosticInvariant(f) });
        }
        clock = new AcceleratedClock(); board = new DiagnosticBoard(clock) { UnknownWithdrawal = true };
        await using (var f = await Fixture.CreateAsync(root, "diagnostic-unknown", sql, actualBoard: board, actualClock: clock))
        {
            var stock = await f.StockAsync(); await f.BuyAsync(stock.Slot); var before = await DiagnosticInvariant(f);
            Check.Equal(ResultCode.Busy, (await f.Market.DiagnoseEmulatorAsync(f.Context(f.Superuser), all)).Code, "Board-wide Unknown/held purchase blocks diagnostics even on another address");
            Check.True(board.Frames.Count == 0 && before == await DiagnosticInvariant(f), "Unknown denial sends zero and keeps original hold"); cases.Add(new { Name = "unknown-held-board", DiagnosticFrames = 0, Before = before });
        }
        clock = new AcceleratedClock(); board = new DiagnosticBoard(clock);
        await using (var f = await Fixture.CreateAsync(root, "diagnostic-drain", sql, actualBoard: board, actualClock: clock))
        {
            var before = await DiagnosticInvariant(f); var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            board.AckBoundary = async lifetime => { entered.TrySetResult(); await release.Task.WaitAsync(lifetime); };
            var running = f.Market.DiagnoseEmulatorAsync(f.Context(f.Superuser), all); await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            var disposing = f.Market.DisposeAsync().AsTask(); await Task.Delay(150); Check.True(!disposing.IsCompleted, "Teardown drains current boundedACK instead of abandoning command");
            release.SetResult(); var result = await running; await disposing;
            Check.True(board.Frames.Count == 1 && result.Value!.Completion == EmulatorDiagnosticCompletion.Cancelled, "Shutdown suppresses40future frames");
            board.AckBoundary = null; await f.ReopenAsync(); Check.True(board.Frames.Count == 1 && before == await DiagnosticInvariant(f), "Reopen after drained diagnostic has no replay or business effects");
            cases.Add(new { Name = "active-ack-teardown", DiagnosticFrames = 1, PendingBeforeAckReleased = true, Snapshot = result.Value });
        }
        return new { Cases = cases, Scope = "Real ACE/dedicated SQL, explicit diagnostic-capable board substitute and accelerated cycle clock; no actual release-emulator or native claim" };
    }
    private static Task<string> DiagnosticInvariant(Fixture f) => f.Market.Store.ReadAsync(async tx => JsonSerializer.Serialize(new
    {
        Slots = (await tx.AllAsync<SlotRow>()).OrderBy(row => row.SlotId).Select(row => new { row.SlotId, row.ProductId, row.ExemplarId, row.Capacity, row.OnHand, row.Enabled, row.PendingDisable }),
        Products = (await tx.AllAsync<ProductRow>()).OrderBy(row => row.ProductId).Select(row => new { row.ProductId, row.Price, row.Approved }),
        Ledger = (await tx.AllAsync<LedgerRow>()).Count, Movements = (await tx.AllAsync<MovementRow>()).Count, Purchases = (await tx.AllAsync<PurchaseRow>()).Count,
        Units = (await tx.AllAsync<UnitRow>()).Count, Holds = (await tx.AllAsync<HoldRow>()).Select(row => new { row.UnitId, row.Credits, row.Status })
    }));
    private static async Task<object> PhysicalPositionAsync(string root, SqlFixture sql)
    {
        await using var f = await Fixture.CreateAsync(root, "physical-position", sql);
        var stock = await f.StockAsync();
        await f.Market.Store.WriteAsync("ExplicitSyntheticThreeSpringTopology", Guid.NewGuid(), f.Clock.UtcNow, tx => tx.ExecuteAsync("DELETE FROM [SlotRow] WHERE [Kind]=0 AND [Address]>=3"));
        var target = new EmulatorDiagnosticTarget(DispensingKind.Spring, 15); var before = await f.CountsAsync();
        foreach (var actor in new[] { f.User, f.Operator }) Check.Equal(ResultCode.Forbidden, (await f.Market.AllocatePhysicalPositionAsync(f.Context(actor), target, stock.Product.ProductId, 10)).Code, "Common/Operator cannot create/allocate physical position");
        Check.Equal(ResultCode.Validation, (await f.Market.AllocatePhysicalPositionAsync(f.Context(), target with { Address = 16 }, stock.Product.ProductId, 10)).Code, "Address16 outside physical Spring range");
        Check.Equal(ResultCode.Validation, (await f.Market.AllocatePhysicalPositionAsync(f.Context(), target, stock.Product.ProductId, 0)).Code, "Zero capacity invalid");
        var context = f.Context(); var results = await Task.WhenAll(f.Market.AllocatePhysicalPositionAsync(context, target, stock.Product.ProductId, 10), f.Market.AllocatePhysicalPositionAsync(context, target, stock.Product.ProductId, 10));
        Check.True(results.All(result => result.Code == ResultCode.Succeeded) && results[0].Value!.SlotId == results[1].Value!.SlotId, "Concurrent same-operation position creation is idempotent");
        var slots = await f.Market.GetSlotsAsync(); Check.True(slots.Count(slot => slot.Kind == DispensingKind.Spring) == 4 && results[0].Value is { Label: "S16", OnHand: 0, Capacity: 10 }, "Exactly chosen missing position created; no automatic expansion or stock");
        Check.Equal(ResultCode.QuoteChanged, (await f.Market.AllocatePhysicalPositionAsync(f.Context(), target, stock.Product.ProductId, 5)).Code, "Different operation cannot overwrite existing physical position");
        var beforeStock = slots.Single(slot => slot.SlotId == stock.Slot.SlotId); Check.True(beforeStock.OnHand == 3 && beforeStock.ProductId == stock.Product.ProductId, "Existing S1 allocation/stock unchanged");
        var movements = await f.Market.Store.ReadAsync(tx => tx.AllAsync<MovementRow>()); Check.Equal(1, movements.Count, "Configuration adds zero stock movement");
        var sync = await f.Sync.TickAsync(); for (var i = 0; sync.PendingCount > 0 && i < 10; i++) sync = await f.Sync.TickAsync(); Check.True(sync.PendingCount == 0 && sync.ConflictCount == 0, "New single position converges to actual SQL");
        await f.ReopenAsync(); Check.True((await f.Market.GetSlotsAsync()).Any(slot => slot.Label == "S16" && slot.OnHand == 0), "Chosen position reopens without provisioning");
        return new { Before = before, Created = results[0].Value, Existing = beforeStock, SpringCount = 4, MovementCount = movements.Count, Scope = "Real ACE/SQL; explicit synthetic3channel topology; data-only chosen-position allocation, no DDL or prior-installation maintenance" };
    }
}
