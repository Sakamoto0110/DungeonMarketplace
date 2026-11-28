using System.Text.Json;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace
{
    public Task<Result<SlotSnapshot>> SaveAllocationAsync(CommandContext context, AllocationRequest request, CancellationToken cancellationToken = default)
        => ResultAsync(() => _store.WriteAsync("SaveAllocation", context.OperationId, _clock.UtcNow, async tx =>
        {
            var actor = await AuthorizeAsync(tx, context.SessionId, Role.Administrator); ValidateContext(context);
            Require(_store.PositionOffersEnabled, ResultCode.UnsupportedConfiguration);
            Require(Enum.IsDefined(request.Kind) && request.Address >= 0 && request.Address < (request.Kind == DispensingKind.Spring ? 16 : 25));
            Require(request.Capacity is > 0 and <= 1000 && (request.Kind == DispensingKind.Spring || request.Capacity == 1));
            Require(request.UnitPriceCredits >= 0 && (request.ProductId is null || request.UnitPriceCredits > 0));
            var hash = Hashing.Text(JsonSerializer.Serialize(new { Actor = actor.UserId, Request = request, context.Reason }));
            var replay = await OperationAsync(tx, "allocation:" + Id(context.OperationId), hash);
            if (replay is not null) return await SlotSnapshotAsync(tx, (await tx.ByIdAsync<SlotRow>("SlotId", replay.ResultId))!);
            var board = request.Kind == DispensingKind.Spring ? "PCB-A" : "PCB-B";
            var lease = await tx.ByIdAsync<OperationRow>("OperationKey", "emulator-lease:" + board);
            Require(lease is null || Time.Parse(lease.ResultId) <= _clock.UtcNow, ResultCode.Busy);
            var slot = (await tx.QueryAsync<SlotRow>("SELECT * FROM [SlotRow] WHERE [BoardId]=@p1 AND [Address]=@p2", board, request.Address)).SingleOrDefault();
            Require(slot is null || slot.Kind == (int)request.Kind, ResultCode.UnsupportedConfiguration);
            Require(slot is null ? request.ExpectedSlotId is null && request.ExpectedRevision == 0 : request.ExpectedSlotId == GuidOf(slot.SlotId) && request.ExpectedRevision == slot.Revision, ResultCode.QuoteChanged);
            var existingOffer = slot is null ? null : await tx.ByIdAsync<SlotOfferRow>("SlotId", slot.SlotId);
            Require(slot?.ProductId.Length is not > 0 || existingOffer?.ProductId == slot.ProductId, ResultCode.UnsupportedConfiguration);
            Require(request.ProductId is not null || slot?.ProductId.Length > 0);
            // Removing an allocation does not clear or reprice its physical position, even for divergent service callers.
            if (request.ProductId is null) Require(existingOffer is not null && request.UnitPriceCredits == existingOffer.UnitPrice);
            if (request.ProductId is { } productId)
            {
                var product = await tx.ByIdAsync<ProductRow>("ProductId", Id(productId)); Require(product is { Approved: 1 });
                Require(product.Collection != "spells" && (request.Kind != DispensingKind.Spring || product.Collection != "monsters"), ResultCode.UnsupportedConfiguration);
            }
            var added = slot is null;
            slot ??= new SlotRow { SlotId = Id(Guid.NewGuid()), Kind = (int)request.Kind, BoardId = board, Address = request.Address,
                Label = request.Kind == DispensingKind.Spring ? "S" + (request.Address + 1) : ((char)('A' + request.Address / 5)).ToString() + (request.Address % 5 + 1), Enabled = 1 };
            var view = await SlotSnapshotAsync(tx, slot);
            Require(!view.Busy && !view.HasUnknown && view.Held == 0, ResultCode.Busy);
            var productKey = request.ProductId is { } selectedProductId ? Id(selectedProductId) : "";
            if (slot.ProductId != productKey)
            {
                Require(slot.OnHand == 0 && slot.ExemplarId.Length == 0 && await tx.ByIdAsync<PlacementRow>("SlotId", slot.SlotId) is null, ResultCode.SlotUnavailable);
                slot.ProductId = productKey;
            }
            Require(request.Capacity == slot.Capacity || slot.OnHand == 0, ResultCode.SlotUnavailable);
            Require(request.Capacity >= slot.OnHand, ResultCode.CapacityExceeded);
            var revision = slot.Revision; slot.Capacity = request.Capacity; slot.Revision++;
            if (added) await tx.InsertAsync(slot); else await tx.UpdateVersionedAsync(slot, "SlotId", revision);
            var offer = existingOffer;
            if (offer is null) await tx.InsertAsync(new SlotOfferRow { SlotId = slot.SlotId, ProductId = slot.ProductId, UnitPrice = request.UnitPriceCredits, Revision = 1 });
            else
            {
                var previous = offer.Revision; offer.ProductId = slot.ProductId; offer.UnitPrice = request.UnitPriceCredits; offer.Revision++;
                await tx.UpdateVersionedAsync(offer, "SlotId", previous);
            }
            await RememberAsync(tx, "allocation:" + Id(context.OperationId), hash, slot.SlotId, "SaveAllocation");
            tx.Reason = context.Reason; tx.Touch("slot", slot.SlotId, "PositionOfferSaved");
            return await SlotSnapshotAsync(tx, slot);
        }, cancellationToken));

    private async Task<long> OfferPriceAsync(AccessTransaction tx, SlotRow slot)
    {
        Require(_store.PositionOffersEnabled, ResultCode.UnsupportedConfiguration);
        var offer = await tx.ByIdAsync<SlotOfferRow>("SlotId", slot.SlotId);
        Require(offer is not null && offer.ProductId == slot.ProductId && offer.UnitPrice > 0 && offer.UnitPrice <= long.MaxValue && offer.UnitPrice == decimal.Truncate(offer.UnitPrice), ResultCode.SlotUnavailable);
        return checked((long)offer.UnitPrice);
    }
}
