using NekoLib.Navigation.Metadata.Attributes;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DungeonMarketplace.Core;
using NekoLib.Navigation;
using NekoLib.Navigation.Contracts.Pages;
using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

[PageReuse(PageReusePolicy.WeakSingleton)]
[PageLoad(NavigationLoadMode.LoadBeforeShow)]
public sealed class SpringPage : PageView, IBackgroundLoadable, IPageStateful
{
    private readonly Grid _root = new() { Margin = new Thickness(28, 12, 28, 16), MaxWidth = 1120, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly SmoothScrollViewer _list = new() { VerticalContentAlignment = VerticalAlignment.Top, MinHeight = 64 };
    private readonly Border _summary = new() { BorderBrush = TerminalDesign.Brush("#805923"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 12, 0, 0), Margin = new Thickness(0, 12, 0, 0) };
    private readonly TextBlock _description = TerminalDesign.Text("Escolha um produto e a quantidade para retirada no canal indicado.", 14, "#E7C78E");
    private IReadOnlyList<SlotSnapshot> _slots = [];
    private IReadOnlyList<ProductSnapshot> _products = [];
    private Dictionary<Guid, BitmapSource?> _images = [];
    private readonly List<object> _input = [];
    private long _generation;
    private bool _active, _buying;
    private long _activation, _purchaseRequest;
    internal Func<Task>? QualificationPurchaseCompletionGate { get; set; }
    private TextBox? _quantity;
    private TextBlock? _total, _message;
    private TextBlock? _quantityHint;
    private Button? _buy;
    private Button? _refresh;
    private FrameworkElement? _quantityControls;
    private long _refreshRequest;
    private Guid? _selectedSlotId;
    private string? _quantityDraft;
    private double? _restoreOffset;
    private long _stateGeneration = -1;
    private int _stateCaptureCount, _stateRestoreCount;
    private bool _lastNavigationWasBack;
    private sealed record PublicState(long Generation, Guid? SlotId, string QuantityDraft, int Quantity, double Offset);
    public object CaptureState() { _stateCaptureCount++; return new PublicState(Ui.Model.Generation, _selectedSlotId, _quantity?.Text ?? _quantityDraft ?? "1", Ui.Model.Quantity, _list.VerticalOffset); }
    public void RestoreState(object? state)
    { if (state is PublicState saved && saved.Generation == Ui.Model.Generation) { _stateRestoreCount++; _stateGeneration = saved.Generation; _selectedSlotId = saved.SlotId; _quantityDraft = saved.QuantityDraft; Ui.Model.Quantity = saved.Quantity; _restoreOffset = saved.Offset; } }
    internal Func<Task>? ReviewRefreshCompletionGate { get; set; }
    public SlotSnapshot? SelectedSlot => _slots.FirstOrDefault(row => row.SlotId == _selectedSlotId);
    public ProductSnapshot? SelectedProduct => _products.FirstOrDefault(row => row.ProductId == SelectedSlot?.ProductId);
    private IEnumerable<SlotSnapshot> VisibleSlots => _slots.Where(slot => slot.Address is >= 0 and < 16 && slot.ProductId is not null && slot.OnHand > 0 && _products.Any(product => product.ProductId == slot.ProductId));
    public SpringPage()
    {
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); _root.RowDefinitions.Add(new RowDefinition()); _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var header = new StackPanel(); header.Children.Add(TerminalDesign.Text("SUPRIMENTOS DE AVENTURA", 12, "#EDAF3C", true));
        var title = new DockPanel { Margin = new Thickness(0, 4, 0, 8) }; var refresh = TerminalDesign.Button("Atualizar", RefreshAsync); _refresh = refresh; refresh.FontSize = 12; refresh.MinHeight = 38; refresh.Padding = new Thickness(14, 6, 14, 6); DockPanel.SetDock(refresh, Dock.Right); title.Children.Add(refresh); title.Children.Add(TerminalDesign.Heading("Prepare sua jornada.", 32)); header.Children.Add(title);
        _description.Margin = new Thickness(0, 0, 0, 16); header.Children.Add(_description); _root.Children.Add(header);
        Grid.SetRow(_list, 1); _root.Children.Add(_list); Grid.SetRow(_summary, 2); _root.Children.Add(_summary); Content = _root;
        SizeChanged += (_, _) => _description.Visibility = ActualHeight < 520 ? Visibility.Collapsed : Visibility.Visible;
        _list.NativeWheelObserved += delta => RecordInput("NativeWheelRoutedEvent", delta);
        _list.NativeTouchObserved += kind => RecordInput(kind, 0);
        _list.PreviewTouchMove += (_, _) => RecordInput("NativeTouchMoveRoutedEvent", 0);
        _list.ScrollChanged += (_, _) => RecordInput("ScrollOffsetObserved", 0);
    }
    private void RecordInput(string kind, int delta)
    { _input.Add(new { Utc = DateTimeOffset.UtcNow, Kind = kind, Delta = delta, Offset = _list.VerticalOffset, SlotId = Ui.Model.SelectedSlot, Quantity = Ui.Model.Quantity }); if (_input.Count > 128) _input.RemoveAt(0); }
    public async Task LoadInBackgroundAsync(object? args)
    {
        _generation = Ui.Model.Generation;
        var generation = _generation; var request = Interlocked.Increment(ref _refreshRequest);
        var data = await Ui.Model.Work(async token =>
        {
            var slots = await Ui.Model.Runtime.Market.GetSlotsAsync(token); var products = await Ui.Model.Runtime.Market.GetProductsAsync(token); var images = new Dictionary<Guid, BitmapSource?>();
            foreach (var product in products.Where(product => slots.Any(slot => slot.Kind == DispensingKind.Spring && slot.ProductId == product.ProductId))) images[product.ProductId] = await TerminalDesign.ImageAsync(product, token);
            return (slots, products, images);
        });
        if (ReviewRefreshCompletionGate is { } completionGate) await completionGate();
        if (request != _refreshRequest || generation != Ui.Model.Generation) return;
        _slots = data.slots.Where(row => row.Kind == DispensingKind.Spring).OrderBy(row => row.Address).ToArray(); _products = data.products; _images = data.images;
    }
    public Task ApplyBackgroundResultAsync() { if (_active && !IsDisposed && _generation == Ui.Model.Generation) Render(); return Task.CompletedTask; }
    public override async Task OnNavigatedToAsync(NavigationArgs args)
    { Interlocked.Increment(ref _activation); _active = true; _lastNavigationWasBack = args.IsBackNavigation; if (_stateGeneration != Ui.Model.Generation) { _selectedSlotId = null; _quantityDraft = null; _restoreOffset = null; _stateGeneration = Ui.Model.Generation; } await RefreshAsync(); }
    public override Task OnNavigatedFromAsync() { Interlocked.Increment(ref _activation); _active = false; _buying = false; return Task.CompletedTask; }
    public async Task RefreshAsync()
    {
        var activation = _activation; var generation = Ui.Model.Generation;
        try { await LoadInBackgroundAsync(null); }
        catch (Exception exception)
        {
            var current = _active && !IsDisposed && activation == _activation && generation == Ui.Model.Generation && ReferenceEquals(NavigationService.Current, this);
            ((App)Application.Current).ObserveUiCompletion(new { Page = "SpringRefresh", Current = current, generation, activation, ErrorType = exception.GetType().Name });
            if (current) Ui.Model.Status = "Não foi possível atualizar. Os últimos itens continuam visíveis. Toque Atualizar para tentar novamente.";
            return;
        }
        if (!_active || IsDisposed || activation != _activation || generation != Ui.Model.Generation || _generation != Ui.Model.Generation) return;
        var selection = _selectedSlotId; var offset = _restoreOffset ?? _list.VerticalOffset; _restoreOffset = null;
        _selectedSlotId = VisibleSlots.Any(row => row.SlotId == selection) ? selection : VisibleSlots.FirstOrDefault()?.SlotId; Ui.Model.SelectedSlot = _selectedSlotId;
        if (int.TryParse(_quantityDraft, out var quantity) && quantity is >= 1 and <= 1000) Ui.Model.Quantity = quantity;
        Render(); _list.ScrollToVerticalOffset(offset);
        if (Ui.Model.Status.StartsWith("Não foi possível atualizar", StringComparison.Ordinal)) Ui.Model.Status = "Estoque atualizado.";
    }
    public void SelectForVisualReview(string label, int quantity)
    { _selectedSlotId = VisibleSlots.FirstOrDefault(row => row.Label == label)?.SlotId; Ui.Model.SelectedSlot = _selectedSlotId; Ui.Model.Quantity = Math.Clamp(quantity, 1, 1000); _quantityDraft = Ui.Model.Quantity.ToString(CultureInfo.InvariantCulture); Render(); }
    internal bool SelectChannel(int address, int? quantity = null)
    {
        if (!_active || IsDisposed || _generation != Ui.Model.Generation || quantity is < 1 or > 1000 || VisibleSlots.FirstOrDefault(row => row.Address == address) is not { } slot) return false;
        var offset = _list.VerticalOffset; _selectedSlotId = slot.SlotId; Ui.Model.SelectedSlot = slot.SlotId; Render(); _list.ScrollToVerticalOffset(offset); if (quantity is { } requested) SetQuantity(requested); return true;
    }
    internal async Task<object> CheckDraftsForReviewAsync()
    {
        var selected = Ui.Model.SelectedSlot; var invalid = new List<object>();
        foreach (var draft in new[] { "", "0", "abc" })
        { _quantity!.Text = draft; await PurchaseAsync(); invalid.Add(new { Draft = draft, BuyDisabled = _buy?.IsEnabled == false, Total = _total?.Text, NoAuthenticationOpened = !((MainWindow)Application.Current.MainWindow).IsChromeBlocked }); }
        SetQuantity(2);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ReviewRefreshCompletionGate = () => { entered.TrySetResult(); return release.Task; };
        var refresh = RefreshAsync(); await entered.Task; SetQuantity(3); release.SetResult(); await refresh; ReviewRefreshCompletionGate = null;
        var latestQuantityPreserved = Ui.Model.Quantity == 3 && _quantity?.Text == "3"; SetQuantity(2);
        return new { InvalidDrafts = invalid, LatestQuantityDuringRefreshPreserved = latestQuantityPreserved, SelectionPreserved = selected == Ui.Model.SelectedSlot, Scope = "UI-only invalid draft rejection before login/quote; read-only refresh with controlled completion" };
    }
    private void Render()
    {
        if (!_active || IsDisposed || _generation != Ui.Model.Generation) return;
        if (!VisibleSlots.Any(slot => slot.SlotId == _selectedSlotId)) _selectedSlotId = VisibleSlots.FirstOrDefault()?.SlotId;
        Ui.Model.SelectedSlot = _selectedSlotId;
        var cards = new StackPanel();
        foreach (var slot in VisibleSlots)
        {
            var product = _products.FirstOrDefault(row => row.ProductId == slot.ProductId); var selected = slot.SlotId == _selectedSlotId;
            var content = new Grid(); content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) }); content.ColumnDefinitions.Add(new ColumnDefinition());
            var picture = new Border { Width = 80, Height = 88, Background = TerminalDesign.Brush("#3B2814"), CornerRadius = new CornerRadius(8), VerticalAlignment = VerticalAlignment.Center };
            picture.Child = product is not null && _images.TryGetValue(product.ProductId, out var image) && image is not null ? new Image { Source = image, Stretch = Stretch.Uniform, Margin = new Thickness(4) } : TerminalDesign.Text("♧", 30, "#BE985C"); content.Children.Add(picture);
            var description = new Grid(); description.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); description.RowDefinitions.Add(new RowDefinition()); description.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            description.Children.Add(TerminalDesign.Text("CANAL " + slot.Label, 12, "#EBAA32", true));
            var identity = new StackPanel { Margin = new Thickness(0, 8, 0, 10), VerticalAlignment = VerticalAlignment.Center }; identity.Children.Add(TerminalDesign.Heading(product?.Name ?? "Canal sem produto", 23)); identity.Children.Add(TerminalDesign.Text(product is null ? "Aguardando preparação da equipe" : "Suprimento · retirada por unidade", 13, "#E2C28E")); Grid.SetRow(identity, 1); description.Children.Add(identity);
            var bottom = new DockPanel(); var available = Math.Max(0, slot.OnHand - slot.Held); var stock = TerminalDesign.Text(available + (available == 1 ? " disponível" : " disponíveis"), 12, "#EBC278"); stock.HorizontalAlignment = HorizontalAlignment.Right; DockPanel.SetDock(stock, Dock.Right); bottom.Children.Add(stock); bottom.Children.Add(TerminalDesign.Text(product is null ? "—" : slot.UnitPriceCredits + " créditos", 21, "#FFF0D2", true)); Grid.SetRow(bottom, 2); description.Children.Add(bottom); Grid.SetColumn(description, 1); content.Children.Add(description);
            var button = TerminalDesign.Button("", () => { if (product is not null) SelectChannel(slot.Address); return Task.CompletedTask; });
            button.Content = content; button.HorizontalContentAlignment = HorizontalAlignment.Stretch; button.Padding = new Thickness(20); button.Margin = new Thickness(0, 0, 0, 14); button.MinHeight = 176; button.IsEnabled = product is not null;
            button.BorderThickness = new Thickness(selected ? 2 : 1); button.BorderBrush = TerminalDesign.Brush(selected ? "#EDAB32" : "#967044");
            System.Windows.Automation.AutomationProperties.SetName(button, "Canal " + slot.Label + " • " + (product?.Name ?? "vazio") + (selected ? " selecionado" : "")); cards.Children.Add(button);
        }
        if (!cards.Children.OfType<Button>().Any()) { var empty = new StackPanel { Margin = new Thickness(20, 24, 20, 24) }; empty.Children.Add(TerminalDesign.Heading("Sem suprimentos disponíveis.", 23)); empty.Children.Add(TerminalDesign.Text("Não há canais com itens em estoque no momento. Consulte a equipe ou atualize a lista.", 15, "#E1BE87")); cards.Children.Add(empty); }
        _list.Content = cards; RenderSummary();
    }
    private void RenderSummary()
    {
        var product = SelectedProduct; var body = new StackPanel();
        body.Children.Add(TerminalDesign.Text("SUA SELEÇÃO", 12, "#EAAE38", true)); var name = TerminalDesign.Heading(product?.Name ?? "Selecione um canal", 23); name.Margin = new Thickness(0, 4, 0, 8); body.Children.Add(name);
        var quantity = new DockPanel { Margin = new Thickness(0, 0, 0, 8) }; var controls = new StackPanel { Orientation = Orientation.Horizontal, IsEnabled = !_buying }; _quantityControls = controls;
        var minus = TerminalDesign.Button("−", () => { SetQuantity(Ui.Model.Quantity - 1); return Task.CompletedTask; }); minus.Width = 42; minus.MinHeight = 38; minus.Padding = new Thickness(4); controls.Children.Add(minus);
        _quantity = new TextBox { Text = _quantityDraft ?? Ui.Model.Quantity.ToString(CultureInfo.InvariantCulture), Width = 66, FontSize = 17, Padding = new Thickness(8), Margin = new Thickness(6, 0, 6, 0), HorizontalContentAlignment = HorizontalAlignment.Center, MaxLength = 4 };
        var quantityBox = _quantity;
        _quantity.TextChanged += (_, _) => { if (!ReferenceEquals(_quantity, quantityBox)) return; _quantityDraft = quantityBox.Text; if (int.TryParse(quantityBox.Text, out var value) && value is >= 1 and <= 1000) Ui.Model.Quantity = value; UpdateAmounts(); }; controls.Children.Add(_quantity);
        var plus = TerminalDesign.Button("+", () => { SetQuantity(Ui.Model.Quantity + 1); return Task.CompletedTask; }); plus.Width = 42; plus.MinHeight = 38; plus.Padding = new Thickness(4); controls.Children.Add(plus); DockPanel.SetDock(controls, Dock.Right); quantity.Children.Add(controls); _quantityHint = TerminalDesign.Text("Quantidade", 14, "#E7C78E"); quantity.Children.Add(_quantityHint); body.Children.Add(quantity);
        System.Windows.Automation.AutomationProperties.SetName(_quantity, "Quantidade");
        var purchase = new DockPanel(); _buy = TerminalDesign.Button(_buying ? "Confirmando…" : "Comprar seleção  →", PurchaseAsync, true); _buy.MinWidth = 204; _buy.MinHeight = 56; _buy.Padding = new Thickness(24, 14, 24, 14); DockPanel.SetDock(_buy, Dock.Right); purchase.Children.Add(_buy); _total = TerminalDesign.Text("", 26, "#FFF1D1", true); _total.VerticalAlignment = VerticalAlignment.Center; purchase.Children.Add(_total); body.Children.Add(purchase);
        _message = TerminalDesign.Text("", 12, "#E8B260"); _message.Visibility = Visibility.Collapsed; body.Children.Add(_message); _summary.Child = body; UpdateAmounts();
    }
    private void SetQuantity(int quantity) { Ui.Model.Quantity = Math.Clamp(quantity, 1, 1000); if (_quantity is not null) _quantity.Text = Ui.Model.Quantity.ToString(CultureInfo.InvariantCulture); UpdateAmounts(); }
    private void UpdateAmounts()
    {
        var product = SelectedProduct; var slot = SelectedSlot; long total = 0; var valid = product is not null && slot is { UnitPriceCredits: > 0 } && long.TryParse(_quantity?.Text, out var quantity) && quantity is >= 1 and <= 1000;
        try { if (valid) total = checked(slot!.UnitPriceCredits * Ui.Model.Quantity); } catch (OverflowException) { valid = false; }
        if (_total is not null) _total.Text = product is null ? "— créditos" : valid ? total + " créditos" : "Quantidade inválida";
        _list.IsEnabled = !_buying; if (_quantityControls is not null) _quantityControls.IsEnabled = !_buying && product is not null; if (_refresh is not null) _refresh.IsEnabled = !_buying;
        var ready = slot is not null && Ui.Model.Runtime.IsBoardReady(slot.BoardId);
        if (_quantityHint is not null) _quantityHint.Text = "Quantidade" + (slot?.HasUnknown == true ? " • Retirada incerta; procure a equipe." : slot?.Busy == true ? " • Retirada em andamento. Aguarde e toque Atualizar." : slot?.Enabled == false ? " • Canal desativado; procure a equipe." : slot is not null && slot.OnHand - slot.Held == 0 ? " • Unidades reservadas. Aguarde e atualize." : slot is not null && Ui.Model.Quantity > slot.OnHand - slot.Held ? " • Acima do estoque disponível." : "");
        if (_buy is not null) { _buy.Content = _buying ? "Confirmando…" : product is null ? "Sem estoque" : "Comprar seleção  →"; _buy.IsEnabled = valid && !_buying && ready && slot is { Enabled: true, Busy: false, HasUnknown: false } && product!.Approved && Ui.Model.Quantity <= slot.OnHand - slot.Held; }
        if (!ready && slot is not null) Message("Retiradas indisponíveis neste controlador. Consulte a equipe.");
    }
    private Task PurchaseAsync() => PurchaseCoreAsync(text => NavigationService.ShowDialogAsync<ConfirmDialog>(text));
    internal Task? BeginActualPurchase()
        => _active && !_buying && _buy is { IsVisible: true, IsEnabled: true } && !((MainWindow)Application.Current.MainWindow).IsChromeBlocked ? Ui.Model.Run(PurchaseAsync) : null;
    internal Task PurchaseForQualificationAsync(Func<string, Task<bool>> confirmation)
    { if (!Ui.Model.Runtime.DevelopmentToolsEnabled) throw new InvalidOperationException("Explicit development fixture required"); return PurchaseCoreAsync(confirmation); }
    private async Task PurchaseCoreAsync(Func<string, Task<bool>> confirmation)
    {
        if (_buying || !_active || SelectedSlot is not { } slot || SelectedProduct is not { } product) return;
        if (!Ui.Model.Runtime.IsBoardReady(slot.BoardId)) { Message("Retiradas indisponíveis neste controlador. Consulte a equipe."); return; }
        if (!int.TryParse(_quantity?.Text, out var quantity) || quantity is < 1 or > 1000) { UpdateAmounts(); Message("Informe uma quantidade válida entre 1 e 1.000."); return; }
        Ui.Model.Quantity = quantity;
        var generation = Ui.Model.Generation; var activation = _activation; var request = Interlocked.Increment(ref _purchaseRequest); var slotId = slot.SlotId; var productId = product.ProductId; var productName = product.Name;
        bool Current() => generation == Ui.Model.Generation && activation == _activation && _active && !IsDisposed && ReferenceEquals(NavigationService.Current, this);
        _buying = true; RenderSummary();
        try
        {
            if (!await Ui.Model.EnsureLoginAsync() || !Current()) return;
            if (Ui.Model.SelectedSlot != slotId || Ui.Model.Quantity != quantity || SelectedProduct?.ProductId != productId) { Message("Sua seleção mudou. Confira os itens novamente."); return; }
            var sessionId = Ui.Model.Session!.SessionId;
            var quote = await Ui.Model.Work(token => Ui.Model.Runtime.Market.QuoteAsync(sessionId, slotId, quantity, token));
            if (!Current()) return;
            if (quote.Value is null || quote.Code != ResultCode.Succeeded) { Message(MarketplaceViewModel.Explain(quote.Code)); return; }
            if (quote.Value.ProductId != productId) return;
            if (!await confirmation(productName + ": confirmar " + quote.Value.Quantity + " unidade(s) por " + quote.Value.TotalCredits + " créditos?")) return;
            if (!Current() || Ui.Model.SelectedSlot != slotId || Ui.Model.Quantity != quantity) return;
            Message("Retirada em andamento. Aguarde a confirmação do terminal."); var context = Ui.Model.Context("Customer confirmed Spring quantity quote");
            var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.PurchaseAsync(context, quote.Value, token));
            if (QualificationPurchaseCompletionGate is { } gate) await gate();
            ((App)Application.Current).ObserveUiCompletion(new { Page = "Spring", generation, activation, Current = Current(), PurchaseId = result.Value?.PurchaseId });
            if (!Current()) return;
            Ui.Model.ReportPurchaseResult(result); await Ui.Model.NavigateAsync<WalletPage>();
        }
        catch (Exception) when (!Current()) { ((App)Application.Current).ObserveUiCompletion(new { Page = "Spring", generation, activation, Current = false, Outcome = "StaleErrorObserved" }); }
        finally { if (request == _purchaseRequest) { _buying = false; if (Current()) UpdateAmounts(); } }
    }
    private void Message(string message) { if (_message is not null) { _message.Text = message; _message.Visibility = Visibility.Visible; } }
    private object Bounds(FrameworkElement element) { var point = element.TranslatePoint(new Point(), this); return new { Left = point.X, Top = point.Y, Width = element.ActualWidth, Height = element.ActualHeight, FullyInPage = point.Y >= -1 && point.Y + element.ActualHeight <= ActualHeight + 1 }; }
    internal void ScrollForQualification(double offset) => _list.ScrollToVerticalOffset(offset);
    private long? DisplayTotalCredits() { try { return checked(SelectedSlot?.UnitPriceCredits * Ui.Model.Quantity); } catch (OverflowException) { return null; } }
    public object SelectionEvidence() => new { Slot = SelectedSlot, Product = SelectedProduct is { } product ? new { product.ProductId, product.Name, product.PriceCredits } : null, Quantity = Ui.Model.Quantity, QuantityDraft = _quantity?.Text, CanBuy = _buy?.IsEnabled, EffectiveUnitPriceCredits = SelectedSlot?.UnitPriceCredits, TotalCredits = DisplayTotalCredits(), VisibleChannels = VisibleSlots.Select(slot => new { slot.SlotId, slot.Label, slot.Address, slot.OnHand, slot.Held, slot.Enabled, slot.Busy, slot.HasUnknown }).ToArray(), ConfiguredChannels = _slots.Count, PhysicalChannelLimit = 16, StateCaptureCount = _stateCaptureCount, StateRestoreCount = _stateRestoreCount, LastNavigationWasBack = _lastNavigationWasBack, List = Bounds(_list), Summary = Bounds(_summary), Buy = _buy is null ? null : Bounds(_buy), QuantityControl = _quantity is null ? null : Bounds(_quantity), ScrollOffset = _list.VerticalOffset, ScrollableHeight = _list.ScrollableHeight, Wheel = _list.WheelEvidence(), Input = _input.ToArray(), Layout = "One column; only stocked assigned channels in addresses0..15; list alone scrolls; selection controls are pinned" };
}
