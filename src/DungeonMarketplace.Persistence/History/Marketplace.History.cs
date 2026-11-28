using DungeonMarketplace.Core;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace : IHistoryService
{
    /// <summary>Read-only complete filtered feed. Original purchase/product/exemplar IDs and unit prices never come from a slot's current allocation.</summary>
    public Task<Result<HistoryPage>> BrowseHistoryAsync(Guid sessionId, HistoryQuery query, CancellationToken cancellationToken = default)
        => ResultAsync(() => _store.ReadAsync(async tx =>
        {
            await AuthorizeAsync(tx, sessionId, Role.Administrator);
            Require(query.FromUtc < query.ToUtc && query.Search.Length <= 100 && query.Offset >= 0 && query.PageSize is > 0 and <= 100);
            Require(query.Kind is "All" or "Withdrawal" or "Welcome" or "InitialCredit" or "Charge" or "Adjustment" or "Refund");
            var accounts = (await tx.AllAsync<AccountRow>()).ToDictionary(row => row.UserId);
            var ledger = await tx.AllAsync<LedgerRow>();
            var ledgerById = ledger.ToDictionary(row => row.EntryId);
            var products = (await tx.AllAsync<ProductRow>()).ToDictionary(row => row.ProductId);
            var exemplars = (await tx.AllAsync<ExemplarRow>()).ToDictionary(row => row.ExemplarId);
            var slots = (await tx.AllAsync<SlotRow>()).ToDictionary(row => row.SlotId);
            var purchases = (await tx.AllAsync<PurchaseRow>()).ToDictionary(row => row.PurchaseId);
            var allUnits = await tx.AllAsync<UnitRow>(); var unitsById = allUnits.ToDictionary(row => row.UnitId);
            var units = allUnits.ToLookup(row => row.PurchaseId);
            var rows = new List<HistoryEntrySnapshot>();
            foreach (var credit in ledger)
            {
                var actor = accounts.GetValueOrDefault(credit.ActorId); var account = accounts.GetValueOrDefault(credit.UserId);
                var relatedCharge = credit.Kind == "Charge" ? credit : credit.Kind == "Refund" ? ledgerById.GetValueOrDefault(credit.OriginalChargeId) : null;
                var relatedUnit = relatedCharge is null ? null : unitsById.GetValueOrDefault(relatedCharge.UnitId);
                var relatedPurchase = relatedUnit is null ? null : purchases.GetValueOrDefault(relatedUnit.PurchaseId);
                RelatedHistoryItem? relatedItem = relatedPurchase is null || relatedUnit is null ? null : new(GuidOf(relatedPurchase.PurchaseId), GuidOf(relatedUnit.UnitId), relatedUnit.UnitIndex,
                    slots[relatedPurchase.SlotId].Label, products.GetValueOrDefault(relatedPurchase.ProductId)?.Name ?? "Produto indisponível", exemplars.GetValueOrDefault(relatedPurchase.ExemplarId)?.Name, checked((long)relatedUnit.UnitPrice));
                rows.Add(new(GuidOf(credit.EntryId), credit.Kind, Time.Parse(credit.PostedUtc), GuidOf(credit.UserId), account?.Username ?? "", account?.PersonalName ?? "",
                    checked((long)credit.Amount), string.IsNullOrEmpty(credit.ActorId) ? null : GuidOf(credit.ActorId), actor?.Username, credit.Reason,
                    GuidOf(credit.OperationId), string.IsNullOrEmpty(credit.OriginalChargeId) ? null : GuidOf(credit.OriginalChargeId), null, relatedItem));
            }
            var holds = (await tx.AllAsync<HoldRow>()).ToDictionary(row => row.UnitId);
            var charges = ledger.Where(row => row.Kind == "Charge").ToLookup(row => row.UnitId);
            foreach (var purchase in purchases.Values)
            {
                var slot = slots[purchase.SlotId]; var account = accounts.GetValueOrDefault(purchase.UserId);
                var product = products.GetValueOrDefault(purchase.ProductId); var exemplar = exemplars.GetValueOrDefault(purchase.ExemplarId);
                var detail = units[purchase.PurchaseId].OrderBy(row => row.UnitIndex).Select(unit =>
                {
                    var charge = charges[unit.UnitId].SingleOrDefault(); var hold = holds.GetValueOrDefault(unit.UnitId);
                    return new HistoryUnitSnapshot(GuidOf(unit.UnitId), unit.UnitIndex, (UnitState)unit.State, checked((long)unit.UnitPrice),
                        charge is null ? 0 : checked((long)-charge.Amount), hold is { Status: 0 } ? checked((long)hold.Credits) : 0, charge is null ? null : GuidOf(charge.EntryId));
                }).ToArray();
                var withdrawal = new WithdrawalHistorySnapshot(GuidOf(purchase.PurchaseId), (DispensingKind)slot.Kind, slot.Label, GuidOf(purchase.ProductId),
                    product?.Name ?? "Produto indisponível", string.IsNullOrEmpty(purchase.ExemplarId) ? null : GuidOf(purchase.ExemplarId), exemplar?.Name,
                    purchase.RequestedQuantity, (PurchaseState)purchase.State, checked((long)purchase.UnitPrice * purchase.RequestedQuantity),
                    detail.Sum(row => row.ChargedCredits), detail.Sum(row => row.HeldCredits), detail);
                rows.Add(new(GuidOf(purchase.PurchaseId), "Withdrawal", Time.Parse(purchase.CreatedUtc), GuidOf(purchase.UserId), account?.Username ?? "", account?.PersonalName ?? "",
                    0, GuidOf(purchase.UserId), account?.Username, "", GuidOf(purchase.OperationId), null, withdrawal));
            }
            var filtered = rows.Where(row => row.OccurredUtc >= query.FromUtc && row.OccurredUtc < query.ToUtc
                && (query.UserId is null || row.UserId == query.UserId) && (query.Kind == "All" || row.Kind == query.Kind)
                && (string.IsNullOrWhiteSpace(query.Search) || new[] { row.Username, row.PersonalName, row.ActorUsername, row.Reason, row.Withdrawal?.ProductName,
                    row.Withdrawal?.ExemplarName, row.Withdrawal?.Position, row.RelatedItem?.ProductName, row.RelatedItem?.ExemplarName, row.RelatedItem?.Position }.Any(value => value?.Contains(query.Search, StringComparison.OrdinalIgnoreCase) == true)))
                .OrderByDescending(row => row.OccurredUtc).ThenBy(row => row.Kind, StringComparer.Ordinal).ThenBy(row => row.Id).ToArray();
            // A changed projection invalidates an offset before it can omit or duplicate rows.
            var revision = Hashing.Text(System.Text.Json.JsonSerializer.Serialize(filtered));
            if (query.Revision is not null && query.Revision != revision) return new HistoryPage([], filtered.Length, 0, query.PageSize, revision, true);
            return new HistoryPage(filtered.Skip(query.Offset).Take(query.PageSize).ToArray(), filtered.Length, query.Offset, query.PageSize, revision);
        }, cancellationToken));
}
