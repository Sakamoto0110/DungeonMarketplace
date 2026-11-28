using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task AuthenticationRacesAsync()
    {
        await Model.SignOutAsync(); var password = await DesktopCampaign.Credential(Runtime.DirectoryPath);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); Guid? orphan = null;
        Model.QualificationAuthenticationCompletionGate = async session => { orphan = session?.SessionId; entered.TrySetResult(); await release.Task; };
        var late = Model.AuthenticateAsync(false, "", "adverse-adventurer", "", password, Guid.NewGuid()); await entered.Task;
        Model.QualificationAuthenticationCompletionGate = null; await Model.SignOutAsync(); await Login("neko-op"); var replacement = Model.Session; var status = Model.Status;
        release.SetResult(); var oldAccepted = await late;
        await Check("late-auth-orphan-session-logged-out", !oldAccepted && orphan is not null && Runtime.Market.GetSession(orphan.Value) is null && ReferenceEquals(replacement, Model.Session) && Model.Status == status && NavigationService.Session.IsAuthenticated, new { OrphanSessionId = orphan, OrphanRemoved = orphan is not null && Runtime.Market.GetSession(orphan.Value) is null, OldAccepted = oldAccepted, Replacement = Model.Session is { } current ? new { current.UserId, current.Username, current.Role } : null, StatusUnchanged = Model.Status == status, Model.Generation });
    }
}
