using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DungeonMarketplace.Qualification;
using NekoLib.Navigation;
using NekoLib.Navigation.Contracts.Pages;
using NekoLib.Navigation.Metadata;
using NekoLib.Pipes;
using DungeonMarketplace.Core;
using NekoLib.Navigation.Contracts.Runtime;

namespace DungeonMarketplace.Desktop;

/// <summary>Explicit disposable-fixture endpoint. Never installed by normal startup or production Inspection.</summary>
internal sealed class QualificationBridge : IAsyncDisposable
{
    private const string Repository = "C:\\Users\\Nekovih\\dev\\DungeonMarketplace";
    private readonly App _app;
    private readonly PipeServer _server;
    private readonly byte[] _capability = RandomNumberGenerator.GetBytes(32);
    private readonly string _leasePath;
    private readonly SemaphoreSlim _gate = new(1, 1);
    // Correlation retains only a safe completion marker, never a privileged read payload.
    private readonly Dictionary<Guid, (string Hash, bool Ok, string Code)> _completed = [];
    private object? _lastNavigation;
    private IReadOnlyList<BridgeAssemblyIdentity> _assemblies = [];
    private DateTimeOffset _diagnosticUntil;
    private long _sequence;
    private bool _disposed;
    private Task? _publicPurchase;
    private long _purchaseGeneration;
    private QualificationBridge(App app, string leasePath, string pipe)
    {
        _app = app; _leasePath = leasePath;
        _server = new PipeServer(new PipeServerOptions { PipeName = pipe, AccessPolicy = PipeAccessPolicy.CurrentUserOnly, MaxMessageBytes = 64 * 1024, MaxClients = 2 });
        _server.Map("qualification.command", HandleAsync);
        NavigationService.Navigated += OnNavigated;
    }
    private void OnNavigated(IPageView? from, IPageView to, NavigationArgs args)
    { _lastNavigation = new { From = from?.GetType().Name, To = to.GetType().Name, args.IsBackNavigation, LifecycleCompleted = true }; }

    internal static async Task<QualificationBridge> StartAsync(App app, string run, string requestedLease)
    {
        var fixture = Path.GetFullPath(app.Runtime!.DirectoryPath);
        var executable = Path.GetFullPath(Environment.ProcessPath!);
        var allowedBuildRoot = Path.Combine(Repository, "work", "desktop-publish") + Path.DirectorySeparatorChar;
        var allowedFixtureRoot = Path.Combine(Repository, "work", "fresh-demo") + Path.DirectorySeparatorChar;
        var allowedRunRoots = new[] { "mcp-navigation-history-20261128-01", "stock-inline-restock-20261128-01", "catalog-allocation-20261128-01", "nekolib-2-migration-20261128-01" }.Select(name => Path.Combine(Repository, "qualification", "desktop", name) + Path.DirectorySeparatorChar);
        var lease = Path.GetFullPath(requestedLease); run = Path.GetFullPath(run);
        if (!DemoRuntime.IsMarkedSynthetic(fixture) || !fixture.StartsWith(allowedFixtureRoot, StringComparison.OrdinalIgnoreCase)
            || !executable.StartsWith(allowedBuildRoot, StringComparison.OrdinalIgnoreCase)
            || !System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(Path.GetDirectoryName(executable)!), @"^fresh-demo-delivery-20261128-(?:15b?|16b?|17|18|19)(?:-candidate\d+)?$", System.Text.RegularExpressions.RegexOptions.CultureInvariant)
            || !allowedRunRoots.Any(root => run.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            || !lease.StartsWith(run + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || File.Exists(lease))
            throw new InvalidOperationException("Bridge requires an explicit delivery15/16/17/18/19 publication, marked disposable fixture and new run-owned lease.");
        var pipe = "DungeonMarketplace.Qualification." + Environment.ProcessId + "." + Guid.NewGuid().ToString("N");
        var bridge = new QualificationBridge(app, lease, pipe);
        var identities = new List<BridgeAssemblyIdentity>();
        foreach (var assembly in new[] { typeof(App).Assembly, typeof(SlotSnapshot).Assembly, typeof(DungeonMarketplace.Persistence.Marketplace).Assembly, typeof(DungeonMarketplace.Integrations.SerialControllerAdapter).Assembly })
        {
            await using var managedFile = File.OpenRead(assembly.Location);
            identities.Add(new(assembly.Location, Convert.ToHexString(await SHA256.HashDataAsync(managedFile)), assembly.ManifestModule.ModuleVersionId.ToString("D")));
        }
        bridge._assemblies = identities.AsReadOnly();
        await using var image = File.OpenRead(executable);
        var descriptor = new BridgeLease { Pid = Environment.ProcessId, Executable = executable, ExecutableSha256 = Convert.ToHexString(await SHA256.HashDataAsync(image)),
            PipeName = pipe, Capability = Convert.ToHexString(bridge._capability), RunDirectory = run, Fixture = fixture, TerminalId = app.Runtime.Configuration.TerminalId, ManagedAssemblies = bridge._assemblies };
        var bytes = JsonSerializer.SerializeToUtf8Bytes(descriptor);
        try { await File.WriteAllBytesAsync(lease, ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser)); bridge._server.Start(); }
        catch { await bridge.DisposeAsync(); throw; }
        finally { CryptographicOperations.ZeroMemory(bytes); }
        return bridge;
    }

    private async Task<PipeMessage> HandleAsync(PipeMessage message, CancellationToken token)
    {
        BridgeRequest? request = null;
        try
        {
            request = message.Data?.Deserialize<BridgeRequest>();
            if (_disposed || request is null || request.RequestId == Guid.Empty || request.Capability.Length != 64
                || !CryptographicOperations.FixedTimeEquals(Convert.FromHexString(request.Capability), _capability)) return Envelope(Reply(false, "Unauthorized", Guid.Empty, new { }));
            request.Capability = "";
            if (request.Arguments.GetRawText().Length > 8192) return Envelope(Reply(false, "InputTooLarge", request.RequestId, new { }));
            var hash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { request.Operation, request.Arguments })));
            await _gate.WaitAsync(token);
            try
            {
                if (_completed.TryGetValue(request.RequestId, out var prior)) return Envelope(prior.Hash == hash
                    ? Reply(prior.Ok, "AlreadyCompleted", request.RequestId, new { OriginalCode = prior.Code, PayloadRedacted = true, Reconciliation = "Query current authorized state; the admitted action was not replayed." })
                    : Reply(false, "CorrelationConflict", request.RequestId, new { }));
                if (_completed.Count >= 4096) return Envelope(Reply(false, "RunRequestLimit", request.RequestId, new { }));
                // Once admitted, do not cancel/replay an action because its client disconnected.
                var reply = await _app.Dispatcher.InvokeAsync(() => ExecuteAsync(request)).Task.Unwrap();
                _completed.Add(request.RequestId, (hash, reply.Ok, reply.Code)); return Envelope(reply);
            }
            finally { _gate.Release(); }
        }
        catch (Exception exception) when (exception is JsonException or FormatException or OperationCanceledException or InvalidOperationException)
        { return Envelope(Reply(false, exception is OperationCanceledException ? "CancelledBeforeAdmission" : "InvalidRequest", request?.RequestId ?? Guid.Empty, new { })); }
    }

    private static PipeMessage Envelope(BridgeReply reply)
    {
        if (JsonSerializer.SerializeToUtf8Bytes(reply).Length > 48 * 1024)
            reply = reply with { Ok = false, Code = "OutputTooLarge", Data = JsonSerializer.SerializeToElement(new { Advice = "Narrow the query or reduce pageSize. No partial success or silent business truncation." }) };
        return new() { Ok = true, Data = JsonSerializer.SerializeToElement(reply) };
    }
    private BridgeReply Reply(bool ok, string code, Guid request, object data) => new(ok, code, request, Environment.ProcessId, Interlocked.Increment(ref _sequence), JsonSerializer.SerializeToElement(data));

    private async Task<BridgeReply> ExecuteAsync(BridgeRequest request)
    {
        var window = (MainWindow)_app.MainWindow; var model = _app.Model!;
        var args = request.Arguments;
        if (window.IsChromeBlocked && request.Operation is "navigate" or "back" or "menu" or "login" or "logout")
            return Reply(false, "ModalOpen", request.RequestId, new { });
        switch (request.Operation)
        {
            case "snapshot":
                await SettleAsync();
                var displayBindings = (NavigationService.Current as StaffAreaPage)?.HistoryEditor is { } displayPanel ? await displayPanel.ReadDisplayBindingsAsync() : null;
                return Reply(true, "Snapshot", request.RequestId, Snapshot(displayBindings));
            case "controls":
                var controlsRoot = NavigationService.Current as DependencyObject;
                var controls = controlsRoot is null ? [] : Descendants(controlsRoot).OfType<FrameworkElement>().Where(item => item.IsLoaded && item.IsVisible).ToArray();
                return Reply(true, "Controls", request.RequestId, new { Page = NavigationService.Current?.GetType().Name,
                    Buttons = controls.OfType<Button>().Take(80).Select(button => new { Label = button.Content as string ?? (button.Content as TextBlock)?.Text, button.IsEnabled, Width = button.ActualWidth, Height = button.ActualHeight }),
                    Headings = controls.OfType<TextBlock>().Where(text => text.FontFamily.Source == "Georgia").Select(text => text.Text).Take(12),
                    Fields = controls.OfType<TextBox>().Take(20).Select(field => new { Name = System.Windows.Automation.AutomationProperties.GetName(field), field.IsEnabled, field.MaxLength, ValueOmitted = true }) });
            case "wait":
                var waitPage = args.GetProperty("page").GetString(); var waitMs = args.GetProperty("timeoutMs").GetInt32();
                var waitCondition = args.GetProperty("condition").GetString();
                if (waitMs is < 0 or > 5000 || !_app.Model!.Navigation!.Registry.AllDescriptors().Any(row => row.PageType.Name == waitPage)) return Reply(false, "InvalidWait", request.RequestId, new { });
                if (waitCondition is not ("page" or "history-complete" or "diagnostic-complete")) return Reply(false, "InvalidWait", request.RequestId, new { });
                bool WaitSatisfied() => NavigationService.Current?.GetType().Name == waitPage && (waitCondition == "page"
                    || waitCondition == "history-complete" && (NavigationService.Current as StaffAreaPage)?.HistoryEditor?.Complete == true
                    || waitCondition == "diagnostic-complete" && DateTimeOffset.UtcNow >= _diagnosticUntil);
                var waitTimer = System.Diagnostics.Stopwatch.StartNew();
                while (!WaitSatisfied() && waitTimer.ElapsedMilliseconds < waitMs) await Task.Delay(20);
                await SettleAsync(); return Reply(WaitSatisfied(), "BoundedWait", request.RequestId, Snapshot());
            case "guard":
                if (window.IsChromeBlocked) return Reply(false, "ModalOpen", request.RequestId, new { });
                var requestedType = args.GetProperty("route").GetString() switch
                {
                    "history" => typeof(StaffHistoryPage), "spring-maintenance" => typeof(StaffSpringMaintenancePage), "locker-maintenance" => typeof(StaffLockerMaintenancePage),
                    "emulator" => typeof(StaffEmulatorPage), "stock" => typeof(StaffStockPage), "catalog" or "allocation" => typeof(StaffAllocationPage), "catalog-api" => typeof(StaffCatalogApiPage), "sync" => typeof(StaffSyncPage),
                    "uncertain" => typeof(StaffUncertainPage), "supervision" => typeof(StaffSupervisionPage), "controllers" => typeof(StaffControllerConfigurationPage), "accounts" => typeof(StaffAccountsPage), _ => null
                };
                if (requestedType is null) return Reply(false, "RouteUnavailable", request.RequestId, new { });
                var navigation = await NavigationService.SwitchPage(requestedType);
                await SettleAsync(); return Reply(true, "GuardEvaluated", request.RequestId, new { Allowed = navigation.Succeeded, navigation.WasRedirected, State = Snapshot() });
            case "accounts":
                var accounts = await model.Work(token => model.Runtime.Market.BrowseAccountsAsync(model.Session?.SessionId ?? Guid.Empty,
                    new AccountBrowseQuery(args.GetProperty("search").GetString() ?? "", args.GetProperty("offset").GetInt32(), args.GetProperty("pageSize").GetInt32()), token));
                return Reply(accounts.Value is not null, accounts.Code.ToString(), request.RequestId, new { Page = accounts.Value });
            case "inventory":
                var inventory = await model.Work(async token => (await model.Runtime.Market.GetSlotsAsync(token), await model.Runtime.Market.GetProductsAsync(token)));
                var filter = args.GetProperty("kind").GetString();
                if (filter is not ("All" or "Spring" or "Locker")) return Reply(false, "InvalidKind", request.RequestId, new { });
                return Reply(true, "Inventory", request.RequestId, new { Slots = inventory.Item1.Where(row => filter == "All" || row.Kind.ToString() == filter).Select(row => new { Slot = row,
                    Product = inventory.Item2.FirstOrDefault(product => product.ProductId == row.ProductId)?.Name,
                    ProductPriceCredits = inventory.Item2.FirstOrDefault(product => product.ProductId == row.ProductId)?.PriceCredits }) });
            case "history":
                var query = args.Deserialize<HistoryQuery>() ?? throw new JsonException();
                var history = await model.Work(token => model.Runtime.Market.BrowseHistoryAsync(model.Session?.SessionId ?? Guid.Empty, query, token));
                return Reply(history.Value is not null, history.Code.ToString(), request.RequestId, new { Page = history.Value });
            case "field":
                if (window.IsChromeBlocked) return Reply(false, "ModalOpen", request.RequestId, new { });
                var targetField = args.GetProperty("target").GetString(); var field = args.GetProperty("field").GetString() ?? ""; var value = args.GetProperty("value").GetString() ?? "";
                var currentArea = NavigationService.Current as StaffAreaPage;
                var applied = targetField switch
                {
                    "controller-spring" or "controller-locker" => currentArea?.SetControllerConfigurationField(targetField, field, value) == true,
                    "history" => currentArea?.HistoryEditor?.SetField(field, value) == true,
                    "stock" => currentArea?.StockEditor?.TrySetNavigationDraft(field, value) == true,
                    "allocation" => currentArea?.AllocationEditor is { } allocationFields && (field == "product" ? value == "" ? allocationFields.ChooseProduct(null) : Guid.TryParse(value, out var catalogProduct) && allocationFields.ChooseProduct(catalogProduct) : allocationFields.SetField(field, value)),
                    "catalog-api" => field == "filter" && currentArea?.CatalogApiEditor?.SetFilter(value) == true,
                    "qualification" => field == "reason" && currentArea?.SetQualificationReason(value) == true,
                    "maintenance" => currentArea?.MaintenanceEditor?.SetField(field, value) == true,
                    _ => false
                };
                await SettleAsync(); return Reply(applied, applied ? "FieldSet" : "FieldUnavailable", request.RequestId, Snapshot());
            case "select":
                if (window.IsChromeBlocked) return Reply(false, "ModalOpen", request.RequestId, new { });
                var targetSelect = args.GetProperty("target").GetString(); var address = args.GetProperty("address").GetInt32();
                var area = NavigationService.Current as StaffAreaPage;
                if (targetSelect == "spring" && NavigationService.Current is SpringPage spring && spring.SelectChannel(address, args.GetProperty("quantity").GetInt32())) { }
                else if (targetSelect == "locker" && NavigationService.Current is LockerPage locker && await locker.SelectAddressAsync(address)) { }
                else if (targetSelect == "maintenance" && area?.MaintenanceEditor is { } maintenance && maintenance.Select(address)) { }
                else if (targetSelect == "stock" && area?.StockEditor is { } stock && Enum.TryParse<DispensingKind>(args.GetProperty("kind").GetString(), out var kind) && Enum.IsDefined(kind) && address >= 0 && address < (kind == DispensingKind.Spring ? 16 : 25) && stock.SelectFromVisibleControl(kind, address)) { }
                else if (targetSelect == "allocation" && area?.AllocationEditor is { } allocationSelector && Enum.TryParse<DispensingKind>(args.GetProperty("kind").GetString(), out var allocationKind) && Enum.IsDefined(allocationKind) && address >= 0 && address < (allocationKind == DispensingKind.Spring ? 16 : 25)) allocationSelector.Select(allocationKind, address);
                else return Reply(false, "SelectionUnavailable", request.RequestId, new { });
                await SettleAsync(); return Reply(true, "Selected", request.RequestId, Snapshot());
            case "allocation-combo":
                if (window.IsChromeBlocked) return Reply(false, "ModalOpen", request.RequestId, new { });
                var comboApplied = (NavigationService.Current as StaffAreaPage)?.AllocationEditor?.SetProductComboOpen(args.GetProperty("open").GetBoolean()) == true;
                await SettleAsync(); return Reply(comboApplied, comboApplied ? "AllocationComboChanged" : "AllocationComboUnavailable", request.RequestId, Snapshot());
            case "catalog-query":
                if (window.IsChromeBlocked) return Reply(false, "ModalOpen", request.RequestId, new { });
                var queryApplied = (NavigationService.Current as StaffAreaPage)?.CatalogApiEditor?.ChooseQuery(args.GetProperty("route").GetInt32(), args.GetProperty("language").GetString() ?? "") == true;
                await SettleAsync(); return Reply(queryApplied, queryApplied ? "CatalogQueryChanged" : "CatalogQueryUnavailable", request.RequestId, Snapshot());
            case "catalog-select":
                if (window.IsChromeBlocked) return Reply(false, "ModalOpen", request.RequestId, new { });
                var memberApplied = (NavigationService.Current as StaffAreaPage)?.CatalogApiEditor?.SelectMember(args.GetProperty("index").GetString() ?? "", args.GetProperty("selected").GetBoolean()) == true;
                await SettleAsync(); return Reply(memberApplied, memberApplied ? "CatalogMemberSelected" : "CatalogMemberUnavailable", request.RequestId, Snapshot());
            case "purchase":
                var purchaseAction = args.GetProperty("action").GetString();
                if (model.Runtime.Serial?.IsVerifiedEmulator != true) return Reply(false, "VerifiedEmulatorRequired", request.RequestId, new { });
                if (purchaseAction == "open")
                {
                    if (window.IsChromeBlocked || _publicPurchase is { IsCompleted: false } || model.Session is null) return Reply(false, "PurchaseUnavailable", request.RequestId, Snapshot());
                    _purchaseGeneration = model.Generation;
                    _publicPurchase = NavigationService.Current is SpringPage publicSpring ? publicSpring.BeginActualPurchase() : NavigationService.Current is LockerPage publicLocker ? publicLocker.BeginActualPurchase() : null;
                    if (_publicPurchase is null) return Reply(false, "PurchaseUnavailable", request.RequestId, Snapshot());
                    await WaitForModalAsync(() => window.ConfirmationDialog is not null || _publicPurchase.IsCompleted);
                    await SettleAsync(); return Reply(window.ConfirmationDialog is not null, window.ConfirmationDialog is not null ? "PurchaseConfirmationShown" : "PurchaseUnavailable", request.RequestId, Snapshot());
                }
                if (purchaseAction is not ("confirm" or "cancel") || _publicPurchase is not { IsCompleted: false } || _purchaseGeneration != model.Generation || window.ConfirmationDialog is not { } purchaseDialog || !purchaseDialog.CompleteActual(purchaseAction == "confirm"))
                    return Reply(false, "PurchaseConfirmationUnavailable", request.RequestId, Snapshot());
                await _publicPurchase.WaitAsync(TimeSpan.FromSeconds(45)); await SettleAsync();
                return Reply(true, purchaseAction == "confirm" ? "PurchaseControllerCompleted" : "PurchaseCancelled", request.RequestId, Snapshot());
            case "stock-step":
                if (window.IsChromeBlocked) return Reply(false, "ModalOpen", request.RequestId, new { });
                var stepAddress = args.GetProperty("address").GetInt32(); var delta = args.GetProperty("delta").GetInt32();
                var stepped = (NavigationService.Current as StaffAreaPage)?.StockEditor?.Step(DispensingKind.Spring, stepAddress, delta) == true;
                await SettleAsync(); return Reply(stepped, stepped ? "DraftStepped" : "StepUnavailable", request.RequestId, Snapshot());
            case "stock-action":
                if (window.IsChromeBlocked) return Reply(false, "ModalOpen", request.RequestId, new { });
                var stockAction = args.GetProperty("action").GetString(); var stockAddress = args.GetProperty("address").GetInt32();
                if (!Enum.TryParse<DispensingKind>(args.GetProperty("kind").GetString(), out var stockKind) || !Enum.IsDefined(stockKind) || stockAddress < 0 || stockAddress >= (stockKind == DispensingKind.Spring ? 16 : 25)
                    || (NavigationService.Current as StaffAreaPage)?.StockEditor is not { } stockActions) return Reply(false, "StockActionUnavailable", request.RequestId, new { });
                if (stockAction == "note-open")
                {
                    if (!stockActions.BeginNote(stockKind, stockAddress)) return Reply(false, "StockActionUnavailable", request.RequestId, Snapshot());
                    await WaitForModalAsync(() => window.StockNoteDialog is not null);
                }
                else if (stockAction == "save" && stockActions.CanSave(stockKind, stockAddress)) { stockActions.CapturePreSaveForQualification(stockKind, stockAddress); await stockActions.SaveRestockAsync(stockKind, stockAddress); }
                else if (stockAction == "cancel" && stockActions.CancelDraft(stockKind, stockAddress)) { }
                else return Reply(false, "StockActionUnavailable", request.RequestId, new { });
                await SettleAsync(); return Reply(true, "StockActionCompleted", request.RequestId, Snapshot());
            case "stock-note":
                if (window.StockNoteDialog is not { } notePrompt) return Reply(false, "NotePromptUnavailable", request.RequestId, new { });
                var noteAction = args.GetProperty("action").GetString();
                if (noteAction == "set") { if (!notePrompt.SetNote(args.GetProperty("value").GetString() ?? "")) return Reply(false, "NoteFieldUnavailable", request.RequestId, new { }); }
                else if (noteAction == "use") notePrompt.UseNote();
                else if (noteAction == "cancel") notePrompt.CancelNote();
                else return Reply(false, "NoteActionUnavailable", request.RequestId, new { });
                await SettleAsync(); return Reply(true, "NoteActionCompleted", request.RequestId, Snapshot());
            case "invoke":
                var command = args.GetProperty("command").GetString(); var activeArea = NavigationService.Current as StaffAreaPage;
                if (window.IsChromeBlocked && command is not ("auth.cancel" or "accounts.create-cancel")) return Reply(false, "ModalOpen", request.RequestId, new { });
                if (command == "history.apply" && activeArea?.HistoryEditor is { } historyPanel) await historyPanel.ApplyAsync();
                else if (command == "controllers.save" && activeArea is StaffControllerConfigurationPage controllerPage) await controllerPage.SaveControllerConfigurationForQualificationAsync();
                else if (command == "controllers.probe" && activeArea is StaffControllerConfigurationPage probePage) await probePage.ProbeControllerConnectionsForQualificationAsync();
                else if (command == "controllers.cancel" && activeArea is StaffControllerConfigurationPage) await NavigationService.GoBackAsync();
                else if (command == "history.load-more" && activeArea?.HistoryEditor is { } nextHistory) await nextHistory.LoadMoreAsync();
                else if (command == "accounts.load-more" && activeArea?.AccountsEditor is { } nextAccounts) await nextAccounts.LoadMoreForQualificationAsync();
                else if (command == "accounts.create-open" && activeArea?.AccountsEditor is { } createAccounts && createAccounts.BeginCreateForQualification()) await WaitForModalAsync(() => window.AccountDialog is not null);
                else if (command == "accounts.create-cancel" && window.AccountDialog is { } accountDialog && accountDialog.CancelForQualification()) { }
                else if (command == "stock.refresh" && activeArea?.StockEditor is not null) { await activeArea.RefreshStockForQualificationAsync(); }
                else if (command == "allocation.refresh" && activeArea?.AllocationEditor is { } allocationRefresh) await allocationRefresh.RefreshAsync();
                else if (command == "allocation.save" && activeArea?.AllocationEditor is { } allocationSave) await allocationSave.SaveAsync();
                else if (command == "allocation.cancel" && activeArea?.AllocationEditor is { } allocationCancel) allocationCancel.Cancel();
                else if (command == "allocation.wheel-down" && activeArea?.AllocationEditor is { } allocationWheel) allocationWheel.WheelProductsForQualification();
                else if (command == "allocation.review" && activeArea?.AllocationEditor is { } allocationReview) allocationReview.Review();
                else if (command == "allocation.open-api" && model.Session?.Role == Role.Superuser && activeArea?.AllocationEditor is { } allocationApi) await allocationApi.OpenApiAsync();
                else if (command == "allocation.open-stock" && activeArea?.AllocationEditor is { } allocationStock) await allocationStock.OpenStockAsync();
                else if (command == "catalog-api.search" && activeArea?.CatalogApiEditor is { } apiSearch) await apiSearch.DiscoverAsync();
                else if (command == "catalog-api.wheel-down" && activeArea?.CatalogApiEditor is { } apiWheel) apiWheel.WheelMembersForQualification();
                else if (command == "catalog-api.import" && activeArea?.CatalogApiEditor is { } apiImport) await apiImport.ImportSelectedAsync();
                else if (command == "catalog-api.download" && activeArea?.CatalogApiEditor is { } apiDownload) await apiDownload.DownloadAsync();
                else if (command == "qualification.client-toggle" && activeArea is StaffQualificationPage availabilityPage) await availabilityPage.ToggleClientAvailabilityAsync();
                else if (command == "stock.review-pre-save-for-test" && activeArea?.StockEditor?.ReviewPreSaveForQualification() == true) { }
                else if (command == "maintenance.refresh" && activeArea?.MaintenanceEditor is { } refreshMaintenance) await refreshMaintenance.RefreshAsync();
                else if (command == "maintenance.toggle" && activeArea?.MaintenanceEditor is { } toggleMaintenance) await toggleMaintenance.ToggleAsync();
                else if (command == "session.expire-current-for-test" && model.Session is { } ownSession) model.Runtime.Market.Logout(ownSession.SessionId);
                else if (command == "auth.open" && model.Session is null) _ = model.Run(async () => { await model.EnsureLoginAsync(); });
                else if (command == "auth.cancel" && window.AuthenticationEvidence().Length > 0) model.Navigation!.Services.Get<IDialogService>().CloseAll();
                else if (command == "help.open" && model.Session?.Role >= Role.Operator) _ = model.Run(async () => { await NavigationService.ShowPopoverAsync<StaffHelpPopover>(); });
                else if (command == "help.close") model.Navigation!.Services.Get<IPopoverService>().CloseAll();
                else if (command == "sync.now" && activeArea is StaffSyncPage syncPage)
                {
                    var synchronized = await syncPage.SynchronizeNowAsync();
                    return Reply(synchronized is not null, synchronized is null ? "CommandUnavailable" : "Synchronized", request.RequestId, new { Sync = synchronized, State = Snapshot() });
                }
                else if (command is "diagnostic.spring.0" or "diagnostic.locker.0" && activeArea is StaffEmulatorPage && activeArea.Diagnostics is { } diagnosticPanel)
                {
                    if (model.Session?.Role != Role.Superuser || model.Runtime.Serial?.IsVerifiedEmulator != true) return Reply(false, "VerifiedEmulatorRequired", request.RequestId, new { });
                    var diagnostic = await diagnosticPanel.RunAsync([new EmulatorDiagnosticTarget(command == "diagnostic.spring.0" ? DispensingKind.Spring : DispensingKind.Locker, 0)]);
                    if (diagnostic.Value?.BusyUntilUtc > _diagnosticUntil) _diagnosticUntil = diagnostic.Value.BusyUntilUtc;
                    await SettleAsync(); return Reply(diagnostic.Code == ResultCode.Succeeded, diagnostic.Code.ToString(), request.RequestId, new { Diagnostic = diagnostic.Value, Counters = model.Runtime.Serial.Counters, State = Snapshot() });
                }
                else return Reply(false, "CommandUnavailable", request.RequestId, new { Allowed = new[] { "history.apply", "history.load-more", "accounts.load-more", "accounts.create-open", "accounts.create-cancel", "stock.refresh", "stock.review-pre-save-for-test", "allocation.refresh", "allocation.save", "allocation.cancel", "allocation.review", "allocation.open-api", "allocation.open-stock", "catalog-api.search", "catalog-api.import", "catalog-api.download", "maintenance.refresh", "maintenance.toggle", "auth.open", "auth.cancel", "help.open", "help.close", "session.expire-current-for-test", "diagnostic.spring.0", "diagnostic.locker.0", "sync.now" }, MotorLockTestNotExposed = true });
                await SettleAsync(); return Reply(true, "CommandCompleted", request.RequestId, Snapshot());
            case "emulator-state":
                if (NavigationService.Current is not StaffEmulatorPage || model.Session?.Role != Role.Superuser || model.Runtime.Serial?.IsVerifiedEmulator != true) return Reply(false, "VerifiedEmulatorRequired", request.RequestId, new { });
                var stateAddress = args.GetProperty("address").GetInt32(); if (stateAddress is < 0 or > 24) return Reply(false, "InvalidAddress", request.RequestId, new { });
                var indicatorState = await model.Work(token => model.Runtime.Serial.ReadLockerIndicatorAsync(stateAddress, token));
                return Reply(indicatorState is not null, indicatorState is null ? "StateUnavailable" : "EmulatorState", request.RequestId, new { Indicator = indicatorState, Counters = model.Runtime.Serial.Counters });
            case "navigate":
                var route = args.GetProperty("route").GetString();
                if (window.IsChromeBlocked) return Reply(false, "ModalOpen", request.RequestId, Snapshot());
                window.CloseSystemMenu(false);
                if (route == "home") await model.NavigateAsync<HomePage>();
                else if (route == "spring") await model.NavigateAsync<SpringPage>();
                else if (route == "locker") await model.NavigateAsync<LockerPage>();
                else if (route == "account") await model.NavigateAsync<WalletPage>();
                else if (route is not null && StaffNavigation.CanOpen(route, model.Session?.Role, model.Runtime.DevelopmentToolsEnabled)) await StaffNavigation.OpenAsync(route);
                else return Reply(false, "RouteDenied", request.RequestId, Snapshot());
                await SettleAsync(); return Reply(true, "NavigationCompleted", request.RequestId, Snapshot());
            case "menu":
                if (model.Session?.Role is not >= Role.Operator) return Reply(false, "FooterDisabled", request.RequestId, Snapshot());
                window.ToggleSystemMenu(); await SettleAsync(); return Reply(true, "Menu", request.RequestId, Snapshot());
            case "back": await window.GoBackFromChromeAsync(); await SettleAsync(); return Reply(true, "BackCompleted", request.RequestId, Snapshot());
            case "logout": await model.SignOutAsync(); await SettleAsync(); return Reply(true, "SignedOut", request.RequestId, Snapshot());
            case "login":
                if (model.Session is not null) return Reply(false, "SignOutRequired", request.RequestId, new { });
                var username = args.GetProperty("username").GetString() ?? "";
                var reference = args.GetProperty("credentialRef").GetString();
                if (username.Length > 64 || reference is not ("staff-seed" or "fixture-customer")) return Reply(false, "CredentialReferenceDenied", request.RequestId, new { });
                var password = reference == "staff-seed" ? "123456" : await ExistingFixtureCredentialAsync();
                try { var success = await model.AuthenticateAsync(false, "", username, "", password, Guid.NewGuid()); await SettleAsync(); return Reply(success, success ? "Authenticated" : "AuthenticationRejected", request.RequestId, Snapshot()); }
                finally { password = ""; }
            case "scroll":
                var offset = args.GetProperty("offset").GetDouble(); if (!double.IsFinite(offset)) return Reply(false, "InvalidOffset", request.RequestId, new { });
                var target = args.GetProperty("target").GetString();
                var current = NavigationService.Current as DependencyObject;
                var viewers = current is null ? [] : Descendants(current).OfType<ScrollViewer>().Where(item => item.IsLoaded && item.IsVisible && item.ScrollableHeight > 0).ToArray();
                var accountsRoot = (NavigationService.Current as StaffAreaPage)?.AccountsEditor?.AccountsGrid;
                var historyRoot = (NavigationService.Current as StaffAreaPage)?.HistoryEditor?.EntriesList;
                var selected = target == "history" && historyRoot is not null ? Descendants(historyRoot).OfType<ScrollViewer>().FirstOrDefault(item => item.IsLoaded && item.IsVisible)
                    : target == "accounts" && accountsRoot is not null ? Descendants(accountsRoot).OfType<ScrollViewer>().FirstOrDefault(item => item.IsLoaded && item.IsVisible)
                    : target == "catalog-results" ? (NavigationService.Current as StaffAreaPage)?.CatalogApiEditor?.MembersScroll
                    : target == "product-picker" ? (NavigationService.Current as StaffAreaPage)?.AllocationEditor?.ProductPickerScroll
                    : target == "page" ? viewers.FirstOrDefault() : target == "channels" && NavigationService.Current is SpringPage ? viewers.FirstOrDefault() : null;
                if (selected is null) return Reply(false, "ScrollTargetUnavailable", request.RequestId, Snapshot());
                selected.ScrollToVerticalOffset(Math.Clamp(offset, 0, selected.ScrollableHeight)); await SettleAsync(); return Reply(true, "Scrolled", request.RequestId, new { Target = target, Viewer = selected.GetType().Name, selected.VerticalOffset, selected.ScrollableHeight, State = Snapshot() });
            case "close":
                _ = _app.Dispatcher.BeginInvoke(async () => { await Task.Delay(150); await _app.StopAsync(); });
                return Reply(true, "GracefulCloseScheduled", request.RequestId, new { });
            default: return Reply(false, "UnknownOperation", request.RequestId, new { Allowed = new[] { "snapshot", "navigate", "menu", "login", "logout", "scroll", "close" } });
        }
    }

    private async Task<string> ExistingFixtureCredentialAsync()
    {
        var bytes = ProtectedData.Unprotect(await File.ReadAllBytesAsync(Path.Combine(_app.Runtime!.DirectoryPath, "synthetic-account.dpapi")), null, DataProtectionScope.CurrentUser);
        try { return System.Text.Encoding.UTF8.GetString(bytes); } finally { CryptographicOperations.ZeroMemory(bytes); }
    }
    private async Task WaitForModalAsync(Func<bool> shown)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while (!shown() && timer.ElapsedMilliseconds < 2000) { await SettleAsync(); if (!shown()) await Task.Delay(20); }
        if (!shown()) throw new TimeoutException("The actual modal did not finish showing within the bounded wait.");
    }
    private async Task SettleAsync()
    {
        await _app.Dispatcher.InvokeAsync(() => _app.MainWindow.UpdateLayout(), DispatcherPriority.Loaded);
        await _app.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
        await _app.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
    }
    private object Snapshot(object? historyDisplayBindings = null)
    {
        var model = _app.Model!; var window = (MainWindow)_app.MainWindow;
        var context = model.Navigation!;
        return new { Pid = Environment.ProcessId, model.Runtime.Configuration.TerminalId, Page = NavigationService.Current?.GetType().Name,
            ManagedAssemblies = _assemblies,
            HistoryDisplayBindings = historyDisplayBindings,
            DiagnosticUntilUtc = _diagnosticUntil, DiagnosticPanel = (NavigationService.Current as StaffAreaPage)?.Diagnostics?.Evidence(),
            Authenticated = model.Session is not null, Username = model.Session?.Username, Role = model.Session?.Role.ToString(), model.Generation,
            LastNavigation = _lastNavigation,
            Selection = NavigationService.Current is SpringPage spring ? spring.SelectionEvidence() : NavigationService.Current is LockerPage locker
                ? new { Slot = locker.SelectedSlot, Product = locker.SelectedProduct is { } product ? new { product.ProductId, product.Name, product.PriceCredits } : null,
                    Exemplar = locker.SelectedExemplar is { } exemplar ? new { exemplar.ExemplarId, exemplar.Name, exemplar.HitPoints } : null } : (object?)null,
            Stock = (NavigationService.Current as StaffAreaPage)?.StockEditor?.Evidence(),
            Allocation = (NavigationService.Current as StaffAreaPage)?.AllocationEditor?.Evidence(),
            CatalogApi = (NavigationService.Current as StaffAreaPage)?.CatalogApiEditor?.Evidence(),
            PositionPriceFeature = new { LocalReady = model.Runtime.Market.Store.PositionOffersEnabled, RemoteReadinessChecks = DungeonMarketplace.Persistence.PositionOfferFeature.RemoteReadinessChecks, SyncClientUnavailableSubstitution = model.Runtime.Offline },
            PurchaseConfirmation = window.ConfirmationDialog?.Evidence(), PurchaseControllerPending = _publicPurchase is { IsCompleted: false },
            HelpVisible = Descendants(window).OfType<StaffHelpPopover>().Any(view => view.IsVisible),
            Maintenance = (NavigationService.Current as StaffAreaPage)?.MaintenanceEditor?.Evidence(),
            History = (NavigationService.Current as StaffAreaPage)?.HistoryEditor?.Evidence(),
            Accounts = NavigationService.Current is StaffAccountsPage accountPage && accountPage.AccountsEditor is { } accountEditor ? AccountSummary(accountEditor) : null,
            AccountDialog = window.AccountDialog?.QualificationFields(), StockNote = window.StockNoteDialog?.Evidence(),
            SupervisionButtons = (NavigationService.Current as StaffAreaPage)?.SupervisionEvidence(),
            ControllerConfiguration = (NavigationService.Current as StaffAreaPage)?.ControllerConfigurationEvidence(),
            Menu = window.SystemMenuEvidence(), Modal = window.ModalEvidence(),
            Routes = context.Registry.AllDescriptors().Select(row => new { Page = row.PageType.Name, row.Name, Reuse = row.ReusePolicy.ToString(), Load = row.LoadMode.ToString(), row.IdleTimeoutSeconds, Guard = row.Guard?.GetType().Name }),
            BackCount = NavigationService.History.HistoryBack.Count, ForwardCount = NavigationService.History.HistoryForward.Count,
            HistorySnapshotLimit = 50,
            Back = NavigationService.History.HistoryBack.Take(50).Select(row => new { Page = row.PageType.Name, row.PageName }),
            Forward = NavigationService.History.HistoryForward.Take(50).Select(row => new { Page = row.PageType.Name, row.PageName }),
            Scroll = NavigationService.Current is DependencyObject current ? Descendants(current).OfType<ScrollViewer>().Where(item => item.IsLoaded).Select(item => new { item.VerticalOffset, item.ScrollableHeight, item.ViewportHeight, Vertical = item.VerticalScrollBarVisibility.ToString(), Horizontal = item.HorizontalScrollBarVisibility.ToString(), VerticalBar = item.ComputedVerticalScrollBarVisibility.ToString(), HorizontalBar = item.ComputedHorizontalScrollBarVisibility.ToString() }).ToArray() : [] };
    }
    private static object AccountSummary(StaffAccountsPanel editor)
    {
        var evidence = JsonSerializer.SerializeToElement(editor.Evidence());
        return new { Total = evidence.GetProperty("Total").GetInt32(), Loaded = evidence.GetProperty("Loaded").GetInt32(), Complete = evidence.GetProperty("Complete").GetBoolean(),
            Selected = evidence.GetProperty("Selected"), Summary = evidence.GetProperty("Summary").GetString() };
    }
    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        yield return root;
        for (var index = 0; index < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
            foreach (var child in Descendants(System.Windows.Media.VisualTreeHelper.GetChild(root, index))) yield return child;
    }
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return; _disposed = true;
        NavigationService.Navigated -= OnNavigated;
        await _server.ShutdownAsync(); await _server.DisposeAsync();
        CryptographicOperations.ZeroMemory(_capability); if (File.Exists(_leasePath)) File.Delete(_leasePath);
        _gate.Dispose(); _completed.Clear();
    }
}
