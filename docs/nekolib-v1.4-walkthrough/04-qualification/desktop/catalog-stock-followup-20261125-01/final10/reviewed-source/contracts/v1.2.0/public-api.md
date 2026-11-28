# Public service and commit contract v1.2.0

The service surface remains consumer-owned. List-returning protected reads reject through ServiceRejectedException; result-returning commands use ResultCode. Event envelopes and batches copy bytes/lists defensively. Current implementation mappings are in transaction-map.md. No Desktop database side channel is introduced.

```csharp
namespace DungeonMarketplace.Core;

public enum Role { Common, Operator, Administrator, Superuser }
public enum DispensingKind { Spring, Locker }
public enum UnitState { Reserved, DispatchStarted, Fulfilled, FailedNoEffect, ReleasedUnattempted, Unknown }
public enum PurchaseState { Reserved, InProgress, Fulfilled, Failed, Cancelled, PartiallyFulfilled, RequiresAttention }
public enum ResolutionOutcome { Fulfilled, NoEffect }
public enum HardwareOutcome { Accepted, NoEffectProven, Unknown }
public enum ResultCode { Succeeded, Pending, Validation, Unauthenticated, Forbidden, DuplicateUsername, DuplicateEmail, InvalidCredentials, OperationConflict, QuoteChanged, InsufficientCredit, InsufficientStock, SlotUnavailable, CapacityExceeded, Busy, UnknownPhysicalOutcome, InsufficientEvidence, AlreadyResolved, LocalStoreUnavailable, RemoteUnavailable, Conflict, UnsupportedConfiguration, CancelledBeforeAdmission }
public sealed record Result<T>(ResultCode Code, T? Value, string? SafeMessage = null);
public sealed record CommandContext(Guid OperationId, Guid SessionId, string Reason);
public sealed record SessionSnapshot(Guid SessionId, Guid UserId, string PersonalName, string Username, Role Role, long Generation);
public sealed record WalletSnapshot(Guid UserId, long PostedCredits, long HeldCredits, long AvailableCredits);
public sealed record ExternalResourceKey(string Provider, string Ruleset, string Collection, string Index);
public sealed record ProductSnapshot(Guid ProductId, ExternalResourceKey Source, string Name, string Description, string RequestedLanguage, string? ServedLanguage, bool Approved, long PriceCredits, long Revision);
public sealed record SlotSnapshot(Guid SlotId, DispensingKind Kind, string BoardId, int Address, string Label, Guid? ProductId, Guid? ExemplarId, int Capacity, int OnHand, int Held, bool Enabled, bool Busy, bool HasUnknown, long Revision);
public sealed record ExemplarSnapshot(Guid ExemplarId, Guid ProductId, string Name, string Category, int? HitPoints, string AttributesJson, string Trait);
public sealed record QuoteSnapshot(Guid QuoteId, Guid SlotId, Guid ProductId, Guid? ExemplarId, int Quantity, long UnitPriceCredits, long TotalCredits, long SlotRevision, long ProductRevision);
public sealed record UnitSnapshot(Guid UnitId, int UnitIndex, Guid? AttemptId, UnitState State, long UnitPriceCredits);
public sealed record PurchaseSnapshot(Guid PurchaseId, Guid UserId, Guid SlotId, int RequestedQuantity, PurchaseState State, IReadOnlyList<UnitSnapshot> Units)
{
    public DateTimeOffset CreatedUtc { get; init; }
    public DateTimeOffset UpdatedUtc { get; init; }
    public long AuthorizedTotalCredits { get; init; }
    public long PostedTotalCredits { get; init; }
    public long HeldTotalCredits { get; init; }
}
public sealed record CreditEntrySnapshot(Guid EntryId, Guid UserId, long Amount, string Kind, string EffectKey, Guid? OriginalChargeId, DateTimeOffset PostedUtc);
public sealed record EvidenceReference(string Kind, string Reference, string Sha256, string Summary);
public sealed record ResolutionRequest(Guid AttemptId, ResolutionOutcome Outcome, IReadOnlyList<EvidenceReference> Evidence);
public sealed record ResolutionSnapshot(Guid ResolutionId, Guid AttemptId, ResolutionOutcome Outcome, Guid ActorId, string Reason, DateTimeOffset ResolvedUtc);
public sealed record DispatchWorkItem(Guid UnitId, Guid AttemptId, string BoardId, int Address, int DurationMs, string ProfileVersion);
public sealed record ActuationEvidence(HardwareOutcome Outcome, Guid AttemptId, DateTimeOffset ObservedUtc, IReadOnlyList<EvidenceReference> Evidence, string ReasonCode);
public sealed record BoardStatus(string BoardId, bool Online, bool Ready, string Protocol, int AddressCount, string? SafeError);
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

public interface IIdentityService
{
    Task<Result<SessionSnapshot>> RegisterAsync(Guid operationId, string personalName, string username, string email, string password, CancellationToken cancellationToken = default);
    Task<Result<SessionSnapshot>> LoginAsync(string username, string password, CancellationToken cancellationToken = default);
    void Logout(Guid sessionId);
    SessionSnapshot? GetSession(Guid sessionId);
}
public interface IWalletService
{
    Task<Result<IReadOnlyList<AccountSnapshot>>> FindAccountsAsync(Guid sessionId, string query, int limit, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<CreditEntrySnapshot>>> GetCreditFlowAsync(Guid sessionId, CreditFlowQuery query, CancellationToken cancellationToken = default);
    Task<Result<WalletSnapshot>> GetOwnAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<Result<CreditEntrySnapshot>> AdjustAsync(CommandContext context, Guid targetUserId, long amount, CancellationToken cancellationToken = default);
    Task<Result<CreditEntrySnapshot>> RefundAsync(CommandContext context, Guid originalChargeId, long amount, CancellationToken cancellationToken = default);
}
public interface IInventoryService
{
    Task<Result<ExemplarSnapshot>> GetExemplarAsync(Guid exemplarId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SlotSnapshot>> GetSlotsAsync(CancellationToken cancellationToken = default);
    Task<Result<SlotSnapshot>> ReplenishAsync(CommandContext context, Guid slotId, Guid productId, int quantity, ExemplarSnapshot? exemplar, long expectedRevision, CancellationToken cancellationToken = default);
    Task<Result<SlotSnapshot>> AllocateAsync(CommandContext context, Guid slotId, Guid productId, int capacity, long expectedRevision, CancellationToken cancellationToken = default);
    Task<Result<SlotSnapshot>> SetEnabledAsync(CommandContext context, Guid slotId, bool enabled, long expectedRevision, CancellationToken cancellationToken = default);
}
public interface ICatalogService
{
    Task<IReadOnlyList<ProductSnapshot>> GetProductsAsync(CancellationToken cancellationToken = default);
    Task<Result<ProductSnapshot>> ImportAsync(CommandContext context, ExternalResourceKey resource, string requestedLanguage, CancellationToken cancellationToken = default);
    Task<Result<ProductSnapshot>> ApproveAsync(CommandContext context, Guid productId, CancellationToken cancellationToken = default);
    Task<Result<ProductSnapshot>> SetPriceAsync(CommandContext context, Guid productId, long priceCredits, long expectedRevision, CancellationToken cancellationToken = default);
}
public interface IFulfillmentService
{
    Task<Result<QuoteSnapshot>> QuoteAsync(Guid sessionId, Guid slotId, int quantity, CancellationToken cancellationToken = default);
    Task<Result<PurchaseSnapshot>> PurchaseAsync(CommandContext context, QuoteSnapshot acknowledgedQuote, CancellationToken cancellationToken = default);
    Task<Result<ResolutionSnapshot>> ResolveAsync(CommandContext context, ResolutionRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PurchaseSnapshot>> GetOwnHistoryAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PurchaseSnapshot>> GetUnknownAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task RecoverAsync(CancellationToken cancellationToken = default);
}
public interface IBoardAdapter
{
    Task<BoardStatus> ProbeAsync(string boardId, CancellationToken cancellationToken = default);
    Task<ActuationEvidence> ActuateOnceAsync(DispatchWorkItem work, CancellationToken cancellationToken = default);
}
public interface ICatalogSource
{
    Task<Result<ProductSnapshot>> FetchAsync(ExternalResourceKey resource, string requestedLanguage, CancellationToken cancellationToken = default);
}
public interface ISyncService
{
    Task<SyncSnapshot> TickAsync(CancellationToken cancellationToken = default);
    Task<SyncSnapshot> GetStatusAsync(CancellationToken cancellationToken = default);
}
public interface IRemoteEventSink
{
    Task<Result<IReadOnlyList<RemoteReceipt>>> ApplyAsync(EventBatch batch, CancellationToken cancellationToken = default);
}
public interface IClock
{
    DateTimeOffset UtcNow { get; }
    long Timestamp { get; }
    TimeSpan GetElapsed(long startTimestamp);
    Task DelayAsync(TimeSpan duration, CancellationToken cancellationToken = default);
}

public sealed record AccountSnapshot(Guid UserId, string PersonalName, string Username, Role Role, bool Enabled, WalletSnapshot Wallet);
public sealed record CreditFlowQuery(Guid? UserId, DateTimeOffset FromUtc, DateTimeOffset ToUtc, int Limit);


```

```csharp
namespace DungeonMarketplace.Core.Persistence;

public class ServiceRejectedException(ResultCode code) : Exception(code.ToString()) { public ResultCode Code { get; } = code; }

public enum InventoryAction { Allocate, Replenish, SetEnabled }
public enum CatalogAction { CacheImport, Approve, SetPrice }
public enum CreditAction { Adjust, Refund }
public sealed record ProtectedEmailWrite(string Index, string Ciphertext, int KeyVersion);
public sealed record CredentialWrite(string Salt, string Verifier, int Iterations, string Algorithm, int Version);
public sealed record RegistrationCommit(Guid OperationId, string RequestHash, Guid UserId, string PersonalName,
    string Username, string UsernameKey, ProtectedEmailWrite Email, CredentialWrite Credential, Role Role, bool Welcome, DateTimeOffset CreatedUtc);
public sealed record AdmissionCommit(CommandContext Context, Guid UserId, QuoteSnapshot Quote, string RequestHash, Guid PurchaseId, DateTimeOffset CreatedUtc);
public sealed record DispatchCommit(Guid UnitId, Guid AttemptId, string BoardId, int Address, int DurationMs, string ProfileVersion, DateTimeOffset StartedUtc);
public sealed record DispositionCommit(Guid UnitId, Guid AttemptId, HardwareOutcome Outcome, DateTimeOffset ObservedUtc, string EvidenceDigest, string ReasonCode);
public sealed record ResolutionCommit(CommandContext Context, Guid ActorId, Role ActorRole, ResolutionRequest Request, string RequestHash, Guid ResolutionId, DateTimeOffset ResolvedUtc);
public sealed record InventoryCommit(CommandContext Context, InventoryAction Action, Guid SlotId, Guid ProductId, int Quantity,
    ExemplarSnapshot? Exemplar, int Capacity, long ExpectedRevision, bool Enabled);
public sealed record CatalogCommit(CommandContext Context, CatalogAction Action, ProductSnapshot Product, long PriceCredits, long ExpectedRevision);
public sealed record CreditCommit(CommandContext Context, CreditAction Action, Guid TargetUserId, long Amount, Guid? OriginalChargeId, string RequestHash);
public sealed record RecoveryCommit(DateTimeOffset RecoveredUtc);
public sealed record OutboxLeaseCommit(Guid LeaseId, int HighWatermark, DateTimeOffset NowUtc, DateTimeOffset LeaseUntilUtc);
public sealed record OutboxAcknowledgementCommit(Guid LeaseId, Guid TransactionId, IReadOnlyList<RemoteReceipt> Receipts, DateTimeOffset AcknowledgedUtc);
public sealed record OutboxConflictCommit(Guid TransactionId, string ReasonCode, DateTimeOffset ObservedUtc);
public sealed record WitnessRequest(Guid AttemptId, string EventKind, DateTimeOffset ObservedUtc, string Summary);

public interface IReconciliationEvidenceService
{
    Task<Result<EvidenceReference>> RecordWitnessAsync(CommandContext context, WitnessRequest witness, CancellationToken cancellationToken = default);
}
public interface IRemoteCatalogStore
{
    Task<Result<ProductSnapshot>> ImportAsync(ProductSnapshot source, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<ProductSnapshot>>> DownloadAsync(CancellationToken cancellationToken = default);
}
```


