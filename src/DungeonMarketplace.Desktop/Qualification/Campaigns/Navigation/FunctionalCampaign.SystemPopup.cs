using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using DungeonMarketplace.Core;
using NekoLib.Navigation;
using NekoLib.Navigation.Contracts.Pages;
using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private static readonly (string Title, Type Page)[] PopupRoutes =
    [ ("Estoque", typeof(StaffStockPage)), ("Catálogo", typeof(StaffAllocationPage)), ("Sincronização", typeof(StaffSyncPage)),
      ("Retiradas incertas", typeof(StaffUncertainPage)), ("Supervisão", typeof(StaffSupervisionPage)), ("Contas e créditos", typeof(StaffAccountsPage)) ];

    private async Task SystemPopupAccountsAsync()
    {
        var window = (MainWindow)app.MainWindow; var footer = (Button)window.FindName("StaffButton"); var back = (Button)window.FindName("BackButton");
        await Check("popup-normal-real-composition", !Runtime.DevelopmentToolsEnabled && Runtime.Serial is null, new { Runtime.DevelopmentToolsEnabled, Scope = "Normal marked fixture, real ACE/SQL. Own input is programmatic WPF commands/events, never native Computer Use." });
        var descriptors = Model.Navigation!.Registry.AllDescriptors().ToArray();
        await Check("popup-attribute-registry-no-menu-page", descriptors.All(row => row.PageType.Name != "StaffPage")
            && PopupRoutes.All(route => Model.Navigation.Registry.GetDescriptor(route.Page).ReusePolicy == PageReusePolicy.Transient)
            && Model.Navigation.Registry.GetDescriptor(typeof(IdlePage)).IdleTimeoutSeconds == 300
            && Model.Navigation.Registry.GetDescriptor(typeof(SpringPage)).LoadMode == NavigationLoadMode.LoadBeforeShow
            && Model.Navigation.Registry.GetDescriptor(typeof(LockerPage)).LoadMode == NavigationLoadMode.LoadInBackground,
            new { Descriptors = descriptors.Select(row => new { Page = row.PageType.Name, Reuse = row.ReusePolicy.ToString(), Load = row.LoadMode.ToString(), row.IdleTimeoutSeconds, Guard = row.Guard?.GetType().Name }) });
        await Model.SignOutAsync(); await Model.NavigateAsync<HomePage>(); window.UpdateLayout();
        var publicPage = NavigationService.Current;
        foreach (var route in PopupRoutes) await NavigationService.SwitchPage(route.Page);
        await Check("popup-anonymous-visible-disabled", footer.IsVisible && !footer.IsEnabled && !window.SystemMenuOpen && ReferenceEquals(publicPage, NavigationService.Current), new { footer.IsVisible, footer.IsEnabled, Menu = window.SystemMenuEvidence() });
        var credential = await DesktopCampaign.Credential(Runtime.DirectoryPath);
        if (!await Model.AuthenticateAsync(false, "", PopupCustomer, "", credential, Guid.NewGuid())) throw new CheckFailure("Prepared popup customer login");
        foreach (var route in PopupRoutes) await NavigationService.SwitchPage(route.Page);
        await Check("popup-customer-visible-disabled", footer.IsVisible && !footer.IsEnabled && !window.SystemMenuOpen && ReferenceEquals(publicPage, NavigationService.Current), new { footer.IsVisible, footer.IsEnabled, Menu = window.SystemMenuEvidence() });

        foreach (var username in new[] { "neko-op", "neko-adm", "neko-su" })
        {
            await Login(username); await Model.NavigateAsync<HomePage>(); var role = Model.Session!.Role; var home = NavigationService.Current;
            await Open();
            var expected = role == Role.Operator ? new[] { "Estoque", "Sincronização", "Retiradas incertas", "Supervisão" } : PopupRoutes.Select(route => route.Title).ToArray();
            var menu = JsonSerializer.SerializeToElement(window.SystemMenuEvidence());
            var labels = menu.GetProperty("Items").EnumerateArray().Select(value => value.GetString()).ToArray();
            var buttons = PopupDescendants(window).OfType<Button>().Where(button => expected.Contains(button.Content?.ToString() ?? "") || button.Content?.ToString() == "Ajuda sobre retiradas").ToArray();
            await Check("popup-menu-" + role, ReferenceEquals(home, NavigationService.Current) && expected.All(labels.Contains)
                && PopupRoutes.Where(route => !expected.Contains(route.Title)).All(route => !labels.Contains(route.Title))
                && menu.GetProperty("Top").GetDouble() + menu.GetProperty("Height").GetDouble() <= menu.GetProperty("Anchor").GetProperty("Y").GetDouble()
                && buttons.All(button => button.ActualHeight >= 44) && buttons.Select(button => Math.Round(button.ActualWidth)).Distinct().Count() == 1,
                new { Role = role.ToString(), Menu = window.SystemMenuEvidence(), Buttons = buttons.Select(button => new { Title = button.Content?.ToString(), Width = button.ActualWidth, Height = button.ActualHeight }) });
            foreach (var title in expected)
            {
                var target = PopupRoutes.Single(route => route.Title == title).Page;
                await Press(PopupButton(window, title), target);
                var area = (PageView)NavigationService.Current!;
                await Check("popup-area-" + role + "-" + target.Name, !window.SystemMenuOpen && PopupDescendants(area).OfType<TextBlock>().Any(text => text.Text == title), new { Current = area.GetType().Name, MenuOpen = window.SystemMenuOpen });
                await Press(back, typeof(HomePage)); await Wait(() => window.SystemMenuOpen);
                await Check("popup-back-public-and-reopen-" + role + "-" + target.Name, area.IsDisposed && ReferenceEquals(home, NavigationService.Current), new { PreviousAreaDisposed = area.IsDisposed, Menu = window.SystemMenuEvidence(), Return = "Explicit forward return to captured public origin, not framework GoBack" });
            }
            window.CloseSystemMenu();
        }

        await Login("neko-adm"); await Model.NavigateAsync<HomePage>(); await Open();
        var retiredButton = PopupButton(window, "Estoque"); window.CloseSystemMenu(); await Open(); retiredButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); await Task.Delay(100);
        await Check("popup-retired-opening-cannot-navigate", window.SystemMenuOpen && NavigationService.Current is HomePage, new { Menu = window.SystemMenuEvidence() });
        await Press(PopupButton(window, "Contas e créditos"), typeof(StaffAccountsPage));
        var accountPage = (StaffAccountsPage)NavigationService.Current!; var editor = accountPage.AccountsEditor!;
        var initial = JsonSerializer.SerializeToElement(editor.Evidence());
        await Check("accounts-initial-browse-all-profiles", initial.GetProperty("Total").GetInt32() == 209 && initial.GetProperty("Loaded").GetInt32() > 0
            && initial.GetProperty("Accounts").EnumerateArray().Select(row => row.GetProperty("Role").GetInt32()).Distinct().Count() == 4
            && !PopupDescendants(accountPage).OfType<Button>().Any(button => button.Content?.ToString() is "← Anterior" or "Próxima →"), editor.Evidence());
        while (await editor.LoadMoreForQualificationAsync()) { }
        var complete = JsonSerializer.SerializeToElement(editor.Evidence()); await SettlePopupUiAsync();
        var accountScroll = PopupDescendants(editor.AccountsGrid).OfType<ScrollViewer>().First(view => view.ScrollableHeight > 0);
        accountScroll.ScrollToEnd(); await SettlePopupUiAsync();
        await Check("accounts-continuous-real-list-beyond200", complete.GetProperty("Loaded").GetInt32() == 209 && complete.GetProperty("Complete").GetBoolean()
            && complete.GetProperty("Accounts").EnumerateArray().Select(row => row.GetProperty("UserId").GetGuid()).Distinct().Count() == 209
            && accountScroll.IsLoaded && editor.AccountsGrid.IsLoaded && ReferenceEquals(NavigationService.Current, accountPage)
            && accountScroll.VerticalOffset > 0 && accountScroll.VerticalScrollBarVisibility == ScrollBarVisibility.Hidden,
            new { Accounts = editor.Evidence(), Scroll = ScrollFacts(accountScroll), GridLoaded = editor.AccountsGrid.IsLoaded, CurrentOwnedPage = ReferenceEquals(NavigationService.Current, accountPage), ActiveViewers = ScrollChrome.ActiveViewers,
                Bars = PopupDescendants(editor.AccountsGrid).OfType<ScrollBar>().Select(bar => new { Orientation = bar.Orientation.ToString(), Visibility = bar.Visibility.ToString(), bar.IsVisible }), Scope = "Actual209 service rows in one continuous collection after Loaded/Render/ContextIdle; bounded internal batches and programmatic real WPF scroll, no visible pager." });
        var firstRead = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var calls = 0;
        editor.ReviewBatchPublicationForQualification = async () => { if (Interlocked.Increment(ref calls) == 1) { firstRead.TrySetResult(); await release.Task; } };
        Task? oldSearch = null;
        try
        {
            oldSearch = editor.LoadAsync("browse-20"); await firstRead.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await editor.LoadAsync("browse-19"); release.TrySetResult(); await oldSearch;
            var searched = JsonSerializer.SerializeToElement(editor.Evidence());
            await Check("accounts-late-search-cannot-replace-new-query", searched.GetProperty("Total").GetInt32() == 10
                && searched.GetProperty("Accounts").EnumerateArray().All(row => row.GetProperty("Username").GetString()!.StartsWith("browse-19", StringComparison.Ordinal)),
                new { Accounts = editor.Evidence(), Scope = "Two real DB reads; explicitly marked UI-publication timing gate only. No service/authorization substitution." });
        }
        finally { release.TrySetResult(); if (oldSearch is not null) await oldSearch; editor.ReviewBatchPublicationForQualification = null; }
        await editor.LoadAsync();
        await CheckScroll("account-area-hidden-scrollbars", accountPage);
        await Press(back, typeof(HomePage)); await Wait(() => window.SystemMenuOpen); window.CloseSystemMenu();

        await Model.NavigateAsync<SpringPage>(); var origin = (SpringPage)NavigationService.Current!; origin.SelectForVisualReview("S12", 2); window.UpdateLayout(); origin.ScrollForQualification(130); await Task.Delay(80); window.UpdateLayout();
        var springBefore = JsonSerializer.SerializeToElement(origin.SelectionEvidence());
        await Open(); await Press(PopupButton(window, "Estoque"), typeof(StaffStockPage)); origin.Dispose();
        await Press(back, typeof(SpringPage)); await Wait(() => window.SystemMenuOpen); window.CloseSystemMenu(); await Task.Delay(80); window.UpdateLayout();
        var returned = (SpringPage)NavigationService.Current!; var springAfter = JsonSerializer.SerializeToElement(returned.SelectionEvidence());
        await Check("popup-public-origin-restores-after-weak-recreation", !ReferenceEquals(origin, returned) && returned.SelectedSlot?.Label == "S12" && Model.Quantity == 2
            && Math.Abs(springAfter.GetProperty("ScrollOffset").GetDouble() - springBefore.GetProperty("ScrollOffset").GetDouble()) < 2
            && !springAfter.GetProperty("LastNavigationWasBack").GetBoolean(),
            new { Before = springBefore, After = springAfter, Recreated = !ReferenceEquals(origin, returned), Scope = "Inactive weak origin deliberately disposed. Generation-bound scalar state restored explicitly before forward enter; not a framework Back claim." });
        var summaryBefore = springAfter.GetProperty("Summary").GetRawText(); returned.ScrollForQualification(350); await Task.Delay(80); window.UpdateLayout(); var scrolled = JsonSerializer.SerializeToElement(returned.SelectionEvidence());
        await Check("spring-hidden-list-scroll-keeps-pinned-summary", scrolled.GetProperty("ScrollableHeight").GetDouble() > 0 && scrolled.GetProperty("ScrollOffset").GetDouble() > 0
            && summaryBefore == scrolled.GetProperty("Summary").GetRawText() && Model.Quantity == 2 && returned.SelectedSlot?.Label == "S12",
            new { State = scrolled, Scope = "Real16 stocked Spring channels. Only channel list offset changed; summary/selection/quantity stayed pinned." });
        await CheckScroll("spring-existing-disabled-horizontal-preserved", returned);

        await Model.NavigateAsync<HomePage>(); await Open(); var signOut = (Button)window.FindName("SignOutButton"); await Press(signOut, typeof(IdlePage)); await Model.WaitForIdleCleanupAsync();
        var afterLogout = JsonSerializer.SerializeToElement(window.SystemMenuEvidence());
        await Check("popup-signout-closes-and-clears-shell-context", Model.Session is null && !window.SystemMenuOpen && afterLogout.GetProperty("ReturnPage").GetString() == nameof(HomePage), new { Menu = window.SystemMenuEvidence(), Anonymous = Model.Session is null });

        foreach (var input in new[] { ("neko-adm", "popup-created-default", Role.Operator, (string?)null, 1000L), ("neko-adm", "popup-created-zero", Role.Common, "0", 0L), ("neko-su", "popup-created-super", Role.Superuser, "37", 37L) })
        {
            await Login(input.Item1); await Model.NavigateAsync<HomePage>(); await Open(); await Press(PopupButton(window, "Contas e créditos"), typeof(StaffAccountsPage));
            accountPage = (StaffAccountsPage)NavigationService.Current!; editor = accountPage.AccountsEditor!; var actor = Model.Session!;
            var create = PopupButton(accountPage, "Cadastrar conta"); Execute(create);
            await Wait(() => PopupDescendants(window).OfType<StaffAccountDialog>().Any(dialog => !dialog.IsDisposed));
            var dialog = PopupDescendants(window).OfType<StaffAccountDialog>().Single(view => !view.IsDisposed); window.UpdateLayout();
            var dialogEvidence = JsonSerializer.SerializeToElement(dialog.Evidence());
            await Check("account-dialog-default-and-touch-roles-" + input.Item2, dialogEvidence.GetProperty("InitialCredits").GetString() == "1000"
                && dialogEvidence.GetProperty("Choices").EnumerateArray().All(row => row.GetProperty("Height").GetDouble() >= 44)
                && dialogEvidence.GetProperty("Choices").GetArrayLength() == (actor.Role == Role.Superuser ? 4 : 3), dialog.Evidence());
            if (input.Item3 == Role.Operator)
            {
                dialog.FillForQualification("Repeated UI person", input.Item2, input.Item2 + "@popup.example.com", credential, input.Item3, ""); await dialog.SubmitAsync();
                await Check("account-dialog-missing-initial-credit-feedback", JsonSerializer.SerializeToElement(dialog.Evidence()).GetProperty("Notice").GetString()!.Contains("créditos iniciais", StringComparison.OrdinalIgnoreCase), dialog.Evidence());
            }
            dialog.FillForQualification("Repeated UI person", input.Item2, input.Item2 + "@popup.example.com", credential, input.Item3, input.Item4 ?? "1000");
            await dialog.SubmitAsync(); await Wait(() => dialog.IsDisposed);
            await Wait(() => JsonSerializer.SerializeToElement(editor.Evidence()).GetProperty("Accounts").EnumerateArray().Any(row => row.GetProperty("Username").GetString() == input.Item2));
            var created = Value(await Model.Work(token => Runtime.Market.BrowseAccountsAsync(actor.SessionId, new(input.Item2), token))).Accounts.Single();
            await Check("account-normal-ui-create-" + input.Item2, Model.Session?.SessionId == actor.SessionId && created.Role == input.Item3 && created.Wallet.PostedCredits == input.Item5,
                new { Actor = new { actor.UserId, actor.Username, actor.Role }, Created = new { created.UserId, created.Username, created.Role, created.Wallet }, Current = NavigationService.Current?.GetType().Name, Input = "Programmatic actual registration dialog; normal authorized transaction, no role flip or actor sign-in replacement" });
        }
        await Check("popup-ui-no-hardware", Runtime.Serial is null && app.SerialObservations.Length == 0, new { Traffic = app.SerialObservations.Length }); await Converge();

        async Task Open() { Execute(footer); await Wait(() => window.SystemMenuOpen); await SettlePopupUiAsync(); }
        async Task Press(Button button, Type expected)
        {
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void Finished(IPageView? from, IPageView to, NavigationArgs args) { if (to.GetType() == expected) done.TrySetResult(); }
            NavigationService.Navigated += Finished;
            try { Execute(button); await done.Task.WaitAsync(TimeSpan.FromSeconds(15)); await SettlePopupUiAsync(); }
            finally { NavigationService.Navigated -= Finished; }
        }
        async Task CheckScroll(string id, DependencyObject root)
        {
            await SettlePopupUiAsync(); var views = PopupDescendants(root).OfType<ScrollViewer>().ToArray();
            await Check(id, views.Length > 0 && views.All(view => view.VerticalScrollBarVisibility is ScrollBarVisibility.Hidden or ScrollBarVisibility.Disabled
                && view.HorizontalScrollBarVisibility is ScrollBarVisibility.Hidden or ScrollBarVisibility.Disabled) && !PopupDescendants(root).OfType<ScrollBar>().Any(bar => bar.IsVisible),
                new { Viewers = views.Select(ScrollFacts), ActiveViewers = ScrollChrome.ActiveViewers, VisibleBars = PopupDescendants(root).OfType<ScrollBar>().Count(bar => bar.IsVisible), Scope = "Allowed axes hidden after Loaded/Render/ContextIdle; previously disabled axes remain disabled. Scrolling range/offset checked separately." });
        }
    }
    private static async Task SettlePopupUiAsync()
    {
        await Application.Current.Dispatcher.InvokeAsync(() => ((MainWindow)Application.Current.MainWindow).UpdateLayout(), DispatcherPriority.Loaded);
        await Application.Current.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
        await Application.Current.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
        await Application.Current.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
    }
    private static object ScrollFacts(ScrollViewer view) => new { view.IsLoaded, view.IsVisible, Policy = ScrollChrome.Describe(view), Vertical = view.VerticalScrollBarVisibility.ToString(), Horizontal = view.HorizontalScrollBarVisibility.ToString(), ComputedVertical = view.ComputedVerticalScrollBarVisibility.ToString(), ComputedHorizontal = view.ComputedHorizontalScrollBarVisibility.ToString(), view.VerticalOffset, view.ScrollableHeight, view.ScrollableWidth };
    private async Task SystemPopupScrollProbeAsync()
    {
        await Login("neko-adm"); await Model.NavigateAsync<StaffAccountsPage>();
        var page = (StaffAccountsPage)NavigationService.Current!; var editor = page.AccountsEditor!;
        while (await editor.LoadMoreForQualificationAsync()) { }
        await SettlePopupUiAsync();
        var scroll = PopupDescendants(editor.AccountsGrid).OfType<ScrollViewer>().First(view => view.ScrollableHeight > 0);
        scroll.ScrollToEnd(); await SettlePopupUiAsync();
        await Check("focused-loaded-account-scroll-policy", scroll.IsLoaded && scroll.IsVisible && scroll.VerticalScrollBarVisibility == ScrollBarVisibility.Hidden
            && !PopupDescendants(editor.AccountsGrid).OfType<ScrollBar>().Any(bar => bar.IsVisible),
            new { Scroll = ScrollFacts(scroll), CurrentPage = NavigationService.Current?.GetType().Name, Accounts = new { Total = JsonSerializer.SerializeToElement(editor.Evidence()).GetProperty("Total").GetInt32() }, Bars = PopupDescendants(editor.AccountsGrid).OfType<ScrollBar>().Select(bar => new { bar.IsVisible, Visibility = bar.Visibility.ToString() }) });
    }
    private static void Execute(Button button)
    {
        if (!button.IsEnabled) throw new CheckFailure("Disabled actual WPF button: " + button.Content);
        if (button.Command is { } command) command.Execute(button.CommandParameter); else button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    private static async Task Wait(Func<bool> condition)
    { var clock = Stopwatch.StartNew(); while (!condition() && clock.Elapsed < TimeSpan.FromSeconds(15)) await Task.Delay(20); if (!condition()) throw new CheckFailure("Bounded popup/account UI wait"); }
    private static Button PopupButton(FrameworkElement root, string title)
    { root.UpdateLayout(); return PopupDescendants(root).OfType<Button>().Single(button => button.Content?.ToString() == title); }
    private static IEnumerable<DependencyObject> PopupDescendants(DependencyObject root)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        { var child = VisualTreeHelper.GetChild(root, index); yield return child; foreach (var nested in PopupDescendants(child)) yield return nested; }
    }
}
