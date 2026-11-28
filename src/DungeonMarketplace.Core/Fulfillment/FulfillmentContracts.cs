namespace DungeonMarketplace.Core;

public enum UnitState { Reserved, DispatchStarted, Fulfilled, FailedNoEffect, ReleasedUnattempted, Unknown }
public enum PurchaseState { Reserved, InProgress, Fulfilled, Failed, Cancelled, PartiallyFulfilled, RequiresAttention }
public enum ResolutionOutcome { Fulfilled, NoEffect }
public sealed record QuoteSnapshot(Guid QuoteId, Guid SlotId, Guid ProductId, Guid? ExemplarId, int Quantity, long UnitPriceCredits, long TotalCredits, long SlotRevision, long ProductRevision);
public sealed record UnitSnapshot(Guid UnitId, int UnitIndex, Guid? AttemptId, UnitState State, long UnitPriceCredits)
{
    public string? HardwareReasonCode { get; init; }
}
public sealed record PurchaseSnapshot(Guid PurchaseId, Guid UserId, Guid SlotId, int RequestedQuantity, PurchaseState State, IReadOnlyList<UnitSnapshot> Units)
{
    public DateTimeOffset CreatedUtc { get; init; }
    public DateTimeOffset UpdatedUtc { get; init; }
    public long AuthorizedTotalCredits { get; init; }
    public long PostedTotalCredits { get; init; }
    public long HeldTotalCredits { get; init; }
}
public sealed record EvidenceReference(string Kind, string Reference, string Sha256, string Summary);
public sealed record ResolutionRequest(Guid AttemptId, ResolutionOutcome Outcome, IReadOnlyList<EvidenceReference> Evidence);
public sealed record ResolutionSnapshot(Guid ResolutionId, Guid AttemptId, ResolutionOutcome Outcome, Guid ActorId, string Reason, DateTimeOffset ResolvedUtc);
public interface IFulfillmentService
{
    Task<Result<QuoteSnapshot>> QuoteAsync(Guid sessionId, Guid slotId, int quantity, CancellationToken cancellationToken = default);
    Task<Result<PurchaseSnapshot>> PurchaseAsync(CommandContext context, QuoteSnapshot acknowledgedQuote, CancellationToken cancellationToken = default);
    Task<Result<ResolutionSnapshot>> ResolveAsync(CommandContext context, ResolutionRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PurchaseSnapshot>> GetOwnHistoryAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PurchaseSnapshot>> GetUnknownAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task RecoverAsync(CancellationToken cancellationToken = default);
}
