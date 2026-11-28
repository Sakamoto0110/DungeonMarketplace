namespace DungeonMarketplace.Core;

public sealed record EmulatorDiagnosticTarget(DispensingKind Kind, int Address)
{
    public string BoardId => Kind == DispensingKind.Spring ? "PCB-A" : "PCB-B";
    public string Label => Kind == DispensingKind.Spring ? "S" + (Address + 1) : ((char)('A' + Address / 5)).ToString() + (Address % 5 + 1);
    public int DurationMs => Kind == DispensingKind.Spring ? DispensingTiming.SpringMs : DispensingTiming.LockerMs;
}
public sealed record EmulatorDiagnosticWork(Guid DiagnosticId, Guid PulseId, EmulatorDiagnosticTarget Target, DateTimeOffset NotAfterUtc);
public sealed record EmulatorDiagnosticPulse(Guid PulseId, EmulatorDiagnosticTarget Target, IndicatorDelivery Delivery, DateTimeOffset ObservedUtc, string ReasonCode);
public enum EmulatorDiagnosticCompletion { Completed, Cancelled, StoppedFailure, Expired }
public sealed record EmulatorDiagnosticSnapshot(Guid DiagnosticId, IReadOnlyList<EmulatorDiagnosticPulse> Pulses, int Requested, EmulatorDiagnosticCompletion Completion, DateTimeOffset BusyUntilUtc)
{ public bool Cancelled => Completion == EmulatorDiagnosticCompletion.Cancelled; }
public interface IEmulatorDiagnosticAdapter
{
    bool IsVerifiedEmulator { get; }
    bool CanDiagnose(string boardId);
    Task<EmulatorDiagnosticPulse> DiagnoseOnceAsync(EmulatorDiagnosticWork work, CancellationToken stopBeforeSend = default, CancellationToken acknowledgementLifetime = default);
}
