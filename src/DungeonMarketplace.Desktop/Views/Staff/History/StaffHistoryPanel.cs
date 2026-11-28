using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Desktop;

/// <summary>Authorized read-only continuous feed, with bounded batches and query/lifetime publication fences.</summary>
internal sealed class StaffHistoryPanel : UserControl, IDisposable
{
    private readonly Func<bool> _current;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly ObservableCollection<HistoryDisplayRow> _rows = [];
    private readonly TextBox _search = new() { MaxLength = 100 };
    private readonly TextBox _from = new() { MaxLength = 10 };
    private readonly TextBox _to = new() { MaxLength = 10 };
    private readonly TextBlock _summary = Ui.Text("Carregando histórico…", 15);
    private readonly ListBox _list;
    private readonly Dictionary<string, RadioButton> _kindChoices = [];
    private HistoryQuery? _query;
    private string _kind = "All";
    private long _version;
    private bool _loading, _disposed, _paused;
    private int _total, _offset;
    internal ListBox EntriesList => _list;
    internal StaffHistoryPanel(Func<bool> current)
    {
        _current = current;
        var body = new StackPanel();
        body.Children.Add(Ui.Text("Retiradas e movimentações de créditos • consulta da equipe autorizada.", 16));
        AddField(body, "Buscar por usuário, nome, produto, posição, autor ou motivo", _search);
        _from.Text = DateTime.Today.AddDays(-30).ToString("yyyy-MM-dd"); _to.Text = DateTime.Today.ToString("yyyy-MM-dd");
        var dates = new Grid(); dates.ColumnDefinitions.Add(new ColumnDefinition()); dates.ColumnDefinitions.Add(new ColumnDefinition());
        var fromPanel = new StackPanel { Margin = new Thickness(0, 0, 8, 0) }; AddField(fromPanel, "De (AAAA-MM-DD)", _from); dates.Children.Add(fromPanel);
        var toPanel = new StackPanel(); AddField(toPanel, "Até (AAAA-MM-DD)", _to); Grid.SetColumn(toPanel, 1); dates.Children.Add(toPanel); body.Children.Add(dates);
        var kinds = new WrapPanel();
        foreach (var entry in new[] { ("All", "Tudo"), ("Withdrawal", "Retiradas"), ("Welcome", "Boas-vindas"), ("InitialCredit", "Crédito inicial"), ("Charge", "Compras"), ("Adjustment", "Ajustes"), ("Refund", "Estornos") })
        {
            var choice = new RadioButton { Content = entry.Item2, GroupName = "HistoryKind", Style = StaffAccountControls.RoleChoice, IsChecked = entry.Item1 == "All" };
            choice.Checked += (_, _) => _kind = entry.Item1; _kindChoices.Add(entry.Item1, choice); kinds.Children.Add(choice);
        }
        body.Children.Add(kinds); body.Children.Add(Ui.Button("Aplicar filtros", ApplyAsync)); body.Children.Add(_summary);
        _list = new ListBox { ItemsSource = _rows, MinHeight = 240, MaxHeight = 640, Background = TerminalDesign.Brush("#23170B"), BorderBrush = TerminalDesign.Brush("#815420"),
            Foreground = TerminalDesign.Brush("#F6E4C3"), ItemContainerStyle = StaffAccountControls.CreditEntry, HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 12, 0, 0) };
        ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled); ScrollViewer.SetVerticalScrollBarVisibility(_list, ScrollBarVisibility.Hidden);
        ScrollViewer.SetCanContentScroll(_list, true); VirtualizingPanel.SetIsVirtualizing(_list, true); VirtualizingPanel.SetVirtualizationMode(_list, VirtualizationMode.Recycling); VirtualizingPanel.SetScrollUnit(_list, ScrollUnit.Pixel);
        ScrollViewer.SetPanningMode(_list, PanningMode.VerticalFirst);
        var template = new DataTemplate(typeof(HistoryDisplayRow)); var stack = new FrameworkElementFactory(typeof(StackPanel));
        foreach (var field in new[] { (nameof(HistoryDisplayRow.Title), 20d), (nameof(HistoryDisplayRow.Context), 15d), (nameof(HistoryDisplayRow.Amounts), 17d), (nameof(HistoryDisplayRow.Detail), 14d), (nameof(HistoryDisplayRow.Reference), 12d) })
        {
            var text = new FrameworkElementFactory(typeof(TextBlock)); text.SetBinding(TextBlock.TextProperty, new Binding(field.Item1)); text.SetValue(TextBlock.FontSizeProperty, field.Item2);
            text.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap); text.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 3, 0, 3)); stack.AppendChild(text);
        }
        template.VisualTree = stack; _list.ItemTemplate = template;
        _list.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnScroll));
        _list.PreviewKeyDown += OnKeyDown;
        body.Children.Add(_list); body.Children.Add(Ui.Text("Role para consultar mais registros. Datas locais; preços e reservas da retirada são os originais. A consulta não altera saldo, estoque ou conciliação.", 13)); Content = body;
    }
    private static void AddField(Panel parent, string label, TextBox field)
    { parent.Children.Add(Ui.Text(label, 14)); field.MinHeight = 44; field.FontSize = 16; field.Padding = new Thickness(10); field.Margin = new Thickness(0, 6, 0, 12); parent.Children.Add(field); }
    internal bool SetField(string field, string value)
    {
        if (_disposed || !_current()) return false;
        switch (field)
        {
            case "search" when value.Length <= 100: _search.Text = value; return true;
            case "from" when value.Length <= 10: _from.Text = value; return true;
            case "to" when value.Length <= 10: _to.Text = value; return true;
            case "kind" when _kindChoices.TryGetValue(value, out var choice): choice.IsChecked = true; return true;
            default: return false;
        }
    }
    internal async Task ApplyAsync()
    {
        if (_disposed || !_current()) return;
        ++_version; _loading = false; _paused = true; _query = null; _rows.Clear(); _offset = _total = 0;
        if (!DateTime.TryParseExact(_from.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var from)
            || !DateTime.TryParseExact(_to.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var to) || from > to || to == DateTime.MaxValue.Date)
        { _summary.Text = "Informe datas válidas em AAAA-MM-DD, com início até o fim do período."; return; }
        _paused = false;
        _query = new(new DateTimeOffset(DateTime.SpecifyKind(from, DateTimeKind.Local)).ToUniversalTime(), new DateTimeOffset(DateTime.SpecifyKind(to.AddDays(1), DateTimeKind.Local)).ToUniversalTime(), _search.Text.Trim(), _kind, PageSize: 10);
        await LoadMoreAsync();
    }
    internal async Task<bool> LoadMoreAsync(int resetBudget = 1)
    {
        if (_disposed || !_current() || _loading || _paused || _query is null || _offset > 0 && _offset >= _total) return false;
        var version = _version; var query = _query with { Offset = _offset }; var pageToken = _lifetime.Token; _loading = true;
        try
        {
            var result = await Ui.Model.Work(async token => { using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, pageToken); return await Ui.Model.Runtime.Market.BrowseHistoryAsync(Ui.Model.Session?.SessionId ?? Guid.Empty, query, linked.Token); });
            if (_disposed || !_current() || version != _version) return false;
            if (result.Value is not { } page)
            {
                if (result.Code is ResultCode.Forbidden or ResultCode.Unauthenticated)
                { ++_version; _loading = false; _paused = true; _query = null; _rows.Clear(); _offset = _total = 0; }
                _summary.Text = MarketplaceViewModel.Explain(result.Code); return false;
            }
            if (page.ResetRequired)
            {
                ++_version; _rows.Clear(); _offset = _total = 0; _loading = false; _query = _query with { Revision = null, Offset = 0 };
                if (resetBudget == 0) { _paused = true; _summary.Text = "Novos registros chegaram. Aplique os filtros novamente para continuar."; return false; }
                _summary.Text = "O histórico mudou. A lista foi reiniciada para não pular registros.";
                return await LoadMoreAsync(resetBudget - 1);
            }
            _query = _query with { Revision = page.Revision };
            _total = page.TotalCount;
            var known = _rows.Select(row => (row.Value.Kind, row.Value.Id)).ToHashSet();
            foreach (var entry in page.Entries) if (known.Add((entry.Kind, entry.Id))) _rows.Add(new(entry));
            _offset = page.Offset + page.Entries.Count; _summary.Text = $"{_rows.Count} de {_total} registros no período • sem limite fixo de histórico";
            return page.HasMore;
        }
        catch (OperationCanceledException) { return false; }
        finally { if (version == _version) _loading = false; }
    }
    private async void OnScroll(object sender, ScrollChangedEventArgs args)
    { if (args.OriginalSource is ScrollViewer viewer && viewer.VerticalOffset + viewer.ViewportHeight >= viewer.ExtentHeight - 100) await Ui.Model.Run(async () => { await LoadMoreAsync(); }); }
    private async void OnKeyDown(object sender, KeyEventArgs args)
    {
        if (args.Key != Key.End || Keyboard.Modifiers != ModifierKeys.Control) return;
        args.Handled = true; await Ui.Model.Run(async () => { while (await LoadMoreAsync()) { } if (!_disposed && _current() && _list.Items.Count > 0) _list.ScrollIntoView(_list.Items[^1]); });
    }
    internal object Evidence() => new { Total = _total, Loaded = _rows.Count, Offset = _offset, Loading = _loading, Paused = _paused, Kind = _kind,
        SelectedKind = _kindChoices.FirstOrDefault(pair => pair.Value.IsChecked == true).Key, Search = _search.Text, From = _from.Text, To = _to.Text, Summary = _summary.Text };
    internal bool Complete => !_loading && !_paused && _query is not null && _offset >= _total;
    internal async Task<object?> ReadDisplayBindingsAsync()
    {
        if (_disposed || !_current() || !_list.IsLoaded || _paused || _query is null || Ui.Model.Session is not { } session) return null;
        var version = _version; var generation = Ui.Model.Generation; var query = _query with { Offset = 0, PageSize = 1 }; var pageToken = _lifetime.Token;
        try
        {
            var authorized = await Ui.Model.Work(async token => { using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, pageToken); return await Ui.Model.Runtime.Market.BrowseHistoryAsync(session.SessionId, query, linked.Token); });
            if (authorized.Value is not { ResetRequired: false } || _disposed || !_current() || version != _version || generation != Ui.Model.Generation
                || Ui.Model.Session?.SessionId != session.SessionId || !ReferenceEquals(_list.ItemsSource, _rows)) return null;
            return new { Limit = 50, Loaded = _rows.Count, HasMoreLoaded = _rows.Count > 50, BoundToActualList = true,
                Rows = _rows.Take(50).Select(row => new { row.Value.Id, row.Value.Kind, row.Title, row.Context, row.Amounts, row.Detail, row.Reference }).ToArray() };
        }
        catch (OperationCanceledException) { return null; }
    }
    public void Dispose()
    {
        if (_disposed) return; _disposed = true; ++_version; _lifetime.Cancel(); _lifetime.Dispose(); _list.RemoveHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnScroll));
        _list.PreviewKeyDown -= OnKeyDown; _rows.Clear(); Content = null;
    }
    private sealed record HistoryDisplayRow(HistoryEntrySnapshot Value)
    {
        public string Title => Value.Withdrawal is { } withdrawal ? $"Resumo da retirada • {withdrawal.ExemplarName ?? withdrawal.ProductName}" : Kind(Value.Kind) + " • " + Signed(Value.Amount) + " créditos";
        public string Context => Value.OccurredUtc.LocalDateTime.ToString("dd/MM/yyyy HH:mm:ss") + " • " + Value.PersonalName + " (@" + Value.Username + ")";
        // Stored unit indices are already one-based; both bound display strings render them unchanged.
        public string Amounts => Value.Withdrawal is { } withdrawal ? $"{withdrawal.Kind} · {withdrawal.Position} • {withdrawal.Quantity} unidade(s) • {Ui.PurchaseStateText(withdrawal.State)}\nDebitado: {withdrawal.ChargedCredits} • Reservado: {withdrawal.HeldCredits} • Total autorizado: {withdrawal.AuthorizedCredits} créditos"
            : (Value.RelatedItem is { } item ? $"{item.ExemplarName ?? item.ProductName} · {item.Position} · unidade {item.UnitIndex} · preço original {item.OriginalUnitPrice} créditos\n" : "")
                + "Autor: " + (Value.ActorUsername is { Length: > 0 } actor ? "@" + actor : "Registro do terminal");
        public string Detail => Value.Withdrawal is { } withdrawal ? string.Join("\n", withdrawal.Units.Select(unit => $"Unidade {unit.Index}: {Unit(unit.State)} • preço original {unit.OriginalUnitPrice} • débito {unit.ChargedCredits} • reserva {unit.HeldCredits} créditos")) : string.IsNullOrWhiteSpace(Value.Reason) ? "" : "Motivo: " + Value.Reason;
        public string Reference => "Referência: " + Value.Id + (Value.OriginalChargeId is { } charge ? " • compra original: " + charge : "");
        private static string Signed(long value) => value > 0 ? "+" + value : value.ToString(CultureInfo.InvariantCulture);
        private static string Kind(string kind) => kind switch { "Welcome" => "Boas-vindas", "InitialCredit" => "Crédito inicial", "Charge" => "Compra", "Adjustment" => "Ajuste", "Refund" => "Estorno", _ => kind };
        private static string Unit(UnitState state) => state switch { UnitState.Fulfilled => "Entregue", UnitState.FailedNoEffect => "Sem efeito, sem débito", UnitState.Unknown => "Resultado incerto, reserva mantida", UnitState.ReleasedUnattempted => "Não acionada, reserva liberada", UnitState.DispatchStarted => "Retirada em andamento", _ => "Reservada" };
    }
}
