# Public C# contract

Contract: `dmp-contracts/1.0.0`; namespace `DungeonMarketplace.Core`. This exact consumer surface is implemented by the Core owner. Internal decomposition/DTO additions that do not change behavior remain owner-local. Desktop/platform adapters implement persistence/hardware/remote ports. All async methods accept the final optional `CancellationToken cancellationToken = default`. Public service methods enforce persisted roles; UI/session IDs do not carry caller-provided roles.

```csharp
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
public sealed record PurchaseSnapshot(Guid PurchaseId, Guid UserId, Guid SlotId, int RequestedQuantity, PurchaseState State, IReadOnlyList<UnitSnapshot> Units);
public sealed record CreditEntrySnapshot(Guid EntryId, Guid UserId, long Amount, string Kind, string EffectKey, Guid? OriginalChargeId, DateTimeOffset PostedUtc);
public sealed record EvidenceReference(string Kind, string Reference, string Sha256, string Summary);
public sealed record ResolutionRequest(Guid AttemptId, ResolutionOutcome Outcome, IReadOnlyList<EvidenceReference> Evidence);
public sealed record ResolutionSnapshot(Guid ResolutionId, Guid AttemptId, ResolutionOutcome Outcome, Guid ActorId, string Reason, DateTimeOffset ResolvedUtc);
public sealed record DispatchWorkItem(Guid UnitId, Guid AttemptId, string BoardId, int Address, int DurationMs, string ProfileVersion);
public sealed record ActuationEvidence(HardwareOutcome Outcome, Guid AttemptId, DateTimeOffset ObservedUtc, IReadOnlyList<EvidenceReference> Evidence, string ReasonCode);
public sealed record BoardStatus(string BoardId, bool Online, bool Ready, string Protocol, int AddressCount, string? SafeError);
public sealed record EventEnvelope(Guid EventId, Guid TransactionId, string TerminalId, string StreamId, long StreamVersion, string EventType, DateTimeOffset OccurredUtc, Guid OperationId, byte[] PayloadUtf8, string PayloadHash);
public sealed record EventBatch(Guid TransactionId, IReadOnlyList<EventEnvelope> Events);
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
    Task<Result<WalletSnapshot>> GetOwnAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<Result<CreditEntrySnapshot>> AdjustAsync(CommandContext context, Guid targetUserId, long amount, CancellationToken cancellationToken = default);
    Task<Result<CreditEntrySnapshot>> RefundAsync(CommandContext context, Guid originalChargeId, long amount, CancellationToken cancellationToken = default);
}
public interface IInventoryService
{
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
```

## Persistence seam

Core owns the durable aggregate records/repositories and one transaction abstraction. Exact persistence API is frozen by the same Core owner before its first adapter handoff; it must expose atomic Admit/MarkDispatch/Settle/Release/Unknown/Resolve plus outbox append, not independent public writes that can split those effects. The Core owner may use an internal transactional state model behind an `ILocalStore` adapter, but a memory/file substitute cannot be labeled real Access. The platform owner must not invent a competing schema. Real adapters are implemented only after receiving that owner-produced record/transaction packet.

This is the only intentionally deferred interface because the assigned single Core/Data owner owns both its logical schema and adapter boundary. It does not block public service implementation/substitute tests. It blocks cross-owner Access adapter coding until the packet is frozen.

## Semantics required beyond signatures

- Identity parameters containing password/email are ephemeral; never log request parameters. Session IDs are unguessable runtime capabilities resolved internally; persisted current role is authoritative. Session loss/restart signs out. No caller role field exists.
- Quote may be anonymous in the UI; use `Guid.Empty` session for browse/quote, but Purchase always requires valid session. Quote fields are untrusted and revalidated. A changed quote returns QuoteChanged for explicit acknowledgement. Checked arithmetic prevents overflow.
- Common history is own-only. Unknown operational query requires Operator+; Common history can show safe own pending status. All credit/admin/inventory/resolve methods enforce the role table directly.
- Evidence is not made sufficient by a nonempty array. Resolution policy validates type/reference/digest, attempt correlation and factual contractual event. A Locker-content-present observation is never sufficient for NoEffect. General human attestation must identify the specific witnessed opening/rotation/no-send event; conflict/insufficient evidence retains holds. Store original evidence immutable.
- ActuateOnce has no automatic actuation retry. Return Unknown after any possible send without matching response; adapter probes are read-only. Accepted evidence is not financial settlement until local commit.
- Partial Spring stops on uncertainty/failure; proven remaining Reserved units release. Same-unit replay cannot dispatch. Conservative cycle timing survives restart.
- Event payload bytes are defensive immutable copies; SQL applies a complete EventBatch atomically. Tick is nonoverlapping and normal scheduling is 120 seconds, separate from UI input timeout.
- Hardware empty test and fault/operations ports belong to Desktop/Operations and require the same service authorization; they cannot bypass Core's reservation/exclusion invariants.
