using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace
{
    /// <summary>Explicit administrator configuration of exactly one physical position.
    /// This creates normal zero-stock data only; no schema or bootstrap expansion.</summary>
    public Task<Result<SlotSnapshot>> AllocatePhysicalPositionAsync(CommandContext context, EmulatorDiagnosticTarget position, Guid productId, int capacity, CancellationToken token = default)
        => ResultAsync(() => _store.WriteAsync("PhysicalPositionAllocation", context.OperationId, _clock.UtcNow, async tx =>
        {
            var actor = await AuthorizeAsync(tx, context.SessionId, Role.Administrator); ValidateContext(context);
            Require(!_store.PositionOffersEnabled, ResultCode.UnsupportedConfiguration);
            Require(Enum.IsDefined(position.Kind) && position.Address >= 0 && position.Address < (position.Kind == DispensingKind.Spring ? 16 : 25));
            Require(capacity is > 0 and <= 1000 && (position.Kind == DispensingKind.Spring || capacity == 1));
            var hash = Hashing.Text(JsonSerializer.Serialize(new { Actor = actor.UserId, Position = position, Product = productId, Capacity = capacity, context.Reason }));
            var replay = await OperationAsync(tx, "physical-position:" + Id(context.OperationId), hash);
            if (replay is not null) return await SlotSnapshotAsync(tx, (await tx.ByIdAsync<SlotRow>("SlotId", replay.ResultId))!);
            var lease = await tx.ByIdAsync<OperationRow>("OperationKey", "emulator-lease:" + position.BoardId);
            Require(lease is null || Time.Parse(lease.ResultId) <= _clock.UtcNow, ResultCode.Busy);
            var row = (await tx.QueryAsync<SlotRow>("SELECT * FROM [SlotRow] WHERE [BoardId]=@p1 AND [Address]=@p2", position.BoardId, position.Address)).SingleOrDefault();
            // This entry point creates a missing position only. Existing positions keep
            // their optimistic-revision AllocateAsync policy and cannot be overwritten.
            Require(row is null, ResultCode.QuoteChanged);
            var product = await tx.ByIdAsync<ProductRow>("ProductId", Id(productId)); Require(product is { Approved: 1 } && product.Price > 0);
            Require(product!.Collection != "spells" && (position.Kind != DispensingKind.Spring || product.Collection != "monsters"), ResultCode.UnsupportedConfiguration);
            row = new SlotRow { SlotId = Id(Guid.NewGuid()), Kind = (int)position.Kind, BoardId = position.BoardId, Address = position.Address, Label = position.Label, ProductId = Id(productId), Capacity = capacity, OnHand = 0, Enabled = 1, Revision = 1 };
            await tx.InsertAsync(row); await RememberAsync(tx, "physical-position:" + Id(context.OperationId), hash, row.SlotId, "PhysicalPositionAllocated");
            tx.Reason = context.Reason; tx.Touch("slot", row.SlotId, "PhysicalPositionAllocated"); return await SlotSnapshotAsync(tx, row);
        }, token));
}
