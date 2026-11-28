namespace DungeonMarketplace.Core;

public sealed record HistoryQuery(DateTimeOffset FromUtc, DateTimeOffset ToUtc, string Search = "", string Kind = "All", Guid? UserId = null, int Offset = 0, int PageSize = 50, string? Revision = null);
public sealed record HistoryUnitSnapshot(Guid UnitId, int Index, UnitState State, long OriginalUnitPrice, long ChargedCredits, long HeldCredits, Guid? ChargeId);
public sealed record WithdrawalHistorySnapshot(Guid PurchaseId, DispensingKind Kind, string Position, Guid ProductId, string ProductName, Guid? ExemplarId,
    string? ExemplarName, int Quantity, PurchaseState State, long AuthorizedCredits, long ChargedCredits, long HeldCredits, IReadOnlyList<HistoryUnitSnapshot> Units);
public sealed record RelatedHistoryItem(Guid PurchaseId, Guid UnitId, int UnitIndex, string Position, string ProductName, string? ExemplarName, long OriginalUnitPrice);
/// <summary>Amount is a ledger movement only; a Withdrawal summary has zero Amount and separate immutable unit/charge/hold detail.</summary>
public sealed record HistoryEntrySnapshot(Guid Id, string Kind, DateTimeOffset OccurredUtc, Guid UserId, string Username, string PersonalName,
    long Amount, Guid? ActorId, string? ActorUsername, string Reason, Guid OperationId, Guid? OriginalChargeId, WithdrawalHistorySnapshot? Withdrawal, RelatedHistoryItem? RelatedItem = null);
public sealed record HistoryPage(IReadOnlyList<HistoryEntrySnapshot> Entries, int TotalCount, int Offset, int PageSize, string Revision, bool ResetRequired = false)
{
    public bool HasMore => (long)Offset + Entries.Count < TotalCount;
}
public interface IHistoryService
{
    Task<Result<HistoryPage>> BrowseHistoryAsync(Guid sessionId, HistoryQuery query, CancellationToken cancellationToken = default);
}
