using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Threading;
using System.Threading.Channels;
using DungeonMarketplace.Core;
using DungeonMarketplace.Persistence;
using DungeonMarketplace.Integrations;
using NekoLib.Core.Logging;
using NekoLib.Core.Telemetry;
using NekoLib.Diagnostics;
using NekoLib.Diagnostics.Windows;
using NekoLib.Logging;
using NekoLib.Logging.Sinks;
using NekoLib.Telemetry;
using NekoLib.Inspection;

namespace DungeonMarketplace.Desktop;

public sealed class OperationsRuntime : IDisposable, IAsyncDisposable
{
    private readonly Logger _logger;
    private readonly CrashHandler _crashes;
    private readonly IDisposable _wpfHook;
    private readonly IDisposable _provider;
    private readonly ConcurrentQueue<object> _recent = new();
    private long _commits;
    private long _providerCalls;
    private bool _disposed;
    internal object? DisposalEvidence { get; private set; }
    private readonly Channel<object> _observations = Channel.CreateBounded<object>(new BoundedChannelOptions(512) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true, SingleWriter = false });
    private readonly Task _consumer;
    private readonly Dictionary<Guid, ITelemetryOperation> _purchases = [];
    private readonly Dictionary<Guid, ITelemetryOperation> _attempts = [];
    private readonly Dictionary<Guid, ITelemetryOperation> _signals = [];
    private readonly HashSet<Guid> _recoveredAttempts = [];
    public ILogger Logger { get; }
    public TelemetryPipeline Telemetry { get; }
    public InspectionRuntime Inspection { get; }
    public int BundlesWritten => Volatile.Read(ref _written);
    public int BundlesFailed => Volatile.Read(ref _failed);
    private readonly ConcurrentQueue<object> _bundleEvents = new();
    internal object[] BundleEvents => _bundleEvents.ToArray();
    public OperationsRuntime(string directory, Dispatcher dispatcher, string? qualificationCrashRoot = null)
    {
        var path = Path.Combine(directory, "operations"); Directory.CreateDirectory(path);
        var sink = new RollingFileLogSink(new RollingFileLogSinkOptions { FilePath = Path.Combine(path, "marketplace.log"), MaximumFileBytes = 1024 * 1024, RetainedFileCount = 3 });
        _logger = new Logger(new LoggerOptions { MinimumLevel = LogLevel.Info, RecentEntryCapacity = 512, DisposeSinks = true }, sink);
        Logger = new IngressLogger(_logger);
        Telemetry = new TelemetryPipeline(new TelemetryPipelineOptions { RecentOperationCapacity = 512 });
        Inspection = new InspectionRuntime(new InspectionOptions { Capacity = 512 });
        _provider = Inspection.RegisterStateProvider("Marketplace", "terminal", () => { Interlocked.Increment(ref _providerCalls); return new { CommitsObserved = Interlocked.Read(ref _commits), Recent = _recent.ToArray().TakeLast(32).ToArray() }; });
        var options = new CrashHandlerOptions
        {
            CrashRootDirectory = qualificationCrashRoot ?? Path.Combine(path, "crashes"), Logger = Logger, LogFlusher = _logger, LogSnapshotSource = _logger,
            TelemetrySnapshotSource = Telemetry, InspectionSnapshotSource = Inspection,
            EvidenceCollectionTimeout = TimeSpan.FromMilliseconds(250), MaxRecentLogEntries = 64,
            MaxRecentTelemetryOperations = 32, MaxInspectionOperations = 64, MaxEvidenceLineLength = 1024,
            TailFiles = [sink.FilePath], TailLines = 64, ExtraLines = () => ["Synthetic fresh-install demo; no native dump", "Observed commits=" + Interlocked.Read(ref _commits)],
            Redact = Redact, DumpLevel = CrashDumpLevel.None
        };
        _crashes = new CrashHandler(options);
        _crashes.CrashBundleWritten += (_, args) => { Interlocked.Increment(ref _written); _bundleEvents.Enqueue(new { Kind = "Written", Utc = DateTimeOffset.UtcNow, Pid = Environment.ProcessId, args.DumpWritten }); while (_bundleEvents.Count > 16) _bundleEvents.TryDequeue(out _); };
        _crashes.CrashBundleFailed += (_, args) => { Interlocked.Increment(ref _failed); var safeReason = Redact(args.Reason); _bundleEvents.Enqueue(new { Kind = "Failed", Utc = DateTimeOffset.UtcNow, Pid = Environment.ProcessId, SafeReason = safeReason[..Math.Min(512, safeReason.Length)] }); while (_bundleEvents.Count > 16) _bundleEvents.TryDequeue(out _); };
        _crashes.Install(); _wpfHook = WindowsCrash.HookWpf(dispatcher, markHandled: false);
        _consumer = Task.Run(ConsumeAsync);
    }
    private int _written, _failed;
    public void ObserveCommit(StoreCommitObservation commit) => _observations.Writer.TryWrite(commit);
    public void ObserveTransport(SerialTraffic traffic) => _observations.Writer.TryWrite(traffic);
    private sealed record UiCompletion(object Value);
    public void ObserveUiCompletion(object observation) => _observations.Writer.TryWrite(new UiCompletion(observation));
    public Action<ResultCode> StartSyncObservation(EventBatch batch)
    {
        var operation = Telemetry.StartOperation("Marketplace", "sync", operationId: Guid.NewGuid().ToString("D"), parentOperationId: batch.TransactionId.ToString("D"),
            dimensions: new Dictionary<string, object> { ["transactionId"] = batch.TransactionId.ToString("D"), ["eventIds"] = string.Join(',', batch.Events.Take(32).Select(item => item.EventId)), ["eventCount"] = batch.Events.Count });
        operation.Checkpoint("remote_send_started"); var completed = 0;
        return code => { if (Interlocked.Exchange(ref completed, 1) != 0) return; operation.Checkpoint("receipt_result_" + code); operation.Complete(code == ResultCode.Succeeded ? TelemetryOutcome.Succeeded : TelemetryOutcome.Unknown); };
    }
    private async Task ConsumeAsync()
    {
        await foreach (var item in _observations.Reader.ReadAllAsync())
        { try { if (item is StoreCommitObservation commit) RecordCommit(commit); else if (item is SerialTraffic traffic) RecordTransport(traffic); else if (item is UiCompletion completion) { Remember(completion.Value); Logger.Log(LogLevel.Info, JsonSerializer.Serialize(completion.Value), category: "Marketplace.UiCompletion"); Inspection.Record("Marketplace", "ui-publication", () => completion.Value); } } catch { /* Observer failures are isolated from business state. */ } }
    }
    private void RecordCommit(StoreCommitObservation commit)
    {
        Interlocked.Increment(ref _commits);
        var events = commit.Events.Take(32).Select(row => new { row.EventId, row.TransactionId, row.EventType, row.StreamId }).ToArray();
        var state = new { commit.Utc, commit.Kind, commit.OperationId, Events = events, Units = commit.Units.Take(128).ToArray() }; Remember(state);
        Logger.Log(LogLevel.Info, JsonSerializer.Serialize(state), category: "Marketplace.Commit");
        if(commit.Kind=="IndicatorSignalAdmission")_signals[commit.OperationId]=Telemetry.StartOperation("Marketplace","indicator_status",operationId:commit.OperationId.ToString("D"));
        if(_signals.TryGetValue(commit.OperationId,out var signal))
        {signal.Checkpoint(commit.Kind);if(commit.Kind=="IndicatorSignalObserved"){signal.Complete(commit.Events.Any(item=>item.EventType=="IndicatorAccepted")?TelemetryOutcome.Succeeded:TelemetryOutcome.Unknown);_signals.Remove(commit.OperationId);}}
        foreach (var purchase in commit.Units.GroupBy(unit => unit.PurchaseId))
        {
            if (commit.Kind == "Recover" && purchase.Any(unit => unit.State == UnitState.Unknown))
            {
                var recoveryId = commit.OperationId.ToString("D") + ":" + purchase.Key.ToString("D");
                var recovery = Telemetry.StartOperation("Marketplace", "purchase_recovery", operationId: recoveryId,
                    dimensions: new Dictionary<string, object> { ["purchaseId"] = purchase.Key.ToString("D"), ["recoveryOperationId"] = commit.OperationId.ToString("D") });
                recovery.Checkpoint("durable_unknown_recovered"); recovery.Complete(TelemetryOutcome.Unknown);
                foreach (var recovered in purchase.Where(unit => unit.State == UnitState.Unknown && unit.AttemptId is not null))
                {
                    var id = recovered.AttemptId!.Value; if (!_recoveredAttempts.Add(id)) continue;
                    var unitRecovery = Telemetry.StartOperation("Marketplace", "unit_recovery", operationId: id.ToString("D"), parentOperationId: recoveryId,
                        dimensions: new Dictionary<string, object> { ["purchaseId"] = recovered.PurchaseId.ToString("D"), ["unitId"] = recovered.UnitId.ToString("D"), ["attemptId"] = id.ToString("D") });
                    unitRecovery.Checkpoint("dispatch_marker_without_durable_disposition"); unitRecovery.Complete(TelemetryOutcome.Unknown);
                }
                if (_recoveredAttempts.Count > 512) _recoveredAttempts.Clear();
            }
            if (commit.Kind == "Admit" && !_purchases.ContainsKey(purchase.Key))
                _purchases[purchase.Key] = Telemetry.StartOperation("Marketplace", "purchase", operationId: commit.OperationId.ToString("D"), dimensions: new Dictionary<string, object> { ["purchaseId"] = purchase.Key.ToString("D") });
            if (_purchases.TryGetValue(purchase.Key, out var operation))
            {
                operation.Checkpoint(commit.Kind);
                if (purchase.Any(unit => unit.State == UnitState.Unknown) || commit.Kind == "FinishCycle")
                { operation.Complete(purchase.Any(unit => unit.State == UnitState.Unknown) ? TelemetryOutcome.Unknown : TelemetryOutcome.Succeeded); _purchases.Remove(purchase.Key); }
            }
            foreach (var unit in purchase.Where(unit => unit.AttemptId is not null))
            {
                var attemptId = unit.AttemptId!.Value;
                if (unit.State == UnitState.DispatchStarted && !_attempts.ContainsKey(attemptId))
                    _attempts[attemptId] = Telemetry.StartOperation("Marketplace", "unit", operationId: attemptId.ToString("D"), parentOperationId: commit.OperationId.ToString("D"), dimensions: new Dictionary<string, object> { ["purchaseId"] = unit.PurchaseId.ToString("D"), ["unitId"] = unit.UnitId.ToString("D"), ["attemptId"] = attemptId.ToString("D") });
                if (_attempts.TryGetValue(attemptId, out var attempt))
                { attempt.Checkpoint(commit.Kind); if (unit.State != UnitState.DispatchStarted) { attempt.Complete(unit.State switch { UnitState.Fulfilled => TelemetryOutcome.Succeeded, UnitState.FailedNoEffect => TelemetryOutcome.Failed, UnitState.Unknown => TelemetryOutcome.Unknown, _ => TelemetryOutcome.Unknown }); _attempts.Remove(attemptId); } }
            }
        }
        while (_purchases.Count > 128) { var first = _purchases.First(); first.Value.Complete(TelemetryOutcome.Unknown); _purchases.Remove(first.Key); }
        while (_attempts.Count > 128) { var first = _attempts.First(); first.Value.Complete(TelemetryOutcome.Unknown); _attempts.Remove(first.Key); }
        while (_signals.Count > 128) { var first = _signals.First(); first.Value.Complete(TelemetryOutcome.Unknown); _signals.Remove(first.Key); }
        Inspection.Record("Marketplace", commit.Kind, () => state);
    }
    private void RecordTransport(SerialTraffic traffic)
    {
        var state = new { traffic.Utc, traffic.BoardId, traffic.Direction, traffic.Purpose, traffic.AttemptId, traffic.SignalId, ByteCount = traffic.Hex.Length / 2 };
        Remember(state); Logger.Log(LogLevel.Info, JsonSerializer.Serialize(state), category: "Marketplace.Transport");
        Inspection.Record("Marketplace", "serial", () => state);
        if (traffic.AttemptId is { } attempt && _attempts.TryGetValue(attempt, out var operation)) operation.Checkpoint(traffic.Direction + "_" + traffic.Purpose);
        if(traffic.SignalId is { } signalId&&_signals.TryGetValue(signalId,out var signal))signal.Checkpoint(traffic.Direction+"_"+traffic.Purpose);
    }
    private void Remember(object state) { _recent.Enqueue(state); while (_recent.Count > 128) _recent.TryDequeue(out _); }
    public object Snapshot() => Inspection.CaptureSnapshot(maxOperations: 64, timeout: TimeSpan.FromMilliseconds(200));
    internal object EvidenceSnapshot() => new { Logs = _logger.GetRecentEntries(512), Operations = Telemetry.GetRecentOperations(512), Inspection = Snapshot() };
    internal bool FlushForQualification() => _logger.Flush(TimeSpan.FromMilliseconds(250));
    internal bool ReportForQualification() { CrashHandler.ReportExternalCrash("SyntheticQualification", new InvalidOperationException("Synthetic unavailable incident output"), false); return true; }
    public static string Redact(string text)
    {
        try
        {
            var bounded = text.Length <= 32768 ? text : text[..32768] + "[truncated]";
            return Regex.Replace(bounded, @"(?i)(password|pwd|token|secret|connectionstring)\s*[:=]\s*[^\s,;]+|Bearer\s+[^\s]+|[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,}", "[REDACTED]", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(25));
        }
        catch { return "[REDACTION_FAILED]"; }
    }
    public void Dispose() => DisposeAsync().AsTask().GetAwaiter().GetResult();
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return; _disposed = true;
        _wpfHook.Dispose(); _crashes.Dispose();
        _observations.Writer.TryComplete(); await _consumer.ConfigureAwait(false);
        foreach (var operation in _purchases.Values.Concat(_attempts.Values).Concat(_signals.Values)) operation.Complete(TelemetryOutcome.Unknown);
        _provider.Dispose();
        Inspection.Dispose();
        var calls = Interlocked.Read(ref _providerCalls); string postDispose;
        try { Inspection.CaptureSnapshot(maxOperations: 1, timeout: TimeSpan.FromMilliseconds(50)); postDispose = "ReturnedWithoutRegisteredProvider"; }
        catch (Exception exception) { postDispose = exception.GetType().Name; }
        await Task.Run(_logger.Dispose).ConfigureAwait(false);
        DisposalEvidence = new { ProviderCallsBeforePostDisposeProbe = calls, ProviderCallsAfterProbe = Interlocked.Read(ref _providerCalls), PostDisposeSnapshot = postDispose, WorkerDrained = _consumer.IsCompletedSuccessfully, WpfHookRemoved = true, CrashHandlersRemoved = true, InspectionDisposed = true, LoggerDisposedOffDispatcher = true, BundleEvents };
    }
    private sealed class IngressLogger(ILogger inner) : ILogger
    {
        public void Log(LogLevel level, string message, Exception? exception = null, string? category = null)
        {
            var safe = Redact(message);
            if (safe.Length > 4096) safe = safe[..4096] + "[truncated]";
            if (exception is not null) safe += " ExceptionType=" + exception.GetType().Name;
            var safeCategory = category is null ? null : Redact(category);
            if (safeCategory?.Length > 128) safeCategory = safeCategory[..128];
            inner.Log(level, safe, null, safeCategory);
        }
    }
}

