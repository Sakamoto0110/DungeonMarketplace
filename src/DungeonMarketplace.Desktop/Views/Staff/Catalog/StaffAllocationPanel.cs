using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Desktop;

internal sealed class StaffAllocationPanel : UserControl, IDisposable
{
    private readonly StaffAllocationState _state;
    private readonly Func<bool> _current;
    private readonly Guid _session;
    private readonly Func<Task> _openApi;
    private readonly Func<SlotSnapshot, Task> _openStock;
    private readonly StackPanel _body = new();
    private IReadOnlyList<SlotSnapshot> _slots;
    private IReadOnlyList<ProductSnapshot> _products;
    private ComboBox? _productsBox;
    private TextBox? _price, _capacity;
    private TextBlock? _notice;
    private bool _busy, _disposed, _setting;
    private long _epoch;
    private string _message = "Selecione uma posição para configurar produto e preço. Reposição é feita em Estoque.";
    private int _serviceSubmissions;
    private readonly Dictionary<int, Border> _rows = [];
    private sealed record Choice(Guid? ProductId, string Label);
    private bool Current => !_disposed && _current() && Ui.Model.Session?.SessionId == _session && Ui.Model.Session.Role >= Role.Administrator;
    private bool Actionable => Current && !_busy && !((MainWindow)Application.Current.MainWindow).IsChromeBlocked;
    private static string Key(DispensingKind kind, int address) => kind + ":" + address;
    internal SlotSnapshot? SelectedSlot => Slot(_state.Kind, _state.Address);
    private SlotSnapshot? Slot(DispensingKind kind, int address) => _slots.SingleOrDefault(slot => slot.Kind == kind && slot.Address == address);
    private AllocationDraft Draft => GetDraft(_state.Kind, _state.Address);
    private AllocationDraft GetDraft(DispensingKind kind, int address)
    {
        var key = Key(kind, address);
        if (!_state.Drafts.TryGetValue(key, out var draft)) _state.Drafts[key] = draft = FromSlot(Slot(kind, address), kind);
        return draft;
    }
    private static AllocationDraft FromSlot(SlotSnapshot? slot, DispensingKind kind) => new()
    {
        SlotId = slot?.SlotId, Revision = slot?.Revision ?? 0, BaselineProductId = slot?.ProductId, ProductId = slot?.ProductId,
        Price = slot?.UnitPriceCredits > 0 ? slot.UnitPriceCredits.ToString(CultureInfo.InvariantCulture) : "",
        Capacity = (slot?.Capacity ?? (kind == DispensingKind.Spring ? 10 : 1)).ToString(CultureInfo.InvariantCulture)
    };
    internal StaffAllocationPanel(StaffAllocationState state, IReadOnlyList<SlotSnapshot> slots, IReadOnlyList<ProductSnapshot> products,
        Func<bool> current, Func<Task> openApi, Func<SlotSnapshot, Task> openStock)
    { _state = state; _slots = slots; _products = products; _current = current; _session = Ui.Model.Session!.SessionId; _openApi = openApi; _openStock = openStock; Content = _body; Render(); }

    private Button Button(string label, Func<Task> action, bool primary = false)
    {
        var epoch = _epoch; var button = TerminalDesign.Button(label, () => epoch == _epoch && Actionable ? action() : Task.CompletedTask, primary);
        button.Margin = new Thickness(0, 4, 8, 4); button.IsEnabled = Current && !_busy; return button;
    }
    private void Render()
    {
        ClosePopups(); ++_epoch; _setting = true; _rows.Clear(); _body.Children.Clear();
        if (Ui.Model.Session?.Role == Role.Superuser) _body.Children.Add(Button("Acessar API", _openApi));
        var modes = new UniformGrid { Columns = 2 };
        foreach (var kind in Enum.GetValues<DispensingKind>()) modes.Children.Add(Button(kind == DispensingKind.Spring ? "Spring • 16 canais" : "Locker • 25 portas", () => { Select(kind, 0); return Task.CompletedTask; }));
        _body.Children.Add(modes);
        _body.Children.Add(Button("Atualizar alocações", RefreshAsync));
        if (_state.Kind == DispensingKind.Spring)
        {
            foreach (var target in EmulatorDiagnosticPanel.Targets(DispensingKind.Spring))
            {
                var slot = Slot(target.Kind, target.Address); var product = _products.FirstOrDefault(item => item.ProductId == slot?.ProductId);
                var line = new Grid(); line.ColumnDefinitions.Add(new()); line.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
                var text = new StackPanel(); text.Children.Add(TerminalDesign.Text(target.Label + " • " + (product?.Name ?? "Sem produto alocado"), 18, "#FFF1D4", true));
                text.Children.Add(TerminalDesign.Text(StateText(slot), 14, "#DCC49A"));
                var select = Button("", () => { Select(target.Kind, target.Address); return Task.CompletedTask; }); select.Content = text; select.HorizontalContentAlignment = HorizontalAlignment.Left; select.HorizontalAlignment = HorizontalAlignment.Stretch; line.Children.Add(select);
                var amount = TerminalDesign.Text(slot?.UnitPriceCredits > 0 ? slot.UnitPriceCredits + " cr / un." : "Sem preço", 15, "#EBC278", true); amount.Margin = new Thickness(12, 0, 0, 0); amount.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(amount, 1); line.Children.Add(amount);
                var body = new StackPanel(); body.Children.Add(line); if (_state.Address == target.Address) body.Children.Add(Editor());
                var card = Ui.Card(body); card.Padding = new Thickness(14, 10, 14, 10); card.Margin = new Thickness(0, 4, 0, 8); if (_state.Address == target.Address) card.BorderBrush = TerminalDesign.Brush("#EDAF3C"); _rows[target.Address] = card; _body.Children.Add(card);
            }
        }
        else
        {
            var grid = new UniformGrid { Columns = 5, Rows = 5 };
            foreach (var target in EmulatorDiagnosticPanel.Targets(DispensingKind.Locker))
            {
                var slot = Slot(target.Kind, target.Address); var button = Button(target.Label, () => { Select(target.Kind, target.Address); return Task.CompletedTask; }); button.MinWidth = 0; button.MinHeight = 48; button.Padding = new Thickness(4); button.Margin = new Thickness(3);
                if (target.Address == _state.Address) button.BorderBrush = TerminalDesign.Brush("#EDAF3C"); button.ToolTip = StateText(slot); grid.Children.Add(button);
            }
            _body.Children.Add(grid); _body.Children.Add(Ui.Card(Editor()));
        }
        _setting = false;
    }
    private UIElement Editor()
    {
        var kind = _state.Kind; var address = _state.Address; var epoch = _epoch; var slot = SelectedSlot; var draft = Draft;
        var panel = new StackPanel(); panel.Children.Add(TerminalDesign.Heading(Label(kind, address) + " • produto e preço", 23));
        if (kind == DispensingKind.Locker) panel.Children.Add(TerminalDesign.Text(StateText(slot) + (slot?.ExemplarId is not null ? " • exemplar presente; identidade preservada" : ""), 15));
        _productsBox = new ComboBox { FontSize = 18, MinHeight = 44, DisplayMemberPath = "Label", HorizontalAlignment = HorizontalAlignment.Stretch };
        var products = _products.Where(item => item.Source.Collection != "spells" && (kind != DispensingKind.Spring || item.Source.Collection != "monsters")).Select(item => new Choice(item.ProductId, item.Name + (item.Approved ? "" : " • aguarda aprovação"))).ToList();
        products.Insert(0, new Choice(null, "Sem produto • remover alocação")); _productsBox.ItemsSource = products; _productsBox.SelectedItem = products.FirstOrDefault(item => item.ProductId == draft.ProductId); panel.Children.Add(Ui.Text("Produto desta posição", 15)); panel.Children.Add(_productsBox);
        _productsBox.IsEnabled = Current && !_busy && !draft.Uncertain;
        _productsBox.SelectionChanged += (_, _) =>
        {
            if (_setting || epoch != _epoch || !Actionable) return;
            draft.ProductId = (_productsBox.SelectedItem as Choice)?.ProductId;
            if (draft.ProductId is null && slot is { ProductId: not null }) draft.Price = slot.UnitPriceCredits.ToString(CultureInfo.InvariantCulture);
            draft.Edited(); Render();
        };
        _price = Ui.Field(panel, kind == DispensingKind.Spring ? "Preço por unidade • créditos inteiros" : "Preço desta porta • créditos inteiros", draft.Price);
        _capacity = Ui.Field(panel, kind == DispensingKind.Spring ? "Capacidade do canal" : "Capacidade da porta", draft.Capacity); _capacity.IsReadOnly = kind == DispensingKind.Locker;
        _price.IsEnabled = _capacity.IsEnabled = Current && !_busy && !draft.Uncertain;
        _price.TextChanged += (_, _) => { if (!_setting && epoch == _epoch && Actionable) { draft.Price = _price.Text; draft.Edited(); } };
        _capacity.TextChanged += (_, _) => { if (!_setting && epoch == _epoch && Actionable) { draft.Capacity = _capacity.Text; draft.Edited(); } };
        panel.Children.Add(Ui.Text("A alocação adiciona zero unidades. O preço pertence a esta posição e é preservado ao trocar ou remover o produto.", 14));
        var product = _products.FirstOrDefault(item => item.ProductId == draft.ProductId);
        if (product is not null)
        {
            var image = new Image { Width = 88, Height = 88, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 8), Visibility = Visibility.Collapsed };
            panel.Children.Add(image); _ = LoadImageAsync();
            async Task LoadImageAsync()
            {
                try
                {
                    var bitmap = await TerminalDesign.ImageAsync(product, CancellationToken.None);
                    if (Current && epoch == _epoch && Draft.ProductId == product.ProductId && bitmap is not null) { image.Source = bitmap; image.Visibility = Visibility.Visible; }
                }
                catch { /* Missing verified media does not replace or mutate the selected product. */ }
            }
        }
        if (product is { Approved: false }) panel.Children.Add(Button("Aprovar produto para alocação", ApproveAsync));
        if (Stale(draft, slot))
        {
            panel.Children.Add(Ui.Text("A posição mudou. Valor atual: " + (slot?.UnitPriceCredits ?? 0) + " créditos. Seu rascunho foi preservado; confira os dados antes de continuar.", 15));
            panel.Children.Add(Button("Revisar com os dados atuais", () => { Review(); return Task.CompletedTask; }));
        }
        var actions = new WrapPanel(); var save = Button("Salvar", SaveAsync, true); save.IsEnabled &= !draft.Uncertain && !Stale(draft, slot); actions.Children.Add(save);
        var cancel = Button("Cancelar", () => { Cancel(); return Task.CompletedTask; }); cancel.IsEnabled &= !draft.Uncertain; actions.Children.Add(cancel); panel.Children.Add(actions);
        if (slot is { ProductId: not null, UnitPriceCredits: > 0 }) panel.Children.Add(Button("Repor no Estoque", () => _openStock(slot)));
        _notice = Ui.Text(draft.Uncertain ? "A confirmação da operação não chegou. Não repita nem descarte esta operação; confira a alocação antes de continuar." : _message, 15); panel.Children.Add(_notice);
        return panel;
    }
    private static string Label(DispensingKind kind, int address) => kind == DispensingKind.Spring ? "S" + (address + 1) : ((char)('A' + address / 5)).ToString() + (address % 5 + 1);
    private static string StateText(SlotSnapshot? slot) => slot is null ? "Não configurada • estoque 0" : $"Estoque {slot.OnHand} • Reservados {slot.Held} • Capacidade {slot.Capacity} • " + (slot.HasUnknown ? "Retirada incerta" : slot.Busy ? "Em uso" : slot.Enabled ? "Ativo" : "Desativado");
    private static bool Stale(AllocationDraft draft, SlotSnapshot? slot) => draft.SlotId != slot?.SlotId || draft.Revision != (slot?.Revision ?? 0);
    internal void Select(DispensingKind kind, int address)
    { if (!Actionable || !Enum.IsDefined(kind) || address < 0 || address >= (kind == DispensingKind.Spring ? 16 : 25)) return; _state.Kind = kind; _state.Address = address; Render(); }
    internal bool SetField(string field, string value)
    {
        if (!Actionable || Draft.Uncertain) return false;
        if (field == "price" && _price is not null) _price.Text = value;
        else if (field == "capacity" && _capacity is not null && !_capacity.IsReadOnly) _capacity.Text = value;
        else if (field == "picker-height-for-test" && Ui.Model.Runtime.DevelopmentToolsEnabled && _productsBox is not null && int.TryParse(value, out var height) && height is >= 44 and <= 360) _productsBox.MaxDropDownHeight = height;
        else return false;
        return true;
    }
    internal bool ChooseProduct(Guid? product)
    {
        if (!Actionable || Draft.Uncertain || _productsBox?.IsEnabled != true) return false;
        var choice = _productsBox.Items.Cast<Choice>().SingleOrDefault(item => item.ProductId == product); if (choice is null) return false;
        _productsBox.SelectedItem = choice; return Draft.ProductId == product;
    }
    internal void Cancel()
    {
        if (!Actionable || Draft.Uncertain) return;
        _state.Drafts[Key(_state.Kind, _state.Address)] = FromSlot(SelectedSlot, _state.Kind); _message = "Rascunho descartado. Nenhuma alocação ou preço foi gravado."; Render();
    }
    internal void Review()
    {
        if (!Actionable || Draft.Uncertain) return;
        var slot = SelectedSlot; Draft.SlotId = slot?.SlotId; Draft.Revision = slot?.Revision ?? 0; Draft.BaselineProductId = slot?.ProductId; Draft.Edited();
        _message = "Dados atuais revisados. Confira produto, preço e capacidade do seu rascunho antes de Salvar."; Render();
    }
    internal async Task RefreshAsync()
    {
        if (!Actionable) return; _busy = true; Render();
        try
        {
            var data = await Ui.Model.Work(async token => (await Ui.Model.Runtime.Market.GetSlotsAsync(token), await Ui.Model.Runtime.Market.GetProductsAsync(token)));
            if (!Current) return; _slots = data.Item1; _products = data.Item2;
            foreach (var key in _state.Drafts.Where(pair => !pair.Value.Dirty && !pair.Value.Uncertain).Select(pair => pair.Key).ToArray()) _state.Drafts.Remove(key);
            _message = "Alocações atualizadas. Rascunhos pendentes mantêm sua revisão original.";
        }
        catch { if (Current) _message = "Não foi possível atualizar. Seus rascunhos foram preservados."; }
        finally { _busy = false; if (Current) Render(); }
    }
    internal async Task SaveAsync()
    {
        if (!Actionable || Draft.Uncertain) return;
        var draft = Draft; var kind = _state.Kind; var address = _state.Address; var errors = new List<string>();
        if (Stale(draft, SelectedSlot)) errors.Add("A posição mudou. Atualize e revise os dados atuais.");
        if (draft.ProductId is null && draft.BaselineProductId is null) errors.Add("Escolha o produto que será alocado.");
        if (!long.TryParse(draft.Price, NumberStyles.None, CultureInfo.InvariantCulture, out var price) || price < 0 || draft.ProductId is not null && price == 0) errors.Add(string.IsNullOrWhiteSpace(draft.Price) ? "Informe o preço desta posição." : "O preço deve ser um número inteiro positivo em créditos.");
        if (draft.ProductId is null && SelectedSlot is { } current && price != current.UnitPriceCredits) errors.Add("Ao remover o produto, mantenha o preço configurado da posição.");
        if (!int.TryParse(draft.Capacity, NumberStyles.None, CultureInfo.InvariantCulture, out var capacity) || capacity is < 1 or > 1000 || kind == DispensingKind.Locker && capacity != 1) errors.Add("Informe uma capacidade válida: 1 a 1.000 no Spring; 1 no Locker.");
        if (draft.ProductId is { } selected && _products.FirstOrDefault(product => product.ProductId == selected) is not { Approved: true }) errors.Add("Aprove o produto selecionado antes de alocar.");
        if (errors.Count > 0) { _message = string.Join("\n", errors); if (_notice is not null) _notice.Text = _message; return; }
        var request = new AllocationRequest(kind, address, draft.ProductId, capacity, price, draft.SlotId, draft.Revision);
        var context = new CommandContext(draft.OperationId, _session, "Administrator configured physical allocation and price at " + Label(kind, address));
        _busy = true; Render(); var admitted = false; var acknowledged = false;
        try
        {
            admitted = true; _serviceSubmissions++;
            var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.SaveAllocationAsync(context, request, token));
            acknowledged = result.Code == ResultCode.Succeeded;
            if (!Current) return;
            if (acknowledged && result.Value is { } saved)
            {
                _slots = _slots.Where(slot => slot.SlotId != saved.SlotId).Append(saved).ToArray();
                _state.Drafts[Key(kind, address)] = FromSlot(saved, kind); _message = Label(kind, address) + ": alocação e preço salvos. Zero unidades adicionadas.";
            }
            else { if (result.Code is ResultCode.LocalStoreUnavailable or ResultCode.Pending) draft.Uncertain = true; _message = MarketplaceViewModel.Explain(result.Code) + " Seu rascunho foi preservado."; }
        }
        catch
        {
            if (admitted && !acknowledged) draft.Uncertain = true;
            if (Current) _message = acknowledged ? "Alocação salva. Atualize a leitura para conferir." : "A confirmação da operação não chegou. Confira a alocação antes de repetir.";
        }
        finally { _busy = false; if (Current) Render(); }
    }
    private async Task ApproveAsync()
    {
        if (!Actionable || Draft.ProductId is not { } product) return; _busy = true; Render();
        try
        {
            var context = Ui.Model.Context("Administrator approved selected local catalog item for allocation");
            var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.ApproveAsync(context, product, token));
            if (!Current) return;
            if (result is { Code: ResultCode.Succeeded, Value: { } approved }) _products = _products.Where(item => item.ProductId != approved.ProductId).Append(approved).ToArray();
            _message = result.Code == ResultCode.Succeeded ? "Produto aprovado. Defina o preço desta posição e Salve para alocar." : MarketplaceViewModel.Explain(result.Code);
        }
        finally { _busy = false; if (Current) Render(); }
    }
    private void ClosePopups() { if (_productsBox is not null) _productsBox.IsDropDownOpen = false; }
    internal bool SetProductComboOpen(bool open)
    { if (!Actionable || _productsBox is not { IsVisible: true, IsEnabled: true }) return false; _productsBox.IsDropDownOpen = open; return true; }
    internal ScrollViewer? ProductPickerScroll => _productsBox?.Template.FindName("DropDownScrollViewer", _productsBox) as ScrollViewer;
    internal void WheelProductsForQualification()
    {
        if (Actionable && ProductPickerScroll?.Content is UIElement content)
            content.RaiseEvent(new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice, Environment.TickCount, -120) { RoutedEvent = System.Windows.Input.Mouse.MouseWheelEvent, Source = content });
    }
    internal Task OpenApiAsync() => Actionable && Ui.Model.Session?.Role == Role.Superuser ? _openApi() : Task.CompletedTask;
    internal Task OpenStockAsync() => Actionable && SelectedSlot is { ProductId: not null, UnitPriceCredits: > 0 } slot ? _openStock(slot) : Task.CompletedTask;
    internal object Evidence() => new { _state.Kind, _state.Address, Position = Label(_state.Kind, _state.Address), SelectedSlot, Draft = new { Draft.SlotId, Draft.Revision, Draft.ProductId, Draft.Price, Draft.Capacity, Draft.Dirty, Draft.Uncertain }, Stale = Stale(Draft, SelectedSlot), Busy = _busy, ServiceSubmissions = _serviceSubmissions, Notice = _notice?.Text, ApiVisible = Ui.Model.Session?.Role == Role.Superuser, SpringRows = _state.Kind == DispensingKind.Spring ? _rows.Keys.Order().Select(address => new { Address = address, Label = Label(DispensingKind.Spring, address), Slot = Slot(_state.Kind, address) }).ToArray() : null, ProductChoices = _productsBox?.Items.Cast<Choice>().Select(item => new { item.ProductId, item.Label }).ToArray(), Picker = ProductPickerScroll is { } picker ? new { picker.VerticalOffset, picker.ScrollableHeight, picker.ViewportHeight } : null, Actions = new[] { "Salvar", "Cancelar" } };
    public void Dispose() { _disposed = true; ++_epoch; ClosePopups(); _body.Children.Clear(); }
}
