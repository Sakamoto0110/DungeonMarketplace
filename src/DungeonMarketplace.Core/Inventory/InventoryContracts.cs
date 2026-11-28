namespace DungeonMarketplace.Core;

public enum DispensingKind { Spring, Locker }
public sealed record SlotSnapshot(Guid SlotId, DispensingKind Kind, string BoardId, int Address, string Label, Guid? ProductId, Guid? ExemplarId, int Capacity, int OnHand, int Held, bool Enabled, bool Busy, bool HasUnknown, long Revision)
{
    public long UnitPriceCredits { get; init; }
    public long OfferRevision { get; init; }
}
public sealed record AllocationRequest(DispensingKind Kind, int Address, Guid? ProductId, int Capacity, long UnitPriceCredits, Guid? ExpectedSlotId, long ExpectedRevision);
public sealed record ExemplarSnapshot(Guid ExemplarId, Guid ProductId, string Name, string Category, int? HitPoints, string AttributesJson, string Trait);
public interface IInventoryService
{
    Task<Result<ExemplarSnapshot>> GetExemplarAsync(Guid exemplarId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SlotSnapshot>> GetSlotsAsync(CancellationToken cancellationToken = default);
    Task<Result<SlotSnapshot>> SaveAllocationAsync(CommandContext context, AllocationRequest request, CancellationToken cancellationToken = default);
    Task<Result<SlotSnapshot>> ReplenishAsync(CommandContext context, Guid slotId, Guid productId, int quantity, ExemplarSnapshot? exemplar, long expectedRevision, CancellationToken cancellationToken = default);
    Task<Result<SlotSnapshot>> AllocateAsync(CommandContext context, Guid slotId, Guid productId, int capacity, long expectedRevision, CancellationToken cancellationToken = default);
    Task<Result<SlotSnapshot>> SetEnabledAsync(CommandContext context, Guid slotId, bool enabled, long expectedRevision, CancellationToken cancellationToken = default);
}
