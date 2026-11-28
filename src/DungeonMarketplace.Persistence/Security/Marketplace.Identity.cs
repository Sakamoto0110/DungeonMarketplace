using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;

namespace DungeonMarketplace.Persistence;

public sealed partial class Marketplace : IIdentityService, IAsyncDisposable
{
    private readonly AccessStore _store;
    private readonly IdentityKeys _keys;
    private readonly IClock _clock;
    private readonly IBoardAdapter _board;
    private readonly ICatalogSource _source;
    private readonly IRemoteCatalogStore _remoteCatalog;
    private readonly ICatalogAssetVerifier? _assets;
    private readonly bool _developmentFaultsEnabled;
    private readonly ConcurrentDictionary<Guid, SessionSnapshot> _sessions = new();
    private readonly ConcurrentDictionary<Guid, Task> _workers = new();
    private readonly ConcurrentDictionary<Guid, Task> _signalWorkers = new();
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _boardGates = new();
    private readonly CancellationTokenSource _shutdown = new();
    private int _recoveryState;
    private volatile bool _closing;
    private bool _disposed;
    private readonly object _lifecycle = new();
    private int _activeAdmissions;
    private TimeSpan _commandTimeout=TimeSpan.FromSeconds(5);
    public TimeSpan CommandTimeout {get=>_commandTimeout;set{if(value<TimeSpan.FromMilliseconds(50)||value>TimeSpan.FromSeconds(30))throw new ArgumentOutOfRangeException(nameof(value));_commandTimeout=value;}}
    public AccessStore Store => _store;
    public IdentityKeys Keys => _keys;
    public Marketplace(AccessStore store, IdentityKeys keys, IClock clock, IBoardAdapter board, ICatalogSource source, IRemoteCatalogStore remoteCatalog,ICatalogAssetVerifier? assets=null,bool developmentFaultsEnabled=false)
    { _store = store; _keys = keys; _clock = clock; _board = board; _source = source; _remoteCatalog = remoteCatalog;_assets=assets; _developmentFaultsEnabled=developmentFaultsEnabled; }

    private static string Id(Guid value) => value == Guid.Empty ? "" : value.ToString("D");
    private static Guid GuidOf(string value) => string.IsNullOrEmpty(value) ? Guid.Empty : Guid.Parse(value);
    private static string Canonical(string value) => value.Trim().ToUpperInvariant();
    private static void Require([DoesNotReturnIf(false)] bool condition, ResultCode code = ResultCode.Validation) { if (!condition) throw new BusinessFailure(code); }
    private static async Task<Result<T>> ResultAsync<T>(Func<Task<T>> body)
    {
        try { return new Result<T>(ResultCode.Succeeded, await body()); }
        catch (BusinessFailure failure) { return new Result<T>(failure.Code, default); }
        catch (LocalStoreException failure) { return new Result<T>(ResultCode.LocalStoreUnavailable, default, failure.Stage + ":" + failure.ErrorType + ":" + failure.SafeCode); }
        catch (OverflowException) { return new Result<T>(ResultCode.Validation, default); }
        catch (ObjectDisposedException) { return new Result<T>(ResultCode.LocalStoreUnavailable, default); }
        catch (OperationCanceledException) { return new Result<T>(ResultCode.CancelledBeforeAdmission, default); }
    }

    private async Task<AccountRow> AuthorizeAsync(AccessTransaction tx, Guid session, Role minimum = Role.Common)
    {
        Require(!_closing, ResultCode.LocalStoreUnavailable);
        Require(_sessions.TryGetValue(session, out var capability), ResultCode.Unauthenticated);
        var account = await tx.ByIdAsync<AccountRow>("UserId", Id(capability!.UserId));
        Require(account is { Enabled: 1 }, ResultCode.Unauthenticated);
        Require(Enum.IsDefined((Role)account!.Role),ResultCode.Unauthenticated);
        Require(account!.Role >= (int)minimum, ResultCode.Forbidden);
        tx.ActorId = GuidOf(account.UserId); tx.ActorRole=account.Role; return account;
    }

    public Task<Result<SessionSnapshot>> RegisterAsync(Guid operationId, string personalName, string username, string email, string password, CancellationToken cancellationToken = default)
        => ResultAsync(async () =>
        {
            Require(!_closing,ResultCode.LocalStoreUnavailable);
            Require(operationId != Guid.Empty && personalName.Trim().Length is > 0 and <= 100 && username.Trim().Length is > 0 and <= 64
                && email.Length <= 254 && email.Contains('@') && email.Contains(".com", StringComparison.OrdinalIgnoreCase) && password.Length is > 0 and <= 256);
            Require(!new[] { "NEKO-OP", "NEKO-ADM", "NEKO-SU" }.Contains(Canonical(username)), ResultCode.Forbidden);
            var requestHash = _keys.OperationHash(JsonSerializer.Serialize(new[] { personalName.Trim(), Canonical(username), Canonical(email), password }));
            var credential = IdentityKeys.HashPassword(password);
            var account = await _store.WriteAsync("Register", operationId, _clock.UtcNow, async tx =>
            {
                Require(!_closing,ResultCode.LocalStoreUnavailable);
                var operationKey = "register:" + Id(operationId);
                var existing = await tx.ByIdAsync<OperationRow>("OperationKey", operationKey);
                if (existing is not null) { Require(existing.RequestHash == requestHash, ResultCode.OperationConflict); return (await tx.ByIdAsync<AccountRow>("UserId", existing.ResultId))!; }
                var version = (await tx.AllAsync<SchemaRow>()).Single().IdentityKeyVersion;
                Require(_keys.HasVersion(version), ResultCode.LocalStoreUnavailable);
                var protectedEmail = _keys.ProtectEmail(Canonical(email), version);
                Require(!(await tx.QueryAsync<AccountRow>("SELECT * FROM [AccountRow] WHERE [UsernameKey]=@p1", Canonical(username))).Any(), ResultCode.DuplicateUsername);
                Require(!(await tx.QueryAsync<AccountRow>("SELECT * FROM [AccountRow] WHERE [EmailIndex]=@p1", protectedEmail.Index)).Any(), ResultCode.DuplicateEmail);
                var commit = new RegistrationCommit(operationId, requestHash, Guid.NewGuid(), personalName.Trim(), username.Trim(), Canonical(username),
                    protectedEmail, credential, Role.Common, true, _clock.UtcNow);
                return await CommitRegistrationAsync(tx, commit);
            }, cancellationToken);
            return StartSession(account);
        });

    private async Task<AccountRow> CommitRegistrationAsync(AccessTransaction tx, RegistrationCommit commit)
    {
        var account = new AccountRow { UserId = Id(commit.UserId), PersonalName = commit.PersonalName, Username = commit.Username,
            UsernameKey = commit.UsernameKey, EmailIndex = commit.Email.Index, EmailCiphertext = commit.Email.Ciphertext, KeyVersion = commit.Email.KeyVersion,
            Salt = commit.Credential.Salt, Verifier = commit.Credential.Verifier, Iterations = commit.Credential.Iterations, Algorithm = commit.Credential.Algorithm,
            CredentialVersion = commit.Credential.Version, Role = (int)commit.Role, Enabled = 1, CreatedUtc = Time.Format(commit.CreatedUtc) };
        await tx.InsertAsync(account);
        await tx.InsertAsync(new OperationRow { OperationKey = "register:" + Id(commit.OperationId), RequestHash = commit.RequestHash, ResultId = account.UserId, Kind = "Register" });
        tx.Reason = "Account registration"; tx.ActorId = commit.Welcome?commit.UserId:Guid.Empty; tx.ActorRole=commit.Welcome?(int)Role.Common:-1;tx.Touch("account", account.UserId, "AccountRegistered");
        if (commit.Welcome)
        {
            await tx.InsertAsync(new LedgerRow { EntryId = Id(Guid.NewGuid()), UserId = account.UserId, Amount = 1000, Kind = "Welcome",
                EffectKey = "welcome:" + account.UserId, ActorId = account.UserId, OperationId = Id(commit.OperationId), PostedUtc = Time.Format(commit.CreatedUtc), Reason = "Public registration welcome grant" });
            tx.Touch("wallet", account.UserId, "WelcomeCreditGranted");
        }
        return account;
    }

    public async Task ProvisionDemoStaffAsync(CancellationToken cancellationToken = default)
    {
        foreach (var seed in new[] { ("neko-op", Role.Operator), ("neko-adm", Role.Administrator), ("neko-su", Role.Superuser) })
        {
            var credential = IdentityKeys.HashPassword("123456");
            await _store.WriteAsync("ProvisionStaff", Guid.NewGuid(), _clock.UtcNow, async tx =>
            {
                if ((await tx.QueryAsync<AccountRow>("SELECT * FROM [AccountRow] WHERE [UsernameKey]=@p1", Canonical(seed.Item1))).Any()) return false;
                var version = (await tx.AllAsync<SchemaRow>()).Single().IdentityKeyVersion;
                var commit = new RegistrationCommit(Guid.NewGuid(), "demo-seed-v1", Guid.NewGuid(), "Demo staff", seed.Item1, Canonical(seed.Item1),
                    _keys.ProtectEmail(Canonical(seed.Item1 + "@demo.example.com"), version), credential, seed.Item2, false, _clock.UtcNow);
                await CommitRegistrationAsync(tx, commit); return true;
            }, cancellationToken);
        }
    }

    public Task<Result<SessionSnapshot>> LoginAsync(string username, string password, CancellationToken cancellationToken = default)
        => ResultAsync(async () =>
        {
            Require(username.Length <= 64 && password.Length <= 256, ResultCode.InvalidCredentials);
            var account = await _store.ReadAsync(async tx => (await tx.QueryAsync<AccountRow>("SELECT * FROM [AccountRow] WHERE [UsernameKey]=@p1", Canonical(username))).SingleOrDefault(), cancellationToken);
            Require(account is { Enabled: 1 } && IdentityKeys.VerifyPassword(password, account), ResultCode.InvalidCredentials);
            return StartSession(account!);
        });
    private SessionSnapshot StartSession(AccountRow account)
    {
        Require(!_closing && Enum.IsDefined((Role)account.Role),ResultCode.Unauthenticated);
        var session = new SessionSnapshot(Guid.NewGuid(), GuidOf(account.UserId), account.PersonalName, account.Username, (Role)account.Role, 1);
        _sessions[session.SessionId] = session; return session;
    }
    public void Logout(Guid sessionId) => _sessions.TryRemove(sessionId, out _);
    public SessionSnapshot? GetSession(Guid sessionId)
    {
        // Runtime display snapshot only. Every protected transaction rechecks persisted authority asynchronously.
        return _sessions.TryGetValue(sessionId, out var session) ? session : null;
    }
    public Task<Result<SessionSnapshot>> RefreshSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
        => ResultAsync(() => _store.ReadAsync(async tx =>
        {
            var account = await AuthorizeAsync(tx, sessionId);
            var refreshed = _sessions[sessionId] with { Role = (Role)account.Role }; _sessions[sessionId] = refreshed; return refreshed;
        }, cancellationToken));

    internal static async Task<WalletSnapshot> WalletAsync(AccessTransaction tx, string user)
    {
        var posted = checked((long)(await tx.QueryAsync<LedgerRow>("SELECT * FROM [LedgerRow] WHERE [UserId]=@p1", user)).Sum(row => row.Amount));
        var held = checked((long)(await tx.QueryAsync<HoldRow>("SELECT * FROM [HoldRow] WHERE [UserId]=@p1 AND [Status]=0", user)).Sum(row => row.Credits));
        return new WalletSnapshot(GuidOf(user), posted, held, checked(posted - held));
    }
    public Task<Result<WalletSnapshot>> GetOwnAsync(Guid sessionId, CancellationToken cancellationToken = default)
        => ResultAsync(() => _store.ReadAsync(async tx => await WalletAsync(tx, (await AuthorizeAsync(tx, sessionId)).UserId), cancellationToken));

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        lock(_lifecycle)_closing = true;
        _sessions.Clear();
        _shutdown.Cancel();
        async Task DrainAsync(){while(Volatile.Read(ref _activeAdmissions)>0 || _workers.Values.Concat(_signalWorkers.Values).Concat(_diagnosticWorkers.Values).Any(task=>!task.IsCompleted))await Task.Delay(10);await Task.WhenAll(_workers.Values.Concat(_signalWorkers.Values).Concat(_diagnosticWorkers.Values));}
        var drain = DrainAsync();
        if (await Task.WhenAny(drain, Task.Delay(TimeSpan.FromSeconds(5))) != drain)
            throw new LocalStoreException("Shutdown", "DrainDeadlineExceeded", 0);
        try { await drain; }
        finally
        {
            var diagnosticUntil = new DateTimeOffset(Interlocked.Read(ref _diagnosticPhaseUntilTicks), TimeSpan.Zero);
            if (diagnosticUntil > _clock.UtcNow) await _clock.DelayAsync(diagnosticUntil - _clock.UtcNow, CancellationToken.None);
            try{await _store.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));}
            catch(TimeoutException){throw new LocalStoreException("Shutdown","StoreDrainDeadlineExceeded",0);}
            foreach (var gate in _boardGates.Values) gate.Dispose();
            _shutdown.Dispose(); _disposed = true;
        }
    }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    public long Timestamp => Stopwatch.GetTimestamp();
    public TimeSpan GetElapsed(long startTimestamp) => Stopwatch.GetElapsedTime(startTimestamp);
    public Task DelayAsync(TimeSpan duration, CancellationToken cancellationToken = default) => Task.Delay(duration, cancellationToken);
}
