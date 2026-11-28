using System.Windows;

namespace DungeonMarketplace.Desktop;

internal static class DevelopmentFaults
{
    internal static void Trigger(string kind, string? syntheticMessage = null)
    {
        switch (kind)
        {
            case "DispatcherFatal": Application.Current.Dispatcher.BeginInvoke(new Action(() => throw new InvalidOperationException(syntheticMessage ?? "Synthetic dispatcher qualification fault"))); break;
            case "WorkerFatal": new Thread(() => throw new InvalidOperationException(syntheticMessage ?? "Synthetic unhandled worker qualification fault")) { IsBackground = true, Name = "Synthetic fatal worker" }.Start(); break;
            case "ForcedExit": Environment.FailFast("Synthetic forced-exit qualification"); break;
            case "DispatcherHang": Application.Current.Dispatcher.BeginInvoke(() => Thread.Sleep(Timeout.Infinite)); break;
            case "BriefStall": Thread.Sleep(3000); break;
            default: throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }
}
