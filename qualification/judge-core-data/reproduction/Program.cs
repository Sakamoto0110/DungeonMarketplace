using System.Data.OleDb;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Persistence;

internal static class Program
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private static void Inspect(string root, string output)
    {
        var reports = new List<object>();
        foreach (var name in new[] { "blocked-4096", "control-4095" })
        {
            using var connection = new OleDbConnection(new OleDbConnectionStringBuilder { Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = Path.Combine(root, name, "local.accdb") }.ConnectionString);
            connection.Open();
            List<object> Read(string predicate)
            {
                using var command = new OleDbCommand("SELECT TOP 8 [EventSeq],[StreamId],[StreamVersion],[State],[TransactionId] FROM [OutboxRow] WHERE " + predicate + " ORDER BY [EventSeq]", connection);
                using var reader = command.ExecuteReader(); var rows = new List<object>();
                while (reader!.Read()) rows.Add(new { EventSeq = reader.GetValue(0), StreamId = reader.GetValue(1), Version = reader.GetValue(2), State = reader.GetValue(3), TransactionId = reader.GetValue(4) });
                return rows;
            }
            var comparisons = new List<object>();
            using var context = new NekoLib.Data.Query.QueryExecutionContext(new NekoLib.Data.Connection.DbConnectionAbstractFactory<OleDbConnection>(connection.ConnectionString), new NekoLib.Data.Query.AccessQueryTranslator());
            var gateway = new NekoLib.Data.Gateway.DatabaseGateway(context);
            foreach (var number in new[] { 2, 2502, 4097 })
            {
                using var candidateQuery = new OleDbCommand("SELECT TOP 1 [StreamId],[TransactionId] FROM [OutboxRow] WHERE [StreamVersion]=? AND [StreamId] LIKE 'wallet:%'", connection);
                candidateQuery.Parameters.Add("version", OleDbType.Integer).Value = number;
                string? streamId = null, transactionId = null;
                using (var candidateReader = candidateQuery.ExecuteReader()) if (candidateReader!.Read()) { streamId = candidateReader.GetString(0); transactionId = candidateReader.GetString(1); }
                if (streamId is null) continue;
                using var count = new OleDbCommand("SELECT COUNT(*) FROM [OutboxRow] WHERE [StreamId]=? AND [StreamVersion]<? AND [TransactionId]<>? AND [State]<>2", connection);
                count.Parameters.Add("stream", OleDbType.VarWChar, 100).Value = streamId;
                var numeric = count.Parameters.Add("version", OleDbType.Decimal); numeric.Precision = 19; numeric.Scale = 0; numeric.Value = (decimal)number;
                count.Parameters.Add("transaction", OleDbType.VarWChar, 36).Value = transactionId!;
                var rawCount = Convert.ToInt32(count.ExecuteScalar());
                using var literalQuery = new OleDbCommand("SELECT COUNT(*) FROM [OutboxRow] WHERE [StreamId]='" + streamId + "' AND [StreamVersion]<" + number + " AND [TransactionId]<>'" + transactionId + "' AND [State]<>2", connection);
                var literalCount = Convert.ToInt32(literalQuery.ExecuteScalar());
                using var diagnostic = new OleDbCommand("SELECT TOP 1 [StreamVersion],([StreamVersion]<" + number + ") AS TestVersion,([TransactionId]<>'" + transactionId + "') AS TestTransaction,([State]<>2) AS TestState FROM [OutboxRow] ORDER BY [EventSeq]", connection);
                object? firstExpression = null; using(var diagnosticReader=diagnostic.ExecuteReader()) if(diagnosticReader!.Read()) firstExpression = new { StoredVersion=diagnosticReader.GetValue(0),VersionPredicate=diagnosticReader.GetValue(1),TransactionPredicate=diagnosticReader.GetValue(2),StatePredicate=diagnosticReader.GetValue(3) };
                var mapped = gateway.GetDto<OutboxRow>("SELECT TOP 1 * FROM [OutboxRow] WHERE [StreamId]=@p1 AND [StreamVersion]<@p2 AND [TransactionId]<>@p3 AND [State]<>2",
                    new Dictionary<string, object?> { ["@p1"] = streamId, ["@p2"] = new NekoLib.Data.DbParameterSpec((decimal)number) { DbType = System.Data.DbType.Decimal, Precision = 19, Scale = 0 }, ["@p3"] = transactionId }).GetAwaiter().GetResult();
                comparisons.Add(new { Version = number, CandidateStream = streamId, CandidateTransaction = transactionId, FirstRowPredicates = firstExpression, RawBlockingCount = rawCount, LiteralBlockingCount = literalCount, GatewayBlockingCount = mapped.Count, FirstVersion = mapped.FirstOrDefault()?.StreamVersion });
            }
            reports.Add(new { Name = name, CompletedOrConflict = Read("[State]<>0"), FirstPending = Read("[State]=0"), BlockingComparisons = comparisons });
        }
        File.WriteAllText(output, JsonSerializer.Serialize(reports, Json));
    }
    private static async Task GateAsync(string path, string output)
    {
        string terminal;
        using (var connection = new OleDbConnection(new OleDbConnectionStringBuilder { Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = path }.ConnectionString))
        {
            connection.Open(); using var query = new OleDbCommand("SELECT [TerminalId] FROM [SchemaRow] WHERE [SchemaId]=1", connection);
            terminal = (string)query.ExecuteScalar()!;
        }
        await using var store = await AccessStore.OpenAsync(path, terminal);
        var remote = new RecordingSink(); var sync = new SyncService(store, remote, new ReviewClock());
        var timer = System.Diagnostics.Stopwatch.StartNew();
        var sending = Task.Run(() => sync.TickAsync());
        await Task.Delay(1000);
        var transactionObserved = store.ActiveTransactions;
        var queryTimer = System.Diagnostics.Stopwatch.StartNew();
        var status = await sync.GetStatusAsync(); var readMs = queryTimer.ElapsedMilliseconds;
        await sending;
        await File.WriteAllTextAsync(output, JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow,
            ActiveTransactionsWhenReadQueued = transactionObserved, ReadQueuedAfterMs = 1000,
            QueuedStatusReadElapsedMs = readMs, TickElapsedMs = timer.ElapsedMilliseconds,
            status.PendingCount, status.ConflictCount, RemoteCalls = remote.Calls,
            Scope = "One further tick on the existing blocked-4096 judge fixture; no new business event or remote mutation",
            SlowTransactionConfirmed = transactionObserved > 0 && readMs > 1000 }, Json));
    }
    private static void Preconditions(string root, string output)
    {
        var reports = new List<object>();
        foreach (var name in new[] { "blocked-4096", "control-4095" })
        {
            using var connection = new OleDbConnection(new OleDbConnectionStringBuilder { Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = Path.Combine(root, name, "local.accdb") }.ConnectionString);
            connection.Open();
            using var command = new OleDbCommand("SELECT [EventSeq],[StreamId],[StreamVersion],[State],[TransactionId],[LeaseId],[LeaseUntilUtc],[NextAttemptUtc] FROM [OutboxRow] ORDER BY [EventSeq]", connection);
            using var reader = command.ExecuteReader();
            var rows = new List<(int Seq,string Stream,decimal Version,int State,string Transaction,bool NoLeaseOrRetry)>();
            while(reader!.Read()) rows.Add((Convert.ToInt32(reader.GetValue(0)),reader.GetString(1),Convert.ToDecimal(reader.GetValue(2)),Convert.ToInt32(reader.GetValue(3)),reader.GetString(4),reader.GetString(5).Length==0&&reader.GetString(6).Length==0&&reader.GetString(7).Length==0));
            var parents = rows.Where(row=>row.State==3).ToDictionary(row=>row.Stream);
            var pending = rows.Where(row=>row.State is 0 or 1).ToList();
            var children = pending.Where(row=>row.Stream.StartsWith("wallet:")).ToList();
            var independent = rows.Single(row=>row.Stream.StartsWith("account:"));
            var top = pending.Take(4096).ToList();
            reports.Add(new { Name=name, TotalEvents=rows.Count, ConflictParents=parents.Count, PendingChildren=children.Count,
                EveryChildHasEarlierConflictingParent=children.All(row=>parents.TryGetValue(row.Stream,out var parent)&&parent.Version==1&&row.Version==2&&parent.Seq<row.Seq&&parent.Transaction!=row.Transaction&&parent.State==3),
                AllPendingHaveNoLeaseOrBackoff=pending.All(row=>row.NoLeaseOrRetry), IndependentSequence=independent.Seq, IndependentState=independent.State,
                PendingWindowCount=top.Count, IndependentInCurrentPendingWindow=top.Any(row=>row.Seq==independent.Seq),
                FirstChildSequence=children.Min(row=>row.Seq),LastChildSequence=children.Max(row=>row.Seq),
                PendingQuery="SELECT TOP 4096 * FROM OutboxRow WHERE State=0 OR State=1 ORDER BY EventSeq",
                BlockerPredicate="same StreamId; earlier StreamVersion; different TransactionId; State<>2",
                Note="Snapshot after reproduction; control independent is already acknowledged, while blocked independent remains pending" });
        }
        File.WriteAllText(output,JsonSerializer.Serialize(reports,Json));
    }
    private static async Task<int> Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "inspect") { Inspect(args[1], args[2]); return 0; }
        if (args.Length == 3 && args[0] == "gate") { await GateAsync(args[1], args[2]); return 0; }
        if (args.Length == 3 && args[0] == "preconditions") { Preconditions(args[1], args[2]); return 0; }
        if (args.Length != 2) return 2;
        try
        {
            var blocked = await RunAsync(args[0], "blocked-4096", 4096, 2);
            var control = await RunAsync(args[0], "control-4095", 4095, 1);
            var reproduced = blocked.IndependentStates.All(state => state == 0) && blocked.RemoteCalls == 0
                && control.IndependentStates.Single() == 2 && control.RemoteCalls == 1;
            var report = new { Utc = DateTimeOffset.UtcNow, Runtime = RuntimeInformation.FrameworkDescription,
                Architecture = RuntimeInformation.ProcessArchitecture.ToString(), Reproduced = reproduced,
                ProductCoreSha256 = Hash(typeof(EventBatch).Assembly.Location),
                ProductPersistenceSha256 = Hash(typeof(SyncService).Assembly.Location),
                Fixture = "Real ACE sender schema with synthetic outbox; remote receipt sink is a substitute, zero SQL/hardware/GUI",
                Blocked = blocked, Control = control };
            await File.WriteAllTextAsync(args[1], JsonSerializer.Serialize(report, Json));
            Console.WriteLine("Large-backlog starvation reproduced: " + reproduced);
            return reproduced ? 0 : 1;
        }
        catch (Exception exception)
        {
            Console.WriteLine(JsonSerializer.Serialize(new { Passed = false, SafeError = exception.GetType().Name, exception.HResult }));
            return 1;
        }
    }
    private static async Task<CaseReport> RunAsync(string root, string name, int descendants, int ticks)
    {
        var directory = Path.Combine(Path.GetFullPath(root), name);
        if (Directory.Exists(directory)) throw new InvalidOperationException("Fresh reproduction fixture required.");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "local.accdb");
        await using var store = await AccessStore.OpenAsync(path, "DMP-JUDGE-" + name + "-" + Guid.NewGuid().ToString("N"));
        var blockedSubject = Guid.NewGuid().ToString("D");
        var independentSubject = Guid.NewGuid().ToString("D");
        var blockedStream = "wallet:" + blockedSubject;
        var independentStream = "account:" + independentSubject;
        var independentEvent = Guid.NewGuid().ToString("D");
        var connectionString = new OleDbConnectionStringBuilder { Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = path }.ConnectionString;
        using (var connection = new OleDbConnection(connectionString))
        {
            connection.Open();
            using var transaction = connection.BeginTransaction();
            using (var stream = new OleDbCommand("INSERT INTO [StreamRow] ([StreamId],[Version]) VALUES (?,?)", connection, transaction))
            {
                stream.Parameters.Add("id", OleDbType.VarWChar, 100); var version = stream.Parameters.Add("version", OleDbType.Decimal); version.Precision = 19; version.Scale = 0;
                // Each blocked stream has only versions 1 and 2, isolating the scan from large-version comparisons.
                stream.Parameters[0].Value = independentStream; version.Value = 1m; stream.ExecuteNonQuery();
            }
            using var insert = new OleDbCommand("INSERT INTO [OutboxRow] ([EventId],[TransactionId],[TerminalId],[StreamId],[StreamVersion],[EventType],[OccurredUtc],[OperationId],[PayloadB64],[PayloadHash],[State],[LeaseId],[LeaseUntilUtc],[Attempts],[NextAttemptUtc],[ConflictReason]) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)", connection, transaction);
            insert.Parameters.Add("event", OleDbType.VarWChar, 36); insert.Parameters.Add("transaction", OleDbType.VarWChar, 36);
            insert.Parameters.Add("terminal", OleDbType.VarWChar, 64); insert.Parameters.Add("stream", OleDbType.VarWChar, 100);
            var streamVersion = insert.Parameters.Add("version", OleDbType.Decimal); streamVersion.Precision = 19; streamVersion.Scale = 0;
            insert.Parameters.Add("type", OleDbType.VarWChar, 64); insert.Parameters.Add("time", OleDbType.VarWChar, 40);
            insert.Parameters.Add("operation", OleDbType.VarWChar, 36); insert.Parameters.Add("bytes", OleDbType.LongVarWChar);
            insert.Parameters.Add("hash", OleDbType.VarWChar, 64); insert.Parameters.Add("state", OleDbType.Integer);
            insert.Parameters.Add("lease", OleDbType.VarWChar, 36); insert.Parameters.Add("expiry", OleDbType.VarWChar, 40);
            insert.Parameters.Add("attempts", OleDbType.Integer); insert.Parameters.Add("retry", OleDbType.VarWChar, 40);
            insert.Parameters.Add("conflict", OleDbType.VarWChar, 64);
            void Add(string eventId, string stream, string subject, int version, int state)
            {
                var payload = JsonSerializer.SerializeToUtf8Bytes(new { schemaVersion = 1, aggregate = stream.StartsWith("wallet:") ? "wallet" : "account", subjectId = subject,
                    accounts = Array.Empty<object>(), ledger = Array.Empty<object>(), holds = Array.Empty<object>(), slots = Array.Empty<object>(), movements = Array.Empty<object>(), exemplars = Array.Empty<object>(),
                    purchases = Array.Empty<object>(), units = Array.Empty<object>(), products = Array.Empty<object>(), attempts = Array.Empty<object>(), resolutions = Array.Empty<object>(), audits = Array.Empty<object>() });
                object[] values = [eventId, Guid.NewGuid().ToString("D"), store.TerminalId, stream, (decimal)version, "QualificationSynthetic", DateTimeOffset.UtcNow.ToString("O"), "", Convert.ToBase64String(payload), Convert.ToHexString(SHA256.HashData(payload)).ToLowerInvariant(), state, "", "", 0, "", state == 3 ? "QualificationConflict" : ""];
                for (var index = 0; index < values.Length; index++) insert.Parameters[index].Value = values[index];
                if (insert.ExecuteNonQuery() != 1) throw new InvalidOperationException("Fixture insert failed.");
            }
            using var insertStream = new OleDbCommand("INSERT INTO [StreamRow] ([StreamId],[Version]) VALUES (?,?)", connection, transaction);
            insertStream.Parameters.Add("id", OleDbType.VarWChar, 100);
            var pairVersion = insertStream.Parameters.Add("version", OleDbType.Decimal); pairVersion.Precision = 19; pairVersion.Scale = 0; pairVersion.Value = 2m;
            for (var index = 0; index < descendants; index++)
            {
                var subject = Guid.NewGuid().ToString("D"); var stream = "wallet:" + subject;
                insertStream.Parameters[0].Value = stream; insertStream.ExecuteNonQuery();
                Add(Guid.NewGuid().ToString("D"), stream, subject, 1, 3);
                Add(Guid.NewGuid().ToString("D"), stream, subject, 2, 0);
            }
            Add(independentEvent, independentStream, independentSubject, 1, 0);
            transaction.Commit();
        }
        var remote = new RecordingSink(); var sync = new SyncService(store, remote, new ReviewClock());
        var states = new List<int>(); var statuses = new List<SyncSnapshot>(); var tickTimes = new List<long>(); var queuedReadTimes = new List<long>();
        for (var tick = 0; tick < ticks; tick++)
        {
            var tickTimer = System.Diagnostics.Stopwatch.StartNew();
            var sending = Task.Run(() => sync.TickAsync());
            var observedTransaction = System.Diagnostics.Stopwatch.StartNew();
            while (store.ActiveTransactions == 0 && !sending.IsCompleted && observedTransaction.ElapsedMilliseconds < 3000) await Task.Delay(2);
            var readTimer = System.Diagnostics.Stopwatch.StartNew();
            await sync.GetStatusAsync(); queuedReadTimes.Add(readTimer.ElapsedMilliseconds);
            statuses.Add(await sending); tickTimes.Add(tickTimer.ElapsedMilliseconds);
            using var connection = new OleDbConnection(connectionString); connection.Open();
            using var query = new OleDbCommand("SELECT [State] FROM [OutboxRow] WHERE [EventId]=?", connection);
            query.Parameters.Add("event", OleDbType.VarWChar, 36).Value = independentEvent;
            states.Add(Convert.ToInt32(query.ExecuteScalar()));
        }
        return new CaseReport(name, descendants, ticks, remote.Calls, independentEvent, states.ToArray(), statuses.ToArray(), tickTimes.ToArray(), queuedReadTimes.ToArray(), store.IsDegraded);
    }
    private static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)); }
}
internal sealed record CaseReport(string Name, int BlockedDescendants, int Ticks, int RemoteCalls, string IndependentEventId, int[] IndependentStates, SyncSnapshot[] Statuses, long[] TickElapsedMs, long[] QueuedStatusReadElapsedMs, bool StoreDegraded);
internal sealed class RecordingSink : IRemoteEventSink
{
    internal int Calls;
    public Task<Result<IReadOnlyList<RemoteReceipt>>> ApplyAsync(EventBatch batch, CancellationToken token = default)
    {
        Calls++; IReadOnlyList<RemoteReceipt> receipts = batch.Events.Select(item => new RemoteReceipt(item.EventId, item.PayloadHash, item.StreamVersion, false)).ToArray();
        return Task.FromResult(new Result<IReadOnlyList<RemoteReceipt>>(ResultCode.Succeeded, receipts));
    }
}
internal sealed class ReviewClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    public long Timestamp => System.Diagnostics.Stopwatch.GetTimestamp();
    public TimeSpan GetElapsed(long value) => System.Diagnostics.Stopwatch.GetElapsedTime(value);
    public Task DelayAsync(TimeSpan duration, CancellationToken token = default) => Task.Delay(duration, token);
}
