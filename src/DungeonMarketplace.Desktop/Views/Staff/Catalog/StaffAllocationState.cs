using DungeonMarketplace.Core;

namespace DungeonMarketplace.Desktop;

internal sealed class StaffAllocationState
{
    internal DispensingKind Kind;
    internal int Address;
    internal readonly Dictionary<string, AllocationDraft> Drafts = [];
}

/// <summary>A draft retains its original quote baseline until explicit review, save or cancel.</summary>
internal sealed class AllocationDraft
{
    internal Guid? SlotId, BaselineProductId, ProductId;
    internal long Revision;
    internal string Price = "", Capacity = "";
    internal bool Dirty, Uncertain;
    internal Guid OperationId = Guid.NewGuid();
    internal void Edited() { Dirty = true; if (!Uncertain) OperationId = Guid.NewGuid(); }
}
