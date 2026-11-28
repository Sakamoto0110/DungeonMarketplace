namespace DungeonMarketplace.Persistence;

public sealed class SchemaRow
{
    public int SchemaId { get; set; }
    public int Version { get; set; }
    public int IdentityKeyVersion { get; set; }
    public string TerminalId { get; set; } = "";
    public string SchemaHash { get; set; } = "";
}

public sealed class SyncStateRow
{
    public int SyncId { get; set; }
    public string LastSuccessUtc { get; set; } = "";
    public string LastTickUtc { get; set; } = "";
}

public sealed class AccountRow
{
    public string UserId { get; set; } = "";
    public string PersonalName { get; set; } = "";
    public string Username { get; set; } = "";
    public string UsernameKey { get; set; } = "";
    public string EmailIndex { get; set; } = "";
    public string EmailCiphertext { get; set; } = "";
    public int KeyVersion { get; set; }
    public string Salt { get; set; } = "";
    public string Verifier { get; set; } = "";
    public int Iterations { get; set; }
    public string Algorithm { get; set; } = "";
    public int CredentialVersion { get; set; }
    public int Role { get; set; }
    public int Enabled { get; set; }
    public string CreatedUtc { get; set; } = "";
}

public sealed class ProductRow
{
    public string ProductId { get; set; } = "";
    public string SourceKey { get; set; } = "";
    public string Provider { get; set; } = "";
    public string Ruleset { get; set; } = "";
    public string Collection { get; set; } = "";
    public string ResourceIndex { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string RequestedLanguage { get; set; } = "";
    public string ServedLanguage { get; set; } = "";
    public int Approved { get; set; }
    public decimal Price { get; set; }
    public decimal Revision { get; set; }
    public decimal MasterRevision { get; set; }
}

public sealed class PriceRow
{
    public string PriceId { get; set; } = "";
    public string ProductId { get; set; } = "";
    public decimal Price { get; set; }
    public string ActorId { get; set; } = "";
    public string EffectiveUtc { get; set; } = "";
}

public sealed class SlotRow
{
    public string SlotId { get; set; } = "";
    public int Kind { get; set; }
    public string BoardId { get; set; } = "";
    public int Address { get; set; }
    public string Label { get; set; } = "";
    public string ProductId { get; set; } = "";
    public string ExemplarId { get; set; } = "";
    public int Capacity { get; set; }
    public int OnHand { get; set; }
    public int Enabled { get; set; }
    public int PendingDisable { get; set; }
    public decimal Revision { get; set; }
    public string BusyUntilUtc { get; set; } = "";
    public int LastDurationMs { get; set; }
}

public sealed class SlotClaimRow
{
    public string SlotId { get; set; } = "";
    public string PurchaseId { get; set; } = "";
}

public sealed class ExemplarRow
{
    public string ExemplarId { get; set; } = "";
    public string ProductId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public int HitPoints { get; set; }
    public string AttributesJson { get; set; } = "";
    public string Trait { get; set; } = "";
}

public sealed class PlacementRow
{
    public string SlotId { get; set; } = "";
    public string ExemplarId { get; set; } = "";
}

public sealed class LedgerRow
{
    public string EntryId { get; set; } = "";
    public string UserId { get; set; } = "";
    public decimal Amount { get; set; }
    public string Kind { get; set; } = "";
    public string EffectKey { get; set; } = "";
    public string OriginalChargeId { get; set; } = "";
    public string ActorId { get; set; } = "";
    public string Reason { get; set; } = "";
    public string OperationId { get; set; } = "";
    public string UnitId { get; set; } = "";
    public string PostedUtc { get; set; } = "";
}

public sealed class HoldRow
{
    public string UnitId { get; set; } = "";
    public string UserId { get; set; } = "";
    public string SlotId { get; set; } = "";
    public decimal Credits { get; set; }
    public int Quantity { get; set; }
    public int Status { get; set; }
}

public sealed class PurchaseRow
{
    public string PurchaseId { get; set; } = "";
    public string UserId { get; set; } = "";
    public string SlotId { get; set; } = "";
    public string OperationId { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public int RequestedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string ProductId { get; set; } = "";
    public string ExemplarId { get; set; } = "";
    public string QuoteId { get; set; } = "";
    public decimal SlotRevision { get; set; }
    public decimal ProductRevision { get; set; }
    public string CreatedUtc { get; set; } = "";
    public string UpdatedUtc { get; set; } = "";
    public int State { get; set; }
}

public sealed class UnitRow
{
    public string UnitId { get; set; } = "";
    public string PurchaseId { get; set; } = "";
    public int UnitIndex { get; set; }
    public string AttemptId { get; set; } = "";
    public int State { get; set; }
    public decimal UnitPrice { get; set; }
}

public sealed class AttemptRow
{
    public string AttemptId { get; set; } = "";
    public string UnitId { get; set; } = "";
    public string BoardId { get; set; } = "";
    public int Address { get; set; }
    public int DurationMs { get; set; }
    public string ProfileVersion { get; set; } = "";
    public string StartedUtc { get; set; } = "";
    public string EvidenceDigest { get; set; } = "";
    public int Outcome { get; set; }
    public string ReasonCode { get; set; } = "";
    public string ObservedUtc { get; set; } = "";
}

public sealed class ResolutionRow
{
    public string ResolutionId { get; set; } = "";
    public string AttemptId { get; set; } = "";
    public int Outcome { get; set; }
    public string ActorId { get; set; } = "";
    public int ActorRole { get; set; }
    public string Reason { get; set; } = "";
    public string EvidenceDigest { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public string OperationId { get; set; } = "";
    public string ResolvedUtc { get; set; } = "";
}

public sealed class MovementRow
{
    public string MovementId { get; set; } = "";
    public string SlotId { get; set; } = "";
    public string ProductId { get; set; } = "";
    public string ExemplarId { get; set; } = "";
    public int Delta { get; set; }
    public string EffectKey { get; set; } = "";
    public string ActorId { get; set; } = "";
    public string Reason { get; set; } = "";
    public string OperationId { get; set; } = "";
    public string UnitId { get; set; } = "";
    public string OccurredUtc { get; set; } = "";
}

public sealed class OperationRow
{
    public string OperationKey { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public string ResultId { get; set; } = "";
    public string Kind { get; set; } = "";
}

public sealed class AuditRow
{
    public string AuditId { get; set; } = "";
    public string Kind { get; set; } = "";
    public string ActorId { get; set; } = "";
    public int ActorRole { get; set; }
    public string OperationId { get; set; } = "";
    public string Reason { get; set; } = "";
    public string SubjectId { get; set; } = "";
    public string OccurredUtc { get; set; } = "";
}

public sealed class EvidenceRow
{
    public string EvidenceId { get; set; } = "";
    public string AttemptId { get; set; } = "";
    public string EventKind { get; set; } = "";
    public string WitnessId { get; set; } = "";
    public int WitnessRole { get; set; }
    public string ObservedUtc { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Reference { get; set; } = "";
    public string Hash { get; set; } = "";
}

public sealed class StreamRow
{
    public string StreamId { get; set; } = "";
    public decimal Version { get; set; }
}

public sealed class OutboxRow
{
    public int EventSeq { get; set; }
    public string EventId { get; set; } = "";
    public string TransactionId { get; set; } = "";
    public string TerminalId { get; set; } = "";
    public string StreamId { get; set; } = "";
    public decimal StreamVersion { get; set; }
    public string EventType { get; set; } = "";
    public string OccurredUtc { get; set; } = "";
    public string OperationId { get; set; } = "";
    public string PayloadB64 { get; set; } = "";
    public string PayloadHash { get; set; } = "";
    public int State { get; set; }
    public string LeaseId { get; set; } = "";
    public string LeaseUntilUtc { get; set; } = "";
    public int Attempts { get; set; }
    public string NextAttemptUtc { get; set; } = "";
    public string ConflictReason { get; set; } = "";
}

public sealed class ConflictRow
{
    public string ConflictId { get; set; } = "";
    public string TransactionId { get; set; } = "";
    public string StreamId { get; set; } = "";
    public string Reason { get; set; } = "";
    public string OccurredUtc { get; set; } = "";
    public int Resolved { get; set; }
}

public sealed class AccountProjectionRow
{
    public string UserId { get; set; } = "";
    public string PersonalName { get; set; } = "";
    public string Username { get; set; } = "";
    public int Role { get; set; }
    public int Enabled { get; set; }
    public string CreatedUtc { get; set; } = "";
}
