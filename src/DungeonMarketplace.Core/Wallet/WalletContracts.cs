namespace DungeonMarketplace.Core;

public sealed record WalletSnapshot(Guid UserId, long PostedCredits, long HeldCredits, long AvailableCredits);
public sealed record CreditEntrySnapshot(Guid EntryId, Guid UserId, long Amount, string Kind, string EffectKey, Guid? OriginalChargeId, DateTimeOffset PostedUtc);
public sealed record AccountSnapshot(Guid UserId, string PersonalName, string Username, Role Role, bool Enabled, WalletSnapshot Wallet);
public sealed record AccountBrowseQuery(string Search = "", int Offset = 0, int PageSize = 50, Guid? FocusUserId = null);
public sealed record AccountBrowsePage(IReadOnlyList<AccountSnapshot> Accounts, int TotalCount, int Offset, int PageSize)
{
    public bool HasPrevious => Offset > 0;
    public bool HasNext => (long)Offset + Accounts.Count < TotalCount;
}
public sealed record CreditFlowQuery(Guid? UserId, DateTimeOffset FromUtc, DateTimeOffset ToUtc, int Limit);


public interface IWalletService
{
    Task<Result<IReadOnlyList<AccountSnapshot>>> FindAccountsAsync(Guid sessionId, string query, int limit, CancellationToken cancellationToken = default);
    Task<Result<AccountBrowsePage>> BrowseAccountsAsync(Guid sessionId, AccountBrowseQuery query, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<CreditEntrySnapshot>>> GetCreditFlowAsync(Guid sessionId, CreditFlowQuery query, CancellationToken cancellationToken = default);
    Task<Result<WalletSnapshot>> GetOwnAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<Result<CreditEntrySnapshot>> AdjustAsync(CommandContext context, Guid targetUserId, long amount, CancellationToken cancellationToken = default);
    Task<Result<CreditEntrySnapshot>> RefundAsync(CommandContext context, Guid originalChargeId, long amount, CancellationToken cancellationToken = default);
}
