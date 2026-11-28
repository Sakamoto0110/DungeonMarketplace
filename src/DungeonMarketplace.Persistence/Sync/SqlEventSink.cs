using System.Data;
using System.Reflection;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;
using Microsoft.Data.SqlClient;
using NekoLib.Data;
using NekoLib.Data.Connection;
using NekoLib.Data.Gateway;
using NekoLib.Data.Query;

namespace DungeonMarketplace.Persistence;

internal sealed class ProjectionConflict(string code, long expected = 0, long actual = 0) : Exception(code)
{ internal string Code { get; } = code; internal long Expected { get; } = expected; internal long Actual { get; } = actual; }
internal sealed class RemoteSchemaFailure : Exception;

public sealed partial class SqlEventSink : IRemoteEventSink, IRemoteCatalogStore, IDisposable
{
    private readonly QueryExecutionContext _context;
    internal readonly DatabaseGateway Gateway;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _schemaVerified;
    public Action<int>? BeforeEventApply { get; set; }
    public Action? AfterCommitBeforeAcknowledgement { get; set; }
    public SqlEventSink(string connectionString)
    {
        _context = new QueryExecutionContext(new DbConnectionAbstractFactory<SqlConnection>(connectionString), new SqlServerQueryTranslator(),
            new DatabaseGatewayOptions { DefaultCommandTimeoutSeconds = 5 });
        Gateway = new DatabaseGateway(_context);
    }

    public async Task<Result<IReadOnlyList<RemoteReceipt>>> ApplyAsync(EventBatch batch, CancellationToken cancellationToken = default)
    {
        // Snapshot before the first asynchronous wait. The Core envelope also defensively copies bytes/lists.
        batch = new EventBatch(batch.TransactionId, batch.Events.Select(item => new EventEnvelope(item.EventId,item.TransactionId,item.TerminalId,item.StreamId,
            item.StreamVersion,item.EventType,item.OccurredUtc,item.OperationId,item.PayloadUtf8,item.PayloadHash,item.SchemaVersion)).ToArray());
        await _gate.WaitAsync(cancellationToken);
        try
        {
            for (var attempt = 0; attempt < 3; attempt++)
            {
                try { return new Result<IReadOnlyList<RemoteReceipt>>(ResultCode.Succeeded, await ApplyTransactionAsync(batch, cancellationToken)); }
                catch (ProjectionConflict conflict)
                {
                    try { await JournalConflictAsync(batch, conflict, cancellationToken); }
                    catch (Exception exception) when (exception is SqlException or IOException or OperationCanceledException) { return new(ResultCode.RemoteUnavailable, null); }
                    return new(ResultCode.Conflict, null, conflict.Code);
                }
                catch(RemoteSchemaFailure){return new(ResultCode.Conflict,null,"IncompatibleRemoteSchema");}
                catch (SqlException exception) when (exception.Number is 1205 or -2 or 2601 or 2627 && attempt < 2)
                { await Task.Delay(25 * (attempt + 1), cancellationToken); }
                catch (Exception exception) when (exception is SqlException or IOException or OperationCanceledException)
                { return new(ResultCode.RemoteUnavailable, null); }
            }
            return new(ResultCode.RemoteUnavailable, null);
        }
        finally { _gate.Release(); }
    }

    private async Task<IReadOnlyList<RemoteReceipt>> ApplyTransactionAsync(EventBatch batch, CancellationToken token)
    {
        if (batch.TransactionId == Guid.Empty || batch.Events.Count is < 1 or > 1024 || batch.Events.Select(item => item.EventId).Distinct().Count() != batch.Events.Count
            || batch.Events.Sum(item => (long)item.PayloadUtf8.Length) > 32 * 1024 * 1024)
            throw new ProjectionConflict("InvalidGroup");
        var terminal = batch.Events[0].TerminalId;
        if (terminal.Length is < 1 or > 64 || batch.Events.Any(item => item.TerminalId != terminal || item.TransactionId != batch.TransactionId)) throw new ProjectionConflict("GroupIdentityMismatch");
        using var session = await Gateway.OpenSessionAsync(token); session.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            await EnsureSchemaAsync(session,token);
            var existing = new List<SqlInboxRow>();
            foreach (var item in batch.Events)
            {
                if (item.SchemaVersion != 1) throw new ProjectionConflict("UnsupportedSchemaVersion");
                var row = (await Gateway.GetDto<SqlInboxRow>("SELECT * FROM DmpInbox WHERE TerminalId=@p1 AND EventId=@p2", P(terminal, item.EventId.ToString("D")), session, token)).SingleOrDefault();
                if (row is not null) existing.Add(row);
                if (item.PayloadUtf8.Length > 4 * 1024 * 1024 || Hashing.Bytes(item.PayloadUtf8) != item.PayloadHash) throw new ProjectionConflict("PayloadHashMismatch");
                if (row is not null && (row.TransactionId != batch.TransactionId.ToString("D") || row.PayloadHash != item.PayloadHash || row.StreamId != item.StreamId || row.StreamVersion != item.StreamVersion
                    || row.EventType != item.EventType || !row.PayloadBytes.AsSpan().SequenceEqual(item.PayloadUtf8))) throw new ProjectionConflict("ReceiptIdentityConflict");
            }
            if (existing.Count != 0)
            {
                if (existing.Count != batch.Events.Count) throw new ProjectionConflict("PartialGroupReceipt");
                var groupCount = await Gateway.GetDto<SqlInboxRow>("SELECT * FROM DmpInbox WHERE TerminalId=@p1 AND TransactionId=@p2", P(terminal, batch.TransactionId.ToString("D")), session, token);
                if (groupCount.Count != batch.Events.Count) throw new ProjectionConflict("GroupMembershipConflict");
                session.Commit();
                return batch.Events.Select(item => new RemoteReceipt(item.EventId, item.PayloadHash, item.StreamVersion, true)).ToList().AsReadOnly();
            }
            var index = 0;
            foreach (var item in batch.Events)
            {
                BeforeEventApply?.Invoke(index++);
                var stream = (await Gateway.GetDto<SqlStreamRow>("SELECT * FROM DmpStreams WHERE TerminalId=@p1 AND StreamId=@p2", P(terminal, item.StreamId), session, token)).SingleOrDefault();
                var expected = checked((stream?.Version ?? 0) + 1);
                if (item.StreamVersion != expected) throw new ProjectionConflict("StreamVersionGap", expected, item.StreamVersion);
                ProjectionPacket packet;
                try
                {
                    using var document = JsonDocument.Parse(item.PayloadUtf8);
                    if (document.RootElement.ValueKind != JsonValueKind.Object || !document.RootElement.TryGetProperty("schemaVersion", out var schema)
                        || schema.ValueKind != JsonValueKind.Number || !schema.TryGetInt32(out var version) || version != 1) throw new ProjectionConflict("UnsupportedSchemaVersion");
                    foreach (var name in new[] { "accounts","ledger","holds","slots","movements","exemplars","purchases","units","products","attempts","resolutions","audits" })
                        if (!document.RootElement.TryGetProperty(name,out var collection) || collection.ValueKind != JsonValueKind.Array
                            || collection.EnumerateArray().Any(element=>element.ValueKind!=JsonValueKind.Object)) throw new ProjectionConflict("InvalidPayloadShape");
                    packet = JsonSerializer.Deserialize<ProjectionPacket>(item.PayloadUtf8,ProjectionJson.Options) ?? throw new JsonException();
                    if (packet.Aggregate is null || packet.SubjectId is null) throw new ProjectionConflict("InvalidPayloadShape");
                }
                catch (JsonException) { throw new ProjectionConflict("InvalidPayload"); }
                ValidatePacket(item.StreamId, packet);
                await ApplyProjectionAsync(terminal, packet, session, token);
                await Gateway.Insert("INSERT INTO DmpInbox(TerminalId,EventId,TransactionId,StreamId,StreamVersion,PayloadHash,PayloadBytes,EventType,OccurredUtc) VALUES(@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9)",
                    P(terminal, item.EventId.ToString("D"), batch.TransactionId.ToString("D"), item.StreamId, item.StreamVersion, item.PayloadHash, item.PayloadUtf8, item.EventType, Time.Format(item.OccurredUtc)), session, token);
                if (stream is null) await Gateway.Insert("INSERT INTO DmpStreams(TerminalId,StreamId,Version) VALUES(@p1,@p2,@p3)", P(terminal, item.StreamId, item.StreamVersion), session, token);
                else AccessTransaction.RequireAffected(await Gateway.Update("UPDATE DmpStreams SET Version=@p1 WHERE TerminalId=@p2 AND StreamId=@p3 AND Version=@p4", P(item.StreamVersion, terminal, item.StreamId, stream.Version), session, token));
            }
            token.ThrowIfCancellationRequested(); session.Commit(); AfterCommitBeforeAcknowledgement?.Invoke();
            return batch.Events.Select(item => new RemoteReceipt(item.EventId, item.PayloadHash, item.StreamVersion, false)).ToList().AsReadOnly();
        }
        catch { try { session.Rollback(); } catch { } throw; }
    }

    private static void ValidatePacket(string stream, ProjectionPacket packet)
    {
        if (stream != packet.Aggregate + ":" + packet.SubjectId || !Guid.TryParse(packet.SubjectId, out _)) throw new ProjectionConflict("AggregateIdentityMismatch");
        if (packet.Offers is null || packet.Offers.Count > 1 || packet.Offers.Any(offer => packet.Aggregate != "slot" || offer.SlotId != packet.SubjectId
            || packet.Slots.Count != 1 || packet.Slots[0].ProductId != offer.ProductId || offer.Revision <= 0 || offer.UnitPrice < 0 || offer.UnitPrice > long.MaxValue
            || offer.UnitPrice != decimal.Truncate(offer.UnitPrice))) throw new ProjectionConflict("PositionOfferMismatch");
        if (packet.Accounts.Any(row => row.UserId != packet.SubjectId) || packet.Ledger.Any(row => row.UserId != packet.SubjectId) || packet.Holds.Any(row => row.UserId != packet.SubjectId)
            || packet.Slots.Any(row => row.SlotId != packet.SubjectId) || packet.Movements.Any(row => row.SlotId != packet.SubjectId)
            || packet.Purchases.Any(row => row.PurchaseId != packet.SubjectId) || packet.Units.Any(row => row.PurchaseId != packet.SubjectId) || packet.Products.Any(row => row.ProductId != packet.SubjectId))
            throw new ProjectionConflict("ProjectionOwnerMismatch");
        if (packet.Ledger.Count > 0 && packet.Aggregate != "wallet" || packet.Holds.Count > 0 && packet.Aggregate != "wallet" || packet.Slots.Count > 0 && packet.Aggregate != "slot"
            || packet.Movements.Count > 0 && packet.Aggregate != "slot" || packet.Purchases.Count > 0 && packet.Aggregate != "purchase" || packet.Products.Count > 0 && packet.Aggregate != "product"
            || packet.Accounts.Count > 0 && packet.Aggregate != "account") throw new ProjectionConflict("ProjectionKindMismatch");
    }

    private async Task ApplyProjectionAsync(string terminal, ProjectionPacket packet, DbSession session, CancellationToken token)
    {
        foreach (var row in packet.Accounts) await UpsertAsync(terminal, row, false, [], session, token);
        foreach (var row in packet.Ledger) await UpsertAsync(terminal, row, true, [], session, token);
        foreach (var row in packet.Holds) await UpsertAsync(terminal, row, false, ["UserId","SlotId","Credits","Quantity"], session, token);
        foreach (var row in packet.Slots) { if (row.OnHand < 0 || row.OnHand > row.Capacity) throw new ProjectionConflict("StockInvariant"); await UpsertAsync(terminal, row, false, ["Kind","BoardId","Address"], session, token); }
        foreach (var row in packet.Offers) await UpsertAsync(terminal, row, false, [], session, token);
        foreach (var row in packet.Movements) await UpsertAsync(terminal, row, true, [], session, token);
        foreach (var row in packet.Exemplars) await UpsertAsync(terminal, row, true, [], session, token);
        foreach (var row in packet.Purchases) await UpsertAsync(terminal, row, false, ["UserId","SlotId","OperationId","RequestHash","RequestedQuantity","UnitPrice","ProductId","ExemplarId","QuoteId","SlotRevision","ProductRevision","CreatedUtc"], session, token);
        foreach (var row in packet.Units) await UpsertAsync(terminal, row, false, ["PurchaseId","UnitIndex","UnitPrice"], session, token);
        foreach (var row in packet.Products) await UpsertAsync(terminal, row, false, ["SourceKey","Provider","Ruleset","Collection","ResourceIndex"], session, token);
        foreach (var row in packet.Attempts) await UpsertAsync(terminal, row, false, ["UnitId","BoardId","Address","DurationMs","ProfileVersion","StartedUtc"], session, token);
        foreach (var row in packet.Resolutions) await UpsertAsync(terminal, row, true, [], session, token);
        foreach (var row in packet.Audits) await UpsertAsync(terminal, row, true, [], session, token);
    }

    private async Task UpsertAsync<T>(string terminal, T row, bool immutable, string[] fixedColumns, DbSession session, CancellationToken token) where T : class, new()
    {
        var columns = typeof(T).GetProperties(); var key = columns[0]; var table = "Dmp" + typeof(T).Name;
        if(columns.Any(column=>column.GetValue(row) is null) || key.GetValue(row) is not string identity || !Guid.TryParse(identity,out _))throw new ProjectionConflict("InvalidProjectionShape");
        if(columns.Any(column=>column.GetValue(row) is decimal number && (number!=decimal.Truncate(number)||number<long.MinValue||number>long.MaxValue)))throw new ProjectionConflict("InvalidIntegralValue");
        var existing = (await Gateway.GetDto<T>($"SELECT * FROM [{table}] WHERE [TerminalId]=@p1 AND [{key.Name}]=@p2", P(terminal, key.GetValue(row)), session, token)).SingleOrDefault();
        if (existing is not null)
        {
            if (existing is SlotOfferRow previousOffer && row is SlotOfferRow nextOffer && (nextOffer.Revision < previousOffer.Revision
                || nextOffer.Revision == previousOffer.Revision && columns.Any(column => !Equals(column.GetValue(existing), column.GetValue(row)))))
                throw new ProjectionConflict("PositionOfferRevisionConflict");
            if ((immutable ? columns : columns.Where(column => fixedColumns.Contains(column.Name))).Any(column => !Equals(column.GetValue(existing), column.GetValue(row))))
                throw new ProjectionConflict("ImmutableProjectionConflict");
            if (existing is HoldRow previousHold && row is HoldRow nextHold && previousHold.Status != 0 && previousHold.Status != nextHold.Status)
                throw new ProjectionConflict("HoldTerminalConflict");
            if (existing is UnitRow previousUnit && row is UnitRow nextUnit && previousUnit.AttemptId.Length > 0 && previousUnit.AttemptId != nextUnit.AttemptId)
                throw new ProjectionConflict("AttemptReplacementConflict");
            if (existing is AttemptRow previousAttempt && row is AttemptRow nextAttempt && previousAttempt.Outcome >= 0 && previousAttempt.Outcome != nextAttempt.Outcome)
                throw new ProjectionConflict("AttemptTerminalConflict");
            if (immutable) return;
            var updates = columns.Skip(1).ToArray();
            var statement = $"UPDATE [{table}] SET " + string.Join(',', updates.Select((column,index) => "["+column.Name+"]=@p"+(index+1)))
                + $" WHERE [TerminalId]=@p{updates.Length+1} AND [{key.Name}]=@p{updates.Length+2}";
            AccessTransaction.RequireAffected(await Gateway.Update(statement, P(updates.Select(column => column.GetValue(row)).Append(terminal).Append(key.GetValue(row)).ToArray()), session, token));
        }
        else
        {
            var statement = $"INSERT INTO [{table}] ([TerminalId]," + string.Join(',', columns.Select(column => "["+column.Name+"]")) + ") VALUES("
                + string.Join(',', Enumerable.Range(1,columns.Length+1).Select(index => "@p"+index)) + ")";
            AccessTransaction.RequireAffected(await Gateway.Insert(statement, P(new object?[] { terminal }.Concat(columns.Select(column => column.GetValue(row))).ToArray()), session, token));
        }
    }

    private async Task JournalConflictAsync(EventBatch batch, ProjectionConflict conflict, CancellationToken token)
    {
        if (batch.Events.Count == 0) return;
        var first = batch.Events[0];
        await Gateway.Insert("INSERT INTO DmpRemoteConflict(ConflictId,TerminalId,EventId,TransactionId,StreamId,ObservedHash,ReasonCode,ExpectedVersion,ActualVersion,OccurredUtc) VALUES(@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10)",
            P(Guid.NewGuid().ToString("D"), first.TerminalId, first.EventId.ToString("D"), batch.TransactionId.ToString("D"), first.StreamId,
                Hashing.Bytes(first.PayloadUtf8), conflict.Code, conflict.Expected, conflict.Actual, Time.Format(DateTimeOffset.UtcNow)), token);
    }

    public async Task<Result<ProductSnapshot>> ImportAsync(ProductSnapshot source, CancellationToken cancellationToken = default)
    {
        source=source with{CatalogVariants=source.CatalogVariants.ToArray()};
        try{CatalogRows.Validate(source);}catch(BusinessFailure){return new(ResultCode.Validation,null);}
        await _gate.WaitAsync(cancellationToken);
        try
        {
            using var session = await Gateway.OpenSessionAsync(cancellationToken); session.BeginTransaction(IsolationLevel.Serializable);
            try
            {
                await EnsureSchemaAsync(session,cancellationToken);
                var key = string.Join('|', source.Source.Provider, source.Source.Ruleset, source.Source.Collection, source.Source.Index);
                var row = (await Gateway.GetDto<ProductRow>("SELECT * FROM DmpCatalogMaster WHERE SourceKey=@p1", P(key), session, cancellationToken)).SingleOrDefault();
                var added = row is null;
                if (row is not null && row.Name == source.Name && row.Description == source.Description && row.RequestedLanguage == source.RequestedLanguage && row.ServedLanguage == (source.ServedLanguage ?? "")
                    && await MasterVariantsMatchAsync(row.ProductId,source,session,cancellationToken))
                {var unchanged=await EnrichMasterAsync(MasterSnapshot(row),session,cancellationToken);session.Commit();return new(ResultCode.Succeeded,unchanged);}
                row ??= new ProductRow { ProductId = Guid.NewGuid().ToString("D"), SourceKey = key, Provider = source.Source.Provider, Ruleset = source.Source.Ruleset, Collection = source.Source.Collection, ResourceIndex = source.Source.Index };
                row.Name = source.Name; row.Description = source.Description; row.RequestedLanguage = source.RequestedLanguage; row.ServedLanguage = source.ServedLanguage ?? ""; row.Revision++; row.MasterRevision = row.Revision;
                var columns = typeof(ProductRow).GetProperties();
                if (added)
                    await Gateway.Insert("INSERT INTO DmpCatalogMaster("+string.Join(',',columns.Select(column=>"["+column.Name+"]"))+") VALUES("+string.Join(',',Enumerable.Range(1,columns.Length).Select(index=>"@p"+index))+")", P(columns.Select(column=>column.GetValue(row)).ToArray()), session, cancellationToken);
                else
                {
                    var updates = columns.Skip(1).ToArray();
                    AccessTransaction.RequireAffected(await Gateway.Update("UPDATE DmpCatalogMaster SET "+string.Join(',',updates.Select((column,index)=>"["+column.Name+"]=@p"+(index+1)))+$" WHERE ProductId=@p{updates.Length+1}",
                        P(updates.Select(column=>column.GetValue(row)).Append(row.ProductId).ToArray()),session,cancellationToken));
                }
                await SaveMasterVariantsAsync(source with{ProductId=Guid.Parse(row.ProductId),Revision=checked((long)row.Revision)},session,cancellationToken);
                var snapshot=await EnrichMasterAsync(MasterSnapshot(row),session,cancellationToken);
                session.Commit(); return new(ResultCode.Succeeded,snapshot);
            }
            catch { try { session.Rollback(); } catch { } throw; }
        }
        catch (Exception exception) when (exception is SqlException or IOException or OperationCanceledException) { return new(ResultCode.RemoteUnavailable, null); }
        catch(RemoteSchemaFailure){return new(ResultCode.UnsupportedConfiguration,null);}
        finally { _gate.Release(); }
    }
    public async Task<Result<IReadOnlyList<ProductSnapshot>>> DownloadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var session=await Gateway.OpenSessionAsync(cancellationToken);session.BeginTransaction(IsolationLevel.RepeatableRead);
            try{await EnsureSchemaAsync(session,cancellationToken);var products=new List<ProductSnapshot>();foreach(var row in await Gateway.GetDto<ProductRow>("SELECT * FROM DmpCatalogMaster",null,session,cancellationToken))products.Add(await EnrichMasterAsync(MasterSnapshot(row),session,cancellationToken));session.Commit();return new(ResultCode.Succeeded,products.AsReadOnly());}
            catch{try{session.Rollback();}catch{}throw;}
        }
        catch (Exception exception) when (exception is SqlException or IOException or OperationCanceledException) { return new(ResultCode.RemoteUnavailable, null); }
        catch(RemoteSchemaFailure){return new(ResultCode.UnsupportedConfiguration,null);}
    }
    private async Task EnsureSchemaAsync(DbSession session,CancellationToken token)
    {
        if(_schemaVerified)return;
        var rows=await Gateway.GetDto<SqlSchemaRow>("SELECT * FROM DmpSchema",null,session,token);
        if(rows.Count!=1 || rows[0].Marker!="DungeonMarketplace.CoreData.v2" || rows[0].Version!=2 || rows[0].SchemaHash!=PositionOfferFeature.SqlExtendedDigest)throw new RemoteSchemaFailure();
        var feature = await Gateway.GetDto<SqlPositionOfferMarker>("SELECT * FROM DmpCurrentFreshFeature WHERE FeatureKey=@p1", P(PositionOfferFeature.FeatureKey), session, token);
        if (feature.Count != 1 || feature[0].Version != 1 || feature[0].DdlHash != PositionOfferFeature.SqlFeatureDigest) throw new RemoteSchemaFailure();
        try { PositionOfferFeature.ValidateSqlMetadata(await Gateway.GetDto<FeatureSqlColumn>(PositionOfferFeature.SqlFeatureColumns, null, session, token), await Gateway.GetDto<FeatureSqlKey>(PositionOfferFeature.SqlFeatureKeys, null, session, token)); }
        catch (InvalidDataException) { throw new RemoteSchemaFailure(); }
        _schemaVerified=true;
    }
    private static ProductSnapshot MasterSnapshot(ProductRow row) => new(Guid.Parse(row.ProductId), new ExternalResourceKey(row.Provider,row.Ruleset,row.Collection,row.ResourceIndex),
        row.Name,row.Description,row.RequestedLanguage,string.IsNullOrEmpty(row.ServedLanguage)?null:row.ServedLanguage,false,0,checked((long)row.Revision));
    internal static Dictionary<string,object?> P(params object?[] values) => AccessTransaction.Parameters(values);
    public void Dispose() { _context.Dispose(); _gate.Dispose(); }
}

public sealed class SqlInboxRow
{
    public string TerminalId { get; set; } = ""; public string EventId { get; set; } = ""; public string TransactionId { get; set; } = "";
    public string StreamId { get; set; } = ""; public long StreamVersion { get; set; } public string PayloadHash { get; set; } = "";
    public byte[] PayloadBytes { get; set; } = []; public string EventType { get; set; } = ""; public string OccurredUtc { get; set; } = "";
}
public sealed class SqlStreamRow
{
    public string TerminalId { get; set; } = ""; public string StreamId { get; set; } = ""; public long Version { get; set; }
}
public sealed class SqlSchemaRow
{
    public string Marker {get;set;}="";public int Version{get;set;}public string SchemaHash{get;set;}="";
}
