namespace DungeonMarketplace.Core;

public enum ResultCode { Succeeded, Pending, Validation, Unauthenticated, Forbidden, DuplicateUsername, DuplicateEmail, InvalidCredentials, OperationConflict, QuoteChanged, InsufficientCredit, InsufficientStock, SlotUnavailable, CapacityExceeded, Busy, UnknownPhysicalOutcome, InsufficientEvidence, AlreadyResolved, LocalStoreUnavailable, RemoteUnavailable, Conflict, UnsupportedConfiguration, CancelledBeforeAdmission, Expired, Cancelled }
public sealed record Result<T>(ResultCode Code, T? Value, string? SafeMessage = null);
public sealed record CommandContext(Guid OperationId, Guid SessionId, string Reason);
public interface IClock
{
    DateTimeOffset UtcNow { get; }
    long Timestamp { get; }
    TimeSpan GetElapsed(long startTimestamp);
    Task DelayAsync(TimeSpan duration, CancellationToken cancellationToken = default);
}

