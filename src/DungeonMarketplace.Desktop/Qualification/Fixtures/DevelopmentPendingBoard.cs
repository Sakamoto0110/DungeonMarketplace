using DungeonMarketplace.Core;

namespace DungeonMarketplace.Desktop;

/// <summary>Explicit marked-fixture qualification seam. It pauses after durable dispatch marking,
/// before forwarding any actuation byte; normal launches never create this decorator.</summary>
internal sealed class DevelopmentPendingBoard(IBoardAdapter inner) : IBoardAdapter
{
    internal bool Armed { get; set; }
    internal TaskCompletionSource<DispatchWorkItem> Arrived { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task<BoardStatus> ProbeAsync(string boardId, CancellationToken cancellationToken = default) => inner.ProbeAsync(boardId, cancellationToken);
    public async Task<ActuationEvidence> ActuateOnceAsync(DispatchWorkItem work, CancellationToken cancellationToken = default)
    {
        if (Armed)
        {
            Arrived.TrySetResult(work);
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        return await inner.ActuateOnceAsync(work, cancellationToken);
    }
}
