using System.Text;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Persistence;

namespace DungeonMarketplace.Core.Data.Tests;

internal static partial class Scenarios
{
    private sealed record AccountCounts(int Accounts, int Ledger, int Operations, int Audits, int Outbox);
    private static Task<AccountCounts> AccountCountsAsync(Fixture fixture) => fixture.Market.Store.ReadAsync(async tx =>
        new AccountCounts((await tx.AllAsync<AccountRow>()).Count, (await tx.AllAsync<LedgerRow>()).Count,
            (await tx.AllAsync<OperationRow>()).Count, (await tx.AllAsync<AuditRow>()).Count, (await tx.AllAsync<OutboxRow>()).Count));

    private static async Task<object> AccountCreationAsync(string root, SqlFixture sql)
    {
        await using var fixture = await Fixture.CreateAsync(root, "account-creation", sql);
        AccountRegistrationRequest Request(string username, Role role, long initial = 1000, string? email = null) => new()
        { PersonalName = "Repeated personal name", Username = username, Email = email ?? username + "@accounts.example.com", Password = fixture.Password, Role = role, InitialCredits = initial };
        var baseline = await AccountCountsAsync(fixture);
        var denied = new List<object>();
        foreach (var actor in new SessionSnapshot?[] { null, fixture.User, fixture.Operator })
        {
            var context = new CommandContext(Guid.NewGuid(), actor?.SessionId ?? Guid.Empty, "Qualification denied account creation");
            var created = await fixture.Market.CreateAccountAsync(context, Request("denied-" + (actor?.Role.ToString() ?? "anonymous"), Role.Common));
            var browse = await fixture.Market.BrowseAccountsAsync(context.SessionId, new());
            var expected = actor is null ? ResultCode.Unauthenticated : ResultCode.Forbidden;
            Check.Equal(expected, created.Code, "Unauthorized account creation"); Check.Equal(expected, browse.Code, "Unauthorized account browse");
            Check.True(created.Value is null && browse.Value is null, "Denied calls do not disclose account results");
            denied.Add(new { Actor = actor?.Role.ToString() ?? "Anonymous", Create = created.Code.ToString(), Browse = browse.Code.ToString() });
        }
        Check.Equal(ResultCode.Forbidden, (await fixture.Market.CreateAccountAsync(fixture.Context(fixture.Administrator), Request("admin-cannot-super", Role.Superuser))).Code, "Administrator role ceiling");
        Check.Equal(ResultCode.Validation, (await fixture.Market.CreateAccountAsync(fixture.Context(fixture.Superuser), Request("invalid-role", (Role)99))).Code, "Undefined role rejected");
        Check.Equal(ResultCode.Validation, (await fixture.Market.CreateAccountAsync(fixture.Context(fixture.Superuser), Request("negative-credit", Role.Common, -1))).Code, "Negative initial credit rejected");
        Check.Equal(baseline, await AccountCountsAsync(fixture), "Denied requests have no partial account/ledger/operation/audit/outbox effect");

        var createdAccounts = new List<AccountSnapshot>();
        foreach (var role in new[] { Role.Common, Role.Operator, Role.Administrator })
        {
            var initial = role == Role.Common ? 0L : role == Role.Operator ? 1000L : 37L;
            var account = Check.Success(await fixture.Market.CreateAccountAsync(fixture.Context(fixture.Administrator), Request("admin-created-" + role.ToString().ToLowerInvariant(), role, initial)), "Administrator allowed target");
            Check.Equal(role, account.Role, "Requested role committed directly"); Check.Equal(initial, account.Wallet.PostedCredits, "Explicit initial amount"); createdAccounts.Add(account);
        }
        foreach (var role in Enum.GetValues<Role>())
        {
            var account = Check.Success(await fixture.Market.CreateAccountAsync(fixture.Context(fixture.Superuser), Request("super-created-" + role.ToString().ToLowerInvariant(), role, 0)), "Superuser allowed target");
            Check.Equal(role, account.Role, "Superuser target role"); Check.Equal(0L, account.Wallet.PostedCredits, "Explicit zero initial balance"); createdAccounts.Add(account);
        }
        var boundary = Check.Success(await fixture.Market.CreateAccountAsync(fixture.Context(fixture.Superuser), Request("initial-int64-max", Role.Superuser, long.MaxValue)), "Full nonnegative Int64 initial-credit range");
        Check.Equal(long.MaxValue, boundary.Wallet.PostedCredits, "No arbitrary initial-credit cap"); createdAccounts.Add(boundary);
        var actorSession = fixture.Market.GetSession(fixture.Superuser.SessionId);
        Check.True(actorSession?.UserId == fixture.Superuser.UserId && actorSession.Username == fixture.Superuser.Username, "Creating an account retains the actor session");

        var operation = fixture.Context(fixture.Administrator, operation: Guid.NewGuid());
        var defaultRequest = new AccountRegistrationRequest { PersonalName = "Repeated personal name", Username = "default-initial", Email = "default-initial@accounts.example.com", Password = fixture.Password, Role = Role.Operator };
        Check.Equal(1000L, defaultRequest.InitialCredits, "Untouched manual-registration default");
        var first = Check.Success(await fixture.Market.CreateAccountAsync(operation, defaultRequest), "Default initial account"); createdAccounts.Add(first);
        var replayBefore = await AccountCountsAsync(fixture);
        var replay = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => fixture.Market.CreateAccountAsync(operation, defaultRequest)));
        Check.True(replay.All(result => result.Code == ResultCode.Succeeded && result.Value?.UserId == first.UserId && result.Value.Wallet.PostedCredits == 1000), "Concurrent exact replay returns original account and one initial credit");
        Check.Equal(replayBefore, await AccountCountsAsync(fixture), "Exact replay adds no account/credit/audit/outbox");
        Check.Equal(ResultCode.OperationConflict, (await fixture.Market.CreateAccountAsync(operation, Request("default-initial", Role.Operator, 1001))).Code, "Changed initial amount conflicts");
        Check.Equal(ResultCode.OperationConflict, (await fixture.Market.CreateAccountAsync(operation with { SessionId = fixture.Superuser.SessionId }, defaultRequest)).Code, "Operation is bound to original actor");
        Check.Equal(ResultCode.DuplicateUsername, (await fixture.Market.CreateAccountAsync(fixture.Context(), Request(" DEFAULT-INITIAL ", Role.Common, 0, "another@accounts.example.com"))).Code, "Canonical username remains unique");
        Check.Equal(ResultCode.DuplicateEmail, (await fixture.Market.CreateAccountAsync(fixture.Context(), Request("different-username", Role.Common, 0, " DEFAULT-INITIAL@ACCOUNTS.EXAMPLE.COM "))).Code, "Canonical protected email remains unique");
        Check.Equal(ResultCode.DuplicateUsername, (await fixture.Market.RegisterAsync(Guid.NewGuid(), "Repeated personal name", first.Username, "public-duplicate@example.com", fixture.Password)).Code, "Public signup cannot re-register/promote an existing manual account");
        Check.Equal(replayBefore, await AccountCountsAsync(fixture), "Conflicts and duplicates add no partial effects");

        // This is fixture-only persisted-authority setup, not an application role-edit capability.
        async Task SetPersistedSuperuserRole(Role role) => await fixture.Market.Store.WriteAsync("QualificationAuthority", Guid.NewGuid(), fixture.Clock.UtcNow, async tx =>
        {
            var row = (await tx.ByIdAsync<AccountRow>("UserId", fixture.Superuser.UserId.ToString("D")))!;
            row.Role = (int)role; await tx.UpdateAsync(row, "UserId"); tx.Reason = "Qualification persisted actor authority fixture only"; tx.Touch("account", row.UserId, "QualificationAuthorityChanged"); return true;
        });
        await SetPersistedSuperuserRole(Role.Administrator);
        Check.Equal(Role.Superuser, fixture.Superuser.Role, "Cached capability intentionally remains stale");
        Check.Equal(ResultCode.Forbidden, (await fixture.Market.CreateAccountAsync(fixture.Context(fixture.Superuser), Request("stale-super-target", Role.Superuser))).Code, "Persisted actor ceiling defeats cached Superuser role");
        await SetPersistedSuperuserRole(Role.Superuser);

        var rollbackBefore = await AccountCountsAsync(fixture); var rollbackOperation = fixture.Context(operation: Guid.NewGuid()); var rollbackRequest = Request("atomic-rollback", Role.Administrator, 42);
        fixture.Market.Store.BeforeCommit = kind => { if (kind == "CreateAccount") throw new OperationCanceledException("Explicit synthetic precommit cut"); };
        try { Check.Equal(ResultCode.CancelledBeforeAdmission, (await fixture.Market.CreateAccountAsync(rollbackOperation, rollbackRequest)).Code, "Precommit cut cancels atomically"); }
        finally { fixture.Market.Store.BeforeCommit = null; }
        Check.Equal(rollbackBefore, await AccountCountsAsync(fixture), "Account, initial credit, operation, audit and outbox all roll back together");
        var recovered = Check.Success(await fixture.Market.CreateAccountAsync(rollbackOperation, rollbackRequest), "Same request after rollback commits once"); createdAccounts.Add(recovered);

        var rows = await fixture.Market.Store.ReadAsync(tx => tx.AllAsync<AccountRow>());
        var ledger = await fixture.Market.Store.ReadAsync(tx => tx.AllAsync<LedgerRow>());
        var audits = await fixture.Market.Store.ReadAsync(tx => tx.AllAsync<AuditRow>());
        var outbox = await fixture.Market.Store.ReadAsync(tx => tx.AllAsync<OutboxRow>());
        foreach (var account in createdAccounts)
        {
            var effects = ledger.Where(row => row.UserId == account.UserId.ToString("D")).ToArray();
            Check.Equal(account.Wallet.PostedCredits == 0 ? 0 : 1, effects.Length, "Zero emits no ledger entry; positive initial is unique");
            Check.True(effects.All(row => row.Kind == "InitialCredit" && row.EffectKey == "initial:" + row.UserId && row.ActorId != row.UserId), "Manual initial effect is distinct from public Welcome and attributed to actor");
            var audit = audits.Single(row => row.Kind == "CreateAccount" && row.SubjectId == account.UserId.ToString("D"));
            Check.True(audit.ActorRole >= (int)Role.Administrator && audit.ActorId != audit.SubjectId && audit.Reason.Contains("initialCredits=" + account.Wallet.PostedCredits), "Account audit binds actor, target role and initial amount");
            var events = outbox.Where(row => row.OperationId == audit.OperationId).ToArray();
            Check.Equal(account.Wallet.PostedCredits == 0 ? 1 : 2, events.Length, "Account and optional wallet events share one operation");
            Check.Equal(1, events.Select(row => row.TransactionId).Distinct().Count(), "Account and initial-credit effects share one transaction");
        }
        Check.Equal(1, ledger.Count(row => row.Kind == "Welcome"), "Existing public customer welcome remains fixed and separate");
        Check.True(rows.Where(row => createdAccounts.Any(account => account.UserId.ToString("D") == row.UserId)).Select(row => row.Salt).Distinct().Count() == createdAccounts.Count, "Every new account has its own salted credential");
        var serialized = JsonSerializer.Serialize(defaultRequest);
        var payloads = string.Join('\n', outbox.Select(row => Encoding.UTF8.GetString(Convert.FromBase64String(row.PayloadB64))));
        Check.True(!serialized.Contains(fixture.Password) && !serialized.Contains(defaultRequest.Email) && !defaultRequest.ToString().Contains(fixture.Password), "Request serialization/string formatting excludes credentials");
        Check.True(!payloads.Contains("@accounts.example.com", StringComparison.OrdinalIgnoreCase) && !payloads.Contains(fixture.Password) && rows.All(row => !payloads.Contains(row.Verifier)), "No plaintext email, password or verifier in replicated events");
        var status = await fixture.Sync.TickAsync(); Check.Equal(0, status.PendingCount, "Real SQL convergence for new account/credit events");
        var remote = await sql.QueryAsync<LedgerRow>("SELECT * FROM DmpLedgerRow WHERE TerminalId=@p1", fixture.Terminal);
        Check.Equal(ledger.Count, remote.Count, "SQL retains each ledger identity once");
        Check.True(ledger.All(local => remote.Any(row => row.EntryId == local.EntryId && row.Amount == local.Amount && row.Kind == local.Kind && row.ActorId == local.ActorId)), "SQL amounts/kinds/actors match the local atomic effects");
        await fixture.Sync.TickAsync(); Check.Equal(remote.Count, (await sql.QueryAsync<LedgerRow>("SELECT * FROM DmpLedgerRow WHERE TerminalId=@p1", fixture.Terminal)).Count, "Repeated synchronization creates no extra initial credit");
        await fixture.ReopenAsync();
        foreach (var account in createdAccounts)
        {
            var session = Check.Success(await fixture.Market.LoginAsync(account.Username, fixture.Password), "New account username login after reopen");
            Check.Equal(account.Role, session.Role, "New account role survives reopen"); Check.Equal(account.Wallet.PostedCredits, Check.Success(await fixture.Market.GetOwnAsync(session.SessionId), "New own wallet after reopen").PostedCredits, "Initial credits survive reopen"); fixture.Market.Logout(session.SessionId);
        }
        var initialBatch = Check.Success(await fixture.Market.BrowseAccountsAsync(fixture.Administrator.SessionId, new("", 0, 2)), "Authorized browse initial internal batch");
        Check.Equal(rows.Count, initialBatch.TotalCount, "Browse reports the complete total");
        var allIds = new HashSet<Guid>(); var offset = 0;
        do { var batch = Check.Success(await fixture.Market.BrowseAccountsAsync(fixture.Administrator.SessionId, new("", offset, 2)), "Complete internal browse batches"); foreach (var account in batch.Accounts) Check.True(allIds.Add(account.UserId), "Browse has no duplicate identity"); offset += batch.Accounts.Count; if (!batch.HasNext) break; } while (true);
        Check.Equal(rows.Count, allIds.Count, "Internal batching does not truncate account list");
        return new { Denied = denied, Created = createdAccounts.Select(account => new { account.UserId, account.Username, Role = account.Role.ToString(), InitialCredits = account.Wallet.PostedCredits }), AccountCount = rows.Count, InitialEffects = ledger.Count(row => row.Kind == "InitialCredit"), PublicWelcomeEffects = 1, SqlLedgerRows = remote.Count, ReplayAddsNoEffects = true, RollbackAtomic = true, PersistedCeiling = true, CredentialsNotReplicated = true, AllRoles = true, BrowseRows = allIds.Count, HardwareCommands = fixture.ActuationCount };
    }
}
