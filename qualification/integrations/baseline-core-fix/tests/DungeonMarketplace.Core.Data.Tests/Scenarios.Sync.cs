using System.Text.Json;
using System.Text.Json.Nodes;
using DungeonMarketplace.Core;
using DungeonMarketplace.Persistence;

namespace DungeonMarketplace.Core.Data.Tests;

internal sealed class CountRow { public int Value{get;set;} }
internal sealed class PermissionRow { public int Sysadmin{get;set;}public int Owner{get;set;}public int CanCreate{get;set;}public int CanUpdateLedger{get;set;}public int CanDeleteLedger{get;set;} }
internal sealed class CountingSync(ISyncService inner):ISyncService
{
    internal int Calls;
    public async Task<SyncSnapshot> TickAsync(CancellationToken cancellationToken=default){Interlocked.Increment(ref Calls);return await inner.TickAsync(cancellationToken);}
    public Task<SyncSnapshot> GetStatusAsync(CancellationToken cancellationToken=default)=>inner.GetStatusAsync(cancellationToken);
}

internal static partial class Scenarios
{
    private static IReadOnlyList<Scenario> SyncCases=>[
        new("SY01","Both real stores available and exact row/hash/version convergence",SyncAvailableAsync),
        new("SY02","SQL client unavailable at boot; local cached sale and convergence",SyncOfflineAsync),
        new("SY03","Remote failure midway through a complete multi-event transaction",SyncMidBatchAsync),
        new("SY04","Real financial SQL commit then lost acknowledgement",SyncLostAckAsync),
        new("SY05","Durable lease survives sender loss and expires on reconstruction",SyncLeaseAsync),
        new("SY06","Restart with pending physical work; sync never reissues commands",SyncPendingAsync),
        new("SY07","Matching duplicate and altered payload identity",SyncDuplicatesAsync),
        new("SY08","Version conflict, dependent stream quarantine and audited original retry",SyncConflictAsync),
        new("SY09","Local acknowledgement failure after real SQL commit, no local bypass",SyncLocalFailureAsync),
        new("SY10","New events past watermark, bounded ticks and nonoverlapping sender",SyncWatermarkAsync),
        new("SYNC-SCHEMA","Unsupported/malformed envelopes and defensive caller mutation",SyncEnvelopeAsync),
        new("SYNC-BACKLOG","Fair ACE scan beyond 4096 blocked streams, bounded gate and round wrap",SyncBacklogAsync),
        new("CAT-CACHE","Separately versioned SQL catalog cache preserves local authority",CatalogCacheAsync),
        new("SQL-PERMISSIONS","Dedicated runtime permissions and immutable projection defenses",SqlPermissionsAsync)
    ];

    private static async Task<object> AssertConvergedAsync(Fixture fixture)
    {
        var local=await fixture.Market.Store.ReadAsync(async tx=>new
        {
            Ledger=await tx.AllAsync<LedgerRow>(),Holds=await tx.AllAsync<HoldRow>(),Slots=await tx.AllAsync<SlotRow>(),Purchases=await tx.AllAsync<PurchaseRow>(),Units=await tx.AllAsync<UnitRow>(),
            Attempts=await tx.AllAsync<AttemptRow>(),Resolutions=await tx.AllAsync<ResolutionRow>(),Audits=await tx.AllAsync<AuditRow>(),Movements=await tx.AllAsync<MovementRow>(),Outbox=await tx.AllAsync<OutboxRow>(),Streams=await tx.AllAsync<StreamRow>()
        });
        var receipts=await fixture.Sql.QueryAsync<SqlInboxRow>("SELECT * FROM DmpInbox WHERE TerminalId=@p1",fixture.Terminal);
        Check.Equal(local.Outbox.Count,receipts.Count,"All immutable events received exactly once");
        foreach(var row in local.Outbox)
        {var receipt=receipts.Single(item=>item.EventId==row.EventId);Check.True(receipt.PayloadHash==row.PayloadHash && receipt.TransactionId==row.TransactionId && receipt.StreamVersion==row.StreamVersion && receipt.PayloadBytes.AsSpan().SequenceEqual(Convert.FromBase64String(row.PayloadB64)),"Exact immutable bytes/hash/version");Check.Equal(2,row.State,"Local ACK follows matching receipt");}
        static void EqualRows<T>(IReadOnlyList<T> left,IReadOnlyList<T> right,string key)
        {
            Check.Equal(left.Count,right.Count,"Projection count "+typeof(T).Name);
            var property=typeof(T).GetProperty(key)!;
            foreach(var value in left)
            {
                var match=right.Single(row=>Equals(property.GetValue(value),property.GetValue(row)));
                Check.True(typeof(T).GetProperties().All(column=>Equals(column.GetValue(value),column.GetValue(match))),"Projection content "+typeof(T).Name);
            }
        }
        EqualRows(local.Ledger,await fixture.Sql.QueryAsync<LedgerRow>("SELECT * FROM DmpLedgerRow WHERE TerminalId=@p1",fixture.Terminal),"EntryId");
        EqualRows(local.Holds,await fixture.Sql.QueryAsync<HoldRow>("SELECT * FROM DmpHoldRow WHERE TerminalId=@p1",fixture.Terminal),"UnitId");
        EqualRows(local.Purchases,await fixture.Sql.QueryAsync<PurchaseRow>("SELECT * FROM DmpPurchaseRow WHERE TerminalId=@p1",fixture.Terminal),"PurchaseId");
        EqualRows(local.Units,await fixture.Sql.QueryAsync<UnitRow>("SELECT * FROM DmpUnitRow WHERE TerminalId=@p1",fixture.Terminal),"UnitId");
        EqualRows(local.Attempts,await fixture.Sql.QueryAsync<AttemptRow>("SELECT * FROM DmpAttemptRow WHERE TerminalId=@p1",fixture.Terminal),"AttemptId");
        EqualRows(local.Resolutions,await fixture.Sql.QueryAsync<ResolutionRow>("SELECT * FROM DmpResolutionRow WHERE TerminalId=@p1",fixture.Terminal),"ResolutionId");
        EqualRows(local.Audits,await fixture.Sql.QueryAsync<AuditRow>("SELECT * FROM DmpAuditRow WHERE TerminalId=@p1",fixture.Terminal),"AuditId");
        EqualRows(local.Movements,await fixture.Sql.QueryAsync<MovementRow>("SELECT * FROM DmpMovementRow WHERE TerminalId=@p1",fixture.Terminal),"MovementId");
        var slots=await fixture.Sql.QueryAsync<SlotRow>("SELECT * FROM DmpSlotRow WHERE TerminalId=@p1",fixture.Terminal);EqualRows(local.Slots.Where(row=>row.Revision>1).ToList(),slots,"SlotId");
        var streams=await fixture.Sql.QueryAsync<SqlStreamRow>("SELECT * FROM DmpStreams WHERE TerminalId=@p1",fixture.Terminal);
        Check.Equal(local.Streams.Count,streams.Count,"All aggregate streams projected");foreach(var stream in local.Streams)Check.Equal(checked((long)stream.Version),streams.Single(row=>row.StreamId==stream.StreamId).Version,"Contiguous stream version");
        return new {Receipts=receipts.Count,LedgerEntries=local.Ledger.Count,ActiveHeldCredits=checked((long)local.Holds.Where(row=>row.Status==0).Sum(row=>row.Credits)),
            PostedCredits=checked((long)local.Ledger.Sum(row=>row.Amount)),OnHand=local.Slots.Sum(row=>row.OnHand),Attempts=local.Attempts.Count,Resolutions=local.Resolutions.Count,Audits=local.Audits.Count,
            ExactEventBytesAndHashes=true,StreamVersions=streams.ToDictionary(row=>row.StreamId,row=>row.Version),ActuationCommands=fixture.Board.Commands.Count,ReadOnlyProbes=fixture.Board.ProbeCount};
    }

    private static async Task<object> SyncAvailableAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"sy01",sql);var stock=await fixture.StockAsync();var purchase=await fixture.BuyAsync(stock.Slot,3);
        Check.Equal(970L,(await fixture.WalletAsync()).PostedCredits,"Three unit debit");Check.Equal(3,fixture.Board.Commands.Count,"Three distinct actuation commands");
        var result=await fixture.Sync.TickAsync();Check.Equal(0,result.PendingCount,"All rows acknowledged");var projection=await AssertConvergedAsync(fixture);
        await fixture.ReopenAsync();Check.True((await fixture.Sync.GetStatusAsync()).LastSuccessUtc is not null,"Sync cursor durable on restart");
        return new {Purchase=purchase.PurchaseId,Projection=projection,DurableLastSuccess=true};
    }
    private static async Task<object> SyncOfflineAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"sy02",sql);var stock=await fixture.StockAsync();await fixture.Sync.TickAsync();
        var receiptsBefore=(await sql.QueryAsync<SqlInboxRow>("SELECT * FROM DmpInbox WHERE TerminalId=@p1",fixture.Terminal)).Count;
        fixture.Remote.Offline=true;await fixture.ReopenAsync();var purchase=await fixture.BuyAsync(stock.Slot);
        var pending=await fixture.Sync.TickAsync();Check.True(pending.PendingCount>0,"Offline outbox durable");
        Check.Equal(receiptsBefore,(await sql.QueryAsync<SqlInboxRow>("SELECT * FROM DmpInbox WHERE TerminalId=@p1",fixture.Terminal)).Count,"No remote effects while client unavailable");
        Check.Equal(990L,(await fixture.WalletAsync()).PostedCredits,"Offline local financial authority");
        fixture.Remote.Offline=false;fixture.Clock.Advance(TimeSpan.FromMinutes(3));Check.Equal(0,(await fixture.Sync.TickAsync()).PendingCount,"Offline replay converges");
        return new {Purchase=purchase.PurchaseId,OfflinePending=pending.PendingCount,RemoteReceiptsBefore=receiptsBefore,Projection=await AssertConvergedAsync(fixture),FaultBoundary="Client only; shared SQL kept running"};
    }
    private static async Task<object> SyncMidBatchAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"sy03",sql);
        var registration=(await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<OutboxRow>())).Single(row=>row.StreamId=="account:"+fixture.User.UserId.ToString("D"));
        sql.Sink.BeforeEventApply=index=>{if(index==1){sql.Sink.BeforeEventApply=null;throw new IOException("Injected remote transaction cut");}};
        var interrupted=await fixture.Sync.TickAsync();
        Check.Equal(0,(await sql.QueryAsync<SqlInboxRow>("SELECT * FROM DmpInbox WHERE TerminalId=@p1 AND TransactionId=@p2",fixture.Terminal,registration.TransactionId)).Count,"Whole group rolled back");
        Check.Equal(0,(await sql.QueryAsync<AccountProjectionRow>("SELECT * FROM DmpAccountProjectionRow WHERE TerminalId=@p1 AND UserId=@p2",fixture.Terminal,fixture.User.UserId.ToString("D"))).Count,"Projection rolled back with receipt");
        fixture.Clock.Advance(TimeSpan.FromMinutes(3));await fixture.Sync.TickAsync();return new {PendingAfterInjectedCut=interrupted.PendingCount,Group=registration.TransactionId,Projection=await AssertConvergedAsync(fixture)};
    }
    private static async Task<object> SyncLostAckAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"sy04",sql);var stock=await fixture.StockAsync();await fixture.Sync.TickAsync();var purchase=await fixture.BuyAsync(stock.Slot);
        var commits=0;sql.Sink.AfterCommitBeforeAcknowledgement=()=>{if(++commits==3){sql.Sink.AfterCommitBeforeAcknowledgement=null;throw new IOException("Injected loss after real SQL settlement commit");}};
        var interrupted=await fixture.Sync.TickAsync();var charges=await sql.QueryAsync<LedgerRow>("SELECT * FROM DmpLedgerRow WHERE TerminalId=@p1 AND Kind=@p2",fixture.Terminal,"Charge");
        Check.Equal(1,charges.Count,"Real charge committed before lost acknowledgement");Check.True(interrupted.PendingCount>0,"Local acknowledgement absent");
        fixture.Clock.Advance(TimeSpan.FromMinutes(3));await fixture.ReopenAsync();fixture.Clock.Advance(TimeSpan.FromMinutes(3));await fixture.Sync.TickAsync();
        Check.Equal(1,(await sql.QueryAsync<LedgerRow>("SELECT * FROM DmpLedgerRow WHERE TerminalId=@p1 AND Kind=@p2",fixture.Terminal,"Charge")).Count,"Lost ACK replay never double charges");
        return new {Purchase=purchase.PurchaseId,PendingAfterLostAck=interrupted.PendingCount,ChargeEffects=1,Projection=await AssertConvergedAsync(fixture)};
    }
    private static async Task<object> SyncLeaseAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"sy05",sql);fixture.Sync.AfterLeaseAcquired=()=>throw new IOException("Injected sender loss after durable claim");
        var crashed=false;try{await fixture.Sync.TickAsync();}catch(IOException){crashed=true;}Check.True(crashed,"Sender-loss seam reached");
        var leased=await fixture.Market.Store.ReadAsync(tx=>tx.QueryAsync<OutboxRow>("SELECT * FROM [OutboxRow] WHERE [State]=1"));Check.True(leased.Count>0,"Durable lease retained");
        await fixture.ReopenAsync();await fixture.Sync.TickAsync();Check.True((await fixture.Sync.GetStatusAsync()).PendingCount>0,"Unexpired old lease not stolen");
        fixture.Clock.Advance(TimeSpan.FromSeconds(31));await fixture.Sync.TickAsync();return new {LeaseId=leased[0].LeaseId,ClaimedEvents=leased.Count,Projection=await AssertConvergedAsync(fixture)};
    }
    private static async Task<object> SyncPendingAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"sy06",sql);var stock=await fixture.StockAsync();fixture.Board.Outcomes.Enqueue(HardwareOutcome.Accepted);fixture.Board.Outcomes.Enqueue(HardwareOutcome.Unknown);
        var purchase=await fixture.BuyAsync(stock.Slot,3);await fixture.ReopenAsync();await fixture.Sync.TickAsync();
        Check.Equal(2,fixture.Board.Commands.Count,"No physical replay on pending restart/sync");Check.Equal(10L,(await fixture.WalletAsync()).HeldCredits,"Unknown reservation remains");
        return new {Purchase=purchase.PurchaseId,RecoveryExtraActuationCommands=0,Projection=await AssertConvergedAsync(fixture)};
    }
    private static async Task<object> SyncDuplicatesAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"sy07",sql);await fixture.Sync.TickAsync();
        var rows=await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<OutboxRow>());var selected=rows.Single(row=>row.StreamId=="wallet:"+fixture.User.UserId.ToString("D"));var group=rows.Where(row=>row.TransactionId==selected.TransactionId).ToList();var batch=SyncService.ToBatch(group);
        var replay=Check.Success(await sql.Sink.ApplyAsync(batch),"Matching duplicate");Check.True(replay.All(receipt=>receipt.AlreadyApplied),"Duplicate returns original receipts");
        var changed=batch.Events.Select((item,index)=>{var bytes=item.PayloadUtf8;if(index==0)bytes[0]=(byte)'[';return new EventEnvelope(item.EventId,item.TransactionId,item.TerminalId,item.StreamId,item.StreamVersion,item.EventType,item.OccurredUtc,item.OperationId,bytes,Hashing.Bytes(bytes));}).ToList();
        Check.Equal(ResultCode.Conflict,(await sql.Sink.ApplyAsync(new EventBatch(batch.TransactionId,changed))).Code,"Altered duplicate quarantined");
        return new {DuplicateAlreadyApplied=true,ChangedPayloadConflict=true,Projection=await AssertConvergedAsync(fixture)};
    }
    private static async Task<object> SyncConflictAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"sy08",sql);await fixture.Sync.TickAsync();
        Check.Success(await fixture.Market.AdjustAsync(fixture.Context(),fixture.User.UserId,10),"First queued adjustment");Check.Success(await fixture.Market.AdjustAsync(fixture.Context(),fixture.User.UserId,20),"Dependent adjustment");
        var other=Check.Success(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana","independent","independent@example.com",fixture.Password),"Independent account");
        var pending=await fixture.Market.Store.ReadAsync(tx=>tx.QueryAsync<OutboxRow>("SELECT * FROM [OutboxRow] WHERE [State]=0 ORDER BY [EventSeq]"));
        var original=pending.First(row=>row.StreamId=="wallet:"+fixture.User.UserId.ToString("D"));
        await sql.ExecuteAdminAsync("UPDATE DmpStreams SET Version=99 WHERE TerminalId=@p1 AND StreamId=@p2",fixture.Terminal,original.StreamId);
        var conflict=await fixture.Sync.TickAsync();Check.True(conflict.ConflictCount>0 && conflict.PendingCount>0,"Conflict retained and dependent held");
        var independent=await sql.QueryAsync<LedgerRow>("SELECT * FROM DmpLedgerRow WHERE TerminalId=@p1 AND UserId=@p2",fixture.Terminal,other.UserId.ToString("D"));Check.Equal(1000L,checked((long)independent.Sum(row=>row.Amount)),"Independent stream progressed");
        Check.Equal(ResultCode.Forbidden,(await fixture.Market.RetrySyncConflictAsync(fixture.Context(fixture.Operator),Guid.Parse(original.TransactionId))).Code,"Operator cannot authorize sync repair");
        await sql.ExecuteAdminAsync("UPDATE DmpStreams SET Version=1 WHERE TerminalId=@p1 AND StreamId=@p2",fixture.Terminal,original.StreamId);
        Check.Success(await fixture.Market.RetrySyncConflictAsync(fixture.Context(fixture.Administrator,"Approved fixture repair of injected version; retry original bytes"),Guid.Parse(original.TransactionId)),"Authorized original replay");
        var retained=(await fixture.Market.Store.ReadAsync(tx=>tx.ByIdAsync<OutboxRow>("EventId",original.EventId)))!;
        Check.True(retained.PayloadB64==original.PayloadB64 && retained.PayloadHash==original.PayloadHash && retained.StreamVersion==original.StreamVersion,"Retry never rewrites event history");
        await fixture.Sync.TickAsync();return new {QuarantinedTransaction=original.TransactionId,IndependentUser=other.UserId,ConflictEvents=conflict.ConflictCount,ApprovedRetry=true,OriginalBytesUnchanged=true,Projection=await AssertConvergedAsync(fixture)};
    }
    private static async Task<object> SyncLocalFailureAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"sy09",sql);await fixture.Sync.TickAsync();Check.Success(await fixture.Market.AdjustAsync(fixture.Context(),fixture.User.UserId,5),"Queued adjustment");
        fixture.Market.Store.BeforeCommit=kind=>{if(kind=="AcknowledgeOutbox")throw new IOException("Injected local acknowledgement commit failure");};
        var pending=await fixture.Sync.TickAsync();Check.True(fixture.Market.Store.IsDegraded && pending.PendingCount>0,"Local ACK failure inhibits writes");
        Check.Equal(ResultCode.LocalStoreUnavailable,(await fixture.Market.AdjustAsync(fixture.Context(),fixture.User.UserId,5)).Code,"SQL availability cannot bypass local failure");
        var committed=await sql.QueryAsync<LedgerRow>("SELECT * FROM DmpLedgerRow WHERE TerminalId=@p1",fixture.Terminal);Check.Equal(1005L,checked((long)committed.Sum(row=>row.Amount)),"Remote effect already committed once");
        await fixture.ReopenAsync();fixture.Clock.Advance(TimeSpan.FromSeconds(31));await fixture.Sync.TickAsync();Check.Equal(0,fixture.Board.Commands.Count,"Sync recovery has no board work");
        return new {LocalPendingAfterRemoteCommit=pending.PendingCount,RemotePostedBeforeRetry=1005,Projection=await AssertConvergedAsync(fixture),RelatedPhysicalCommitCuts="X08-LOCAL-FAILURES"};
    }
    private static async Task<object> SyncWatermarkAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"sy10",sql);var entered=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);var release=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);var first=true;
        fixture.Remote.Intercept=async(batch,token)=>{if(first){first=false;entered.SetResult();await release.Task.WaitAsync(token);}return await sql.Sink.ApplyAsync(batch,token);};
        var sending=fixture.Sync.TickAsync();await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));var overlap=await fixture.Sync.TickAsync();Check.True(overlap.Running,"Overlapping tick observes existing sender");Check.Equal(1,fixture.Remote.Calls,"No parallel remote call");
        var created=Check.Success(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana","after-watermark","after-watermark@example.com",fixture.Password),"New event during remote I/O");release.SetResult();
        var firstResult=await sending;Check.Equal(2,firstResult.PendingCount,"New transaction beyond high watermark deferred");
        Check.Equal(0,(await sql.QueryAsync<AccountProjectionRow>("SELECT * FROM DmpAccountProjectionRow WHERE TerminalId=@p1 AND UserId=@p2",fixture.Terminal,created.UserId.ToString("D"))).Count,"No premature catalog/identity projection");
        await fixture.Sync.TickAsync();var projection=await AssertConvergedAsync(fixture);
        await using var bounded=await Fixture.CreateAsync(root,"sy10-bounded",sql);var small=new SyncService(bounded.Market.Store,bounded.Remote,bounded.Clock,2,8);
        var partial=await small.TickAsync();Check.True(partial.PendingCount>0,"Tick group budget enforced");
        var receipts=await sql.QueryAsync<SqlInboxRow>("SELECT * FROM DmpInbox WHERE TerminalId=@p1",bounded.Terminal);Check.True(receipts.Select(row=>row.TransactionId).Distinct().Count()<=2,"No more than configured groups");
        await small.TickAsync();Check.Equal(0,(await small.GetStatusAsync()).PendingCount,"Next bounded tick progresses");
        var timed=Check.Success(await bounded.Market.RegisterAsync(Guid.NewGuid(),"Ana","timer-user","timer-user@example.com",bounded.Password),"Timer event");var counting=new CountingSync(small);
        Check.Equal(TimeSpan.FromSeconds(120),SyncScheduler.NormalInterval,"Normal scheduler interval");await using(var scheduler=new SyncScheduler(counting,TimeSpan.FromMilliseconds(10)))
        {await WaitUntilAsync(async()=>(await small.GetStatusAsync()).PendingCount==0,"Accelerated scheduler executes real sync");}
        var calls=counting.Calls;await Task.Delay(40);Check.Equal(calls,counting.Calls,"Scheduler stops completely");
        return new {DeferredEvents=firstResult.PendingCount,NoOverlappingSender=true,TickMaxGroups=2,NormalIntervalSeconds=120,QualificationTimerOverrideMs=10,SchedulerCalls=calls,Projection=projection,TimerUser=timed.UserId};
    }

    private static async Task<object> SyncEnvelopeAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"envelope",sql);var rows=await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<OutboxRow>());var original=rows.First();var batch=SyncService.ToBatch(rows.Where(row=>row.TransactionId==original.TransactionId).ToList());var item=batch.Events[0];
        var unsupported=new EventEnvelope(item.EventId,item.TransactionId,item.TerminalId,item.StreamId,item.StreamVersion,item.EventType,item.OccurredUtc,item.OperationId,item.PayloadUtf8,item.PayloadHash,2);
        Check.Equal(ResultCode.Conflict,(await sql.Sink.ApplyAsync(new EventBatch(batch.TransactionId,[unsupported]))).Code,"Unsupported envelope schema permanent conflict");
        async Task MalformedAsync(Action<JsonObject> change)
        {
            var node=JsonNode.Parse(item.PayloadUtf8)!.AsObject();change(node);var bytes=JsonSerializer.SerializeToUtf8Bytes(node);
            var malformed=new EventEnvelope(item.EventId,item.TransactionId,item.TerminalId,item.StreamId,item.StreamVersion,item.EventType,item.OccurredUtc,item.OperationId,bytes,Hashing.Bytes(bytes));
            Check.Equal(ResultCode.Conflict,(await sql.Sink.ApplyAsync(new EventBatch(batch.TransactionId,[malformed]))).Code,"Malformed/version payload permanent conflict");
        }
        await MalformedAsync(node=>node["schemaVersion"]=99);await MalformedAsync(node=>node.Remove("schemaVersion"));await MalformedAsync(node=>node["ledger"]=null);await MalformedAsync(node=>node["accounts"]=new JsonArray((JsonNode?)null));
        var suppliedBytes=item.PayloadUtf8;var exposedCopy=item.PayloadUtf8;var suppliedList=batch.Events.ToList();
        var supplied=new EventEnvelope(item.EventId,item.TransactionId,item.TerminalId,item.StreamId,item.StreamVersion,item.EventType,item.OccurredUtc,item.OperationId,suppliedBytes,item.PayloadHash);
        suppliedList[0]=supplied;var mutableBatch=new EventBatch(batch.TransactionId,suppliedList);var applying=sql.Sink.ApplyAsync(mutableBatch);
        suppliedBytes[0]^=0x20;exposedCopy[0]^=0x20;suppliedList.Clear();Check.Success(await applying,"Caller mutations cannot change accepted bytes");
        var persisted=(await sql.QueryAsync<SqlInboxRow>("SELECT * FROM DmpInbox WHERE TerminalId=@p1 AND EventId=@p2",fixture.Terminal,item.EventId.ToString("D"))).Single();Check.True(persisted.PayloadBytes.AsSpan().SequenceEqual(item.PayloadUtf8),"Exact original bytes persisted");
        await fixture.Sync.TickAsync();return new {UnsupportedEnvelopeRejected=true,UnsupportedPayloadRejected=true,NullCollectionsRejected=true,CallerByteAndListMutationIsolated=true,Projection=await AssertConvergedAsync(fixture)};
    }
    private static async Task<object> CatalogCacheAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"cache",sql);var stock=await fixture.StockAsync();await fixture.BuyAsync(stock.Slot);
        var before=await fixture.WalletAsync();var row=(await fixture.Market.GetProductsAsync()).Single();
        var changed=new ProductSnapshot(row.ProductId,row.Source,"Potion revised",row.Description,"en","en",false,0,row.Revision);
        Check.Success(await sql.Sink.ImportAsync(changed),"Actual central catalog revision");Check.Success(await fixture.Market.RefreshCatalogAsync(fixture.Administrator.SessionId),"Atomic catalog cache refresh");
        var after=(await fixture.Market.GetProductsAsync()).Single(product=>product.ProductId==row.ProductId);Check.Equal(10L,after.PriceCredits,"Remote catalog cannot overwrite local retail price");Check.True(after.Approved,"Remote catalog cannot revoke local approval");
        Check.Equal(before,await fixture.WalletAsync(),"Remote catalog never overwrites wallet");Check.Equal(2,(await fixture.Market.GetSlotsAsync()).Single(slot=>slot.SlotId==stock.Slot.SlotId).OnHand,"Remote catalog never overwrites onhand");
        await fixture.Sync.TickAsync();return new {Product=after.ProductId,PriceCredits=after.PriceCredits,SourceMasterRefresh=true,WalletUnchanged=true,StockUnchanged=true,Projection=await AssertConvergedAsync(fixture)};
    }
    private static async Task<object> SqlPermissionsAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"permissions",sql);await fixture.Sync.TickAsync();
        var permission=(await sql.QueryAsync<PermissionRow>("SELECT CAST(IS_SRVROLEMEMBER('sysadmin') AS int) AS Sysadmin, CAST(IS_MEMBER('db_owner') AS int) AS Owner, CAST(HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CREATE TABLE') AS int) AS CanCreate, CAST(HAS_PERMS_BY_NAME('dbo.DmpLedgerRow','OBJECT','UPDATE') AS int) AS CanUpdateLedger, CAST(HAS_PERMS_BY_NAME('dbo.DmpLedgerRow','OBJECT','DELETE') AS int) AS CanDeleteLedger")).Single();
        Check.True(permission.Sysadmin==0&&permission.Owner==0&&permission.CanCreate==0&&permission.CanUpdateLedger==0&&permission.CanDeleteLedger==0,"Scoped append-only runtime permissions");
        var denied=false;try{await sql.Sink.Gateway.Update("UPDATE DmpLedgerRow SET Amount=0 WHERE TerminalId=@p1",SqlEventSink.P(fixture.Terminal));}catch(Microsoft.Data.SqlClient.SqlException error)when(error.Number==229){denied=true;}Check.True(denied,"SQL blocks historical ledger overwrite");
        var ledger=(await sql.QueryAsync<LedgerRow>("SELECT * FROM DmpLedgerRow WHERE TerminalId=@p1",fixture.Terminal)).Single();var stream=(await sql.QueryAsync<SqlStreamRow>("SELECT * FROM DmpStreams WHERE TerminalId=@p1 AND StreamId=@p2",fixture.Terminal,"wallet:"+fixture.User.UserId.ToString("D"))).Single();
        var changed=Clone(ledger);changed.Amount+=5;var packet=new ProjectionPacket{Aggregate="wallet",SubjectId=ledger.UserId,Ledger=[changed]};var bytes=JsonSerializer.SerializeToUtf8Bytes(packet,ProjectionJson.Options);var transaction=Guid.NewGuid();
        var result=await sql.Sink.ApplyAsync(new EventBatch(transaction,[new EventEnvelope(Guid.NewGuid(),transaction,fixture.Terminal,stream.StreamId,stream.Version+1,"CreditAdjusted",fixture.Clock.UtcNow,Guid.NewGuid(),bytes,Hashing.Bytes(bytes))]));
        Check.Equal(ResultCode.Conflict,result.Code,"Later event cannot rewrite same historical effect");
        Check.Equal(1000L,checked((long)(await sql.QueryAsync<LedgerRow>("SELECT * FROM DmpLedgerRow WHERE TerminalId=@p1",fixture.Terminal)).Sum(row=>row.Amount)),"Original history preserved");
        return new {permission.Sysadmin,permission.Owner,permission.CanCreate,permission.CanUpdateLedger,permission.CanDeleteLedger,OverwritePermissionDenied=true,ImmutableProjectionConflict=true};
    }
}
