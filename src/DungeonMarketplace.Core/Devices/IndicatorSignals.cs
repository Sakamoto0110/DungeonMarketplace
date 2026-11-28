namespace DungeonMarketplace.Core;

public static class DispensingTiming
{
    public const int SpringMs = 5000;
    public const int LockerMs = 7500;
    public const int ErrorSignalMs = 5000;
}
public enum IndicatorSignalKind { Waiting, ConfirmedError }
public enum IndicatorDelivery { Accepted, RefusedBeforeSend, Uncertain }
public sealed record IndicatorSignalRequest(Guid SlotId,long ExpectedRevision,IndicatorSignalKind Kind,DateTimeOffset RequestedUtc,DateTimeOffset NotAfterUtc);
public sealed record IndicatorSignalWork(Guid SignalId, Guid? OriginalAttemptId, string BoardId, int Address, IndicatorSignalKind Kind, int DurationMs,DateTimeOffset RequestedUtc,DateTimeOffset NotAfterUtc);
public sealed record IndicatorSignalEvidence(Guid SignalId, IndicatorDelivery Delivery, DateTimeOffset ObservedUtc, string ReasonCode);
public sealed record IndicatorSignalSnapshot(Guid SignalId, Guid SlotId, IndicatorSignalKind Kind, IndicatorDelivery Delivery, DateTimeOffset ObservedUtc, DateTimeOffset ExpiresUtc, string ReasonCode)
{ public Guid? OriginalAttemptId{get;init;} public DateTimeOffset RequestedUtc{get;init;} public DateTimeOffset NotAfterUtc{get;init;} }
public interface IIndicatorSignalAdapter
{
    bool IsVerifiedEmulator { get; }
    bool CanSignal(string boardId);
    Task<IndicatorSignalEvidence> SignalOnceAsync(IndicatorSignalWork work, CancellationToken cancellationToken = default);
}
public enum DiagnosticSeverity { Waiting, CommunicationWarning, ConfirmedError, Working }
public static class HardwareDiagnostics
{
    public static DiagnosticSeverity Classify(string? reason) => reason switch
    {
        "NoReplyTimeout" or "ResponseDeadlineElapsed" => DiagnosticSeverity.CommunicationWarning,
        null or "" or "Pending" => DiagnosticSeverity.Waiting,
        "ContractAck" or "SignalContractAck" => DiagnosticSeverity.Working,
        _ => DiagnosticSeverity.ConfirmedError
    };
}
