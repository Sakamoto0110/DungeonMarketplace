using System.Globalization;
using System.Text.Json;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace
{
    public Task<Result<AccountSnapshot>> CreateAccountAsync(CommandContext context, AccountRegistrationRequest request, CancellationToken cancellationToken = default)
        => ResultAsync(async () =>
        {
            ValidateContext(context);
            Require(request is not null && Enum.IsDefined(request.Role) && request.InitialCredits >= 0);
            Require(request.PersonalName is not null && request.Username is not null && request.Email is not null && request.Password is not null);
            Require(request.PersonalName.Trim().Length is > 0 and <= 100 && request.Username.Trim().Length is > 0 and <= 64
                && request.Email.Length <= 254 && request.Email.Contains('@') && request.Email.Contains(".com", StringComparison.OrdinalIgnoreCase)
                && request.Password.Length is > 0 and <= 256);
            Require(!new[] { "NEKO-OP", "NEKO-ADM", "NEKO-SU" }.Contains(Canonical(request.Username)), ResultCode.Forbidden);
            // Authenticate persisted authority before expensive password work, then recheck it
            // inside the atomic write. Cached session roles never authorize this command.
            var actorId = await _store.ReadAsync(async tx =>
            {
                var actor = await AuthorizeAsync(tx, context.SessionId, Role.Administrator);
                Require((int)request.Role <= actor.Role, ResultCode.Forbidden);
                return actor.UserId;
            }, cancellationToken);
            var hash = _keys.OperationHash(JsonSerializer.Serialize(new[]
            {
                actorId, request.PersonalName.Trim(), Canonical(request.Username), Canonical(request.Email), request.Password,
                ((int)request.Role).ToString(CultureInfo.InvariantCulture), request.InitialCredits.ToString(CultureInfo.InvariantCulture)
            }));
            var credential = IdentityKeys.HashPassword(request.Password);
            return await _store.WriteAsync("CreateAccount", context.OperationId, _clock.UtcNow, async tx =>
            {
                var actor = await AuthorizeAsync(tx, context.SessionId, Role.Administrator);
                Require(actor.UserId == actorId && (int)request.Role <= actor.Role, ResultCode.Forbidden);
                var operationKey = "create-account:" + Id(context.OperationId);
                var replay = await OperationAsync(tx, operationKey, hash);
                if (replay is not null)
                {
                    var original = await tx.ByIdAsync<AccountRow>("UserId", replay.ResultId);
                    Require(original is not null, ResultCode.LocalStoreUnavailable);
                    return await AccountSnapshotAsync(tx, original);
                }
                var version = (await tx.AllAsync<SchemaRow>()).Single().IdentityKeyVersion;
                Require(_keys.HasVersion(version), ResultCode.LocalStoreUnavailable);
                var email = _keys.ProtectEmail(Canonical(request.Email), version);
                Require(!(await tx.QueryAsync<AccountRow>("SELECT * FROM [AccountRow] WHERE [UsernameKey]=@p1", Canonical(request.Username))).Any(), ResultCode.DuplicateUsername);
                Require(!(await tx.QueryAsync<AccountRow>("SELECT * FROM [AccountRow] WHERE [EmailIndex]=@p1", email.Index)).Any(), ResultCode.DuplicateEmail);
                var account = new AccountRow
                {
                    UserId = Id(Guid.NewGuid()), PersonalName = request.PersonalName.Trim(), Username = request.Username.Trim(), UsernameKey = Canonical(request.Username),
                    EmailIndex = email.Index, EmailCiphertext = email.Ciphertext, KeyVersion = email.KeyVersion,
                    Salt = credential.Salt, Verifier = credential.Verifier, Iterations = credential.Iterations, Algorithm = credential.Algorithm,
                    CredentialVersion = credential.Version, Role = (int)request.Role, Enabled = 1, CreatedUtc = Time.Format(_clock.UtcNow)
                };
                await tx.InsertAsync(account);
                await RememberAsync(tx, operationKey, hash, account.UserId, "CreateAccount");
                // Construct audit text from non-secret typed values. Never serialize the
                // request, password or email into an event/audit/log payload.
                tx.Reason = "Authorized new account; role=" + request.Role + "; initialCredits=" + request.InitialCredits.ToString(CultureInfo.InvariantCulture);
                tx.Touch("account", account.UserId, "AccountRegistered");
                if (request.InitialCredits > 0)
                {
                    await tx.InsertAsync(new LedgerRow
                    {
                        EntryId = Id(Guid.NewGuid()), UserId = account.UserId, Amount = request.InitialCredits, Kind = "InitialCredit",
                        EffectKey = "initial:" + account.UserId, ActorId = actor.UserId, OperationId = Id(context.OperationId),
                        PostedUtc = Time.Format(_clock.UtcNow), Reason = "Initial credits at authorized account registration"
                    });
                    tx.Touch("wallet", account.UserId, "InitialCreditGranted");
                }
                return await AccountSnapshotAsync(tx, account);
            }, cancellationToken);
        });

    public Task<Result<AccountBrowsePage>> BrowseAccountsAsync(Guid sessionId, AccountBrowseQuery query, CancellationToken cancellationToken = default)
        => ResultAsync(() => _store.ReadAsync(async tx =>
        {
            await AuthorizeAsync(tx, sessionId, Role.Administrator);
            Require(query is not null && query.Search is not null && query.Search.Length <= 100 && query.Offset >= 0 && query.PageSize is > 0 and <= 100);
            var search = query.Search.Trim();
            var all = (await tx.AllAsync<AccountRow>()).Where(account => account.Username.Contains(search, StringComparison.OrdinalIgnoreCase)
                || account.PersonalName.Contains(search, StringComparison.OrdinalIgnoreCase)).OrderBy(account => account.UsernameKey, StringComparer.Ordinal).ToArray();
            var offset = Math.Min(query.Offset / query.PageSize * query.PageSize, Math.Max(0, all.Length - 1) / query.PageSize * query.PageSize);
            if (query.FocusUserId is { } focus)
            {
                var index = Array.FindIndex(all, row => row.UserId == Id(focus));
                if (index >= 0) offset = index / query.PageSize * query.PageSize;
            }
            var result = new List<AccountSnapshot>();
            foreach (var account in all.Skip(offset).Take(query.PageSize)) result.Add(await AccountSnapshotAsync(tx, account));
            return new AccountBrowsePage(result.AsReadOnly(), all.Length, offset, query.PageSize);
        }, cancellationToken));

    private static async Task<AccountSnapshot> AccountSnapshotAsync(AccessTransaction tx, AccountRow account)
        => new(GuidOf(account.UserId), account.PersonalName, account.Username, (Role)account.Role, account.Enabled == 1, await WalletAsync(tx, account.UserId));
}
