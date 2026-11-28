using System.Windows;
using System.Windows.Controls;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;
using NekoLib.Navigation;
using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Metadata.Attributes;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

/// <summary>Shared operations for distinct transient staff routes; only the active area's data and controls are loaded.</summary>
public abstract partial class StaffAreaPage : PageView
{
    protected abstract string Area { get; }
    internal string SystemMenuArea => Area switch
    {
        "API do catálogo" => "Alocação",
        "Histórico" or "Testes do emulador" or "Manutenção de Springs" or "Manutenção de Lockers" or "Qualificação" or "Configurar controladores" => "Supervisão",
        _ => Area
    };
    private readonly StackPanel _body = new();
    private StaffWorkspace? _workspace;
    private StaffWorkspace Workspace => _workspace!;
    private StaffStockSelection _stockSelection => Workspace.Stock;
    private StaffCatalogState _catalogState => Workspace.Catalog;
    private long _generation, _fullRefreshVersion, _publishedFullRefresh, _catalogView, _installedCatalogView, _stockRefreshVersion;
    private bool _active;
    private StaffStockPanel? _stockPanel;
    private StaffCatalogPanel? _catalogPanel;
    private StaffAllocationPanel? _allocationPanel;
    private StaffCatalogApiPanel? _catalogApiPanel;
    internal StaffAllocationPanel? AllocationEditor => ActiveArea?._allocationPanel;
    internal StaffCatalogApiPanel? CatalogApiEditor => ActiveArea?._catalogApiPanel;
    private EmulatorDiagnosticPanel? _diagnostics;
    private StaffMaintenancePanel? _maintenance;
    private StaffHistoryPanel? _history;
    internal StaffMaintenancePanel? MaintenanceEditor => ActiveArea?._maintenance;
    internal StaffHistoryPanel? HistoryEditor => ActiveArea?._history;
    private Func<Task>? _importPublicationGate, _parentPublicationGate;
    private readonly System.Windows.Threading.DispatcherTimer _stockExpiry = new();
    private Task _stockRefresh = Task.CompletedTask;
    internal Func<Task>? ImportPublicationForQualification { set { ValidatePublicationGate(value); _importPublicationGate = value; } }
    internal Func<Task>? ParentPublicationForQualification { set { ValidatePublicationGate(value); _parentPublicationGate = value; } }
    // Qualification callers may retain a prior route; their read-only handles resolve only the actual current area.
    private StaffAreaPage? ActiveArea => NavigationService.Current as StaffAreaPage;
    internal StaffCatalogPanel? CatalogEditor => ActiveArea?._catalogPanel;
    internal StaffStockPanel? StockEditor => ActiveArea?._stockPanel;
    internal EmulatorDiagnosticPanel? Diagnostics => ActiveArea?._diagnostics;
    internal StaffAccountsPanel? AccountsEditor => ActiveArea?._accountsPanel;
    internal object CatalogLifetimeEvidence()
    { var page = ActiveArea ?? this; return new { Requested = page._fullRefreshVersion, Published = page._publishedFullRefresh, CatalogView = page._catalogView, InstalledCatalogView = page._installedCatalogView }; }
    internal Task WaitForStockRefreshAsync() => ActiveArea?._stockRefresh ?? Task.CompletedTask;
    internal Task RefreshStockForQualificationAsync() => Current && Area == "Estoque" ? _stockRefresh = RefreshStockAsync() : Task.CompletedTask;
    internal Task SelectSectionAsync(string area)
    {
        if (_generation != Ui.Model.Generation || !ReferenceEquals(_workspace, Ui.Model.StaffWorkspace)) return Task.CompletedTask;
        return StaffNavigation.OpenAsync(area);
    }
    protected StaffAreaPage()
    {
        var scroll = Ui.Scroll(_body); scroll.VerticalContentAlignment = VerticalAlignment.Top;
        if (scroll.Content is FrameworkElement frame) frame.VerticalAlignment = VerticalAlignment.Top;
        Content = scroll;
        _stockExpiry.Tick += (_, _) => { _stockExpiry.Stop(); if (Current && Area == "Estoque") _stockRefresh = RefreshStockAsync(); };
    }
    public override async Task OnNavigatedToAsync(NavigationArgs args)
    { _active = true; _generation = Ui.Model.Generation; _workspace = Ui.Model.StaffWorkspace; await RefreshAsync(); }
    public override Task OnNavigatedFromAsync()
    { Deactivate(); return Task.CompletedTask; }
    private void Deactivate()
    {
        if (_active && ReferenceEquals(_workspace, Ui.Model.StaffWorkspace)) _stockPanel?.PreserveDrafts(); _active = false; ++_stockRefreshVersion; ++_catalogView;
        _stockExpiry.Stop(); _stockPanel?.CloseComboPopups(); _allocationPanel?.Dispose(); _catalogApiPanel?.Dispose(); _diagnostics?.Dispose(); _accountsPanel?.Dispose(); _maintenance?.Dispose(); _history?.Dispose(); _body.Children.Clear();
    }
    public override void Dispose() { Deactivate(); base.Dispose(); }
    private bool Current => _active && !IsDisposed && _generation == Ui.Model.Generation && ReferenceEquals(_workspace, Ui.Model.StaffWorkspace)
        && StaffNavigation.CanOpen(Area, Ui.Model.Session?.Role, Ui.Model.Runtime.DevelopmentToolsEnabled);
    private Button ActionButton(string title, Func<Task> action) => Ui.Button(title, async () => { if (Current) await action(); });
    private void AddSection(string name, UIElement content) => _body.Children.Add(Ui.Card(content));
    private void ValidatePublicationGate(Func<Task>? gate)
    { if (gate is not null && (!Current || !Ui.Model.Runtime.DevelopmentToolsEnabled || Ui.Model.Session?.Role < Role.Administrator)) throw new InvalidOperationException("Explicit marked administrator qualification required"); }
    private async Task WaitForPublicationGateAsync(Func<Task>? gate)
    { if (gate is null) return; ValidatePublicationGate(gate); await gate().WaitAsync(TimeSpan.FromSeconds(10)); }
    public Task<SupervisorStatus> ReadSupervisorAsync(bool unavailableQualification = false)
    {
        if (!Current || unavailableQualification && !Ui.Model.Runtime.DevelopmentToolsEnabled) return Task.FromResult(new SupervisorStatus(false, Environment.ProcessId, null, null, 0, "Forbidden", 0, null));
        return Ui.Model.Work(token => SupervisorStatusReader.ReadAsync(unavailableQualification, token));
    }
    public Task<Result<CreditEntrySnapshot>> AdjustCreditsAsync(Guid user, long amount, string reason)
    { if (!Current || Ui.Model.Session?.Role < Role.Administrator) return Task.FromResult(new Result<CreditEntrySnapshot>(ResultCode.Forbidden, null)); var context = Ui.Model.Context(reason); return Ui.Model.Work(token => Ui.Model.Runtime.Market.AdjustAsync(context, user, amount, token)); }
    public Task<Result<CreditEntrySnapshot>> RefundCreditAsync(Guid charge, long amount, string reason)
    { if (!Current || Ui.Model.Session?.Role < Role.Administrator) return Task.FromResult(new Result<CreditEntrySnapshot>(ResultCode.Forbidden, null)); var context = Ui.Model.Context(reason); return Ui.Model.Work(token => Ui.Model.Runtime.Market.RefundAsync(context, charge, amount, token)); }
    public Task<Result<IndicatorSignalSnapshot>> SignalIndicatorAsync(SlotSnapshot slot,IndicatorSignalKind kind,string reason)
    {
        if(!Current||Ui.Model.Session?.Role!=Role.Superuser||!Ui.Model.Runtime.DevelopmentToolsEnabled)return Task.FromResult(new Result<IndicatorSignalSnapshot>(ResultCode.Forbidden,null));
        var context=Ui.Model.Context(reason);var requested=DateTimeOffset.UtcNow;var request=new IndicatorSignalRequest(slot.SlotId,slot.Revision,kind,requested,requested.AddMilliseconds(DispensingTiming.ErrorSignalMs));
        return Ui.Model.Work(token=>Ui.Model.Runtime.Market.SignalIndicatorAsync(context,request,token));
    }
    public async Task<Result<IReadOnlyList<CatalogMemberSnapshot>>> DiscoverCatalogAsync(CatalogQuery query, string language)
    {
        if (!Current || Ui.Model.Session?.Role != Role.Superuser) return new(ResultCode.Forbidden, null);
        var session = Ui.Model.Session.SessionId;
        return await Ui.Model.Work(token => Ui.Model.Runtime.Market.DiscoverCatalogAsync(session, query, language, token));
    }
    public async Task<Result<ProductSnapshot>> ImportCatalogResourceAsync(ExternalResourceKey resource, string language)
    {
        if (!Current || Ui.Model.Session?.Role != Role.Superuser) return new(ResultCode.Forbidden, null);
        var context = Ui.Model.Context("Superuser imported live SRD resource through WPF"); var editor = _catalogPanel; var version = editor?.SelectionVersion; var view = _catalogView;
        var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.ImportAsync(context, resource, language, token));
        await WaitForPublicationGateAsync(_importPublicationGate);
        if (Current && view == _catalogView && view == _installedCatalogView && ReferenceEquals(editor, _catalogPanel) && editor?.SelectionVersion == version)
        { if (result.Value is { } product && result.Code == ResultCode.Succeeded) editor?.SelectImported(product);  }
        return result;
    }
    private async Task ShowResult<T>(Task<Result<T>> work)
    { var result = await work; if (Current) { Ui.Model.Status = MarketplaceViewModel.Explain(result.Code); NavigationService.ShowToast<OperationToast>(Ui.Model.Status, 5000); await RefreshAsync(); } }
    private async Task RefreshStockAsync()
    {
        if (!Current || _stockPanel is null) return;
        var version = ++_stockRefreshVersion; var editor = _stockPanel; editor.SetRefreshing(true);
        try
        {
            var model = Ui.Model;
            var data = await model.Work(async token => (await model.Runtime.Market.GetSlotsAsync(token), await model.Runtime.Market.GetProductsAsync(token)));
            if (!Current || version != _stockRefreshVersion || !ReferenceEquals(editor, _stockPanel)) return;
            editor.ApplySnapshots(data.Item1, data.Item2); editor.SetRefreshing(false); ArmStockExpiry(data.Item1);
        }
        catch (Exception)
        {
            if (!Current || version != _stockRefreshVersion || !ReferenceEquals(editor, _stockPanel)) return;
            editor.ShowNotice("Não foi possível atualizar o estoque. Seus campos foram preservados. Use Atualizar estoque para tentar novamente.");
            // Keep stale commands blocked; the separate refresh action remains usable.
            Ui.Model.Status = "Estoque indisponível. Atualize antes de realizar uma alteração.";
        }
    }

    private void DiagnosticFinished(EmulatorDiagnosticSnapshot? result)
    {
        if (!Current) return;
        if (result is not null && result.BusyUntilUtc > Workspace.KnownStockExpiry) Workspace.KnownStockExpiry = result.BusyUntilUtc;
        ArmStockExpiry();
    }
    private void ArmStockExpiry(IReadOnlyList<SlotSnapshot>? slots = null)
    {
        _stockExpiry.Stop();
        if (Area != "Estoque" || slots is not null && !slots.Any(slot => slot.Busy && !slot.HasUnknown)) return;
        var remaining = Workspace.KnownStockExpiry - DateTimeOffset.UtcNow;
        // A diagnostic page may be left while its already admitted finite pulse drains.
        // Re-read authoritative stock while such a phase is busy, even if that retired
        // page can no longer publish its result/deadline into the UI.
        _stockExpiry.Interval = remaining > TimeSpan.Zero ? remaining + TimeSpan.FromMilliseconds(100) : TimeSpan.FromSeconds(1);
        _stockExpiry.Start();
    }
    private async Task RefreshAsync()
    {
        if (!Current) return;
        var version = ++_fullRefreshVersion; ++_catalogView;
        var model = Ui.Model; var session = model.Session!;
        switch (Area)
        {
            case "Estoque":
                var stock = await model.Work(async token => (await model.Runtime.Market.GetSlotsAsync(token), await model.Runtime.Market.GetProductsAsync(token)));
                if (!Current || version != _fullRefreshVersion) return;
                BeginArea(); RenderStock(stock.Item1, stock.Item2); ArmStockExpiry(stock.Item1); break;
            case "Alocação":
                var allocation = await model.Work(async token => (await model.Runtime.Market.GetSlotsAsync(token), await model.Runtime.Market.GetProductsAsync(token)));
                await WaitForPublicationGateAsync(_parentPublicationGate);
                if (!Current || version != _fullRefreshVersion) return;
                BeginArea();
                var allocationView = _catalogView; _allocationPanel?.Dispose();
                _allocationPanel = new StaffAllocationPanel(Workspace.Allocation, allocation.Item1, allocation.Item2, () => Current && allocationView == _catalogView,
                    () => StaffNavigation.OpenAsync("API do catálogo"), async slot =>
                    {
                        if (!Current) return;
                        Workspace.Stock.Kind = slot.Kind; Workspace.Stock.Address = slot.Address; Workspace.Stock.ProductId = slot.ProductId;
                        Workspace.Stock.PendingCatalogProductId = slot.ProductId; await StaffNavigation.OpenAsync("Estoque");
                    });
                AddSection(Area, _allocationPanel); break;
            case "API do catálogo":
                var apiProducts = await model.Work(token => model.Runtime.Market.GetProductsAsync(token));
                if (!Current || version != _fullRefreshVersion) return;
                BeginArea(); var apiView = _catalogView; _catalogApiPanel?.Dispose();
                _catalogApiPanel = new StaffCatalogApiPanel(Workspace.CatalogApi, apiProducts, () => Current && apiView == _catalogView); AddSection(Area, _catalogApiPanel); break;
            case "Sincronização":
                var sync = await model.Work(token => model.Runtime.Sync.GetStatusAsync(token));
                if (!Current || version != _fullRefreshVersion) return;
                BeginArea(); RenderSync(sync); break;
            case "Retiradas incertas":
                var unknown = await model.Work(token => model.Runtime.Market.GetUnknownAsync(session.SessionId, token));
                if (!Current || version != _fullRefreshVersion) return;
                BeginArea(); RenderUnknown(unknown); break;
            case "Supervisão": BeginArea(); RenderSupervision(); break;
            case "Configurar controladores":
                var connections = await model.Work(token => DungeonMarketplace.Integrations.ControllerConnectionSettings.LoadAsync(model.Runtime.DirectoryPath, token));
                if (!Current || version != _fullRefreshVersion) return;
                BeginArea(); RenderControllerConfiguration(connections); break;
            case "Contas e créditos": BeginArea(); await RenderAccountsAsync(); break;
            case "Testes do emulador":
                BeginArea(); _diagnostics = new EmulatorDiagnosticPanel(() => Current, DiagnosticFinished); AddSection(Area, _diagnostics); break;
            case "Manutenção de Springs":
            case "Manutenção de Lockers":
                BeginArea(); _maintenance = new StaffMaintenancePanel(Area == "Manutenção de Springs" ? DispensingKind.Spring : DispensingKind.Locker, () => Current);
                AddSection(Area, _maintenance); await _maintenance.RefreshAsync(); break;
            case "Histórico":
                BeginArea(); _history = new StaffHistoryPanel(() => Current); AddSection(Area, _history); await _history.ApplyAsync(); break;
            case "Qualificação": BeginArea(); RenderQualification(); break;
        }
        _publishedFullRefresh = version;
    }
    private void BeginArea()
    {
        _diagnostics?.Dispose(); _body.Children.Clear(); _body.Children.Add(Ui.Heading(Area));
    }
    private async Task<SlotSnapshot?> SelectedStockSlotAsync()
    {
        if (!Current) return null;
        var slots = await Ui.Model.Work(token => Ui.Model.Runtime.Market.GetSlotsAsync(token));
        return Current ? slots.FirstOrDefault(slot => slot.Kind == _stockSelection.Kind && slot.Address == _stockSelection.Address) : null;
    }
    private sealed record AttemptChoice(Guid PurchaseId, Guid AttemptId, long Price) { public string Label => AttemptId + " • " + Price + " créditos"; }
    internal Task RefreshForQualificationAsync() => ActiveArea?.RefreshAsync() ?? Task.CompletedTask;
}
