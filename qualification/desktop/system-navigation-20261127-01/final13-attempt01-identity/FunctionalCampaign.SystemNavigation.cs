using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DungeonMarketplace.Core;
using NekoLib.Navigation;
using NekoLib.Navigation.Contracts.Pages;
using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private const string NavigationCustomer = "navigation-customer";

    private async Task SystemNavigationSetupAsync()
    {
        await Check("system-setup-normal-providers", !Runtime.DevelopmentToolsEnabled && Runtime.Serial is null,
            new { Runtime.DevelopmentToolsEnabled, SerialOpened = Runtime.Serial is not null, Scope = "Explicit new fixture setup; normal real ACE/SQL/public HTTP; zero hardware." });
        var credential = await DesktopCampaign.Credential(Runtime.DirectoryPath);
        var registered = await Model.AuthenticateAsync(true, "Navigation customer", NavigationCustomer, "navigation-customer@example.com", credential, Guid.NewGuid());
        if (!registered) throw new InvalidOperationException("The new navigation fixture must have no existing customer.");
        await Check("system-setup-customer-welcome-once", (await Wallet()).PostedCredits == 1000, new { Model.LastAuthenticationResult, Wallet = await Wallet() });
        await Login("neko-adm");
        var imported = Value(await Model.Work(token => Runtime.Market.ImportAsync(Model.Context("New navigation fixture: one live catalog identity, no stock"), new("dnd5eapi", "2014", "equipment", "rope-silk-50-feet"), "pt-BR", token)));
        var approved = Value(await Model.Work(token => Runtime.Market.ApproveAsync(Model.Context("New navigation fixture approved identity"), imported.ProductId, token)));
        Value(await Model.Work(token => Runtime.Market.SetPriceAsync(Model.Context("New navigation fixture price23"), imported.ProductId, 23, approved.Revision, token)));
        await Check("system-setup-product-no-units", (await Model.Work(token => Runtime.Market.GetSlotsAsync(token))).All(slot => slot.OnHand == 0 && slot.ProductId is null),
            new { imported.ProductId, imported.Source, Price = 23, Scope = "Fixture-only import/approval/price; no allocation, replenishment, purchase or diagnostic command." });
        await Converge();
    }

    private async Task SystemNavigationAsync()
    {
        var window = (MainWindow)app.MainWindow;
        var footerSystem = (Button)window.FindName("StaffButton");
        var footerBack = (Button)window.FindName("BackButton");
        var footerSignOut = (Button)window.FindName("SignOutButton");
        var descriptors = Model.Navigation!.Registry.AllDescriptors().Select(row => new
        {
            Page = row.PageType.Name, row.Name, Role = row.Role.ToString(), Reuse = row.ReusePolicy.ToString(),
            Load = row.LoadMode.ToString(), row.IdleTimeoutSeconds, Guard = row.Guard?.GetType().Name
        }).ToArray();
        var registry = Model.Navigation.Registry;
        var idle = registry.GetDescriptor(typeof(IdlePage));
        await Check("system-effective-attribute-policies", idle.Role == PageRole.Idle && idle.ReusePolicy == PageReusePolicy.StrongSingleton && idle.IdleTimeoutSeconds == 300
            && descriptors.Count(row => row.Role == "Idle") == 1
            && registry.GetDescriptor(typeof(HomePage)).ReusePolicy == PageReusePolicy.StrongSingleton
            && registry.GetDescriptor(typeof(SpringPage)).ReusePolicy == PageReusePolicy.WeakSingleton
            && registry.GetDescriptor(typeof(SpringPage)).LoadMode == NavigationLoadMode.LoadBeforeShow
            && registry.GetDescriptor(typeof(LockerPage)).ReusePolicy == PageReusePolicy.WeakSingleton
            && registry.GetDescriptor(typeof(LockerPage)).LoadMode == NavigationLoadMode.LoadInBackground
            && descriptors.Where(row => row.Page.StartsWith("Staff", StringComparison.Ordinal)).All(row => row.Reuse == "Transient"),
            new { Descriptors = descriptors, EffectiveInputOnlyTimeoutMs = MainWindow.TerminalIdleTimeoutMs, Scope = "Actual running registry descriptors built from public attributes; no ConfigurePages overrides." });

        await Model.SignOutAsync(); await Model.NavigateAsync<HomePage>();
        var beforeDenied = NavigationService.Current;
        foreach (var area in StaffNavigation.Destinations(Role.Superuser)) await NavigationService.SwitchPage(SystemRouteType(area));
        await Check("system-anonymous-disabled-and-route-denied", footerSystem.IsVisible && !footerSystem.IsEnabled && ReferenceEquals(beforeDenied, NavigationService.Current),
            new { FooterVisible = footerSystem.IsVisible, footerSystem.IsEnabled, Current = NavigationService.Current?.GetType().Name });
        var credential = await DesktopCampaign.Credential(Runtime.DirectoryPath);
        if (!await Model.AuthenticateAsync(false, "", NavigationCustomer, "", credential, Guid.NewGuid())) throw new InvalidOperationException("Missing prepared navigation customer.");
        await Model.NavigateAsync<HomePage>(); beforeDenied = NavigationService.Current;
        await Model.NavigateAsync<StaffPage>();
        foreach (var area in StaffNavigation.Destinations(Role.Superuser)) await NavigationService.SwitchPage(SystemRouteType(area));
        await Check("system-customer-disabled-and-routes-denied", footerSystem.IsVisible && !footerSystem.IsEnabled && ReferenceEquals(beforeDenied, NavigationService.Current) && (await Wallet()).PostedCredits == 1000,
            new { FooterVisible = footerSystem.IsVisible, footerSystem.IsEnabled, Current = NavigationService.Current?.GetType().Name, Wallet = await Wallet() });

        foreach (var username in new[] { "neko-op", "neko-adm", "neko-su" })
        {
            await Login(username); await Model.NavigateAsync<HomePage>();
            var role = Model.Session!.Role;
            await Press(footerSystem, typeof(StaffPage));
            var menu = (StaffPage)NavigationService.Current!;
            var menuButtons = SystemDescendants(menu).OfType<Button>().Select(button => button.Content?.ToString()).ToArray();
            var expected = StaffNavigation.Destinations(role);
            await Check("system-menu-" + role, footerSystem.IsEnabled && expected.All(menuButtons.Contains)
                && StaffNavigation.Destinations(Role.Superuser).Except(expected).All(area => !menuButtons.Contains(area))
                && !SystemDescendants(menu).Any(node => node is StaffStockPanel or StaffCatalogPanel or EmulatorDiagnosticPanel or TextBox or ComboBox)
                && !menuButtons.Contains("Sair da conta"),
                new { Role = role.ToString(), Expected = expected, Buttons = menuButtons, Page = menu.GetType().Name, Scope = "Actual lightweight menu and control tree; no hidden area forms." });
            if (role == Role.Operator)
            {
                await Model.NavigateAsync<StaffCatalogPage>(); await Model.NavigateAsync<StaffAccountsPage>();
                await Check("system-operator-admin-routes-denied", ReferenceEquals(menu, NavigationService.Current), new { Current = NavigationService.Current?.GetType().Name });
            }
            foreach (var area in expected)
            {
                var target = SystemRouteType(area);
                await Press(FindSystemButton((PageView)NavigationService.Current!, area), target);
                var page = (PageView)NavigationService.Current!;
                await Check("system-area-" + role + "-" + target.Name, !ReferenceEquals(menu, page) && menu.IsDisposed
                    && SystemDescendants(page).OfType<TextBlock>().Any(text => text.Text == area)
                    && SystemDescendants(page).OfType<StaffStockPanel>().Count() == (area == "Estoque" ? 1 : 0)
                    && SystemDescendants(page).OfType<StaffCatalogPanel>().Count() == (area == "Catálogo" ? 1 : 0),
                    new { Area = area, Page = page.GetType().Name, PreviousMenuDisposed = menu.IsDisposed, StockPanels = SystemDescendants(page).OfType<StaffStockPanel>().Count(), CatalogPanels = SystemDescendants(page).OfType<StaffCatalogPanel>().Count(), Input = "Programmatic actual WPF command/event, not native input" });
                await Press(footerBack, typeof(StaffPage));
                menu = (StaffPage)NavigationService.Current!;
                await Check("system-back-menu-" + role + "-" + target.Name, page.IsDisposed, new { Current = menu.GetType().Name, PreviousAreaDisposed = page.IsDisposed });
            }
            if (role == Role.Superuser)
            {
                await Press(FindSystemButton(menu, "Supervisão"), typeof(StaffSupervisionPage));
                var supervision = (StaffSupervisionPage)NavigationService.Current!;
                await Press(FindSystemButton(supervision, "Testes do emulador"), typeof(StaffEmulatorPage));
                await Check("system-emulator-route-preserved-without-actuation", SystemDescendants((PageView)NavigationService.Current!).OfType<EmulatorDiagnosticPanel>().Count() == 1 && Runtime.Serial is null,
                    new { Current = NavigationService.Current?.GetType().Name, Scope = "Superuser-only diagnostic page materialized; no emulator or channel command opened." });
                var areaPage = (PageView)NavigationService.Current!;
                await Press(footerSystem, typeof(StaffPage)); menu = (StaffPage)NavigationService.Current!;
                await Check("system-footer-from-area-opens-menu", areaPage.IsDisposed, new { Current = menu.GetType().Name, PreviousAreaDisposed = areaPage.IsDisposed });
            }
            await Press(footerBack, typeof(HomePage));
            await Check("system-menu-back-home-no-cycle-" + role, NavigationService.Current is HomePage, new { Current = NavigationService.Current?.GetType().Name });
        }

        await Login("neko-adm"); await Model.NavigateAsync<StaffStockPage>();
        var stockPage = (StaffStockPage)NavigationService.Current!; var stock = stockPage.StockEditor!;
        stock.Select(DispensingKind.Spring, 3); stock.SetDraft("quantity", "3"); stock.SetDraft("reason", "Unsent navigation draft");
        await Press(FindSystemButton(stockPage, "Cadastrar novo item no Catálogo"), typeof(StaffCatalogPage));
        var catalogPage = (StaffCatalogPage)NavigationService.Current!; var catalog = catalogPage.CatalogEditor!;
        var product = (await Model.Work(token => Runtime.Market.GetProductsAsync(token))).Single();
        catalog.ChooseProduct(product.ProductId); catalog.PriceDraft = "41";
        await Press(FindSystemButton(catalogPage, "Usar produto no Estoque • escolher posição"), typeof(StaffStockPage));
        stockPage = (StaffStockPage)NavigationService.Current!; stock = stockPage.StockEditor!;
        var stockEvidence = JsonSerializer.SerializeToElement(stock.Evidence());
        await Check("system-catalog-stock-exact-context", Model.StaffWorkspace.Stock is { Address: 3, Kind: DispensingKind.Spring } && Model.StaffWorkspace.Stock.ProductId == product.ProductId
            && stockEvidence.GetProperty("Quantity").GetString() == "3" && stockEvidence.GetProperty("DraftValues").GetProperty("reason").GetString() == "Unsent navigation draft"
            && stock.ServiceSubmissions == 0,
            new { Product = new { product.ProductId, product.Source }, Stock = stock.Evidence(), Input = "Programmatic actual navigation shortcut; no allocation or replenishment." });
        var orphanState = JsonSerializer.Serialize(new { CatalogProduct = Model.StaffWorkspace.Catalog.ProductId, Model.StaffWorkspace.Catalog.Notice, StockProduct = Model.StaffWorkspace.Stock.ProductId, Model.StaffWorkspace.Stock.PendingCatalogProductId });
        await catalog.UseStockAsync();
        await Check("system-orphan-catalog-cannot-navigate-or-publish", NavigationService.Current == stockPage
            && orphanState == JsonSerializer.Serialize(new { CatalogProduct = Model.StaffWorkspace.Catalog.ProductId, Model.StaffWorkspace.Catalog.Notice, StockProduct = Model.StaffWorkspace.Stock.ProductId, Model.StaffWorkspace.Stock.PendingCatalogProductId }),
            new { CatalogDisposed = catalogPage.IsDisposed, Current = NavigationService.Current?.GetType().Name });
        await Press(FindSystemButton(stockPage, "Cadastrar novo item no Catálogo"), typeof(StaffCatalogPage));
        catalogPage = (StaffCatalogPage)NavigationService.Current!; catalog = catalogPage.CatalogEditor!;
        await Check("system-stock-catalog-selection-and-draft", catalog.SelectedProduct?.ProductId == product.ProductId && catalog.PriceDraft == "41" && Model.StaffWorkspace.Stock.Address == 3,
            new { Catalog = catalog.Evidence(), Position = "S4", SavedPrice = product.PriceCredits, UnsavedDraft = catalog.PriceDraft });
        var savedQuantity = Model.StaffWorkspace.Stock.Quantity; stock.SetDraft("quantity", "999");
        await Check("system-orphan-stock-draft-rejected", Model.StaffWorkspace.Stock.Quantity == savedQuantity, new { StockPageDisposed = stockPage.IsDisposed, Model.StaffWorkspace.Stock.Quantity });
        await Press(footerBack, typeof(StaffPage)); await Press(footerBack, typeof(HomePage));
        await Check("system-shortcut-back-menu-home", NavigationService.Current is HomePage, new { Current = NavigationService.Current?.GetType().Name });
        var oldWorkspace = Model.StaffWorkspace;
        await Press(footerSignOut, typeof(IdlePage)); await Model.WaitForIdleCleanupAsync();
        await catalog.UseStockAsync();
        await Check("system-footer-logoff-clears-context", Model.Session is null && !ReferenceEquals(oldWorkspace, Model.StaffWorkspace)
            && Model.StaffWorkspace.Catalog.ProductId is null && Model.StaffWorkspace.Stock.PendingCatalogProductId is null && NavigationService.Current is IdlePage,
            new { Anonymous = Model.Session is null, WorkspaceReplaced = !ReferenceEquals(oldWorkspace, Model.StaffWorkspace), Current = NavigationService.Current?.GetType().Name });
        await Check("system-no-hardware-opened", Runtime.Serial is null && app.SerialObservations.Length == 0 && !Runtime.DevelopmentToolsEnabled,
            new { Runtime.DevelopmentToolsEnabled, Traffic = app.SerialObservations.Length, Scope = "Navigation campaign only; setup has separate result. No financial/stock/physical operation submitted." });
        await Converge();

        async Task Press(Button button, Type expected)
        {
            if (!button.IsEnabled) throw new InvalidOperationException("Disabled qualification button: " + button.Content);
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void Navigated(IPageView? from, IPageView to, NavigationArgs args)
            { if (to.GetType() == expected) completion.TrySetResult(); }
            NavigationService.Navigated += Navigated;
            try
            {
                if (button.Command is { } command) command.Execute(button.CommandParameter);
                else button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                // Current is published before load/enter/old-page cleanup. Wait for the
                // documented terminal instead of mistaking attachment for completion.
                await completion.Task.WaitAsync(TimeSpan.FromSeconds(15));
                window.UpdateLayout();
            }
            finally { NavigationService.Navigated -= Navigated; }
        }
    }

    private static Type SystemRouteType(string area) => area switch
    {
        "Estoque" => typeof(StaffStockPage), "Catálogo" => typeof(StaffCatalogPage), "Sincronização" => typeof(StaffSyncPage),
        "Retiradas incertas" => typeof(StaffUncertainPage), "Supervisão" => typeof(StaffSupervisionPage), "Contas e créditos" => typeof(StaffAccountsPage),
        _ => throw new ArgumentOutOfRangeException(nameof(area))
    };
    private static Button FindSystemButton(PageView page, string title) => SystemDescendants(page).OfType<Button>().Single(button => button.Content?.ToString() == title);
    private static IEnumerable<DependencyObject> SystemDescendants(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        { var child = VisualTreeHelper.GetChild(parent, index); yield return child; foreach (var descendant in SystemDescendants(child)) yield return descendant; }
    }
}
