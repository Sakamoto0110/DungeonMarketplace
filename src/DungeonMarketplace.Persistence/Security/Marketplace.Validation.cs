using DungeonMarketplace.Core;
using System.Diagnostics.CodeAnalysis;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace
{
    private static async Task ValidateDurableStateAsync(AccessTransaction tx)
    {
        static void Valid([DoesNotReturnIf(false)]bool condition){if(!condition)throw new LocalStoreException("StartupValidation","DurableInvariantViolation",0);}
        var accounts=await tx.AllAsync<AccountRow>();var ledger=await tx.AllAsync<LedgerRow>();var holds=await tx.AllAsync<HoldRow>();
        var slots=await tx.AllAsync<SlotRow>();var purchases=await tx.AllAsync<PurchaseRow>();var units=await tx.AllAsync<UnitRow>();var attempts=await tx.AllAsync<AttemptRow>();
        var movements=await tx.AllAsync<MovementRow>();var placements=await tx.AllAsync<PlacementRow>();var exemplars=await tx.AllAsync<ExemplarRow>();var claims=await tx.AllAsync<SlotClaimRow>();
        foreach(var account in accounts)
        {
            Valid(Enum.IsDefined((Role)account.Role));var posted=ledger.Where(row=>row.UserId==account.UserId).Sum(row=>row.Amount);var held=holds.Where(row=>row.UserId==account.UserId&&row.Status==0).Sum(row=>row.Credits);
            Valid(posted>=held && held>=0 && posted<=long.MaxValue);
        }
        foreach(var entry in ledger)
        {
            Valid(accounts.Any(account=>account.UserId==entry.UserId));
            if(entry.Kind=="Welcome")Valid(entry.Amount==1000 && entry.EffectKey=="welcome:"+entry.UserId);
            if(entry.Kind=="InitialCredit")Valid(entry.Amount>0 && entry.EffectKey=="initial:"+entry.UserId && accounts.Any(actor=>actor.UserId==entry.ActorId));
            if(entry.Kind=="Charge")Valid(units.Any(unit=>unit.UnitId==entry.UnitId && unit.State==(int)UnitState.Fulfilled && entry.Amount==-unit.UnitPrice));
            if(entry.Kind=="Refund")
            {
                var original=ledger.SingleOrDefault(row=>row.EntryId==entry.OriginalChargeId);Valid(original is {Kind:"Charge"} && original.UserId==entry.UserId && entry.Amount>0
                    && ledger.Where(row=>row.OriginalChargeId==original.EntryId && row.Kind=="Refund").Sum(row=>row.Amount)<=-original.Amount);
            }
        }
        foreach(var unit in units)
        {
            var purchase=purchases.SingleOrDefault(row=>row.PurchaseId==unit.PurchaseId);var hold=holds.SingleOrDefault(row=>row.UnitId==unit.UnitId);
            Valid(purchase is not null && hold is not null && hold.UserId==purchase.UserId && hold.SlotId==purchase.SlotId && hold.Credits==unit.UnitPrice && hold.Quantity==1 && unit.UnitPrice>0 && Enum.IsDefined((UnitState)unit.State));
            Valid(hold!.Status==(unit.State==(int)UnitState.Fulfilled?1:unit.State is (int)UnitState.FailedNoEffect or (int)UnitState.ReleasedUnattempted?2:0));
            Valid(unit.AttemptId.Length==0?unit.State is (int)UnitState.Reserved or (int)UnitState.ReleasedUnattempted:attempts.Any(attempt=>attempt.AttemptId==unit.AttemptId && attempt.UnitId==unit.UnitId));
            if(hold.Status==0)Valid(claims.Any(claim=>claim.SlotId==purchase!.SlotId && claim.PurchaseId==purchase.PurchaseId));
        }
        foreach(var hold in holds)Valid(units.Any(unit=>unit.UnitId==hold.UnitId));
        foreach(var slot in slots)
        {
            var held=holds.Where(hold=>hold.SlotId==slot.SlotId && hold.Status==0).Sum(hold=>hold.Quantity);
            Valid(Enum.IsDefined((DispensingKind)slot.Kind) && slot.OnHand>=0 && slot.OnHand<=slot.Capacity && slot.OnHand>=held && slot.OnHand==movements.Where(row=>row.SlotId==slot.SlotId).Sum(row=>row.Delta));
            if(slot.Kind==(int)DispensingKind.Locker)
            {
                Valid(slot.OnHand is 0 or 1 && slot.Capacity==1);
                var placement=placements.SingleOrDefault(row=>row.SlotId==slot.SlotId);
                Valid(slot.OnHand==0?slot.ExemplarId.Length==0 && placement is null:placement is not null && placement.ExemplarId==slot.ExemplarId && exemplars.Any(row=>row.ExemplarId==placement.ExemplarId && row.ProductId==slot.ProductId));
            }
        }
    }
}
