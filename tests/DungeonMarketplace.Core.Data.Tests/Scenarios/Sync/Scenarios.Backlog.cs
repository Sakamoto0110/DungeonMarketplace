using System.Diagnostics;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Persistence;

namespace DungeonMarketplace.Core.Data.Tests;

internal sealed class BacklogReceiptSink : IRemoteEventSink
{
    internal readonly HashSet<string> Received=new(StringComparer.Ordinal);
    internal readonly List<string> ReceivedOrder=[];
    internal int Calls;
    public Task<Result<IReadOnlyList<RemoteReceipt>>> ApplyAsync(EventBatch batch,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();Calls++;
        foreach(var item in batch.Events){Received.Add(item.EventId.ToString("D"));ReceivedOrder.Add(item.EventId.ToString("D"));}
        IReadOnlyList<RemoteReceipt> receipts=batch.Events.Select(item=>new RemoteReceipt(item.EventId,item.PayloadHash,item.StreamVersion,false)).ToArray();
        return Task.FromResult(new Result<IReadOnlyList<RemoteReceipt>>(ResultCode.Succeeded,receipts));
    }
}
internal sealed class NonPumpingContext : SynchronizationContext
{
    internal int Posts;
    public override void Post(SendOrPostCallback callback,object? state)=>Interlocked.Increment(ref Posts);
}
internal sealed class SchedulerProbe : ISyncService
{
    internal readonly TaskCompletionSource Ran=new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal bool BackgroundContext;
    public Task<SyncSnapshot> TickAsync(CancellationToken cancellationToken=default)
    {BackgroundContext=SynchronizationContext.Current is null;Ran.TrySetResult();return GetStatusAsync(cancellationToken);}
    public Task<SyncSnapshot> GetStatusAsync(CancellationToken cancellationToken=default)=>Task.FromResult(new SyncSnapshot(0,0,null,null,false));
}

internal static partial class Scenarios
{
    private static OutboxRow SyntheticRow(Fixture fixture,string stream,int version,int state=0)=>new()
    {
        EventId=Guid.NewGuid().ToString("D"),TransactionId=Guid.NewGuid().ToString("D"),TerminalId=fixture.Terminal,
        StreamId=stream,StreamVersion=version,EventType="QualificationSynthetic",OccurredUtc=Time.Format(fixture.Clock.UtcNow),State=state,
        PayloadB64=Convert.ToBase64String("{\"schemaVersion\":1,\"qualification\":\"synthetic-outbox-only\"}"u8.ToArray()),
        PayloadHash=Hashing.Bytes("{\"schemaVersion\":1,\"qualification\":\"synthetic-outbox-only\"}"u8.ToArray()),
        ConflictReason=state==3?"QualificationConflict":""
    };
    private static string ImmutableOutbox(OutboxRow row)=>JsonSerializer.Serialize(new{row.EventSeq,row.EventId,row.TransactionId,row.TerminalId,row.StreamId,row.StreamVersion,row.EventType,row.OccurredUtc,row.OperationId,row.PayloadB64,row.PayloadHash});
    private static async Task<object> SyncBacklogAsync(string root,SqlFixture sql)
    {
        var cases=new List<object>();
        foreach(var blocked in new[]{4096,4095})
        {
            await using var fixture=await Fixture.CreateAsync(root,"backlog-"+blocked,sql);
            var stock=await fixture.StockAsync();await fixture.Sync.TickAsync();
            var store=fixture.Market.Store;var synthetic=new List<OutboxRow>();
            // Marked synthetic outbox, inserted through the consumer's real ACE executor.
            // It has no financial effect and is never submitted to the real SQL projection.
            await store.WriteAsync("QualificationBacklogSeed",Guid.NewGuid(),fixture.Clock.UtcNow,async tx=>
            {
                for(var index=0;index<blocked;index++)
                {
                    var stream="qualification:"+Guid.NewGuid().ToString("N");
                    await tx.InsertAsync(new StreamRow{StreamId=stream,Version=2});
                    var parent=SyntheticRow(fixture,stream,1,3);var child=SyntheticRow(fixture,stream,2);
                    synthetic.Add(parent);synthetic.Add(child);await tx.InsertAsync(parent);await tx.InsertAsync(child);
                }
                return true;
            });
            var independent=SyntheticRow(fixture,"qualification:"+Guid.NewGuid().ToString("N"),1);
            await AddSyntheticAsync(store,fixture,independent);
            var initial=await store.ReadAsync(tx=>tx.AllAsync<OutboxRow>());
            var syntheticIds=synthetic.Select(row=>row.EventId).ToHashSet(StringComparer.Ordinal);
            var original=initial.Where(row=>syntheticIds.Contains(row.EventId)).ToDictionary(row=>row.EventId,ImmutableOutbox);
            var parents=initial.Where(row=>row.State==3).ToDictionary(row=>row.StreamId);
            Check.Equal(blocked,parents.Count,"Every blocked stream has its own quarantined parent");
            Check.True(initial.Where(row=>row.State==0&&row.EventId!=independent.EventId).All(row=>parents.TryGetValue(row.StreamId,out var parent)&&parent.StreamVersion==1&&row.StreamVersion==2&&parent.EventSeq<row.EventSeq&&parent.TransactionId!=row.TransactionId),"Verified simple version1/2 backlog preconditions");
            Check.True(!initial.Where(row=>row.State is 0 or 1).OrderBy(row=>row.EventSeq).Take(4096).Any(row=>row.EventId==independent.EventId)||blocked==4095,"Independent lies beyond the old fixed window in 4096 fixture");
            var sink=new BacklogReceiptSink();var sync=new SyncService(store,sink,fixture.Clock);
            var times=new List<long>();var appended=new List<string>();long readMs=0,admissionMs=0;var overlapObserved=false;var tickCount=0;
            while(!sink.Received.Contains(independent.EventId)&&tickCount<40)
            {
                // Continuous tail growth cannot move the active round's watermark.
                if(tickCount>0){var tail=SyntheticRow(fixture,"qualification:"+Guid.NewGuid().ToString("N"),1);await AddSyntheticAsync(store,fixture,tail);appended.Add(tail.EventId);}
                var timer=Stopwatch.StartNew();var sending=Task.Run(()=>sync.TickAsync());
                if(tickCount==0)
                {
                    await Task.Delay(100);overlapObserved=!sending.IsCompleted;
                    var reading=Stopwatch.StartNew();await sync.GetStatusAsync();readMs=reading.ElapsedMilliseconds;
                    var admitting=Stopwatch.StartNew();await fixture.BuyAsync(stock.Slot);admissionMs=admitting.ElapsedMilliseconds;
                    Check.True(readMs<2500,"Concurrent real ACE status read completes within 2.5s");
                    Check.True(admissionMs<3000,"Concurrent real financial/physical admission completes within 3s");
                }
                await sending;times.Add(timer.ElapsedMilliseconds);tickCount++;
                Check.True(times[^1]<5000,"One bounded scan tick completes within 5s on this host");
                Check.True(!appended.Any(sink.Received.Contains),"Continuous append remains excluded until finite old round completes");
            }
            Check.True(overlapObserved,"Read and admission were queued during an active scan tick");
            Check.True(sink.Received.Contains(independent.EventId),"Independent work past blocked prefix reaches ACK in finite ticks");
            var after=await store.ReadAsync(tx=>tx.AllAsync<OutboxRow>());
            foreach(var row in after.Where(row=>syntheticIds.Contains(row.EventId)))
            {
                Check.Equal(original[row.EventId],ImmutableOutbox(row),"Blocked original bytes/hash/identity unchanged");
                Check.Equal(parents.ContainsKey(row.StreamId)&&row.StreamVersion==1?3:0,row.State,"Quarantine and blocked child unchanged");
            }
            Check.Equal(2,after.Single(row=>row.EventId==independent.EventId).State,"Independent receipt acknowledged");
            Check.Equal(1,sink.Calls,"Exactly independent group sent during old round");
            var repair=parents.Values.OrderBy(row=>row.EventSeq).First();
            Check.Success(await fixture.Market.RetrySyncConflictAsync(fixture.Context(reason:"Approved synthetic remote repair; retry original bytes"),Guid.Parse(repair.TransactionId)),"Authorized original retry");
            var repaired=new List<OutboxRow>();var wrapTicks=0;
            // A tick that consumes its exact candidate budget can need one later tick to
            // observe end-of-round before the following tick scans the beginning again.
            while(wrapTicks<3 && (repaired.Count==0 || repaired.Any(row=>row.State!=2)))
            {
                await sync.TickAsync();wrapTicks++;
                repaired=await store.ReadAsync(tx=>tx.QueryAsync<OutboxRow>("SELECT * FROM [OutboxRow] WHERE [StreamId]=@p1 ORDER BY [EventSeq]",repair.StreamId));
            }
            Check.True(repaired.All(row=>row.State==2),"Cursor wrap revisits earlier repaired parent and then its ordered child");
            Check.Equal(2,repaired.Count,"Original repaired pair retained");
            Check.True(sink.ReceivedOrder.IndexOf(repaired[0].EventId)>=0 && sink.ReceivedOrder.IndexOf(repaired[0].EventId)<sink.ReceivedOrder.IndexOf(repaired[1].EventId),"Original parent reaches remote ACK before its child dispatch");
            Check.True(repaired.All(row=>original[row.EventId]==ImmutableOutbox(row)),"Repair preserves original bytes and identities");
            using(var cancel=new CancellationTokenSource())
            {
                var canceled=Task.Run(()=>sync.TickAsync(cancel.Token));cancel.CancelAfter(40);var canceledTimer=Stopwatch.StartNew();
                try{await canceled;}catch(OperationCanceledException){}
                Check.True(canceledTimer.ElapsedMilliseconds<2500,"Bounded scan cancellation completes within 2.5s");
                Check.True(!store.IsDegraded,"Cancellation leaves real store healthy");
            }
            cases.Add(new{BlockedStreams=blocked,OriginalEvents=blocked*2+1,IndependentSequence=after.Single(row=>row.EventId==independent.EventId).EventSeq,TicksToIndependent=tickCount,TickElapsedMs=times,ConcurrentReadMs=readMs,ConcurrentAdmissionMs=admissionMs,TickBoundMs=5000,ReadBoundMs=2500,AdmissionBoundMs=3000,BlockedOriginalBytesUnchanged=true,RepairWrap=true,RepairWrapTicks=wrapTicks,RepairWrapBoundTicks=3,ParentAcknowledgedBeforeChild=true,ContinuousTailEvents=appended.Count,ActuationCommands=fixture.Board.Commands.Count,ReadOnlyProbes=fixture.Board.ProbeCount,Remote="Substitute matching-receipt sink; no SQL backlog apply",Local="Real ACE 16 x64"});
        }
        await using(var fixture=await Fixture.CreateAsync(root,"backlog-expiry",sql))
        {
            await fixture.Sync.TickAsync();var sink=new BacklogReceiptSink();var store=fixture.Market.Store;
            var leased=SyntheticRow(fixture,"qualification:"+Guid.NewGuid().ToString("N"),1,1);
            leased.LeaseId=Guid.NewGuid().ToString("D");leased.LeaseUntilUtc=Time.Format(fixture.Clock.UtcNow.AddSeconds(30));await AddSyntheticAsync(store,fixture,leased);
            var sync=new SyncService(store,sink,fixture.Clock,maxScanCandidates:1,maxDependencyChecks:1);
            await sync.TickAsync();await sync.TickAsync();Check.True(!sink.Received.Contains(leased.EventId),"Unexpired lease remains unsent");
            fixture.Clock.Advance(TimeSpan.FromSeconds(31));await sync.TickAsync();Check.True(sink.Received.Contains(leased.EventId),"Expired earlier lease revisited after cursor wrap");
        }
        var context=new NonPumpingContext();var previous=SynchronizationContext.Current;var probe=new SchedulerProbe();SyncScheduler scheduler;
        try{SynchronizationContext.SetSynchronizationContext(context);scheduler=new SyncScheduler(probe,TimeSpan.FromMilliseconds(10));}
        finally{SynchronizationContext.SetSynchronizationContext(previous);}
        await probe.Ran.Task.WaitAsync(TimeSpan.FromSeconds(3));await scheduler.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(3));
        Check.True(probe.BackgroundContext&&context.Posts==0,"Scheduler starts outside a nonpumping caller SynchronizationContext");
        return new{Cases=cases,LeaseExpiryWrap=true,SchedulerBackgroundContext=true,SchemaChanged=false,Scope="Real ACE fairness/responsiveness; fake receipt sink, synthetic outbox, accelerated lease clock, no GUI/serial"};
    }
    private static Task<bool> AddSyntheticAsync(AccessStore store,Fixture fixture,OutboxRow row)=>store.WriteAsync("QualificationSyntheticAppend",Guid.NewGuid(),fixture.Clock.UtcNow,async tx=>
    {await tx.InsertAsync(new StreamRow{StreamId=row.StreamId,Version=row.StreamVersion});await tx.InsertAsync(row);return true;});
}
