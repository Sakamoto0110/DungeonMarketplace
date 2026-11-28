using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace : IWalletService
{
    public Task<Result<IReadOnlyList<AccountSnapshot>>> FindAccountsAsync(Guid sessionId, string query, int limit, CancellationToken cancellationToken = default)
        => ResultAsync<IReadOnlyList<AccountSnapshot>>(() => _store.ReadAsync<IReadOnlyList<AccountSnapshot>>(async tx =>
        {
            await AuthorizeAsync(tx, sessionId, Role.Administrator); Require(query.Length <= 100 && limit is > 0 and <= 200);
            var accounts = (await tx.AllAsync<AccountRow>()).Where(account => account.Username.Contains(query, StringComparison.OrdinalIgnoreCase)
                || account.PersonalName.Contains(query, StringComparison.OrdinalIgnoreCase)).OrderBy(account => account.UsernameKey).Take(limit);
            var results = new List<AccountSnapshot>();
            foreach (var account in accounts) results.Add(new AccountSnapshot(GuidOf(account.UserId), account.PersonalName, account.Username, (Role)account.Role,
                account.Enabled == 1, await WalletAsync(tx, account.UserId)));
            return results.AsReadOnly();
        }, cancellationToken));

    public Task<Result<IReadOnlyList<CreditEntrySnapshot>>> GetCreditFlowAsync(Guid sessionId, CreditFlowQuery query, CancellationToken cancellationToken = default)
        => ResultAsync<IReadOnlyList<CreditEntrySnapshot>>(() => _store.ReadAsync<IReadOnlyList<CreditEntrySnapshot>>(async tx =>
        {
            await AuthorizeAsync(tx, sessionId, Role.Administrator);
            Require(query.Limit is > 0 and <= 200 && query.ToUtc > query.FromUtc && query.ToUtc - query.FromUtc <= TimeSpan.FromDays(31));
            var rows = await tx.QueryAsync<LedgerRow>("SELECT * FROM [LedgerRow] WHERE [PostedUtc]>=@p1 AND [PostedUtc]<@p2", Time.Format(query.FromUtc), Time.Format(query.ToUtc));
            return rows.Where(row => query.UserId is null || row.UserId == Id(query.UserId.Value)).OrderBy(row => row.PostedUtc)
                .Take(query.Limit).Select(CreditSnapshot).ToList().AsReadOnly();
        }, cancellationToken));

    public Task<Result<CreditEntrySnapshot>> AdjustAsync(CommandContext context, Guid targetUserId, long amount, CancellationToken cancellationToken = default)
        => CreditAsync(new CreditCommit(context, CreditAction.Adjust, targetUserId, amount, null,
            Hashing.Text(JsonSerializer.Serialize(new { Kind = "Adjust", Target = targetUserId, Amount = amount, context.Reason }))), cancellationToken);
    public Task<Result<CreditEntrySnapshot>> RefundAsync(CommandContext context, Guid originalChargeId, long amount, CancellationToken cancellationToken = default)
        => CreditAsync(new CreditCommit(context, CreditAction.Refund, Guid.Empty, amount, originalChargeId,
            Hashing.Text(JsonSerializer.Serialize(new { Kind = "Refund", Original = originalChargeId, Amount = amount, context.Reason }))), cancellationToken);

    private Task<Result<CreditEntrySnapshot>> CreditAsync(CreditCommit commit, CancellationToken cancellationToken)
        => ResultAsync(() => _store.WriteAsync(commit.Action.ToString(), commit.Context.OperationId, _clock.UtcNow, async tx =>
        {
            var actor = await AuthorizeAsync(tx, commit.Context.SessionId, Role.Administrator); ValidateContext(commit.Context);
            var requestHash = Hashing.Text(commit.RequestHash + "|" + actor.UserId);
            var operationKey = "credit:" + Id(commit.Context.OperationId);
            var replay = await OperationAsync(tx, operationKey, requestHash);
            if (replay is not null) return CreditSnapshot((await tx.ByIdAsync<LedgerRow>("EntryId", replay.ResultId))!);
            var target = Id(commit.TargetUserId);
            var original = commit.OriginalChargeId is null ? null : await tx.ByIdAsync<LedgerRow>("EntryId", Id(commit.OriginalChargeId.Value));
            if (commit.Action == CreditAction.Refund)
            {
                Require(original is { Kind: "Charge" } && original.Amount < 0 && commit.Amount > 0);
                var refunded = (await tx.QueryAsync<LedgerRow>("SELECT * FROM [LedgerRow] WHERE [OriginalChargeId]=@p1 AND [Kind]=@p2", original!.EntryId, "Refund")).Sum(row => row.Amount);
                Require(commit.Amount <= -original.Amount - refunded); target = original.UserId;
            }
            else Require(commit.Amount != 0);
            Require(await tx.ByIdAsync<AccountRow>("UserId", target) is not null);
            var wallet = await WalletAsync(tx, target);
            Require(checked(wallet.PostedCredits + commit.Amount - wallet.HeldCredits) >= 0, ResultCode.InsufficientCredit);
            var row = new LedgerRow { EntryId = Id(Guid.NewGuid()), UserId = target, Amount = commit.Amount,
                Kind = commit.Action == CreditAction.Refund ? "Refund" : "Adjustment", EffectKey = (commit.Action == CreditAction.Refund ? "refund:" : "adjust:") + Id(commit.Context.OperationId),
                OriginalChargeId = original?.EntryId ?? "", ActorId = actor.UserId, Reason = commit.Context.Reason.Trim(), OperationId = Id(commit.Context.OperationId), PostedUtc = Time.Format(_clock.UtcNow) };
            await tx.InsertAsync(row); await RememberAsync(tx, operationKey, requestHash, row.EntryId, row.Kind);
            tx.Reason = commit.Context.Reason.Trim(); tx.Touch("wallet", target, commit.Action == CreditAction.Refund ? "CreditRefunded" : "CreditAdjusted");
            return CreditSnapshot(row);
        }, cancellationToken));

    private static CreditEntrySnapshot CreditSnapshot(LedgerRow row) => new(GuidOf(row.EntryId), GuidOf(row.UserId), checked((long)row.Amount), row.Kind, row.EffectKey,
        string.IsNullOrEmpty(row.OriginalChargeId) ? null : GuidOf(row.OriginalChargeId), Time.Parse(row.PostedUtc));
    private static void ValidateContext(CommandContext context) => Require(context.OperationId != Guid.Empty && !string.IsNullOrWhiteSpace(context.Reason) && context.Reason.Length <= 256);
    private static async Task<OperationRow?> OperationAsync(AccessTransaction tx, string key, string hash)
    {
        var row = await tx.ByIdAsync<OperationRow>("OperationKey", key);
        if (row is not null) Require(row.RequestHash == hash, ResultCode.OperationConflict); return row;
    }
    private static Task RememberAsync(AccessTransaction tx, string key, string hash, string result, string kind)
        => tx.InsertAsync(new OperationRow { OperationKey = key, RequestHash = hash, ResultId = result, Kind = kind });
}
