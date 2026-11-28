using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed class StaffMaintenancePanel : UserControl, IDisposable
{
    private readonly DispensingKind _kind;
    private readonly Func<bool> _current;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly StackPanel _body = new();
    private readonly TextBlock _notice = Ui.Text("", 15);
    private IReadOnlyList<SlotSnapshot> _slots = [];
    private IReadOnlyList<ProductSnapshot> _products = [];
    private int _address;
    private string _reason = "";
    private long _version;
    private bool _busy, _disposed;
    private SlotSnapshot? Selected => _slots.FirstOrDefault(row => row.Kind == _kind && row.Address == _address);
    private string Target => (_kind == DispensingKind.Spring ? "canal " : "porta ") + (Selected?.Label ?? Label(_address));
    private string Label(int address) => _kind == DispensingKind.Spring ? "S" + (address + 1) : "ABCDE"[address / 5] + (address % 5 + 1).ToString();
    internal StaffMaintenancePanel(DispensingKind kind, Func<bool> current) { _kind = kind; _current = current; Content = _body; }
    internal async Task RefreshAsync()
    {
        var version = ++_version;
        var pageToken = _lifetime.Token;
        var data = await Ui.Model.Work(async token => { using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, pageToken); return (await Ui.Model.Runtime.Market.GetSlotsAsync(linked.Token), await Ui.Model.Runtime.Market.GetProductsAsync(linked.Token)); });
        if (_disposed || !_current() || version != _version) return;
        _slots = data.Item1; _products = data.Item2; Render();
    }
    internal bool Select(int address)
    {
        if (_disposed || !_current() || _busy || address < 0 || address >= (_kind == DispensingKind.Spring ? 16 : 25)) return false;
        _address = address; _notice.Text = ""; Render(); return true;
    }
    internal bool SetField(string field, string value)
    { if (_disposed || !_current() || _busy || field != "reason" || value.Length > 256) return false; _reason = value; Render(); return true; }
    internal object Evidence() => new { Kind = _kind.ToString(), Address = _address, Target, Positions = Enumerable.Range(0, _kind == DispensingKind.Spring ? 16 : 25).Select(Label), Selected,
        Product = _products.FirstOrDefault(row => row.ProductId == Selected?.ProductId)?.Name, Notice = _notice.Text, Busy = _busy, IndependentOfStockSelection = true };
    private void Render()
    {
        _body.Children.Clear();
        _body.Children.Add(Ui.Text(_kind == DispensingKind.Spring ? "Escolha um dos 16 canais Spring." : "Escolha uma das 25 portas Locker.", 18));
        var grid = new UniformGrid { Columns = _kind == DispensingKind.Spring ? 4 : 5, Margin = new Thickness(0, 12, 0, 16) };
        for (var address = 0; address < (_kind == DispensingKind.Spring ? 16 : 25); address++)
        {
            var chosen = address; var position = _slots.FirstOrDefault(row => row.Kind == _kind && row.Address == chosen);
            var button = Ui.Button(Label(address) + (position is null ? "\nSem cadastro" : position.Enabled ? "\nAtivo" : "\nDesativado"), () => { Select(chosen); return Task.CompletedTask; });
            button.MinHeight = 64; button.Padding = new Thickness(6); button.HorizontalAlignment = HorizontalAlignment.Stretch; button.IsEnabled = !_busy;
            if (address == _address) { button.Background = TerminalDesign.Brush("#5A3B13"); button.BorderBrush = TerminalDesign.Brush("#E9AC41"); }
            grid.Children.Add(button);
        }
        _body.Children.Add(grid); _body.Children.Add(TerminalDesign.Heading("Selecionado: " + Target, 25));
        if (Selected is not { } slot) { _body.Children.Add(Ui.Text("Posição sem cadastro. Nenhum comando físico disponível.")); return; }
        _body.Children.Add(Ui.Text(_products.FirstOrDefault(row => row.ProductId == slot.ProductId)?.Name ?? (_kind == DispensingKind.Spring ? "Canal vazio, sem produto alocado" : "Porta vazia, sem exemplar"), 22));
        _body.Children.Add(Ui.Text($"Em estoque: {slot.OnHand} • Reservados: {slot.Held} • Capacidade: {slot.Capacity}\n{(slot.Enabled ? "Ativo" : "Desativado")} • {(slot.HasUnknown ? "Retirada incerta: conferência necessária" : slot.Busy ? "Ocupado: aguarde o ciclo atual" : "Livre")}", 16));
        var reason = Ui.Field(_body, "Motivo da intervenção (registro da equipe)"); reason.MaxLength = 256; reason.Text = _reason; reason.TextChanged += (_, _) => _reason = reason.Text;
        var toggle = Ui.Button((slot.Enabled ? "Desativar " : "Ativar ") + Target, ToggleAsync);
        // Disable may be queued during an existing pulse; enable keeps the service's unheld/clear rules.
        toggle.IsEnabled = !_busy && (slot.Enabled || !slot.Busy && !slot.HasUnknown && slot.Held == 0); _body.Children.Add(toggle);
        _body.Children.Add(Ui.Text("Desativar impede novas retiradas; um ciclo já admitido termina normalmente. Ativar exige posição livre, sem reserva nem retirada incerta.", 14));
        var empty = Ui.Button("Testar " + Target + " fisicamente vazio", TestEmptyAsync);
        empty.IsEnabled = !_busy && slot.OnHand == 0 && slot.Held == 0 && !slot.Busy && !slot.HasUnknown && Ui.Model.Runtime.IsBoardReady(slot.BoardId); _body.Children.Add(empty);
        _body.Children.Add(Ui.Text((_kind == DispensingKind.Spring ? "O teste aciona o motor por 5 segundos." : "O teste aciona a fechadura por 7,5 segundos.") + " Confirme que está fisicamente vazio. A posição ficará desativada para inspeção. Estoque, reservas e saldo não são removidos por esta tela.", 14));
        _body.Children.Add(Ui.Button("Atualizar estado", RefreshAsync)); _body.Children.Add(_notice);
    }
    private bool CanSubmit()
    {
        if (_disposed || !_current() || _busy || Selected is null || Ui.Model.Session?.Role != Role.Superuser) return false;
        if (string.IsNullOrWhiteSpace(_reason)) { _notice.Text = "Informe o motivo da intervenção."; return false; }
        return true;
    }
    internal async Task ToggleAsync()
    {
        if (!CanSubmit()) return; var slot = Selected!; var context = Ui.Model.Context(_reason.Trim()); _busy = true; Render();
        try { var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.SetEnabledAsync(context, slot.SlotId, !slot.Enabled, slot.Revision, token)); if (_current()) _notice.Text = MarketplaceViewModel.Explain(result.Code); }
        finally { _busy = false; if (!_disposed && _current()) await RefreshAsync(); }
    }
    private async Task TestEmptyAsync()
    {
        if (!CanSubmit()) return; var slot = Selected!;
        if (!await NavigationService.ShowDialogAsync<ConfirmDialog>("Acionar fisicamente " + Target + "? Confirme que está vazio. A posição ficará desativada.")) return;
        if (!_current() || Selected?.SlotId != slot.SlotId) return;
        var context = Ui.Model.Context(_reason.Trim()); _busy = true; Render();
        try { var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.TestEmptySlotAsync(context, slot.SlotId, slot.Revision, token)); if (_current()) _notice.Text = MarketplaceViewModel.Explain(result.Code); }
        finally { _busy = false; if (!_disposed && _current()) await RefreshAsync(); }
    }
    public void Dispose() { if (_disposed) return; _disposed = true; ++_version; _lifetime.Cancel(); _lifetime.Dispose(); _body.Children.Clear(); }
}
