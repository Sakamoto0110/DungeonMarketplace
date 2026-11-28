namespace DungeonMarketplace.Core;

public sealed record EventEnvelope
{
    private readonly byte[] _payload;
    public Guid EventId { get; }
    public Guid TransactionId { get; }
    public string TerminalId { get; }
    public string StreamId { get; }
    public long StreamVersion { get; }
    public string EventType { get; }
    public DateTimeOffset OccurredUtc { get; }
    public Guid OperationId { get; }
    public byte[] PayloadUtf8 => _payload.ToArray();
    public string PayloadHash { get; }
    public int SchemaVersion { get; }
    public EventEnvelope(Guid EventId, Guid TransactionId, string TerminalId, string StreamId, long StreamVersion, string EventType,
        DateTimeOffset OccurredUtc, Guid OperationId, byte[] PayloadUtf8, string PayloadHash, int SchemaVersion = 1)
    {
        this.EventId=EventId; this.TransactionId=TransactionId; this.TerminalId=TerminalId; this.StreamId=StreamId; this.StreamVersion=StreamVersion;
        this.EventType=EventType; this.OccurredUtc=OccurredUtc; this.OperationId=OperationId; _payload=PayloadUtf8.ToArray(); this.PayloadHash=PayloadHash; this.SchemaVersion=SchemaVersion;
    }
}
public sealed record EventBatch
{
    public Guid TransactionId { get; }
    public IReadOnlyList<EventEnvelope> Events { get; }
    public EventBatch(Guid TransactionId, IReadOnlyList<EventEnvelope> Events) { this.TransactionId=TransactionId; this.Events=Array.AsReadOnly(Events.ToArray()); }
}
public sealed record RemoteReceipt(Guid EventId, string PayloadHash, long StreamVersion, bool AlreadyApplied);
public sealed record SyncSnapshot(int PendingCount, int ConflictCount, DateTimeOffset? OldestPendingUtc, DateTimeOffset? LastSuccessUtc, bool Running);

public interface ISyncService
{
    Task<SyncSnapshot> TickAsync(CancellationToken cancellationToken = default);
    Task<SyncSnapshot> GetStatusAsync(CancellationToken cancellationToken = default);
}
public interface IRemoteEventSink
{
    Task<Result<IReadOnlyList<RemoteReceipt>>> ApplyAsync(EventBatch batch, CancellationToken cancellationToken = default);
}
