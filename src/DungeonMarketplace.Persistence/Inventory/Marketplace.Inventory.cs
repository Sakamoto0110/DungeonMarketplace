using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace : IInventoryService, ICatalogService
{
    private static ExemplarSnapshot ExemplarSnapshotOf(ExemplarRow row) => new(GuidOf(row.ExemplarId), GuidOf(row.ProductId), row.Name, row.Category,
        row.HitPoints < 0 ? null : row.HitPoints, row.AttributesJson, row.Trait);
    public async Task<IReadOnlyList<SlotSnapshot>> GetSlotsAsync(CancellationToken cancellationToken = default)
        => await _store.ReadAsync<IReadOnlyList<SlotSnapshot>>(async tx =>
        {
            var results = new List<SlotSnapshot>(); foreach (var slot in await tx.AllAsync<SlotRow>()) results.Add(await SlotSnapshotAsync(tx, slot));
            return results.AsReadOnly();
        }, cancellationToken);
    private async Task<SlotSnapshot> SlotSnapshotAsync(AccessTransaction tx, SlotRow slot)
    {
        var holds = await tx.QueryAsync<HoldRow>("SELECT * FROM [HoldRow] WHERE [SlotId]=@p1 AND [Status]=0", slot.SlotId);
        var unknown = false;
        foreach (var hold in holds) if ((await tx.ByIdAsync<UnitRow>("UnitId", hold.UnitId))?.State == (int)UnitState.Unknown) unknown = true;
        var claimed = await tx.ByIdAsync<SlotClaimRow>("SlotId", slot.SlotId) is not null;
        var offer = _store.PositionOfferTablesAvailable ? await tx.ByIdAsync<SlotOfferRow>("SlotId", slot.SlotId) : null;
        return new SlotSnapshot(GuidOf(slot.SlotId), (DispensingKind)slot.Kind, slot.BoardId, slot.Address, slot.Label,
            string.IsNullOrEmpty(slot.ProductId) ? null : GuidOf(slot.ProductId), string.IsNullOrEmpty(slot.ExemplarId) ? null : GuidOf(slot.ExemplarId),
            slot.Capacity, slot.OnHand, holds.Sum(hold => hold.Quantity), slot.Enabled == 1 && slot.PendingDisable == 0,
            claimed || IsCycleBusy(slot), unknown, checked((long)slot.Revision))
        { UnitPriceCredits = offer?.ProductId == slot.ProductId ? checked((long)offer.UnitPrice) : 0, OfferRevision = checked((long)(offer?.Revision ?? 0)) };
    }
    private bool IsCycleBusy(SlotRow slot) => slot.BusyUntilUtc.Length > 0 && Time.Parse(slot.BusyUntilUtc) > _clock.UtcNow;
    public Task<Result<ExemplarSnapshot>> GetExemplarAsync(Guid exemplarId, CancellationToken cancellationToken = default)
        => ResultAsync(() => _store.ReadAsync(async tx =>
        {
            var row = await tx.ByIdAsync<ExemplarRow>("ExemplarId", Id(exemplarId)); Require(row is not null); return ExemplarSnapshotOf(row!);
        }, cancellationToken));
    public Task<Result<SlotSnapshot>> ReplenishAsync(CommandContext context, Guid slotId, Guid productId, int quantity, ExemplarSnapshot? exemplar, long expectedRevision, CancellationToken cancellationToken = default)
        => InventoryAsync(new InventoryCommit(context, InventoryAction.Replenish, slotId, productId, quantity, exemplar, 0, expectedRevision, true), cancellationToken);
    public Task<Result<SlotSnapshot>> AllocateAsync(CommandContext context, Guid slotId, Guid productId, int capacity, long expectedRevision, CancellationToken cancellationToken = default)
        => InventoryAsync(new InventoryCommit(context, InventoryAction.Allocate, slotId, productId, 0, null, capacity, expectedRevision, true), cancellationToken);
    public Task<Result<SlotSnapshot>> SetEnabledAsync(CommandContext context, Guid slotId, bool enabled, long expectedRevision, CancellationToken cancellationToken = default)
        => InventoryAsync(new InventoryCommit(context, InventoryAction.SetEnabled, slotId, Guid.Empty, 0, null, 0, expectedRevision, enabled), cancellationToken);
    private Task<Result<SlotSnapshot>> InventoryAsync(InventoryCommit commit, CancellationToken token)
        => ResultAsync(() => _store.WriteAsync(commit.Action.ToString(), commit.Context.OperationId, _clock.UtcNow, async tx =>
        {
            var minimum = commit.Action == InventoryAction.Allocate ? Role.Administrator : commit.Action == InventoryAction.SetEnabled ? Role.Superuser : Role.Operator;
            var actor = await AuthorizeAsync(tx, commit.Context.SessionId, minimum); ValidateContext(commit.Context);
            Require(commit.Action != InventoryAction.Allocate || !_store.PositionOffersEnabled, ResultCode.UnsupportedConfiguration);
            var hash = Hashing.Text(JsonSerializer.Serialize(new { Actor = actor.UserId, commit.Action, commit.SlotId, commit.ProductId, commit.Quantity,
                commit.Exemplar, commit.Capacity, commit.ExpectedRevision, commit.Enabled, commit.Context.Reason }));
            var replay = await OperationAsync(tx, "stock:" + Id(commit.Context.OperationId), hash);
            var slot = await tx.ByIdAsync<SlotRow>("SlotId", Id(commit.SlotId)); Require(slot is not null);
            if (replay is not null) return await SlotSnapshotAsync(tx, slot!);
            Require(slot!.Revision == commit.ExpectedRevision, ResultCode.QuoteChanged);
            var view = await SlotSnapshotAsync(tx, slot);
            if (commit.Action != InventoryAction.SetEnabled || commit.Enabled) Require(!view.Busy && !view.HasUnknown && view.Held == 0, ResultCode.Busy);
            var revision = slot.Revision; slot.Revision++;
            if (commit.Action == InventoryAction.SetEnabled)
            {
                if (!commit.Enabled && view.Busy) slot.PendingDisable = 1;
                else { slot.Enabled = commit.Enabled ? 1 : 0; slot.PendingDisable = 0; }
            }
            else
            {
                var product = await tx.ByIdAsync<ProductRow>("ProductId", Id(commit.ProductId)); Require(product is { Approved: 1 });
                if (_store.PositionOffersEnabled) Require(view.UnitPriceCredits > 0, ResultCode.SlotUnavailable);
                else Require(product.Price > 0);
                Require(product!.Collection != "spells", ResultCode.UnsupportedConfiguration);
                if (commit.Action == InventoryAction.Allocate)
                {
                    Require(slot.OnHand == 0 && view.Held == 0, ResultCode.SlotUnavailable);
                    Require(commit.Capacity is > 0 and <= 1000 && (slot.Kind == 0 || commit.Capacity == 1));
                    Require(slot.Kind != 0 || product.Collection != "monsters");
                    slot.ProductId = product.ProductId; slot.Capacity = commit.Capacity; slot.ExemplarId = "";
                }
                else
                {
                    Require(view.Enabled && slot.ProductId == product.ProductId && commit.Quantity > 0, ResultCode.SlotUnavailable);
                    Require(checked(slot.OnHand + commit.Quantity) <= slot.Capacity, ResultCode.CapacityExceeded);
                    if (slot.Kind == 1)
                    {
                        var exemplar = commit.Exemplar; Require(slot.OnHand == 0 && commit.Quantity == 1 && exemplar is not null && exemplar.ExemplarId != Guid.Empty && exemplar.ProductId == commit.ProductId);
                        Require(exemplar!.Name.Length is > 0 and <= 100 && exemplar.Category.Length <= 100 && exemplar.Trait.Length <= 10000 && exemplar.AttributesJson.Length <= 10000);
                        Require(await tx.ByIdAsync<PlacementRow>("ExemplarId", Id(exemplar.ExemplarId)) is null, ResultCode.SlotUnavailable);
                        var existing = await tx.ByIdAsync<ExemplarRow>("ExemplarId", Id(exemplar.ExemplarId));
                        if (existing is null) await tx.InsertAsync(new ExemplarRow { ExemplarId = Id(exemplar.ExemplarId), ProductId = Id(exemplar.ProductId), Name = exemplar.Name,
                            Category = exemplar.Category, HitPoints = exemplar.HitPoints ?? -1, AttributesJson = exemplar.AttributesJson, Trait = exemplar.Trait });
                        else Require(existing.ProductId == Id(exemplar.ProductId) && existing.Name == exemplar.Name && existing.AttributesJson == exemplar.AttributesJson);
                        await tx.InsertAsync(new PlacementRow { SlotId = slot.SlotId, ExemplarId = Id(exemplar.ExemplarId) }); slot.ExemplarId = Id(exemplar.ExemplarId);
                    }
                    else Require(commit.Exemplar is null);
                    slot.OnHand += commit.Quantity;
                    await tx.InsertAsync(new MovementRow { MovementId = Id(Guid.NewGuid()), SlotId = slot.SlotId, ProductId = product.ProductId,
                        ExemplarId = slot.ExemplarId, Delta = commit.Quantity, EffectKey = "replenish:" + Id(commit.Context.OperationId),
                        ActorId = actor.UserId, Reason = commit.Context.Reason, OperationId = Id(commit.Context.OperationId), OccurredUtc = Time.Format(_clock.UtcNow) });
                }
            }
            await tx.UpdateVersionedAsync(slot, "SlotId", revision); await RememberAsync(tx, "stock:" + Id(commit.Context.OperationId), hash, slot.SlotId, commit.Action.ToString());
            tx.Reason = commit.Context.Reason; tx.Touch("slot", slot.SlotId, commit.Action == InventoryAction.Replenish ? "StockReplenished" : commit.Action == InventoryAction.Allocate ? "AllocationChanged" : "SlotStateChanged");
            return await SlotSnapshotAsync(tx, slot);
        }, token));
}
