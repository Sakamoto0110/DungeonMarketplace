using System.Windows;
using System.Windows.Controls;
using NekoLib.Navigation.Metadata.Attributes;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

internal sealed record StockNoteContext(Func<bool> Current, string Position, string Initial);

[RequireRole("Operator")]
public sealed class StockNotePrompt : PromptViewBase<string>
{
    // Leaves room for automatic position/product/quantity context within the service's total 256-character reason limit.
    internal const int MaximumNoteLength = 128;
    private IDisposable? _lease;
    private StockNoteContext? _context;
    private TextBox? _note;
    private MainWindow? _owner;
    private Border? _card;
    private SmoothScrollViewer? _scroll;
    private TextBlock? _notice;
    private Button? _use, _cancel;
    protected override Task OnShownAsync(object? payload)
    {
        _context = payload as StockNoteContext;
        if (_context?.Current() != true) { CompletePrompt(null!); return Task.CompletedTask; }
        var window = (MainWindow)Application.Current.MainWindow; _owner = window; _lease = window.AcquireModalChrome(this); window.SizeChanged += OwnerResized;
        var body = new StackPanel(); body.Children.Add(Ui.Heading("Observação da reposição")); body.Children.Add(Ui.Text(_context.Position + " • opcional. Usar observação prepara o texto; a entrada só é registrada ao Salvar na posição.", 16));
        _note = Ui.Field(body, "Observação • até 128 caracteres", _context.Initial); _note.MaxLength = MaximumNoteLength; _note.AcceptsReturn = true; _note.TextWrapping = TextWrapping.Wrap; _note.Height = 104; _note.MinHeight = 88;
        ScrollViewer.SetVerticalScrollBarVisibility(_note, ScrollBarVisibility.Hidden); ScrollViewer.SetHorizontalScrollBarVisibility(_note, ScrollBarVisibility.Disabled);
        _notice = Ui.Text("", 14); body.Children.Add(_notice);
        var grid = new Grid(); grid.RowDefinitions.Add(new() { Height = new GridLength(1, GridUnitType.Star) }); grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        _scroll = new SmoothScrollViewer { Content = body }; grid.Children.Add(_scroll);
        var actions = new WrapPanel(); _use = Ui.Button("Usar observação", () => { UseNote(); return Task.CompletedTask; }); actions.Children.Add(_use); _cancel = Ui.Button("Cancelar", () => { CancelNote(); return Task.CompletedTask; }); actions.Children.Add(_cancel); Grid.SetRow(actions, 1); grid.Children.Add(actions);
        _card = Ui.Card(grid); Content = _card; Fit(); Loaded += (_, _) => _note.Focus(); return Task.CompletedTask;
    }
    private void OwnerResized(object sender, SizeChangedEventArgs args) => Fit();
    private void Fit() { if (_owner is null || _card is null || _scroll is null) return; _card.Width = Math.Min(540, Math.Max(280, _owner.ModalViewport.Width - 48)); _card.MaxHeight = Math.Max(180, _owner.ModalViewport.Height - 36); _scroll.MaxHeight = Math.Max(80, _owner.ModalViewport.Height - 220); }
    internal bool SetNote(string value) { if (_context?.Current() != true || value.Length > MaximumNoteLength || _note is null) return false; _note.Text = value; return true; }
    internal void UseNote() { if (_context?.Current() != true) { CancelNote(); return; } if (_note?.Text.Length > MaximumNoteLength) { _notice!.Text = "Reduza a observação para até 128 caracteres. Seu texto foi preservado."; return; } CompletePrompt(_note?.Text.Trim() ?? ""); }
    internal void CancelNote() => CompletePrompt(null!);
    internal object Evidence() => new { Position = _context?.Position, Value = _context?.Current() == true ? _note?.Text : null, Maximum = _note?.MaxLength, EditorHeight = _note?.ActualHeight, CardHeight = _card?.ActualHeight, CardMaxHeight = _card?.MaxHeight, PositiveLabel = _use?.Content as string, CancelLabel = _cancel?.Content as string, Notice = _notice?.Text, IsLoaded, Current = _context?.Current() == true };
    public override void Dispose() { if (_owner is not null) _owner.SizeChanged -= OwnerResized; _lease?.Dispose(); _lease = null; _note?.Clear(); _context = null; Content = null; base.Dispose(); }
}
