namespace DungeonMarketplace.Core;

public enum HardwareOutcome { Accepted, NoEffectProven, Unknown }
public sealed record DispatchWorkItem(Guid UnitId, Guid AttemptId, string BoardId, int Address, int DurationMs, string ProfileVersion);
public sealed record ActuationEvidence(HardwareOutcome Outcome, Guid AttemptId, DateTimeOffset ObservedUtc, IReadOnlyList<EvidenceReference> Evidence, string ReasonCode);
public sealed record BoardStatus(string BoardId, bool Online, bool Ready, string Protocol, int AddressCount, string? SafeError);
public interface IBoardAdapter
{
    Task<BoardStatus> ProbeAsync(string boardId, CancellationToken cancellationToken = default);
    Task<ActuationEvidence> ActuateOnceAsync(DispatchWorkItem work, CancellationToken cancellationToken = default);
}
