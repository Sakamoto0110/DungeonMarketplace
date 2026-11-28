using System.Data;
using System.Data.OleDb;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DungeonMarketplace.Core;
using NekoLib.Data;
using NekoLib.Data.Connection;
using NekoLib.Data.Gateway;
using NekoLib.Data.Query;

[assembly: InternalsVisibleTo("DungeonMarketplace.Core.Data.Tests")]
namespace DungeonMarketplace.Persistence;

public sealed class LocalStoreException(string stage, string errorType, int code) : Exception("Local store unavailable: " + stage)
{
    public string Stage { get; } = stage;
    public string ErrorType { get; } = errorType;
    public int SafeCode { get; } = code;
}
internal sealed class BusinessFailure(ResultCode code) : DungeonMarketplace.Core.Persistence.ServiceRejectedException(code);
public sealed record StoreEventObservation(Guid EventId, Guid TransactionId, string EventType, string StreamId);
public sealed record UnitCorrelation(Guid PurchaseId, Guid UnitId, Guid? AttemptId, UnitState State);
public sealed record StoreCommitObservation(DateTimeOffset Utc, string Kind, Guid OperationId, IReadOnlyList<StoreEventObservation> Events)
{ public IReadOnlyList<UnitCorrelation> Units { get; init; } = []; }

public sealed class AccessStore : IAsyncDisposable
{
    private readonly FileStream _lease;
    private readonly TerminalWriterLease _terminalLease;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly QueryExecutionContext _context;
    internal readonly DatabaseGateway Gateway;
    private bool _disposed;
    public string DatabasePath { get; }
    public string TerminalId { get; }
    public bool IsDegraded { get; private set; }
    public bool CreatedNew { get; }
    public bool PositionOffersEnabled { get; internal set; }
    internal bool PositionOfferTablesAvailable { get; set; }
    public bool AcquiredAbandonedWriterLease => _terminalLease.WasAbandoned;
    public int ActiveTransactions { get; private set; }
    public Action<string>? BeforeCommit { get; set; }
    public Action<StoreCommitObservation>? CommitObserved { get; set; }
    public string? UpgradeBackupDirectory { get; private set; }
    internal static Action<string>? UpgradeBoundary;

    private AccessStore(string path, string terminal, FileStream lease, TerminalWriterLease terminalLease, bool created)
    {
        DatabasePath = path; TerminalId = terminal; _lease = lease; _terminalLease = terminalLease; CreatedNew = created;
        var connection = new OleDbConnectionStringBuilder { Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = path }.ConnectionString;
        _context = new QueryExecutionContext(new DbConnectionAbstractFactory<OleDbConnection>(connection), new AccessQueryTranslator());
        Gateway = new DatabaseGateway(_context);
    }

    public static Task<AccessStore> OpenAsync(string path,string terminal,CancellationToken cancellationToken=default)
        =>OpenCoreAsync(path,terminal,null,cancellationToken);
    public static Task<AccessStore> OpenCurrentFreshAsync(string path, string terminal, CancellationToken cancellationToken = default)
        => OpenCoreAsync(path, terminal, null, cancellationToken, currentFreshFeature: true);
    public static Task<AccessStore> OpenUpgradedAsync(string path,string terminal,string identityKeyPath,CancellationToken cancellationToken=default)
        =>OpenCoreAsync(path,terminal,Path.GetFullPath(identityKeyPath),cancellationToken);
    private static async Task<AccessStore> OpenCoreAsync(string path, string terminal,string? identityKeyPath,CancellationToken cancellationToken, bool currentFreshFeature = false)
    {
        if (string.IsNullOrWhiteSpace(terminal) || terminal.Length > 64) throw new ArgumentException("Invalid terminal identity.");
        path = Path.GetFullPath(path); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        FileStream lease;
        try { lease = new FileStream(path + ".writer.lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException failure) when ((failure.HResult & 0xffff) is 32 or 33) { throw new TerminalWriterConflictException(); }
        AccessStore? store = null;
        TerminalWriterLease? terminalLease = null;
        try
        {
            terminalLease = new TerminalWriterLease(terminal);
            var created = !File.Exists(path);
            if (created) CreateAccess(path);
            store = new AccessStore(path, terminal, lease, terminalLease, created);
            if (created)
            {
                foreach (var statement in ReadSchema("AccessV2.sql")) await store.Gateway.Insert(statement, null, cancellationToken);
                using var session = await store.Gateway.OpenSessionAsync(cancellationToken); session.BeginTransaction();
                var tx = new AccessTransaction(store, session, "Bootstrap", Guid.Empty, DateTimeOffset.UtcNow);
                await tx.InsertAsync(new SchemaRow { SchemaId = 1, Version = 2, IdentityKeyVersion = 1, TerminalId = terminal, SchemaHash = SchemaDigest("AccessV2.sql") });
                await tx.InsertAsync(new SyncStateRow { SyncId = 1 });
                for (var i = 0; i < 41; i++) await tx.InsertAsync(new SlotRow { SlotId = Guid.NewGuid().ToString("D"),
                    Kind = i < 16 ? 0 : 1, BoardId = i < 16 ? "PCB-A" : "PCB-B", Address = i < 16 ? i : i - 16,
                    Label = i < 16 ? $"S{i + 1}" : $"{(char)('A' + (i - 16) / 5)}{(i - 16) % 5 + 1}",
                    Capacity = i < 16 ? 10 : 1, Enabled = 1, Revision = 1 });
                session.Commit();
            }
            var schema = (await store.Gateway.GetDto<SchemaRow>("SELECT * FROM [SchemaRow] WHERE [SchemaId]=1", null, cancellationToken)).Single();
            if(schema.Version==1 && identityKeyPath is not null && schema.TerminalId==terminal && schema.SchemaHash==SchemaDigest("AccessV1.sql"))
            {
                store._context.Dispose();
                var backup=await UpgradeAccessFileAsync(path,terminal,identityKeyPath,cancellationToken);
                store=new AccessStore(path,terminal,lease,terminalLease,false){UpgradeBackupDirectory=backup};
                schema=(await store.Gateway.GetDto<SchemaRow>("SELECT * FROM [SchemaRow] WHERE [SchemaId]=1",null,cancellationToken)).Single();
            }
            if (schema.Version != 2 || schema.TerminalId != terminal || schema.SchemaHash != SchemaDigest("AccessV2.sql") && !(currentFreshFeature && schema.SchemaHash == PositionOfferFeature.AccessExtendedDigest)) throw new InvalidOperationException("Unsupported schema or terminal identity; explicit maintenance upgrade may be required.");
            if (currentFreshFeature && schema.SchemaHash == PositionOfferFeature.AccessExtendedDigest)
                await PositionOfferFeature.ValidateOpenAsync(store, cancellationToken);
            return store;
        }
        catch
        {
            try { if (store is not null) store._context.Dispose(); }
            finally { lease.Dispose(); terminalLease?.Dispose(); }
            throw;
        }
    }

    private sealed class UpgradeCount {public int CountValue{get;set;}}
    private static async Task<string> UpgradeAccessFileAsync(string path,string terminal,string identityKeyPath,CancellationToken token)
    {
        if(!File.Exists(identityKeyPath))throw new IOException("Paired identity key backup is required for upgrade.");
        var backup=path+".upgrade-v2-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(backup);
        var candidate=Path.Combine(backup,"candidate.accdb");var original=Path.Combine(backup,"original-v1.accdb");
        await File.WriteAllBytesAsync(Path.Combine(backup,"identity.dpapi"),await File.ReadAllBytesAsync(identityKeyPath,token),token);
        File.Copy(path,candidate);UpgradeBoundary?.Invoke("Copied");
        var connection=new OleDbConnectionStringBuilder{Provider="Microsoft.ACE.OLEDB.16.0",DataSource=candidate}.ConnectionString;
        var counts=new Dictionary<string,int>();
        using(var context=new QueryExecutionContext(new DbConnectionAbstractFactory<OleDbConnection>(connection),new AccessQueryTranslator()))
        {
            var gateway=new DatabaseGateway(context);
            foreach(var table in new[]{"AccountRow","LedgerRow","HoldRow","PurchaseRow","UnitRow","AttemptRow","ResolutionRow","MovementRow","ProductRow","SlotRow","OutboxRow","StreamRow"})
                counts[table]=(await gateway.GetDto<UpgradeCount>("SELECT COUNT(*) AS CountValue FROM ["+table+"]",null,token)).Single().CountValue;
            using var session=await gateway.OpenSessionAsync(token);session.BeginTransaction();
            try
            {
                foreach(var statement in ReadSchema("AccessUpgradeV2.sql")){token.ThrowIfCancellationRequested();await gateway.Insert(statement,null,session,token);}
                AccessTransaction.RequireAffected(await gateway.Update("UPDATE [SchemaRow] SET [Version]=2,[SchemaHash]=@p1 WHERE [SchemaId]=1 AND [Version]=1 AND [TerminalId]=@p2",
                    AccessTransaction.Parameters(SchemaDigest("AccessV2.sql"),terminal),session,token));
                session.Commit();
            }
            catch{try{session.Rollback();}catch{}throw;}
            foreach(var pair in counts)
                if((await gateway.GetDto<UpgradeCount>("SELECT COUNT(*) AS CountValue FROM ["+pair.Key+"]",null,token)).Single().CountValue!=pair.Value)throw new IOException("Upgrade row preservation validation failed.");
            var schema=(await gateway.GetDto<SchemaRow>("SELECT * FROM [SchemaRow]",null,token)).Single();
            if(schema.Version!=2||schema.TerminalId!=terminal||schema.SchemaHash!=SchemaDigest("AccessV2.sql"))throw new IOException("Candidate upgrade schema validation failed.");
        }
        UpgradeBoundary?.Invoke("Validated");token.ThrowIfCancellationRequested();
        await File.WriteAllTextAsync(Path.Combine(backup,"upgrade-report.json"),JsonSerializer.Serialize(new{Terminal=terminal,Phase="ValidatedBeforeReplace",PreservedCounts=counts,SourceVersion=1,TargetVersion=2}),token);
        UpgradeBoundary?.Invoke("BeforeReplace");File.Replace(candidate,path,original);UpgradeBoundary?.Invoke("Replaced");
        await File.WriteAllTextAsync(Path.Combine(backup,"upgrade-report.json"),JsonSerializer.Serialize(new{Terminal=terminal,Phase="Replaced",PreservedCounts=counts,SourceVersion=1,TargetVersion=2}),CancellationToken.None);
        return backup;
    }

    private static void CreateAccess(string path)
    {
        var type = Type.GetTypeFromProgID("ADOX.Catalog") ?? throw new InvalidOperationException("ADOX unavailable.");
        object? catalog = null; object? connection = null;
        try
        {
            catalog = Activator.CreateInstance(type)!;
            ((dynamic)catalog).Create(new OleDbConnectionStringBuilder { Provider = "Microsoft.ACE.OLEDB.16.0", DataSource = path }.ConnectionString);
            connection = ((dynamic)catalog).ActiveConnection; ((dynamic)connection).Close();
        }
        finally
        {
            if (connection is not null && Marshal.IsComObject(connection)) Marshal.FinalReleaseComObject(connection);
            if (catalog is not null && Marshal.IsComObject(catalog)) Marshal.FinalReleaseComObject(catalog);
        }
    }

    internal static string[] ReadSchema(string name)
    {
        using var resource = typeof(AccessStore).Assembly.GetManifestResourceStream("DungeonMarketplace.Persistence.Schema." + name)!;
        using var reader = new StreamReader(resource);
        return reader.ReadToEnd().Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
    internal static string SchemaDigest(string name) => Hashing.Text(string.Join('\n',ReadSchema(name)));

    internal async Task<T> ReadAsync<T>(Func<AccessTransaction, Task<T>> body, CancellationToken cancellationToken = default)
        => await ExecuteAsync("Read", Guid.Empty, DateTimeOffset.UtcNow, body, false, cancellationToken);
    internal async Task<T> WriteAsync<T>(string kind, Guid operation, DateTimeOffset utc, Func<AccessTransaction, Task<T>> body, CancellationToken cancellationToken = default)
        => await ExecuteAsync(kind, operation, utc, body, true, cancellationToken);

    private async Task<T> ExecuteAsync<T>(string kind, Guid operation, DateTimeOffset utc, Func<AccessTransaction, Task<T>> body, bool write, CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (write && IsDegraded) throw new LocalStoreException(kind, "AdmissionInhibited", 0);
            using var session = await Gateway.OpenSessionAsync(token); session.BeginTransaction(); ActiveTransactions++;
            try
            {
                var tx = new AccessTransaction(this, session, kind, operation, utc);
                var value = await body(tx);
                if (write)
                {
                    await tx.AppendEventsAsync();
                    BeforeCommit?.Invoke(kind);
                }
                token.ThrowIfCancellationRequested(); session.Commit();
                if (write && CommitObserved is { } observer)
                { try { observer(new(utc, kind, operation, tx.EventObservations.AsReadOnly()) { Units = tx.UnitCorrelations.AsReadOnly() }); } catch { /* Optional passive observers never change committed business effects. */ } }
                return value;
            }
            catch (BusinessFailure)
            {
                try { session.Rollback(); }
                catch (Exception failure) { IsDegraded = true; throw new LocalStoreException(kind, "RollbackFailed:" + failure.GetType().Name, failure.HResult); }
                throw;
            }
            catch (OperationCanceledException)
            {
                try { session.Rollback(); }
                catch (Exception failure) { IsDegraded = true; throw new LocalStoreException(kind, "RollbackFailed:" + failure.GetType().Name, failure.HResult); }
                throw;
            }
            catch (OverflowException)
            {
                try { session.Rollback(); }
                catch (Exception failure) { IsDegraded = true; throw new LocalStoreException(kind, "RollbackFailed:" + failure.GetType().Name, failure.HResult); }
                throw new BusinessFailure(ResultCode.Validation);
            }
            catch (Exception exception)
            {
                IsDegraded = true;
                try { session.Rollback(); } catch { /* Preserve the original sanitized failure and write inhibition. */ }
                throw exception is LocalStoreException ? exception : new LocalStoreException(kind, exception.GetType().Name, exception.HResult);
            }
            finally { ActiveTransactions--; }
        }
        catch (OleDbException exception) { IsDegraded = true; throw new LocalStoreException(kind, exception.GetType().Name, exception.ErrorCode); }
        finally { _gate.Release(); }
    }

    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (_disposed) return; _disposed = true;
            try { _context.Dispose(); } finally { _lease.Dispose(); _terminalLease.Dispose(); }
        }
        finally { _gate.Release(); }
    }
}

internal sealed class AccessTransaction(AccessStore store, DbSession session, string kind, Guid operation, DateTimeOffset utc)
{
    internal List<StoreEventObservation> EventObservations { get; } = [];
    internal List<UnitCorrelation> UnitCorrelations { get; } = [];
    private readonly Dictionary<string, (string Kind, string Id, string EventType)> _changes = [];
    private AuditRow? _audit;
    private readonly Dictionary<Type, HashSet<string>> _written = [];
    internal Guid ActorId { get; set; }
    internal int ActorRole { get; set; } = -1;
    internal string Reason { get; set; } = "System transaction";
    internal static Dictionary<string, object?> Parameters(params object?[] values)
        => values.Select((value, index) => new KeyValuePair<string, object?>("@p" + (index + 1), value switch
        {
            long integer => new DbParameterSpec((decimal)integer) { DbType = DbType.Decimal, Precision = 19, Scale = 0 },
            decimal integral => new DbParameterSpec(integral) { DbType = DbType.Decimal, Precision = 19, Scale = 0 },
            _ => value
        })).ToDictionary();
    internal Task<List<T>> QueryAsync<T>(string sql, params object?[] values) where T : new()
        => store.Gateway.GetDto<T>(sql, Parameters(values), session);
    internal Task<List<T>> AllAsync<T>() where T : new() => QueryAsync<T>($"SELECT * FROM [{typeof(T).Name}]");
    internal async Task<T?> ByIdAsync<T>(string column, string id) where T : class, new()
        => (await QueryAsync<T>($"SELECT * FROM [{typeof(T).Name}] WHERE [{column}]=@p1", id)).SingleOrDefault();
    internal Task<int> ExecuteAsync(string sql, params object?[] values) => store.Gateway.Update(sql, Parameters(values), session);
    internal async Task InsertAsync<T>(T row)
    {
        var columns = typeof(T).GetProperties().Where(property => property.Name != "EventSeq").ToArray();
        var sql = $"INSERT INTO [{typeof(T).Name}] (" + string.Join(',', columns.Select(column => "[" + column.Name + "]"))
                  + ") VALUES (" + string.Join(',', columns.Select((_, index) => "@p" + (index + 1))) + ")";
        RequireAffected(await store.Gateway.Insert(sql, Parameters(columns.Select(column => column.GetValue(row)).ToArray()), session));
        Track(row);
    }
    internal async Task UpdateAsync<T>(T row, string key)
    {
        var columns = typeof(T).GetProperties().Where(property => property.Name != key).ToArray();
        var sql = $"UPDATE [{typeof(T).Name}] SET " + string.Join(',', columns.Select((column, index) => "[" + column.Name + "]=@p" + (index + 1)))
            + $" WHERE [{key}]=@p{columns.Length + 1}";
        RequireAffected(await ExecuteAsync(sql, columns.Select(column => column.GetValue(row)).Append(typeof(T).GetProperty(key)!.GetValue(row)).ToArray()));
        Track(row);
    }
    internal async Task UpdateVersionedAsync<T>(T row, string key, decimal expectedRevision)
    {
        var columns = typeof(T).GetProperties().Where(property => property.Name != key).ToArray();
        var sql = $"UPDATE [{typeof(T).Name}] SET " + string.Join(',', columns.Select((column, index) => "[" + column.Name + "]=@p" + (index + 1)))
            + $" WHERE [{key}]=@p{columns.Length + 1} AND [Revision]=@p{columns.Length + 2}";
        RequireAffected(await ExecuteAsync(sql, columns.Select(column => column.GetValue(row)).Append(typeof(T).GetProperty(key)!.GetValue(row)).Append(expectedRevision).ToArray()));
        Track(row);
    }
    private void Track<T>(T row)
    {
        if (!_written.TryGetValue(typeof(T), out var keys)) _written[typeof(T)] = keys = [];
        keys.Add(typeof(T).GetProperties()[0].GetValue(row)?.ToString() ?? "");
    }
    private List<T> Changed<T>(IEnumerable<T> rows)
        => _written.TryGetValue(typeof(T), out var keys) ? rows.Where(row => keys.Contains(typeof(T).GetProperties()[0].GetValue(row)?.ToString() ?? "")).ToList() : [];
    internal static void RequireAffected(int count) { if (count != 1) throw new InvalidOperationException("Atomic affected-row check failed."); }
    internal void Touch(string aggregate, string id, string eventType) => _changes[aggregate + ":" + id] = (aggregate, id, eventType);

    internal async Task AppendEventsAsync()
    {
        if (_changes.Count == 0) return;
        if (_changes.Count > 1024) throw new BusinessFailure(ResultCode.Validation);
        _audit = new AuditRow { AuditId = Guid.NewGuid().ToString("D"), Kind = kind, ActorId = ActorId == Guid.Empty ? "" : ActorId.ToString("D"), ActorRole = ActorRole,
            OperationId = operation == Guid.Empty ? "" : operation.ToString("D"), Reason = Reason, OccurredUtc = Time.Format(utc), SubjectId = _changes.First().Value.Id };
        await InsertAsync(_audit);
        var transaction = Guid.NewGuid();
        long groupBytes = 0;
        foreach (var change in _changes.OrderBy(item => item.Key, StringComparer.Ordinal))
        {
            var stream = await ByIdAsync<StreamRow>("StreamId", change.Key);
            var version = checked((long)(stream?.Version ?? 0) + 1);
            if (stream is null) await InsertAsync(new StreamRow { StreamId = change.Key, Version = version });
            else RequireAffected(await ExecuteAsync("UPDATE [StreamRow] SET [Version]=@p1 WHERE [StreamId]=@p2 AND [Version]=@p3", version, change.Key, stream.Version));
            var bytes = JsonSerializer.SerializeToUtf8Bytes(await ProjectionAsync(change.Value.Kind, change.Value.Id), ProjectionJson.Options);
            if (bytes.Length > 4 * 1024 * 1024) throw new BusinessFailure(ResultCode.Validation);
            groupBytes += bytes.Length;
            if (groupBytes > 32 * 1024 * 1024) throw new BusinessFailure(ResultCode.Validation);
            var eventId = Guid.NewGuid();
            await InsertAsync(new OutboxRow { EventId = eventId.ToString("D"), TransactionId = transaction.ToString("D"), TerminalId = store.TerminalId,
                StreamId = change.Key, StreamVersion = version, EventType = change.Value.EventType, OccurredUtc = Time.Format(utc),
                OperationId = operation == Guid.Empty ? "" : operation.ToString("D"), PayloadB64 = Convert.ToBase64String(bytes), PayloadHash = Hashing.Bytes(bytes) });
            EventObservations.Add(new(eventId, transaction, change.Value.EventType, change.Key));
        }
    }

    private async Task<ProjectionPacket> ProjectionAsync(string aggregate, string id)
    {
        var packet = new ProjectionPacket { Aggregate = aggregate, SubjectId = id, Audits = _audit is null ? [] : [_audit] };
        switch (aggregate)
        {
            case "account":
                var account = (await ByIdAsync<AccountRow>("UserId", id))!;
                packet.Accounts = [new AccountProjectionRow { UserId = account.UserId, PersonalName = account.PersonalName, Username = account.Username,
                    Role = account.Role, Enabled = account.Enabled, CreatedUtc = account.CreatedUtc }]; break;
            case "wallet":
                packet.Ledger = Changed(await QueryAsync<LedgerRow>("SELECT * FROM [LedgerRow] WHERE [UserId]=@p1", id));
                packet.Holds = Changed(await QueryAsync<HoldRow>("SELECT * FROM [HoldRow] WHERE [UserId]=@p1", id)); break;
            case "slot":
                packet.Slots = [await ByIdAsync<SlotRow>("SlotId", id) ?? throw new InvalidOperationException("Missing slot projection.")];
                if (store.PositionOfferTablesAvailable && await ByIdAsync<SlotOfferRow>("SlotId", id) is { } offer) packet.Offers = [offer];
                packet.Movements = Changed(await QueryAsync<MovementRow>("SELECT * FROM [MovementRow] WHERE [SlotId]=@p1", id));
                packet.Exemplars = Changed(await AllAsync<ExemplarRow>()); break;
            case "purchase":
                packet.Purchases = [await ByIdAsync<PurchaseRow>("PurchaseId", id) ?? throw new InvalidOperationException("Missing purchase projection.")];
                packet.Units = await QueryAsync<UnitRow>("SELECT * FROM [UnitRow] WHERE [PurchaseId]=@p1", id);
                UnitCorrelations.AddRange(packet.Units.Select(unit => new UnitCorrelation(Guid.Parse(id), Guid.Parse(unit.UnitId), string.IsNullOrEmpty(unit.AttemptId) ? null : Guid.Parse(unit.AttemptId), (UnitState)unit.State))); break;
            case "product": packet.Products = [await ByIdAsync<ProductRow>("ProductId", id) ?? throw new InvalidOperationException("Missing product projection.")]; break;
        }
        foreach (var unit in packet.Units.Where(unit => unit.AttemptId.Length > 0))
        {
            var attempt = await ByIdAsync<AttemptRow>("AttemptId", unit.AttemptId); if (attempt is not null) packet.Attempts.Add(attempt);
            var resolution = await ByIdAsync<ResolutionRow>("AttemptId", unit.AttemptId); if (resolution is not null) packet.Resolutions.Add(resolution);
        }
        return packet;
    }
}

public sealed class ProjectionPacket
{
    public int SchemaVersion { get; set; } = 1;
    public string Aggregate { get; set; } = "";
    public string SubjectId { get; set; } = "";
    public List<AccountProjectionRow> Accounts { get; set; } = [];
    public List<LedgerRow> Ledger { get; set; } = [];
    public List<HoldRow> Holds { get; set; } = [];
    public List<SlotRow> Slots { get; set; } = [];
    public List<SlotOfferRow> Offers { get; set; } = [];
    public List<MovementRow> Movements { get; set; } = [];
    public List<ExemplarRow> Exemplars { get; set; } = [];
    public List<PurchaseRow> Purchases { get; set; } = [];
    public List<UnitRow> Units { get; set; } = [];
    public List<ProductRow> Products { get; set; } = [];
    public List<AttemptRow> Attempts { get; set; } = [];
    public List<ResolutionRow> Resolutions { get; set; } = [];
    public List<AuditRow> Audits { get; set; } = [];
}
internal static class ProjectionJson
{
    internal static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
}
internal static class Time
{
    internal static string Format(DateTimeOffset value) => value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
    internal static DateTimeOffset Parse(string value) => DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
}
internal static class Hashing
{
    internal static string Bytes(byte[] value) => Convert.ToHexString(SHA256.HashData(value)).ToLowerInvariant();
    internal static string Text(string value) => Bytes(Encoding.UTF8.GetBytes(value));
}
