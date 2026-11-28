using DungeonMarketplace.Core;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace
{
    /// <summary>Revalidates the persisted account and live session before changing terminal connection settings.</summary>
    public Task<Result<bool>> AuthorizeControllerConfigurationAsync(Guid sessionId, CancellationToken token = default) =>
        ResultAsync(() => _store.ReadAsync(async tx =>
        {
            await AuthorizeAsync(tx, sessionId, Role.Operator);
            return true;
        }, token));
}
