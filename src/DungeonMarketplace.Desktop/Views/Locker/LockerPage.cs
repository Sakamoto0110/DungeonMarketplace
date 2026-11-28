using NekoLib.Navigation.Metadata.Attributes;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DungeonMarketplace.Core;
using NekoLib.Navigation;
using NekoLib.Navigation.Contracts.Pages;
using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

/// <summary>Responsive real-DIP terminal layout following the owner's composition reference.</summary>
[PageReuse(PageReusePolicy.WeakSingleton)]
[PageLoad(NavigationLoadMode.LoadInBackground)]
public sealed class LockerPage : PageView, IBackgroundLoadable, IPageStateful
{
    private IReadOnlyList<SlotSnapshot> _slots = [];
    private IReadOnlyList<ProductSnapshot> _products = [];
    private ExemplarSnapshot? _exemplar;
    private BitmapSource? _image;
    private CatalogImageSnapshot? _imageMetadata;
    private long _generation;
    private bool _active;
    private bool _buying;
    private long _activation, _purchaseRequest;
    internal Func<Task>? QualificationPurchaseCompletionGate { get; set; }
    private long _selectionRequest;
    private long _appliedSelectionRequest;
    private Guid? _pageSelection;
    private long _stateGeneration = -1;
    private double? _restoreOffset;
    private sealed record PublicState(long Generation, Guid? SlotId, double Offset);
    public object CaptureState() => new PublicState(Ui.Model.Generation, _pageSelection, _scroll.VerticalOffset);
    public void RestoreState(object? state)
    { if (state is PublicState saved && saved.Generation == Ui.Model.Generation) { _stateGeneration = saved.Generation; _pageSelection = saved.SlotId; _restoreOffset = saved.Offset; } }
    internal Func<Task>? ReviewSelectionCompletionGate { get; set; }
    private readonly Grid _root = new() { Margin = new Thickness(28, 12, 28, 0), MaxWidth = 1120, HorizontalAlignment = HorizontalAlignment.Stretch };
    private UniformGrid? _slotGrid;
    private readonly SmoothScrollViewer _scroll;
    private FrameworkElement? _sheet;
    private Button? _actionButton;
    private bool _updatingLayout;
    private readonly NekoLib.Mvvm.RelayCommand<SlotSnapshot> _selectSlot;
    private bool CanSelectSlot(SlotSnapshot? slot) => slot is not null && _active && !IsDisposed && _generation == Ui.Model.Generation && _slots.Any(current => ReferenceEquals(current, slot));
    public SlotSnapshot? SelectedSlot => _slots.FirstOrDefault(slot => slot.SlotId == Ui.Model.SelectedSlot);
    public ProductSnapshot? SelectedProduct => _products.FirstOrDefault(product => product.ProductId == SelectedSlot?.ProductId);
    public ExemplarSnapshot? SelectedExemplar => _exemplar;
    internal async Task<bool> SelectAddressAsync(int address)
    {
        var slot = _slots.FirstOrDefault(row => row.Address == address); if (!CanSelectSlot(slot)) return false;
        await SelectAsync(slot!); return true;
    }
    public LockerPage()
    {
        _selectSlot = new NekoLib.Mvvm.RelayCommand<SlotSnapshot>(slot =>
        {
            // Execute does not consult CanExecute; reject stale command parameters here too.
            if (CanSelectSlot(slot)) _ = Ui.Model.Run(() => SelectAsync(slot!));
        }, slot => slot is not null);
        _scroll = new SmoothScrollViewer { Content = _root, VerticalContentAlignment = VerticalAlignment.Top }; Content = _scroll;
        SizeChanged += (_, _) => UpdateResponsiveLayout();
        _root.SizeChanged += (_, _) => UpdateResponsiveLayout();
    }
    private void UpdateResponsiveLayout()
    {
        if (_updatingLayout || _slotGrid is null || _sheet is null || ActualWidth <= 0 || ActualHeight <= 0) return;
        _updatingLayout = true;
        try
        {
            var width = _root.ActualWidth > 0 ? _root.ActualWidth : Math.Min(ActualWidth - 56, 1120);
            var gridHeight = Math.Clamp(Math.Min((width + 8) / 2.0 + 30, Math.Max(220, ActualHeight - 420)), 220, 630);
            _slotGrid.Height = gridHeight;
        }
        finally { _updatingLayout = false; }
    }
    private static SolidColorBrush Brush(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
    private static TextBlock Text(string value, double size = 14, string color = "#F4E2C0", bool bold = false)
        => new() { Text = value, FontSize = size, Foreground = Brush(color), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap };
    public async Task LoadInBackgroundAsync(object? args)
    {
        var generation = Ui.Model.Generation; var request = Interlocked.Increment(ref _loadRequest);
        var data = await Ui.Model.Work(async token => (await Ui.Model.Runtime.Market.GetSlotsAsync(token), await Ui.Model.Runtime.Market.GetProductsAsync(token)));
        if (ReviewLoadCompletionGate is { } gate) await gate();
        if (generation != Ui.Model.Generation || request != _loadRequest || IsDisposed) return;
        _generation = generation;
        _slots = data.Item1.Where(slot => slot.Kind == DispensingKind.Locker).OrderBy(slot => slot.Address).ToArray(); _products = data.Item2;
    }
    public Task ApplyBackgroundResultAsync() { if (_generation == Ui.Model.Generation && _active && !IsDisposed) Render(); return Task.CompletedTask; }
    public override async Task OnNavigatedToAsync(NavigationArgs args)
    {
        Interlocked.Increment(ref _activation);
        if (_stateGeneration != Ui.Model.Generation) { _pageSelection = null; _restoreOffset = null; _stateGeneration = Ui.Model.Generation; }
        _active = true; await LoadInBackgroundAsync(null);
        if (_generation != Ui.Model.Generation || !_active) return;
        var selected = _slots.FirstOrDefault(slot => slot.SlotId == _pageSelection) ?? _slots.FirstOrDefault(slot => slot.SlotId == Ui.Model.SelectedSlot) ?? _slots.FirstOrDefault(slot => slot.Label == "A1") ?? _slots.FirstOrDefault();
        if (selected is not null) await SelectAsync(selected); else Render();
        if (_restoreOffset is { } offset) { _restoreOffset = null; _scroll.ScrollToVerticalOffset(offset); }
    }
    private long _loadRequest;
    internal Func<Task>? ReviewLoadCompletionGate { get; set; }
    public override Task OnNavigatedFromAsync() { Interlocked.Increment(ref _activation); Interlocked.Increment(ref _loadRequest); _active = false; _buying = false; Interlocked.Increment(ref _selectionRequest); return Task.CompletedTask; }
    private async Task SelectAsync(SlotSnapshot slot)
    {
        var generation = Ui.Model.Generation; var request = Interlocked.Increment(ref _selectionRequest);
        _pageSelection = slot.SlotId; Ui.Model.SelectedSlot = slot.SlotId; Ui.Model.Quantity = 1;
        ExemplarSnapshot? exemplar = null; BitmapSource? bitmapResult = null; CatalogImageSnapshot? metadata = null;
        var product = _products.FirstOrDefault(row => row.ProductId == slot.ProductId);
        if (slot.ExemplarId is { } id) exemplar = (await Ui.Model.Work(token => Ui.Model.Runtime.Market.GetExemplarAsync(id, token))).Value;
        if (!IsCurrent()) return;
        var image = product?.CatalogVariants.Select(variant => variant.Image).FirstOrDefault(candidate => candidate.Status == CatalogImageStatus.Verified);
        if (image is not null)
        {
            bitmapResult = await Ui.Model.Work(async token =>
            {
                var path = await Ui.Model.Runtime.Media.ResolveVerifiedPathAsync(image, token); if (path is null) return null;
                var bytes = await File.ReadAllBytesAsync(path, token);
                if (!Convert.ToHexString(SHA256.HashData(bytes)).Equals(image.Sha256, StringComparison.OrdinalIgnoreCase)) return null;
                using var stream = new MemoryStream(bytes);
                var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad; bitmap.DecodePixelWidth = 120; bitmap.StreamSource = stream; bitmap.EndInit(); bitmap.Freeze(); return (BitmapSource?)bitmap;
            });
            if (bitmapResult is not null) metadata = image;
        }
        if (ReviewSelectionCompletionGate is { } completionGate) await completionGate();
        if (!IsCurrent()) return;
        _appliedSelectionRequest = request; _exemplar = exemplar; _image = bitmapResult; _imageMetadata = metadata; Render();
        bool IsCurrent() => request == _selectionRequest && generation == Ui.Model.Generation && _active && !IsDisposed && Ui.Model.SelectedSlot == slot.SlotId;
    }
    internal async Task<object> CheckLateSelectionForReviewAsync()
    {
        var a = _slots.First(slot => slot.Label == "A1"); var b = _slots.First(slot => slot.Label == "A2");
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ReviewSelectionCompletionGate = () => { entered.TrySetResult(); return release.Task; };
        var late = SelectAsync(a); await entered.Task; ReviewSelectionCompletionGate = null; await SelectAsync(b);
        var applied = _appliedSelectionRequest; release.SetResult(); await late;
        var differentSlot = SelectedSlot?.SlotId == b.SlotId && _exemplar?.ExemplarId == b.ExemplarId && applied == _appliedSelectionRequest;
        entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ReviewSelectionCompletionGate = () => { entered.TrySetResult(); return release.Task; };
        late = SelectAsync(a); await entered.Task; ReviewSelectionCompletionGate = null; await SelectAsync(a);
        applied = _appliedSelectionRequest; release.SetResult(); await late;
        return new { DifferentSlotLateResultRejected = differentSlot, SameSlotOlderRequestRejected = applied == _appliedSelectionRequest, AppliedRequest = _appliedSelectionRequest, CurrentRequest = _selectionRequest, Scope = "Read-only actual catalog/exemplar/image loads with controlled completion gates" };
    }
    private void Render()
    {
        if (!_active || IsDisposed) return;
        var body = new StackPanel(); _sheet = null; _actionButton = null; _root.Children.Clear(); _root.Children.Add(body);
        body.Children.Add(Text("CRIATURAS & EQUIPAMENTOS", 12, "#F0AD32", true));
        var title = new DockPanel { Margin = new Thickness(0, 4, 0, 18) };
        var terminal = Text("Locker 01", 12, "#E4B35A"); terminal.HorizontalAlignment = HorizontalAlignment.Right; terminal.VerticalAlignment = VerticalAlignment.Bottom; terminal.Margin = new Thickness(12, 0, 0, 5); DockPanel.SetDock(terminal, Dock.Right); title.Children.Add(terminal);
        var heading = Text("Encontre seu exemplar.", 32, "#FFF1D9", true); heading.FontFamily = new FontFamily("Georgia"); title.Children.Add(heading); body.Children.Add(title);
        var grid = new UniformGrid { Columns = 5, Rows = 5, Height = 360, Margin = new Thickness(-4, 0, -4, 0) }; _slotGrid = grid;
        foreach (var slot in _slots)
        {
            var product = _products.FirstOrDefault(row => row.ProductId == slot.ProductId);
            var occupied = slot.OnHand > 0 && product is not null; var selected = Ui.Model.SelectedSlot == slot.SlotId;
            var button = new Button { MinHeight = 36, Padding = new Thickness(4), Margin = new Thickness(4), FontSize = 17,
                BorderBrush = Brush(selected ? "#E9A634" : occupied ? "#9B713D" : "#786039"), BorderThickness = new Thickness(selected ? 1.6 : 0.7),
                Background = Brush(selected ? "#50310F" : occupied ? "#301D0D" : "#1C1004"), Foreground = Brush(slot.Enabled ? "#F3D19B" : "#897957"),
                Content = slot.Label + (occupied ? "  ♙" : !slot.Enabled ? "  ⊘" : ""),
                Command = _selectSlot, CommandParameter = slot };
            System.Windows.Automation.AutomationProperties.SetName(button, "Compartimento " + slot.Label + (selected ? " selecionado" : "") + (occupied ? " ocupado" : " vazio"));
            button.ToolTip = product?.Name ?? (!slot.Enabled ? "Compartimento desativado" : "Compartimento vazio");
            if (!occupied)
            {
                button.BorderThickness = new Thickness(0);
                var frame = new Grid(); frame.Children.Add(button);
                var outline = new System.Windows.Shapes.Rectangle { Stroke = Brush("#9A7840"), StrokeThickness = 1, StrokeDashArray = [3, 2.5], RadiusX = 6, RadiusY = 6, Margin = new Thickness(4), IsHitTestVisible = false };
                frame.Children.Add(outline); grid.Children.Add(frame);
            }
            else grid.Children.Add(button);
        }
        body.Children.Add(grid);
        var occupancy = new DockPanel { Margin = new Thickness(0, 6, 0, 14) };
        var selectedLabel = Text("Selecionado: " + (SelectedSlot?.Label ?? "—"), 12, "#F2C674"); DockPanel.SetDock(selectedLabel, Dock.Right); occupancy.Children.Add(selectedLabel);
        var occupiedCount = _slots.Count(slot => slot.OnHand > 0); var disabledCount = _slots.Count(slot => !slot.Enabled);
        occupancy.Children.Add(Text(occupiedCount + (occupiedCount == 1 ? " ocupado · " : " ocupados · ") + disabledCount + (disabledCount == 1 ? " desativado" : " desativados"), 12, "#F2C674")); body.Children.Add(occupancy);
        RenderSheet(body); UpdateResponsiveLayout();
    }
    private void RenderSheet(Panel body)
    {
        var slot = SelectedSlot; var product = SelectedProduct;
        if (slot is null || product is null || slot.OnHand <= 0)
        {
            var empty = new Border { Background = Brush("#301D0D"), BorderBrush = Brush("#806035"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(20), MinHeight = 180 };
            var copy = new StackPanel(); copy.Children.Add(Text(slot?.Label ?? "Locker", 15, "#E6AF51", true)); copy.Children.Add(Text("Compartimento sem exemplar disponível.", 18)); empty.Child = copy; _sheet = empty; empty.Height = 330; body.Children.Add(empty); return;
        }
        var sheet = new Grid(); for (var row = 0; row < 4; row++) sheet.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var top = new Grid { Margin = new Thickness(0, 0, 0, 14) };
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(108) }); top.ColumnDefinitions.Add(new ColumnDefinition()); top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var portrait = new Border { Width = 96, Height = 96, CornerRadius = new CornerRadius(48), BorderBrush = Brush("#93632C"), BorderThickness = new Thickness(1), Background = Brush("#3E270F"), VerticalAlignment = VerticalAlignment.Center };
        if (_image is not null) portrait.Child = new Image { Source = _image, Stretch = Stretch.UniformToFill, Clip = new EllipseGeometry(new Point(47.5, 47.5), 47.5, 47.5), Width = 95, Height = 95 };
        else portrait.Child = new TextBlock { Text = "♙", FontSize = 28, Foreground = Brush("#D8AD65"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        top.Children.Add(portrait);
        var identity = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        identity.Children.Add(Text((_exemplar?.Category ?? product.Name).ToUpperInvariant(), 12, "#F0A72E", true));
        var name = Text(_exemplar?.Name ?? product.Name, 30, "#FFF3DE", true); name.FontFamily = new FontFamily("Georgia"); name.Margin = new Thickness(0, 4, 0, 0); identity.Children.Add(name); Grid.SetColumn(identity, 1); top.Children.Add(identity);
        var identifier = Text("Exemplar " + (_exemplar?.ExemplarId.ToString("N")[..6].ToUpperInvariant() ?? product.Source.Index) + " · Compartimento " + slot.Label, 12, "#D6BC92"); identifier.Margin = new Thickness(0, 5, 0, 0); identity.Children.Add(identifier);
        var availability = !slot.Enabled ? "Desativado" : slot.HasUnknown ? "Aguardando conciliação" : slot.Busy ? "Retirada em andamento" : slot.OnHand > slot.Held && product.Approved ? "Disponível" : "Indisponível";
        var condition = Text((_exemplar?.HitPoints?.ToString(CultureInfo.InvariantCulture) ?? "—") + " pontos de vida  ·  " + availability, 13, "#E9BD70"); condition.Margin = new Thickness(0, 6, 0, 0); identity.Children.Add(condition);
        var badge = new Border { Child = Text(slot.Label, 12, "#E9BA69"), BorderBrush = Brush("#8B5E25"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3), Padding = new Thickness(7, 5, 7, 5), VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(badge, 2); top.Children.Add(badge); sheet.Children.Add(top);
        var divider = new Border { Height = 1, Background = Brush("#805923"), Margin = new Thickness(0, 0, 0, 8) }; Grid.SetRow(divider, 1); sheet.Children.Add(divider);
        var abilities = new UniformGrid { Columns = 6, Height = 72 }; Grid.SetRow(abilities, 2);
        foreach (var ability in new[] { ("strength", "str", "Força"), ("dexterity", "dex", "Destreza"), ("constitution", "con", "Constituição"), ("intelligence", "int", "Inteligência"), ("wisdom", "wis", "Sabedoria"), ("charisma", "cha", "Carisma") })
        {
            var column = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var label = Text(ability.Item3, 11, "#E1BD7F", true); label.TextAlignment = TextAlignment.Center; column.Children.Add(label);
            var value = Text(AbilityValue(ability.Item1, ability.Item2), 22, "#FFF0CD", true); value.TextAlignment = TextAlignment.Center; value.Margin = new Thickness(0, 4, 0, 0); column.Children.Add(value); abilities.Children.Add(new Border { Child = column, Background = Brush("#23170C"), BorderBrush = Brush("#70522B"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(6), Margin = new Thickness(0, 0, 6, 0) });
        }
        sheet.Children.Add(abilities);
        var statusLine = Text("Observação: " + (_exemplar?.Trait ?? "Sem observação individual informada"), 13, "#E9BD70"); statusLine.Margin = new Thickness(0, 14, 0, 0); Grid.SetRow(statusLine, 3); sheet.Children.Add(statusLine);
        _sheet = new Border { Child = sheet, Background = Brush("#301D0D"), BorderBrush = Brush("#8F6028"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(20), Margin = new Thickness(0, 0, 0, 16), MinHeight = 260 }; body.Children.Add(_sheet);
        var action = new Grid(); action.ColumnDefinitions.Add(new ColumnDefinition()); action.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var price = new StackPanel(); price.Children.Add(Text("Valor do exemplar", 12, "#ECC778")); var amount = Text(slot.UnitPriceCredits + " créditos", 26, "#FFF1D1", true); amount.Margin = new Thickness(0, 6, 0, 0); price.Children.Add(amount); action.Children.Add(price);
        var button = new Button { Content = _buying ? "Aguarde…" : "Retirar exemplar  →", Background = Brush("#EEAE3D"), Foreground = Brush("#261600"), BorderBrush = Brush("#EEAE3D"), FontSize = 17, Padding = new Thickness(24, 14, 24, 14), MinHeight = 56, IsEnabled = !_buying && slot.Enabled && !slot.Busy && !slot.HasUnknown && slot.OnHand > slot.Held && slot.UnitPriceCredits > 0 && product.Approved };
        _actionButton = button;
        button.Command = new NekoLib.Mvvm.RelayCommand(() => _ = Ui.Model.Run(PurchaseAsync)); Grid.SetColumn(button, 1); action.Children.Add(button); body.Children.Add(action);
    }
    private string AbilityValue(string name, string abbreviation)
    {
        if (_exemplar is not null)
        {
            try { using var document = JsonDocument.Parse(_exemplar.AttributesJson); if (document.RootElement.TryGetProperty(name, out var value) || document.RootElement.TryGetProperty(abbreviation, out value)) return value.ToString(); }
            catch (JsonException) { }
        }
        return SelectedProduct?.CatalogVariants.SelectMany(variant => variant.Attributes).FirstOrDefault(attribute => attribute.Name == name)?.Value ?? "—";
    }
    private Task PurchaseAsync() => PurchaseCoreAsync(text => NavigationService.ShowDialogAsync<ConfirmDialog>(text));
    internal Task? BeginActualPurchase()
        => _active && !_buying && _actionButton is { IsVisible: true, IsEnabled: true } && !((MainWindow)Application.Current.MainWindow).IsChromeBlocked ? Ui.Model.Run(PurchaseAsync) : null;
    internal Task PurchaseForQualificationAsync(Func<string, Task<bool>> confirmation)
    { if (!Ui.Model.Runtime.DevelopmentToolsEnabled) throw new InvalidOperationException("Explicit development fixture required"); return PurchaseCoreAsync(confirmation); }
    private async Task PurchaseCoreAsync(Func<string, Task<bool>> confirmation)
    {
        if (_buying || !_active || SelectedSlot is not { } slot) return;
        if (!Ui.Model.Runtime.IsBoardReady(slot.BoardId)) { Ui.Model.Status = "Retiradas indisponíveis neste controlador. Consulte a equipe."; return; }
        var generation = Ui.Model.Generation; var activation = _activation; var request = Interlocked.Increment(ref _purchaseRequest);
        bool Current() => generation == Ui.Model.Generation && activation == _activation && _active && !IsDisposed && ReferenceEquals(NavigationService.Current, this);
        if (!await Ui.Model.EnsureLoginAsync() || !Current()) return;
        _buying = true; Render();
        try
        {
            var quote = await Ui.Model.Work(token => Ui.Model.Runtime.Market.QuoteAsync(Ui.Model.Session!.SessionId, slot.SlotId, 1, token));
            if (!Current()) return;
            if (quote.Value is null || quote.Code != ResultCode.Succeeded) { Ui.Model.Status = MarketplaceViewModel.Explain(quote.Code); return; }
            if (!await confirmation((SelectedProduct?.Name ?? "Exemplar") + ": confirmar retirada por " + quote.Value.TotalCredits + " créditos?")) return;
            if (!Current() || Ui.Model.SelectedSlot != slot.SlotId || SelectedProduct?.ProductId != quote.Value.ProductId) return;
            Ui.Model.Status = "Retirada em andamento. Aguarde a confirmação de abertura.";
            var context = Ui.Model.Context("Customer confirmed Locker quote"); var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.PurchaseAsync(context, quote.Value, token));
            if (QualificationPurchaseCompletionGate is { } gate) await gate();
            ((App)Application.Current).ObserveUiCompletion(new { Page = "Locker", generation, activation, Current = Current(), PurchaseId = result.Value?.PurchaseId });
            if (!Current()) return;
            Ui.Model.ReportPurchaseResult(result); await Ui.Model.NavigateAsync<WalletPage>();
        }
        catch (Exception) when (!Current()) { ((App)Application.Current).ObserveUiCompletion(new { Page = "Locker", generation, activation, Current = false, Outcome = "StaleErrorObserved" }); }
        finally { if (request == _purchaseRequest) { _buying = false; if (Current()) Render(); } }
    }
    public void ScrollSelectionIntoView() => _scroll.ScrollToEnd();
    private object? Geometry(FrameworkElement? element)
    {
        if (element is null || !element.IsVisible) return null;
        var point = element.TranslatePoint(new Point(0, 0), this);
        return new { Left = point.X, Top = point.Y, Width = element.ActualWidth, Height = element.ActualHeight, FullyInPage = point.Y >= -1 && point.Y + element.ActualHeight <= ActualHeight + 1 && point.X >= -1 && point.X + element.ActualWidth <= ActualWidth + 1 };
    }
    public object SelectionEvidence() => new { Slot = SelectedSlot, EffectiveUnitPriceCredits = SelectedSlot?.UnitPriceCredits, Product = SelectedProduct is { } product ? new { product.ProductId, product.Name, product.PriceCredits, product.Source } : null, Exemplar = _exemplar, Image = _imageMetadata, ImageRendered = _image is not null, Layout = "Responsive WPF Grid/Auto/star rows and real-DIP controls; tight local grouping, no global zoom or tall-only distributed gaps", PageWidth = ActualWidth, PageHeight = ActualHeight, Grid = Geometry(_slotGrid), Sheet = Geometry(_sheet), Action = Geometry(_actionButton), LowerGap = _actionButton is null ? (double?)null : ActualHeight - _actionButton.TranslatePoint(new Point(0, _actionButton.ActualHeight), this).Y, LocalSpacing = new { PageTop = 12, HeadingBottom = 18, OccupancyTop = 6, OccupancyBottom = 14, SheetAction = 16 }, ScrollOffset = _scroll.VerticalOffset, ScrollableHeight = _scroll.ScrollableHeight };
}
