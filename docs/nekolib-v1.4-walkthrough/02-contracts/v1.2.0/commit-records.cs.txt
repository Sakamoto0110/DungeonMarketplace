namespace DungeonMarketplace.Core.Persistence;

public class ServiceRejectedException(ResultCode code) : Exception(code.ToString()) { public ResultCode Code { get; } = code; }

public enum InventoryAction { Allocate, Replenish, SetEnabled }
public enum CatalogAction { CacheImport, Approve, SetPrice }
public enum CreditAction { Adjust, Refund }
public sealed record ProtectedEmailWrite(string Index, string Ciphertext, int KeyVersion);
public sealed record CredentialWrite(string Salt, string Verifier, int Iterations, string Algorithm, int Version);
public sealed record RegistrationCommit(Guid OperationId, string RequestHash, Guid UserId, string PersonalName,
    string Username, string UsernameKey, ProtectedEmailWrite Email, CredentialWrite Credential, Role Role, bool Welcome, DateTimeOffset CreatedUtc);
public sealed record AdmissionCommit(CommandContext Context, Guid UserId, QuoteSnapshot Quote, string RequestHash, Guid PurchaseId, DateTimeOffset CreatedUtc);
public sealed record DispatchCommit(Guid UnitId, Guid AttemptId, string BoardId, int Address, int DurationMs, string ProfileVersion, DateTimeOffset StartedUtc);
public sealed record DispositionCommit(Guid UnitId, Guid AttemptId, HardwareOutcome Outcome, DateTimeOffset ObservedUtc, string EvidenceDigest, string ReasonCode);
public sealed record ResolutionCommit(CommandContext Context, Guid ActorId, Role ActorRole, ResolutionRequest Request, string RequestHash, Guid ResolutionId, DateTimeOffset ResolvedUtc);
public sealed record InventoryCommit(CommandContext Context, InventoryAction Action, Guid SlotId, Guid ProductId, int Quantity,
    ExemplarSnapshot? Exemplar, int Capacity, long ExpectedRevision, bool Enabled);
public sealed record CatalogCommit(CommandContext Context, CatalogAction Action, ProductSnapshot Product, long PriceCredits, long ExpectedRevision);
public sealed record CreditCommit(CommandContext Context, CreditAction Action, Guid TargetUserId, long Amount, Guid? OriginalChargeId, string RequestHash);
public sealed record RecoveryCommit(DateTimeOffset RecoveredUtc);
public sealed record OutboxLeaseCommit(Guid LeaseId, int HighWatermark, DateTimeOffset NowUtc, DateTimeOffset LeaseUntilUtc);
public sealed record OutboxAcknowledgementCommit(Guid LeaseId, Guid TransactionId, IReadOnlyList<RemoteReceipt> Receipts, DateTimeOffset AcknowledgedUtc);
public sealed record OutboxConflictCommit(Guid TransactionId, string ReasonCode, DateTimeOffset ObservedUtc);
public sealed record WitnessRequest(Guid AttemptId, string EventKind, DateTimeOffset ObservedUtc, string Summary);

public interface IReconciliationEvidenceService
{
    Task<Result<EvidenceReference>> RecordWitnessAsync(CommandContext context, WitnessRequest witness, CancellationToken cancellationToken = default);
}
public interface IRemoteCatalogStore
{
    Task<Result<ProductSnapshot>> ImportAsync(ProductSnapshot source, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<ProductSnapshot>>> DownloadAsync(CancellationToken cancellationToken = default);
}
