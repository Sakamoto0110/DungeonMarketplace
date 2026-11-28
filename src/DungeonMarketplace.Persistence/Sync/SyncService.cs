using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;

namespace DungeonMarketplace.Persistence;

public sealed class SyncService : ISyncService
{
    public Action<StoreCommitObservation>? BatchObserved { get; set; }
    private readonly AccessStore _store;
    private readonly IRemoteEventSink _remote;
    private readonly IClock _clock;
    private int _running;
    private readonly int _maxGroups;
    private readonly int _maxEvents;
    private readonly int _maxScanCandidates;
    private readonly int _maxDependencyChecks;
    private int _scanAfterSequence;
    private int? _roundWatermark;
    private readonly Queue<OutboxScanRow> _scanPage = new();
    private PendingInspection? _inspection;
    private const int ScanPageSize = 16;
    private const int DependencyPageSize = 8;
    public Action? AfterLeaseAcquired { get; set; }
    public SyncService(AccessStore store, IRemoteEventSink remote, IClock clock, int maxGroups = 64, int maxEvents = 1024,
        int maxScanCandidates = 128, int maxDependencyChecks = 128)
    {
        if(maxGroups is <1 or >64 || maxEvents is <2 or >1024)throw new ArgumentOutOfRangeException(nameof(maxGroups));
        if(maxScanCandidates is <1 or >1024 || maxDependencyChecks is <1 or >1024)throw new ArgumentOutOfRangeException(nameof(maxScanCandidates));
        _store = store; _remote = remote; _clock = clock; _maxGroups=maxGroups;_maxEvents=maxEvents;
        _maxScanCandidates=maxScanCandidates;_maxDependencyChecks=maxDependencyChecks;
    }

    public async Task<SyncSnapshot> TickAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.CompareExchange(ref _running, 1, 0) != 0) return await GetStatusAsync(cancellationToken);
        try
        {
            // Keep one round finite even while producers append on every tick. A later round
            // captures the new tail only after wrapping, so earlier repaired/expired work is revisited.
            _roundWatermark ??= await _store.ReadAsync(async tx => (await tx.QueryAsync<OutboxScanRow>("SELECT TOP 1 [EventSeq] FROM [OutboxRow] ORDER BY [EventSeq] DESC")).FirstOrDefault()?.EventSeq??0, cancellationToken);
            var watermark=_roundWatermark.Value;
            await _store.WriteAsync("RecordSyncTick", Guid.NewGuid(), _clock.UtcNow, async tx =>
            {
                var cursor=(await tx.AllAsync<SyncStateRow>()).Single();cursor.LastTickUtc=Time.Format(_clock.UtcNow);await tx.UpdateAsync(cursor,"SyncId");return true;
            },cancellationToken);
            var claimedGroups=0;var claimedEvents=0;var scannedCandidates=0;var checkedDependencies=0;
            while (claimedGroups<_maxGroups && claimedEvents<_maxEvents && scannedCandidates<_maxScanCandidates && checkedDependencies<_maxDependencyChecks)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if(_inspection is null)
                {
                    if(_scanPage.Count==0)
                    {
                        var page=await _store.ReadAsync(tx=>tx.QueryAsync<OutboxScanRow>(
                            "SELECT TOP "+ScanPageSize+" "+ScanColumns+" FROM [OutboxRow] WHERE [EventSeq]>@p1 AND [EventSeq]<=@p2 AND ([State]=0 OR [State]=1) ORDER BY [EventSeq]",
                            _scanAfterSequence,watermark),cancellationToken);
                        if(page.Count==0){_scanAfterSequence=0;_roundWatermark=null;break;}
                        foreach(var row in page)_scanPage.Enqueue(row);
                    }
                    var candidate=_scanPage.Dequeue();_scanAfterSequence=candidate.EventSeq;scannedCandidates++;
                    var headers=await _store.ReadAsync(tx=>tx.QueryAsync<OutboxScanRow>(
                        "SELECT TOP 1025 "+ScanColumns+" FROM [OutboxRow] WHERE [TransactionId]=@p1 ORDER BY [EventSeq]",candidate.TransactionId),cancellationToken);
                    if(headers.Count>1024)throw new LocalStoreException("ScanOutbox","GroupLimitExceeded",0);
                    if(headers.Count==0 || headers.Count>_maxEvents-claimedEvents || !Ready(headers,watermark))continue;
                    _inspection=new PendingInspection(headers);
                }
                var inspection=_inspection;
                var count=Math.Min(DependencyPageSize,Math.Min(inspection.Streams.Length-inspection.CheckedStreams,_maxDependencyChecks-checkedDependencies));
                var eligible=await _store.ReadAsync(async tx=>
                {
                    for(var index=inspection.CheckedStreams;index<inspection.CheckedStreams+count;index++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        // EventSeq is immutable append order; sent predecessors never become unsent.
                        // This avoids composite numeric version predicates and checks at most one frontier per stream.
                        var first=(await tx.QueryAsync<OutboxScanRow>("SELECT TOP 1 [EventSeq],[TransactionId] FROM [OutboxRow] WHERE [StreamId]=@p1 AND [State]<>2 ORDER BY [EventSeq]",inspection.Streams[index])).FirstOrDefault();
                        if(first is null || first.TransactionId!=inspection.Rows[0].TransactionId)return false;
                    }
                    return true;
                },cancellationToken);
                checkedDependencies+=count;
                if(!eligible){_inspection=null;continue;}
                inspection.CheckedStreams+=count;
                if(inspection.CheckedStreams<inspection.Streams.Length)continue;
                _inspection=null;
                var lease = Guid.NewGuid();
                var leaseCommit=new OutboxLeaseCommit(lease,watermark,_clock.UtcNow,_clock.UtcNow.AddSeconds(30));
                var group = await _store.WriteAsync("ClaimOutbox", Guid.NewGuid(), _clock.UtcNow, async tx =>
                {
                    var full = await tx.QueryAsync<OutboxRow>("SELECT TOP 1025 * FROM [OutboxRow] WHERE [TransactionId]=@p1 ORDER BY [EventSeq]",inspection.Rows[0].TransactionId);
                    if(full.Count!=inspection.Rows.Count || full.Where((row,index)=>!inspection.Rows[index].Matches(row)).Any()
                        || !Ready(full.Select(OutboxScanRow.From).ToList(),watermark))return new List<OutboxRow>();
                    // Recheck both full mutable group state and stream frontiers in the atomic claim.
                    // One bounded query covers up to 16 streams; no per-candidate backlog traversal.
                    var frontiers=full.GroupBy(row=>row.StreamId).Select(rows=>(Stream:rows.Key,Sequence:rows.Min(row=>row.EventSeq))).ToArray();
                    foreach(var page in frontiers.Chunk(16))
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var predicates=string.Join(" OR ",page.Select((_,index)=>"([StreamId]=@p"+(index*2+1)+" AND [EventSeq]<@p"+(index*2+2)+")"));
                        var values=page.SelectMany(item=>new object?[]{item.Stream,item.Sequence}).ToArray();
                        if((await tx.QueryAsync<OutboxScanRow>("SELECT TOP 1 [EventSeq] FROM [OutboxRow] WHERE [State]<>2 AND ("+predicates+")",values)).Count!=0)return new List<OutboxRow>();
                    }
                    foreach (var row in full)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        row.State = 1; row.LeaseId = leaseCommit.LeaseId.ToString("D"); row.LeaseUntilUtc = Time.Format(leaseCommit.LeaseUntilUtc); row.Attempts++;
                        await tx.UpdateAsync(row, "EventSeq");
                    }
                    return full;
                }, cancellationToken);
                if (group.Count == 0) continue;
                claimedGroups++;claimedEvents+=group.Count;
                // Deliberate qualification crash seam: a throw retains the durable lease for restart expiry.
                AfterLeaseAcquired?.Invoke();
                var batch = ToBatch(group);
                Result<IReadOnlyList<RemoteReceipt>> result;
                try { result = await _remote.ApplyAsync(batch, cancellationToken); }
                catch (OperationCanceledException) { throw; }
                catch (Exception) { result = new(ResultCode.RemoteUnavailable, null); }
                if (result.Code == ResultCode.Succeeded && ReceiptsMatch(group, result.Value))
                {
                    var acknowledgement=new OutboxAcknowledgementCommit(lease,batch.TransactionId,Array.AsReadOnly(result.Value!.ToArray()),_clock.UtcNow);
                    await _store.WriteAsync("AcknowledgeOutbox", Guid.NewGuid(), _clock.UtcNow, async tx =>
                    {
                        foreach (var row in group)
                            AccessTransaction.RequireAffected(await tx.ExecuteAsync("UPDATE [OutboxRow] SET [State]=2,[LeaseId]=@p1,[LeaseUntilUtc]=@p2,[NextAttemptUtc]=@p3 WHERE [EventId]=@p4 AND [LeaseId]=@p5 AND [State]=1", "", "", "", row.EventId, lease.ToString("D")));
                        var cursor=(await tx.AllAsync<SyncStateRow>()).Single();cursor.LastSuccessUtc=Time.Format(acknowledgement.AcknowledgedUtc);await tx.UpdateAsync(cursor,"SyncId");
                        return true;
                    }, cancellationToken);
                }
                else if (result.Code == ResultCode.Conflict || result.Code == ResultCode.Succeeded)
                {
                    var conflictCommit=new OutboxConflictCommit(batch.TransactionId,"RemoteConflict",_clock.UtcNow);
                    await _store.WriteAsync("ConflictOutbox", Guid.NewGuid(), _clock.UtcNow, async tx =>
                    {
                        foreach (var row in group)
                        {
                            AccessTransaction.RequireAffected(await tx.ExecuteAsync("UPDATE [OutboxRow] SET [State]=3,[ConflictReason]=@p1,[LeaseId]=@p2,[LeaseUntilUtc]=@p3 WHERE [EventId]=@p4 AND [LeaseId]=@p5", "RemoteConflict", "", "", row.EventId, lease.ToString("D")));
                            await tx.InsertAsync(new ConflictRow { ConflictId = Guid.NewGuid().ToString("D"), TransactionId = row.TransactionId, StreamId = row.StreamId,
                                Reason = "Remote receipt/hash/version/group conflict", OccurredUtc = Time.Format(conflictCommit.ObservedUtc) });
                        }
                        return true;
                    }, cancellationToken);
                }
                else
                {
                    await _store.WriteAsync("RetryOutbox", Guid.NewGuid(), _clock.UtcNow, async tx =>
                    {
                        foreach (var row in group)
                        {
                            var backoffSeconds = Math.Min(120, Math.Pow(2, Math.Min(row.Attempts, 6))) + Random.Shared.NextDouble();
                            AccessTransaction.RequireAffected(await tx.ExecuteAsync("UPDATE [OutboxRow] SET [State]=0,[LeaseId]=@p1,[LeaseUntilUtc]=@p2,[NextAttemptUtc]=@p3 WHERE [EventId]=@p4 AND [LeaseId]=@p5", "", "", Time.Format(_clock.UtcNow.AddSeconds(backoffSeconds)), row.EventId, lease.ToString("D")));
                        }
                        return true;
                    }, CancellationToken.None);
                }
                if (BatchObserved is { } observer)
                { try { observer(new(_clock.UtcNow, "Sync" + result.Code, Guid.Empty, batch.Events.Select(row => new StoreEventObservation(row.EventId, row.TransactionId, row.EventType, row.StreamId)).ToArray())); } catch { } }
            }
        }
        catch (LocalStoreException) { /* Local failure cannot be bypassed through the SQL path. */ }
        finally { Interlocked.Exchange(ref _running, 0); }
        return await GetStatusAsync(cancellationToken);
    }

    private bool Ready(IReadOnlyList<OutboxScanRow> rows,int watermark)=>rows.All(row=>row.EventSeq<=watermark && row.State is 0 or 1
        && (row.State!=1 || row.LeaseUntilUtc.Length==0 || Time.Parse(row.LeaseUntilUtc)<=_clock.UtcNow)
        && (row.NextAttemptUtc.Length==0 || Time.Parse(row.NextAttemptUtc)<=_clock.UtcNow));
    private const string ScanColumns="[EventSeq],[EventId],[TransactionId],[StreamId],[StreamVersion],[PayloadHash],[State],[LeaseUntilUtc],[NextAttemptUtc]";
    private sealed class PendingInspection(List<OutboxScanRow> rows)
    {
        internal readonly List<OutboxScanRow> Rows=rows;
        internal readonly string[] Streams=rows.Select(row=>row.StreamId).Distinct(StringComparer.Ordinal).ToArray();
        internal int CheckedStreams;
    }

    internal static EventBatch ToBatch(IReadOnlyList<OutboxRow> rows) => new(Guid.Parse(rows[0].TransactionId), rows.Select(row => new EventEnvelope(Guid.Parse(row.EventId),
        Guid.Parse(row.TransactionId), row.TerminalId, row.StreamId, checked((long)row.StreamVersion), row.EventType, Time.Parse(row.OccurredUtc),
        string.IsNullOrEmpty(row.OperationId) ? Guid.Empty : Guid.Parse(row.OperationId), Convert.FromBase64String(row.PayloadB64), row.PayloadHash)).ToList().AsReadOnly());
    private static bool ReceiptsMatch(IReadOnlyList<OutboxRow> group, IReadOnlyList<RemoteReceipt>? receipts)
        => receipts is not null && receipts.Count == group.Count && receipts.Select(receipt => receipt.EventId).Distinct().Count() == group.Count
           && group.All(row => receipts.Any(receipt => receipt.EventId.ToString("D") == row.EventId && receipt.PayloadHash == row.PayloadHash && receipt.StreamVersion == row.StreamVersion));
    public Task<SyncSnapshot> GetStatusAsync(CancellationToken cancellationToken = default)
        => _store.ReadAsync(async tx =>
        {
            var counts=await tx.QueryAsync<OutboxCountRow>("SELECT [State],COUNT(*) AS [EventCount],MIN([OccurredUtc]) AS [OldestUtc] FROM [OutboxRow] GROUP BY [State]");
            var pending=counts.Where(row=>row.State is 0 or 1).ToList();
            var cursor=(await tx.AllAsync<SyncStateRow>()).Single();
            return new SyncSnapshot(pending.Sum(row=>row.EventCount), counts.Where(row=>row.State==3).Sum(row=>row.EventCount), pending.Count == 0 ? null : pending.Min(row => Time.Parse(row.OldestUtc)),
                cursor.LastSuccessUtc.Length==0?null:Time.Parse(cursor.LastSuccessUtc), Volatile.Read(ref _running) != 0);
        }, cancellationToken);
}

internal sealed class OutboxScanRow
{
    public int EventSeq{get;set;}
    public string EventId{get;set;}="";
    public string TransactionId{get;set;}="";
    public string StreamId{get;set;}="";
    public decimal StreamVersion{get;set;}
    public string PayloadHash{get;set;}="";
    public int State{get;set;}
    public string LeaseUntilUtc{get;set;}="";
    public string NextAttemptUtc{get;set;}="";
    internal bool Matches(OutboxRow row)=>EventSeq==row.EventSeq && EventId==row.EventId && TransactionId==row.TransactionId && StreamId==row.StreamId && StreamVersion==row.StreamVersion && PayloadHash==row.PayloadHash;
    internal static OutboxScanRow From(OutboxRow row)=>new(){EventSeq=row.EventSeq,EventId=row.EventId,TransactionId=row.TransactionId,StreamId=row.StreamId,StreamVersion=row.StreamVersion,PayloadHash=row.PayloadHash,State=row.State,LeaseUntilUtc=row.LeaseUntilUtc,NextAttemptUtc=row.NextAttemptUtc};
}
internal sealed class OutboxCountRow
{
    public int State{get;set;}
    public int EventCount{get;set;}
    public string OldestUtc{get;set;}="";
}

public sealed class SyncScheduler : IAsyncDisposable
{
    public static TimeSpan NormalInterval => TimeSpan.FromSeconds(120);
    private readonly PeriodicTimer _timer;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _loop;
    public SyncScheduler(ISyncService service, TimeSpan? qualificationInterval = null)
    {
        _timer = new PeriodicTimer(qualificationInterval ?? NormalInterval);
        // Construction on a Dispatcher must not attach the timer/ADO continuation chain to it.
        _loop = Task.Run(()=>RunAsync(service));
    }
    private async Task RunAsync(ISyncService service)
    {
        try { while (await _timer.WaitForNextTickAsync(_stop.Token)) await service.TickAsync(_stop.Token); }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested) { }
    }
    public async ValueTask DisposeAsync() { _stop.Cancel(); _timer.Dispose(); await _loop; _stop.Dispose(); }
}
