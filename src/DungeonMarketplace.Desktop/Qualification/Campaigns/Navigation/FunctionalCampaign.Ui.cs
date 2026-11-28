using System.Diagnostics;
using System.IO;
using System.Windows;
using DungeonMarketplace.Core;
using NekoLib.Navigation;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task StockedUiAsync()
    {
        await Login("neko-su");
        var slots = await Model.Work(token => Runtime.Market.GetSlotsAsync(token));
        var springs = slots.Where(slot => slot.Kind == DispensingKind.Spring).ToArray();
        await Check("fresh-sixteen-channel-addresses", springs.Length == 16 && springs.Select(slot => slot.Address).Order().SequenceEqual(Enumerable.Range(0, 16)) && slots.All(slot => slot.OnHand == 0), new { Configured = springs, Scope = "New empty fixture only; existing installations are not expanded/reset" });
        await Model.NavigateAsync<StaffStockPage>(); var staff = (StaffStockPage)NavigationService.Current!;
        var members = Value(await staff.DiscoverCatalogAsync(new("equipment-categories", "potion"), "pt-BR"));
        var potion = Value(await staff.ImportCatalogResourceAsync(members.First(member => member.Resource.Collection == "magic-items").Resource, "pt-BR"));
        potion = Value(await Model.Work(token => Runtime.Market.ApproveAsync(Model.Context("Synthetic UI fixture approval"), potion.ProductId, token)));
        potion = Value(await Model.Work(token => Runtime.Market.SetPriceAsync(Model.Context("Synthetic UI fixture price"), potion.ProductId, 10, potion.Revision, token)));
        foreach (var label in new[] { "S1", "S16" })
        {
            var slot = springs.Single(row => row.Label == label);
            slot = Value(await Model.Work(token => Runtime.Market.AllocateAsync(Model.Context("Marked sixteen-channel UI fixture allocation"), slot.SlotId, potion.ProductId, 10, slot.Revision, token)));
            Value(await Model.Work(token => Runtime.Market.ReplenishAsync(Model.Context("Marked UI fixture explicit stock"), slot.SlotId, potion.ProductId, label == "S1" ? 2 : 1, null, slot.Revision, token)));
        }
        await Model.SignOutAsync(); var credential = await DesktopCampaign.Credential(Runtime.DirectoryPath);
        var registered = await Model.AuthenticateAsync(true, "Ana", Username, "functional-adventurer@example.com", credential, Guid.NewGuid());
        await Check("ui-customer-registration", registered && (await Wallet()).PostedCredits == 1000, new { registered, Model.LastAuthenticationResult, Wallet = registered ? await Wallet() : null });
        await Model.NavigateAsync<HomePage>(); var home = (PageView)NavigationService.Current!;
        await Model.NavigateAsync<SpringPage>(); var spring = (SpringPage)NavigationService.Current!; spring.SelectForVisualReview("S1", 2);
        var window = (MainWindow)app.MainWindow; window.WindowState = WindowState.Normal; window.Width = 820; window.Height = 700;
        await Task.Delay(150); window.UpdateLayout(); spring.ScrollForQualification(70); await Task.Delay(100);
        await Save("before-real-back.json", spring.SelectionEvidence());
        await Model.NavigateAsync<LockerPage>(); await NavigationService.GoBackAsync(); await Task.Delay(150); window.UpdateLayout();
        var restored = (SpringPage)NavigationService.Current!;
        var restoredState = System.Text.Json.JsonSerializer.SerializeToElement(restored.SelectionEvidence());
        await Check("actual-back-restores-spring-state", restored.SelectedSlot?.Label == "S1" && Model.Quantity == 2 && restoredState.GetProperty("QuantityDraft").GetString() == "2" && restoredState.GetProperty("StateRestoreCount").GetInt32() > 0 && restoredState.GetProperty("LastNavigationWasBack").GetBoolean() && Math.Abs(restoredState.GetProperty("ScrollOffset").GetDouble() - 70) < 1, new { State = restored.SelectionEvidence(), WeakInstanceRetainedWhileAlive = ReferenceEquals(spring, restored), ActualNavigation = "NavigationService.GoBackAsync; not forward SwitchPage", Input = "Programmatic offset; not native touch or wheel" });
        await Model.NavigateAsync<HomePage>(); var homeAgain = NavigationService.Current;
        await Model.NavigateAsync<WalletPage>(); var firstWallet = (PageView)NavigationService.Current!;
        await Model.NavigateAsync<HomePage>(); await Model.NavigateAsync<WalletPage>(); var secondWallet = (PageView)NavigationService.Current!;
        await Check("actual-reuse-policies", ReferenceEquals(home, homeAgain) && firstWallet.IsDisposed && !ReferenceEquals(firstWallet, secondWallet), new { HomeStrongReused = ReferenceEquals(home, homeAgain), WalletFirstDisposed = firstWallet.IsDisposed, WalletTransientChanged = !ReferenceEquals(firstWallet, secondWallet), LoadPolicies = "Actual Navigation logs: Home/Wallet ShowImmediately; Spring LoadBeforeShow; Locker LoadInBackground" });
        await Model.NavigateAsync<SpringPage>(); spring = (SpringPage)NavigationService.Current!; spring.SelectForVisualReview("S1", 2); window.WindowState = WindowState.Maximized; await Task.Delay(200); window.UpdateLayout();
        var visible = System.Text.Json.JsonSerializer.SerializeToElement(spring.SelectionEvidence()).GetProperty("VisibleChannels").EnumerateArray().Select(row => row.GetProperty("Label").GetString()).ToArray();
        await Check("mixed-stocked-only-list", visible.SequenceEqual(new[] { "S1", "S16" }), new { Selection = spring.SelectionEvidence(), Scope = "Fourteen actual empty channels hidden; upper physical address15 is S16" });
        await CaptureGate("mixed-stocked", spring);
        spring.SelectForVisualReview("S16", 1); await spring.PurchaseForQualificationAsync(_ => Task.FromResult(true));
        await Model.NavigateAsync<SpringPage>(); spring = (SpringPage)NavigationService.Current!;
        await spring.LoadInBackgroundAsync(null); await spring.ApplyBackgroundResultAsync();
        var afterSixteen = System.Text.Json.JsonSerializer.SerializeToElement(spring.SelectionEvidence());
        await Check("emptied-sixteen-hidden-selection-reconciled", afterSixteen.GetProperty("VisibleChannels").GetArrayLength() == 1 && spring.SelectedSlot?.Label == "S1" && (await Wallet()).PostedCredits == 990, new { Selection = spring.SelectionEvidence(), History = await History(), Scope = "Actual normal purchase consumed address15; background apply hides it and selects remaining stocked channel" });
        spring.SelectForVisualReview("S1", 2); await spring.PurchaseForQualificationAsync(_ => Task.FromResult(true));
        await Model.NavigateAsync<SpringPage>(); spring = (SpringPage)NavigationService.Current!; await spring.RefreshAsync();
        var empty = System.Text.Json.JsonSerializer.SerializeToElement(spring.SelectionEvidence());
        await Check("all-empty-no-stale-purchase", empty.GetProperty("VisibleChannels").GetArrayLength() == 0 && spring.SelectedSlot is null && empty.GetProperty("CanBuy").GetBoolean() == false && (await Wallet()).PostedCredits == 970, new { Selection = spring.SelectionEvidence(), History = await History() });
        await CaptureGate("all-empty", spring);
        var oldGeneration = Model.Generation; await Model.SignOutAsync(); var historyCleared = !NavigationService.History.CanGoBack; await Model.NavigateAsync<SpringPage>(); spring = (SpringPage)NavigationService.Current!;
        await Check("logout-clears-page-state", Model.Generation > oldGeneration && Model.Session is null && historyCleared && spring.SelectedSlot is null && Model.Quantity == 1 && home.IsDisposed && secondWallet.IsDisposed, new { Generation = Model.Generation, OldGeneration = oldGeneration, CoreAnonymous = Model.Session is null, NavigationAnonymous = !NavigationService.Session.IsAuthenticated, HistoryClearedBeforeNewNavigation = historyCleared, Selection = spring.SelectionEvidence(), OldHomeDisposed = home.IsDisposed, OldWalletDisposed = secondWallet.IsDisposed });
    }
    private async Task CaptureGate(string name, SpringPage page)
    {
        await Save(name + "-native-state.json", new { Utc = DateTimeOffset.UtcNow, Pid = Environment.ProcessId, Native = ((MainWindow)app.MainWindow).Capture(name), Selection = page.SelectionEvidence(), Mode = "Awaiting unretouched external native capture; no UI input injected by this gate" });
        await Save(name + ".ready.json", new { Ready = true, Pid = Environment.ProcessId });
        var clock = Stopwatch.StartNew(); while (!File.Exists(Path.Combine(output, name + ".continue")) && clock.Elapsed < TimeSpan.FromSeconds(70)) await Task.Delay(100);
        if (!File.Exists(Path.Combine(output, name + ".continue"))) throw new CheckFailure("Native capture gate timed out: " + name);
    }
}
