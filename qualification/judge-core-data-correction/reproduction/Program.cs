using System.Data.OleDb;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Persistence;

internal static class Program
{
    internal static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private static async Task<int> Main(string[] args)
    {
        if (args.Length != 2) return 2;
        try
        {
            var cases = new List<object>();
            cases.Add(await AtomicAndWatermarkAsync(args[0]));
            cases.Add(await LeaseRevalidationAsync(args[0]));
            cases.Add(await FrontierRevalidationAsync(args[0]));
            await File.WriteAllTextAsync(args[1], JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow, Passed = true,
                Runtime = RuntimeInformation.FrameworkDescription, Architecture = RuntimeInformation.ProcessArchitecture.ToString(),
                CoreSha256 = Hash(typeof(EventBatch).Assembly.Location), PersistenceSha256 = Hash(typeof(SyncService).Assembly.Location),
                Scope = "Real ACE; exact corrected sender; substitute receipt sink; synthetic outbox; no SQL/hardware/GUI", Cases = cases }, Json));
            Console.WriteLine("129-stream correction checks PASS"); return 0;
        }
        catch (Exception failure)
        {
            await File.WriteAllTextAsync(args[1], JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow, Passed = false,
                SafeError = failure.GetType().Name, Assertion = failure is ReviewAssertion ? failure.Message : null }, Json));
            Console.WriteLine("Focused correction check failed: " + failure.GetType().Name); return 1;
        }
    }
    private static async Task<object> AtomicAndWatermarkAsync(string root)
    {
        await using var fixture = await GroupFixture.CreateAsync(root, "atomic-cancel-watermark", false);
        var sink = new RecordingSink(fixture); var sync = new SyncService(fixture.Store, sink, new SystemClock(), maxScanCandidates:16);
        var initial = fixture.GroupRows(); var original = Identity(initial);
        await sync.TickAsync();
        Require(sink.Calls.Count == 0 && fixture.GroupRows().All(row => row.State == 0), "129 frontiers do not split into a 128-event claim");
        var canceled = false;
        using (var stop = new CancellationTokenSource())
        {
            stop.Cancel(); try { await sync.TickAsync(stop.Token); } catch (OperationCanceledException) { canceled = true; }
        }
        Require(canceled && !fixture.Store.IsDegraded && fixture.GroupRows().All(row => row.State == 0), "Cancellation preserves pending complete group and store health");
        var tail = fixture.AppendTail();
        await sync.TickAsync();
        Require(sink.Calls.Count == 1 && sink.Calls[0].EventCount == 129, "Resumed inspection claims and sends all 129 events once");
        Require(fixture.GroupRows().All(row => row.State == 2), "Complete group ACK is atomic");
        Require(fixture.Rows().Single(row => row.EventId == tail).State == 0, "Tail appended beyond captured watermark is not sent with old round");
        Require(original == Identity(fixture.GroupRows()), "Group bytes, IDs and versions remain unchanged");
        var tailTicks = 0;
        while (fixture.Rows().Single(row => row.EventId == tail).State != 2 && tailTicks < 4) { await sync.TickAsync(); tailTicks++; }
        Require(fixture.Rows().Single(row => row.EventId == tail).State == 2 && sink.Calls.Count == 2, "Later finite round sends the independent tail");
        return new { Id = "J-FIX-129-ATOMIC", Passed = true, GroupEvents = 129, DiscoveryBudget = 128,
            PendingAfterFirstTick = 129, CancellationPreservedPending = canceled, WholeGroupRemoteCalls = 1,
            TailDeferredUntilNextRound = true, TailTicksAfterGroup = tailTicks, OriginalIdentityUnchanged = true, Calls = sink.Calls };
    }
    private static async Task<object> LeaseRevalidationAsync(string root)
    {
        await using var fixture = await GroupFixture.CreateAsync(root, "changed-lease", false);
        var sink = new RecordingSink(fixture); var sync = new SyncService(fixture.Store, sink, new SystemClock(), maxScanCandidates:1);
        var original = Identity(fixture.GroupRows()); await sync.TickAsync(); Require(sink.Calls.Count == 0, "Lease case starts with partial discovery");
        var lease = Guid.NewGuid().ToString("D"); fixture.SetGroupLease(lease);
        await sync.TickAsync(); var rows = fixture.GroupRows();
        Require(sink.Calls.Count == 0 && rows.Count == 129 && rows.All(row => row.State == 1 && row.Lease == lease), "Atomic recheck never overwrites a newly active whole-group lease");
        Require(original == Identity(rows) && !fixture.Store.IsDegraded, "Lease revalidation preserves bytes and store health");
        return new { Id = "J-FIX-129-LEASE", Passed = true, GroupEvents = 129, RemoteCalls = 0,
            ActiveLeasePreserved = true, WholeGroupUnchanged = true, FaultBoundary = "Direct qualification metadata lease update between inspection ticks" };
    }
    private static async Task<object> FrontierRevalidationAsync(string root)
    {
        await using var fixture = await GroupFixture.CreateAsync(root, "changed-frontier", true);
        var sink = new RecordingSink(fixture); var sync = new SyncService(fixture.Store, sink, new SystemClock(), maxScanCandidates:1);
        var original = Identity(fixture.GroupRows()); await sync.TickAsync(); Require(sink.Calls.Count == 0, "Frontier case starts with 128 checked streams");
        fixture.InvalidateCheckedPredecessor(); await sync.TickAsync(); var rows = fixture.GroupRows();
        Require(sink.Calls.Count == 0 && rows.Count == 129 && rows.All(row => row.State == 0 && row.Lease.Length == 0), "Final atomic frontier recheck stops the entire 129-event claim");
        Require(original == Identity(rows) && !fixture.Store.IsDegraded, "Changed predecessor causes no partial claim or payload mutation");
        return new { Id = "J-FIX-129-FRONTIER", Passed = true, GroupEvents = 129, RemoteCalls = 0,
            NoPartialClaim = true, RecheckedPreviouslyInspectedStream = true,
            FaultBoundary = "Synthetic direct State2-to-State3 predecessor mutation after discovery; normal product never unsends terminal ACK history" };
    }
    internal static void Require(bool condition, string name) { if (!condition) throw new ReviewAssertion(name); }
    private static string Identity(IReadOnlyList<EventRow> rows) => JsonSerializer.Serialize(rows.Select(row => new { row.Sequence,row.EventId,row.Transaction,row.Stream,row.Version,row.Bytes,row.Hash }));
    private static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)); }
}
internal sealed class ReviewAssertion(string text) : Exception(text);
internal sealed record EventRow(int Sequence,string EventId,string Transaction,string Stream,decimal Version,string Bytes,string Hash,int State,string Lease);
internal sealed record RemoteCall(string Transaction,int EventCount,bool WholeGroupLeased,bool OutsideLocalTransaction);
internal sealed class RecordingSink(GroupFixture fixture) : IRemoteEventSink
{
    internal readonly List<RemoteCall> Calls = [];
    public Task<Result<IReadOnlyList<RemoteReceipt>>> ApplyAsync(EventBatch batch,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested(); var rows = fixture.Rows().Where(row => row.Transaction == batch.TransactionId.ToString("D")).ToList();
        var whole = rows.Count == batch.Events.Count && rows.All(row => row.State == 1 && row.Lease.Length > 0) && rows.Select(row => row.Lease).Distinct().Count() == 1;
        Program.Require(whole && fixture.Store.ActiveTransactions == 0, "Remote port sees one committed whole-group lease outside Access transaction");
        Calls.Add(new RemoteCall(batch.TransactionId.ToString("D"),batch.Events.Count,whole,true));
        IReadOnlyList<RemoteReceipt> receipts = batch.Events.Select(item => new RemoteReceipt(item.EventId,item.PayloadHash,item.StreamVersion,false)).ToArray();
        return Task.FromResult(new Result<IReadOnlyList<RemoteReceipt>>(ResultCode.Succeeded,receipts));
    }
}
internal sealed class GroupFixture : IAsyncDisposable
{
    internal readonly AccessStore Store; private readonly string _connection; private readonly string _group;
    private readonly string? _firstParent;
    private GroupFixture(AccessStore store,string connection,string group,string? firstParent) { Store=store;_connection=connection;_group=group;_firstParent=firstParent; }
    internal static async Task<GroupFixture> CreateAsync(string root,string name,bool predecessors)
    {
        var directory = Path.Combine(Path.GetFullPath(root),name); if(Directory.Exists(directory)) throw new InvalidOperationException("Fresh judge fixture required.");
        Directory.CreateDirectory(directory); var path = Path.Combine(directory,"local.accdb");
        var store = await AccessStore.OpenAsync(path,"DMP-JFIX-"+Guid.NewGuid().ToString("N"));
        var connection = new OleDbConnectionStringBuilder { Provider="Microsoft.ACE.OLEDB.16.0",DataSource=path }.ConnectionString;
        var group = Guid.NewGuid().ToString("D"); string? firstParent = null;
        using(var database = new OleDbConnection(connection))
        {
            database.Open(); using var transaction = database.BeginTransaction(); var streams = Enumerable.Range(0,129).Select(_=>"audit:"+Guid.NewGuid().ToString("D")).ToArray();
            using(var insert = new OleDbCommand("INSERT INTO [StreamRow] ([StreamId],[Version]) VALUES (?,?)",database,transaction))
            {
                insert.Parameters.Add("stream",OleDbType.VarWChar,100); var version=insert.Parameters.Add("version",OleDbType.Decimal);version.Precision=19;version.Scale=0;version.Value=predecessors?2m:1m;
                foreach(var stream in streams){insert.Parameters[0].Value=stream;insert.ExecuteNonQuery();}
            }
            if(predecessors)foreach(var stream in streams){var id=Guid.NewGuid().ToString("D");firstParent??=id;Insert(database,transaction,store.TerminalId,id,Guid.NewGuid().ToString("D"),stream,1,2);}
            foreach(var stream in streams)Insert(database,transaction,store.TerminalId,Guid.NewGuid().ToString("D"),group,stream,predecessors?2:1,0);
            transaction.Commit();
        }
        return new GroupFixture(store,connection,group,firstParent);
    }
    internal List<EventRow> Rows()
    {
        using var connection=new OleDbConnection(_connection);connection.Open();using var query=new OleDbCommand("SELECT [EventSeq],[EventId],[TransactionId],[StreamId],[StreamVersion],[PayloadB64],[PayloadHash],[State],[LeaseId] FROM [OutboxRow] ORDER BY [EventSeq]",connection);using var reader=query.ExecuteReader();var rows=new List<EventRow>();
        while(reader!.Read())rows.Add(new EventRow(Convert.ToInt32(reader.GetValue(0)),reader.GetString(1),reader.GetString(2),reader.GetString(3),Convert.ToDecimal(reader.GetValue(4)),reader.GetString(5),reader.GetString(6),Convert.ToInt32(reader.GetValue(7)),reader.GetString(8)));
        return rows;
    }
    internal List<EventRow> GroupRows()=>Rows().Where(row=>row.Transaction==_group).ToList();
    internal string AppendTail()
    {
        using var connection=new OleDbConnection(_connection);connection.Open();using var transaction=connection.BeginTransaction();var stream="audit:"+Guid.NewGuid().ToString("D");var id=Guid.NewGuid().ToString("D");
        using(var insert=new OleDbCommand("INSERT INTO [StreamRow] ([StreamId],[Version]) VALUES (?,?)",connection,transaction)){insert.Parameters.Add("stream",OleDbType.VarWChar,100).Value=stream;var version=insert.Parameters.Add("version",OleDbType.Decimal);version.Precision=19;version.Scale=0;version.Value=1m;insert.ExecuteNonQuery();}
        Insert(connection,transaction,Store.TerminalId,id,Guid.NewGuid().ToString("D"),stream,1,0);transaction.Commit();return id;
    }
    internal void SetGroupLease(string lease)
    {
        using var connection=new OleDbConnection(_connection);connection.Open();using var transaction=connection.BeginTransaction();using var update=new OleDbCommand("UPDATE [OutboxRow] SET [State]=1,[LeaseId]=?,[LeaseUntilUtc]=? WHERE [TransactionId]=?",connection,transaction);
        update.Parameters.Add("lease",OleDbType.VarWChar,36).Value=lease;update.Parameters.Add("expiry",OleDbType.VarWChar,40).Value=DateTimeOffset.UtcNow.AddHours(1).ToString("O");update.Parameters.Add("group",OleDbType.VarWChar,36).Value=_group;Program.Require(update.ExecuteNonQuery()==129,"Fixture changes the complete lease atomically");transaction.Commit();
    }
    internal void InvalidateCheckedPredecessor()
    {
        using var connection=new OleDbConnection(_connection);connection.Open();using var update=new OleDbCommand("UPDATE [OutboxRow] SET [State]=3 WHERE [EventId]=? AND [State]=2",connection);update.Parameters.Add("event",OleDbType.VarWChar,36).Value=_firstParent!;Program.Require(update.ExecuteNonQuery()==1,"Fixture changes the already checked first stream predecessor");
    }
    private static void Insert(OleDbConnection connection,OleDbTransaction transaction,string terminal,string id,string group,string stream,int version,int state)
    {
        var bytes=JsonSerializer.SerializeToUtf8Bytes(new ProjectionPacket { Aggregate="audit",SubjectId=stream.Split(':')[1] },new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase});
        using var insert=new OleDbCommand("INSERT INTO [OutboxRow] ([EventId],[TransactionId],[TerminalId],[StreamId],[StreamVersion],[EventType],[OccurredUtc],[OperationId],[PayloadB64],[PayloadHash],[State],[LeaseId],[LeaseUntilUtc],[Attempts],[NextAttemptUtc],[ConflictReason]) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)",connection,transaction);
        insert.Parameters.Add("event",OleDbType.VarWChar,36);insert.Parameters.Add("group",OleDbType.VarWChar,36);insert.Parameters.Add("terminal",OleDbType.VarWChar,64);insert.Parameters.Add("stream",OleDbType.VarWChar,100);var value=insert.Parameters.Add("version",OleDbType.Decimal);value.Precision=19;value.Scale=0;insert.Parameters.Add("type",OleDbType.VarWChar,64);insert.Parameters.Add("utc",OleDbType.VarWChar,40);insert.Parameters.Add("operation",OleDbType.VarWChar,36);insert.Parameters.Add("bytes",OleDbType.LongVarWChar);insert.Parameters.Add("hash",OleDbType.VarWChar,64);insert.Parameters.Add("state",OleDbType.Integer);insert.Parameters.Add("lease",OleDbType.VarWChar,36);insert.Parameters.Add("expiry",OleDbType.VarWChar,40);insert.Parameters.Add("attempts",OleDbType.Integer);insert.Parameters.Add("retry",OleDbType.VarWChar,40);insert.Parameters.Add("reason",OleDbType.VarWChar,64);
        object[] values=[id,group,terminal,stream,(decimal)version,"JudgeMultiStream",DateTimeOffset.UtcNow.ToString("O"),"",Convert.ToBase64String(bytes),Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),state,"","",0,"",""];
        for(var index=0;index<values.Length;index++)insert.Parameters[index].Value=values[index];Program.Require(insert.ExecuteNonQuery()==1,"Fixture event insert");
    }
    public async ValueTask DisposeAsync()=>await Store.DisposeAsync();
}
