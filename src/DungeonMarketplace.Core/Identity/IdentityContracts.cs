namespace DungeonMarketplace.Core;

public enum Role { Common, Operator, Administrator, Superuser }
public sealed record SessionSnapshot(Guid SessionId, Guid UserId, string PersonalName, string Username, Role Role, long Generation);

/// <summary>New-account input only. Credentials are deliberately excluded from serialization and string formatting.</summary>
public sealed class AccountRegistrationRequest
{
    public string PersonalName { get; init; } = "";
    public string Username { get; init; } = "";
    [System.Text.Json.Serialization.JsonIgnore]
    public string Email { get; init; } = "";
    [System.Text.Json.Serialization.JsonIgnore]
    public string Password { get; init; } = "";
    public Role Role { get; init; }
    public long InitialCredits { get; init; } = 1000;
    public override string ToString() => "AccountRegistrationRequest (credentials redacted)";
}
public interface IIdentityService
{
    Task<Result<SessionSnapshot>> RegisterAsync(Guid operationId, string personalName, string username, string email, string password, CancellationToken cancellationToken = default);
    Task<Result<SessionSnapshot>> LoginAsync(string username, string password, CancellationToken cancellationToken = default);
    Task<Result<AccountSnapshot>> CreateAccountAsync(CommandContext context, AccountRegistrationRequest request, CancellationToken cancellationToken = default);
    void Logout(Guid sessionId);
    SessionSnapshot? GetSession(Guid sessionId);
}
