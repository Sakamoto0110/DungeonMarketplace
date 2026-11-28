using System.Diagnostics;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task LatePurchaseAsync()
    {
        await Login(Username); var buyer = Model.Session!.UserId; var before = await Wallet();
        await Check("late-purchase-starting-state", before.PostedCredits == 935 && (await History()).Count == 3, new { Wallet = before, History = await History() });
        await WaitForSlotAsync("S1"); await Model.NavigateAsync<SpringPage>(); var page = (SpringPage)NavigationService.Current!; page.SelectForVisualReview("S1", 1);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        page.QualificationPurchaseCompletionGate = () => { entered.TrySetResult(); return release.Task; };
        var commands = Runtime.Serial!.Counters.Sum(board => board.ActuationCommands); var oldGeneration = Model.Generation;
        var buying = page.PurchaseForQualificationAsync(_ => Task.FromResult(true)); await entered.Task.WaitAsync(TimeSpan.FromSeconds(12));
        var committed = await Wallet(); await Model.NavigateAsync<HomePage>(); var homeWasShown = NavigationService.Current is HomePage; await Model.NavigateAsync<SpringPage>(); var destination = NavigationService.Current; var status = Model.Status;
        release.SetResult(); await buying; page.QualificationPurchaseCompletionGate = null;
        await Check("old-activation-cannot-steal-reentered-page", homeWasShown && ReferenceEquals(destination, NavigationService.Current) && ReferenceEquals(page, destination) && Model.Generation == oldGeneration && Model.Status == status && committed.PostedCredits == 925 && committed.HeldCredits == 0 && Runtime.Serial.Counters.Sum(board => board.ActuationCommands) == commands + 1, new { Wallet = committed, CurrentPage = NavigationService.Current?.GetType().Name, HomeShownWhileCompletionHeld = homeWasShown, SameWeakInstanceReentered = ReferenceEquals(page, destination), GenerationUnchanged = Model.Generation == oldGeneration, StatusUnchanged = Model.Status == status, Counters = Runtime.Serial.Counters, Scope = "Actual service effects completed; only UI publication held. Leave+reentry proves activation fence beyond bool_active" });
        await WaitForSlotAsync("S1"); page = (SpringPage)NavigationService.Current!; await page.RefreshAsync(); page.SelectForVisualReview("S1", 1);
        entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        page.QualificationPurchaseCompletionGate = () => { entered.TrySetResult(); return release.Task; };
        var ack = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var previous = Runtime.Serial.Observe;
        Runtime.Serial.Observe = traffic => { previous?.Invoke(traffic); if (traffic.BoardId == "PCB-A" && traffic.Direction == "RX" && traffic.Purpose == "Actuation") ack.TrySetResult(); };
        commands = Runtime.Serial.Counters.Sum(board => board.ActuationCommands); oldGeneration = Model.Generation;
        buying = page.PurchaseForQualificationAsync(_ => Task.FromResult(true)); await ack.Task.WaitAsync(TimeSpan.FromSeconds(8));
        await Model.SignOutAsync(); await Login("functional-adventurer-two"); await Model.NavigateAsync<HomePage>(); destination = NavigationService.Current; status = Model.Status;
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(8)); release.SetResult(); await buying; page.QualificationPurchaseCompletionGate = null;
        await WaitForSlotAsync("S1"); var secondWallet = await Wallet();
        await Check("logout-detaches-ui-keeps-durable-worker", Model.Generation > oldGeneration && Model.Session?.UserId != buyer && ReferenceEquals(destination, NavigationService.Current) && Model.Status == status && secondWallet.PostedCredits == 1000 && secondWallet.HeldCredits == 0 && (await History()).Count == 0 && Runtime.Serial.Counters.Sum(board => board.ActuationCommands) == commands + 1, new { OriginalBuyer = buyer, ReplacementUser = Model.Session?.UserId, ReplacementWallet = secondWallet, ReplacementOwnHistory = await History(), CurrentPage = NavigationService.Current?.GetType().Name, StatusUnchanged = Model.Status == status, Model.Generation, OldGeneration = oldGeneration, Counters = Runtime.Serial.Counters, Slots = await Model.Work(token => Runtime.Market.GetSlotsAsync(token)), Scope = "Logout after real controllerACK while cycle still busy; caller detaches, durable worker settles original purchase independently; no resend" });
        await Converge(); await Save("late-result-final-state.json", await Snapshot());
    }
}
