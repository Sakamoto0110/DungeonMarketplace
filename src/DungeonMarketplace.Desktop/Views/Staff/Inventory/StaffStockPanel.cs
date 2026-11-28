using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Desktop;

internal sealed class StaffStockSelection
{
    internal DispensingKind Kind; internal int Address; internal Guid? ProductId;
    internal Guid? PendingCatalogProductId;
    internal bool AllocationOpen;
    internal readonly Dictionary<string, Guid?> AllocationChoices = [];
    internal readonly Dictionary<string, StockPositionDraft> Drafts = [];
}

/// <summary>A session-owned draft belongs to a physical position and product, never to the last clicked row.</summary>
internal sealed class StockPositionDraft
{
    internal int Quantity;
    internal string Note = "";
    internal readonly Dictionary<string, string> Fields = [];
    internal Guid Operation = Guid.NewGuid();
    internal bool Uncertain;
    internal void Edited() { if (!Uncertain) Operation = Guid.NewGuid(); }
}

internal sealed partial class StaffStockPanel : UserControl
{
    private readonly StaffStockSelection _state;
    private IReadOnlyList<SlotSnapshot> _slots;
    private IReadOnlyList<ProductSnapshot> _products;
    private readonly Func<bool> _current;
    private readonly Func<Task> _refresh;
    private readonly Guid _actorSession;
    private readonly StackPanel _body = new();
    private readonly Dictionary<string, TextBox> _draftFields = [];
    private readonly Dictionary<int, SpringRow> _springRows = [];
    private TextBlock? _notice;
    private ComboBox? _productChoices;
    private Button? _replenish, _allocate, _lockerNote, _lockerCancel;
    private (DispensingKind Kind, int Address)? _operationPosition;
    private long _selection;
    private bool _refreshing, _submitting, _lockerFieldsVisible;
    private string[] _validation = [];
    private string? _firstInvalidField, _lastAuditReason;
    private int _serviceSubmissions;
    internal ResultCode? LastResultCode { get; private set; }
    private bool Current => _current() && Ui.Model.Session?.SessionId == _actorSession;
    internal SlotSnapshot? SelectedSlot => Slot(_state.Kind, _state.Address);
    internal bool IsSelected(DispensingKind kind, int address) => _state.Kind == kind && _state.Address == address;
    internal bool CanReplenish => Current && !_refreshing && !_submitting && Eligible(SelectedSlot) && !PositionUncertain(_state.Kind, _state.Address);
    private bool PositionUncertain(DispensingKind kind, int address) => _state.Drafts.Any(pair => pair.Key.StartsWith(kind + ":" + address + ":", StringComparison.Ordinal) && pair.Value.Uncertain);
    private SlotSnapshot? Slot(DispensingKind kind, int address) => _slots.FirstOrDefault(slot => slot.Kind == kind && slot.Address == address);
    private static string Key(DispensingKind kind, int address, Guid? product) => kind + ":" + address + ":" + product;
    private StockPositionDraft Draft(DispensingKind kind, int address, Guid? product)
    {
        var key = Key(kind, address, product);
        if (!_state.Drafts.TryGetValue(key, out var draft)) _state.Drafts[key] = draft = new();
        return draft;
    }
    private StockPositionDraft SelectedDraft => Draft(_state.Kind, _state.Address, _state.ProductId);
    private bool Eligible(SlotSnapshot? slot) => Ui.Model.Session?.Role >= Role.Operator && slot is { Enabled: true, Busy: false, HasUnknown: false, Held: 0, ProductId: not null, UnitPriceCredits: > 0 } && slot.OnHand < slot.Capacity;
    internal StaffStockPanel(StaffStockSelection state, IReadOnlyList<SlotSnapshot> slots, IReadOnlyList<ProductSnapshot> products, Func<bool> current, Func<Task> refresh)
    { _state = state; _slots = slots; _products = products; _current = current; _refresh = refresh; _actorSession = Ui.Model.Session!.SessionId; Content = _body; Render(); }
    internal void SetRefreshing(bool value)
    {
        _refreshing = value; IsEnabled = !_refreshing && !_submitting;
        if (!value) { foreach (var address in _springRows.Keys) UpdateSpringRow(address); UpdateSelectedActions(); }
    }
    internal void ShowNotice(string message)
    {
        if (_operationPosition is { Kind: DispensingKind.Spring } target && _springRows.TryGetValue(target.Address, out var row)) { row.Notice.Text = message; row.Notice.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible; }
        else if (_notice is not null) _notice.Text = message;
    }
    internal void PreserveDrafts()
    {
        if (!Current) return;
        foreach (var pair in _draftFields) SelectedDraft.Fields[pair.Key] = pair.Value.Text;
        if (Ui.Model.Session?.Role >= Role.Administrator && SelectedSlot is null or { OnHand: 0 }) _state.AllocationChoices[_state.Kind + ":" + _state.Address] = _state.ProductId;
    }
    internal void ApplySnapshots(IReadOnlyList<SlotSnapshot> slots, IReadOnlyList<ProductSnapshot> products)
    {
        var previous = SelectedSlot;
        PreserveDrafts(); _slots = slots; _products = products; var slot = SelectedSlot;
        if (slot?.OnHand > 0 || Ui.Model.Session?.Role < Role.Administrator) _state.ProductId = slot?.ProductId;
        else if (previous?.ProductId != slot?.ProductId) _state.ProductId = _state.PendingCatalogProductId ?? slot?.ProductId;
        // An unchanged empty position keeps the operator's current eligible allocation choice and its product-bound fields.
        else _state.ProductId ??= _state.PendingCatalogProductId ?? slot?.ProductId;
        Render();
    }
    internal void Select(DispensingKind kind, int address)
    {
        if (!Current || _submitting || _refreshing || !Enum.IsDefined(kind) || address < 0 || address >= (kind == DispensingKind.Spring ? 16 : 25)) return;
        PreserveDrafts(); _state.Kind = kind; _state.Address = address;
        _state.ProductId = SelectedSlot is { OnHand: > 0 } occupied || Ui.Model.Session?.Role < Role.Administrator ? SelectedSlot?.ProductId : _state.PendingCatalogProductId ?? _state.AllocationChoices.GetValueOrDefault(kind + ":" + address) ?? SelectedSlot?.ProductId;
        if (kind == DispensingKind.Spring && !AllocationEligible(SelectedSlot)) _state.AllocationOpen = false;
        Render();
    }
    internal void OfferCatalogProduct(Guid product)
    { if (!Current) return; PreserveDrafts(); _state.PendingCatalogProductId = product; if (SelectedSlot is null or { OnHand: 0 }) _state.ProductId = product; Render(); }
    internal void ChooseProduct(Guid product)
    { if (!Current || _productChoices?.Items.OfType<ProductSnapshot>().FirstOrDefault(item => item.ProductId == product) is not { } choice) return; _productChoices.SelectedItem = choice; }
    // Historical local campaigns use this adapter; MCP exposes only the actual +/- quantity callbacks.
    internal void SetDraft(string field, string value)
    {
        if (!Current) return;
        if (field == "quantity" && int.TryParse(value, out var quantity) && quantity is >= 0 and <= 1000) { SelectedDraft.Quantity = quantity; SelectedDraft.Edited(); UpdateSpringRow(_state.Address); }
        else if (field == "reason" && value.Length <= StockNotePrompt.MaximumNoteLength) { SelectedDraft.Note = value; SelectedDraft.Edited(); }
        else if (_draftFields.TryGetValue(field, out var input)) input.Text = value;
    }
    internal bool TrySetNavigationDraft(string field, string value)
    {
        if (!Current || _submitting || _refreshing || value.Length > 256) return false;
        if (field == "product" && Guid.TryParse(value, out var product) && _productChoices?.IsVisible == true && _productChoices.IsEnabled) { ChooseProduct(product); return _state.ProductId == product; }
        if (field is "quantity" or "reason" || !_draftFields.TryGetValue(field, out var input) || !input.IsVisible || !input.IsEnabled) return false;
        input.Text = value; return true;
    }
    private void Render()
    {
        CloseComboPopups();
        ++_selection; _draftFields.Clear(); _springRows.Clear(); _body.Children.Clear(); _replenish = _allocate = _lockerNote = _lockerCancel = null; _productChoices = _allocationPositions = null; _lockerFieldsVisible = false;
        _state.ProductId = SelectedSlot?.ProductId; _state.AllocationOpen = false;
        var modes = new WrapPanel(); modes.Children.Add(Ui.Button("Spring", () => { SelectMode(DispensingKind.Spring); return Task.CompletedTask; })); modes.Children.Add(Ui.Button("Locker", () => { SelectMode(DispensingKind.Locker); return Task.CompletedTask; })); _body.Children.Add(modes);
        if (_state.Kind == DispensingKind.Spring) RenderSpringRows();
        else
        {
            var grid = new UniformGrid { Columns = 5 };
            foreach (var target in EmulatorDiagnosticPanel.Targets(DispensingKind.Locker))
            { var button = Ui.Button(target.Label, () => { Select(target.Kind, target.Address); return Task.CompletedTask; }); button.HorizontalAlignment = HorizontalAlignment.Stretch; if (target.Address == _state.Address) button.BorderBrush = TerminalDesign.Brush("#EDAF3C"); grid.Children.Add(button); }
            _body.Children.Add(grid);
        }
        if (_state.Kind == DispensingKind.Locker) RenderSelectedPosition();
        else { _notice = Ui.Text("", 16); _body.Children.Add(_notice); }
    }
    private void RenderSelectedPosition()
    {
        var epoch = _selection; var kind = _state.Kind; var address = _state.Address;
        var slot = SelectedSlot; var assigned = _products.FirstOrDefault(product => product.ProductId == slot?.ProductId);
        _body.Children.Add(Ui.Text(new EmulatorDiagnosticTarget(_state.Kind, _state.Address).Label + " • " + (assigned?.Name ?? "Sem produto alocado"), 23));
        if (_state.Kind == DispensingKind.Locker)
        {
            _body.Children.Add(Ui.Text(slot is null ? "Porta ainda não configurada." : StateText(slot), 16));
            if (slot?.ExemplarId is { } exemplarId)
            {
                var identity = Ui.Text("Carregando exemplar…", 17); _body.Children.Add(identity); _ = LoadIdentityAsync();
                async Task LoadIdentityAsync() { try { var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.GetExemplarAsync(exemplarId, token)); if (Current && epoch == _selection && result.Value is { } item) identity.Text = "Exemplar atual: " + item.Name + " • " + item.Category + (item.HitPoints is { } hp ? " • " + hp + " pontos de vida" : ""); } catch { if (Current && epoch == _selection) identity.Text = "Atualize a posição para carregar o exemplar."; } }
            }
            else _body.Children.Add(Ui.Text("Porta vazia • sem exemplar presente.", 17));
        }
        _state.ProductId = slot?.ProductId;
        if (slot?.ProductId is null) _body.Children.Add(Ui.Text("Configure o produto e o preço desta posição em Alocação antes de repor.", 16));
        if (_state.Kind == DispensingKind.Locker && slot is { OnHand: 0, ProductId: not null } && slot.ProductId == _state.ProductId)
        {
            RenderLockerFields();
            _lockerNote = NoteButton(DispensingKind.Locker, _state.Address, slot.ProductId); _body.Children.Add(_lockerNote);
            var actions = new WrapPanel();
            _replenish = Ui.Button("Salvar", () => epoch == _selection ? SaveRestockAsync(kind, address) : Task.CompletedTask); _replenish.IsEnabled = Eligible(slot); actions.Children.Add(_replenish);
            _lockerCancel = Ui.Button("Cancelar", () => { if (epoch == _selection) CancelDraft(kind, address); return Task.CompletedTask; }); actions.Children.Add(_lockerCancel); _body.Children.Add(actions);
        }
        _notice = Ui.Text("", 16); _body.Children.Add(_notice); UpdateSelectedActions();
    }
    private void UpdateSelectedActions()
    {
        var editable = Current && !_refreshing && !_submitting && !PositionUncertain(_state.Kind, _state.Address);
        if (_replenish is not null) _replenish.IsEnabled = editable && Eligible(SelectedSlot);
        if (_lockerCancel is not null) _lockerCancel.IsEnabled = editable;
        if (_lockerNote is not null) _lockerNote.IsEnabled = editable;
        if (_allocate is not null) _allocate.IsEnabled = editable;
        if (_productChoices is not null) _productChoices.IsEnabled = editable;
        foreach (var field in _draftFields.Values) field.IsEnabled = editable;
    }
    private TextBox AddDraftField(Panel parent, string field, string label, string initial = "")
    {
        var epoch = _selection; var draft = SelectedDraft; var input = Ui.Field(parent, label, draft.Fields.GetValueOrDefault(field, initial)); _draftFields[field] = input;
        input.TextChanged += (_, _) => { if (Current && epoch == _selection && _draftFields.GetValueOrDefault(field) == input && ReferenceEquals(draft, SelectedDraft)) { draft.Fields[field] = input.Text; draft.Edited(); } }; return input;
    }
    private static string StateText(SlotSnapshot slot) => $"Estoque {slot.OnHand} • Reservados {slot.Held} • Capacidade {slot.Capacity}\n" + (slot.Enabled ? "Ativo" : "Desativado") + " • " + (slot.HasUnknown ? "Retirada incerta • concilie antes" : slot.Busy ? "Ocupado • aguarde" : "Sem retirada em andamento");
    internal int ServiceSubmissions => _serviceSubmissions;
    internal string[] Validation => _validation;
    internal object Evidence() => new { Kind = _state.Kind.ToString(), _state.Address, Slot = SelectedSlot, _state.ProductId, Quantity = SelectedDraft.Quantity.ToString(CultureInfo.InvariantCulture), Note = SelectedDraft.Note, Uncertain = SelectedDraft.Uncertain, LockerFieldsVisible = _lockerFieldsVisible, Validation = _validation, FirstInvalidField = _firstInvalidField, ServiceSubmissions = _serviceSubmissions, LastAuditReason = _lastAuditReason, LastResultCode, CanReplenish, Notice = _notice?.Text, Refreshing = _refreshing, DraftValues = _draftFields.ToDictionary(pair => pair.Key, pair => pair.Value.Text), SaveLabel = _replenish?.Content as string, CancelLabel = _lockerCancel?.Content as string, StaleViewReview = StaleViewEvidence(), Allocation = AllocationEvidence(), SpringRowCount = _springRows.Count, SpringRows = _springRows.Values.Select(row => row.Evidence()) };
    internal void ScrollDetailsForQualification() { _notice?.BringIntoView(); }
}
