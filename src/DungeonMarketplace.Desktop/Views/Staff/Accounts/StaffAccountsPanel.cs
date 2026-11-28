using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed class StaffAccountsPanel : UserControl, IDisposable
{
    private readonly Func<bool> _current;
    private readonly Func<Guid, long, string, Task<Result<CreditEntrySnapshot>>> _adjust, _refund;
    private readonly TextBox _search = new() { FontSize = 17, MaxLength = 100, MinHeight = 44 };
    private readonly DataGrid _accounts;
    private readonly TextBlock _summary = Ui.Text("Carregando contas…", 16), _notice = Ui.Text("", 15), _accountText = Ui.Text("Selecione uma conta para consultar os créditos.", 16);
    private readonly ObservableCollection<Row> _rows = [];
    private readonly List<Button> _actionButtons = [];
    private readonly HashSet<Guid> _loadedIds = [];
    private string _querySearch = "";
    private int _nextOffset, _total;
    private bool _loading, _complete;
    private readonly StackPanel _tools = new();
    private readonly ListBox _entries = new() { DisplayMemberPath = "Label", FontSize = 15, MinHeight = 44, MaxHeight = 144, Background = TerminalDesign.Brush("#23170B"), Foreground = TerminalDesign.Brush("#F6E4C3"), BorderBrush = TerminalDesign.Brush("#815420"), ItemContainerStyle = StaffAccountControls.CreditEntry };
    private readonly TextBox _amount;
    private readonly TextBox _reason;
    private long _version, _selection;
    private bool _disposed;
    private Func<Task>? _reviewBatchPublication;
    internal Func<Task>? ReviewBatchPublicationForQualification
    {
        set
        {
            if (value is not null && (!Current || !System.IO.File.Exists(System.IO.Path.Combine(Ui.Model.Runtime.DirectoryPath, "functional-fixture.json")))) throw new InvalidOperationException("Explicit active marked account qualification required");
            _reviewBatchPublication = value;
        }
    }
    private Guid? _selectedUser;
    private bool Current => !_disposed && _current() && Ui.Model.Session?.Role >= Role.Administrator;
    private sealed record Row(AccountSnapshot Account)
    {
        public string PersonalName => Account.PersonalName;
        public string Username => Account.Username;
        public string RoleLabel => RoleName(Account.Role);
        public string StatusLabel => Account.Enabled ? "Ativa" : "Desativada";
    }
    private sealed record CreditRow(CreditEntrySnapshot Entry)
    {
        public string Label => Entry.PostedUtc.ToLocalTime().ToString("g") + " • " + (Entry.Kind switch
        { "Welcome" => "Boas-vindas", "InitialCredit" => "Crédito inicial", "Adjust" => "Ajuste", "Charge" => "Compra", "Refund" => "Estorno", _ => "Lançamento" })
            + " • " + (Entry.Amount > 0 ? "+" : "") + Entry.Amount + " créditos";
    }
    internal static string RoleName(Role role) => role switch { Role.Common => "Cliente", Role.Operator => "Operador", Role.Administrator => "Administrador", Role.Superuser => "Superusuário", _ => "Perfil inválido" };

    internal StaffAccountsPanel(Func<bool> current, Func<Guid, long, string, Task<Result<CreditEntrySnapshot>>> adjust, Func<Guid, long, string, Task<Result<CreditEntrySnapshot>>> refund)
    {
        _current = current; _adjust = adjust; _refund = refund;
        var body = new StackPanel(); Content = body;
        body.Children.Add(Ui.Text("Todas as contas cadastradas, de todos os perfis. Use a busca ou role a lista.", 17));
        var actions = new WrapPanel(); actions.Children.Add(Button("Cadastrar conta", CreateAsync)); actions.Children.Add(Button("Atualizar lista", () => LoadAsync(_search.Text, _selectedUser))); _tools.Children.Add(actions);
        _tools.Children.Add(Ui.Text("Buscar por nome ou usuário", 14)); _tools.Children.Add(_search);
        var searchActions = new WrapPanel(); searchActions.Children.Add(Button("Buscar contas", () => LoadAsync(_search.Text)));
        searchActions.Children.Add(Button("Mostrar todas", () => { _search.Clear(); return LoadAsync(); })); _tools.Children.Add(searchActions);
        body.Children.Add(_tools); body.Children.Add(_summary);
        _accounts = new DataGrid
        {
            AutoGenerateColumns = false, IsReadOnly = true, CanUserAddRows = false, CanUserDeleteRows = false, CanUserReorderColumns = false,
            SelectionMode = DataGridSelectionMode.Single, SelectionUnit = DataGridSelectionUnit.FullRow,
            HeadersVisibility = DataGridHeadersVisibility.Column, MinHeight = 180, MaxHeight = 350, MinRowHeight = 44, FontSize = 15,
            Background = TerminalDesign.Brush("#23170B"), RowBackground = TerminalDesign.Brush("#23170B"), AlternatingRowBackground = TerminalDesign.Brush("#2F1F0F"),
            Foreground = TerminalDesign.Brush("#F6E4C3"), BorderBrush = TerminalDesign.Brush("#815420"), BorderThickness = new Thickness(1),
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal, HorizontalGridLinesBrush = TerminalDesign.Brush("#65451F"), Margin = new Thickness(0, 10, 0, 8)
        };
        var header = new Style(typeof(DataGridColumnHeader)); header.Setters.Add(new Setter(BackgroundProperty, TerminalDesign.Brush("#3D2810"))); header.Setters.Add(new Setter(ForegroundProperty, TerminalDesign.Brush("#E9C48B"))); header.Setters.Add(new Setter(PaddingProperty, new Thickness(8, 10, 8, 10))); _accounts.ColumnHeaderStyle = header;
        var cell = new Style(typeof(DataGridCell)); cell.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(0))); cell.Setters.Add(new Setter(PaddingProperty, new Thickness(8, 8, 8, 8)));
        foreach (var column in new[] { ("Nome", "PersonalName", 1.6), ("Usuário", "Username", 1.5), ("Perfil", "RoleLabel", 1.2), ("Situação", "StatusLabel", 0.8) })
            _accounts.Columns.Add(new DataGridTextColumn { Header = column.Item1, Binding = new Binding(column.Item2), Width = new DataGridLength(column.Item3, DataGridLengthUnitType.Star), MinWidth = 75 });
        _accounts.Resources[SystemColors.HighlightBrushKey] = TerminalDesign.Brush("#5A3B13");
        _accounts.Resources[SystemColors.InactiveSelectionHighlightBrushKey] = TerminalDesign.Brush("#493315");
        _accounts.Resources[SystemColors.HighlightTextBrushKey] = TerminalDesign.Brush("#F6E4C3");
        _accounts.Resources[SystemColors.InactiveSelectionHighlightTextBrushKey] = TerminalDesign.Brush("#F6E4C3");
        var selectedCell = new Trigger { Property = DataGridCell.IsSelectedProperty, Value = true };
        selectedCell.Setters.Add(new Setter(BackgroundProperty, TerminalDesign.Brush("#5A3B13"))); selectedCell.Setters.Add(new Setter(ForegroundProperty, TerminalDesign.Brush("#F6E4C3"))); cell.Triggers.Add(selectedCell); _accounts.CellStyle = cell;
        ScrollViewer.SetPanningMode(_accounts, PanningMode.VerticalFirst);
        VirtualizingPanel.SetScrollUnit(_accounts, ScrollUnit.Pixel);
        _accounts.EnableRowVirtualization = true;
        _accounts.SelectionChanged += (_, _) =>
        {
            if (!Current) return; ++_selection; _entries.ItemsSource = null;
            var account = (_accounts.SelectedItem as Row)?.Account; _selectedUser = account?.UserId;
            _accountText.Text = account is null ? "Selecione uma conta para consultar os créditos." : account.PersonalName + " • " + account.Username + " • " + RoleName(account.Role) + "\nSaldo: " + account.Wallet.PostedCredits + " créditos • Reservados: " + account.Wallet.HeldCredits;
        };
        body.Children.Add(_accounts);
        _accounts.ItemsSource = _rows;
        _accounts.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(async (_, args) =>
        {
            if (!Current || _loading || _complete || args.OriginalSource is not ScrollViewer viewer) return;
            if (viewer.ExtentHeight > viewer.ViewportHeight && viewer.VerticalOffset + viewer.ViewportHeight >= viewer.ExtentHeight - Math.Max(1, viewer.ViewportHeight / 3))
                await LoadNextAsync(_version);
        }));
        _accounts.PreviewKeyDown += async (_, args) =>
        {
            if (args.Key != Key.End || (Keyboard.Modifiers & ModifierKeys.Control) == 0 || !Current) return;
            args.Handled = true; var version = _version;
            while (Current && version == _version && !_complete)
            {
                if (_loading) { await Task.Delay(20); continue; }
                if (!await LoadNextAsync(version)) break;
            }
            if (Current && version == _version && _rows.Count > 0) { _accounts.SelectedItem = _rows[^1]; _accounts.ScrollIntoView(_rows[^1]); }
        };
        body.Children.Add(_notice); body.Children.Add(_accountText);
        body.Children.Add(Button("Consultar extrato • 30 dias", ReadFlowAsync));
        _amount = Ui.Field(body, "Créditos (ajuste aceita valor negativo)"); _reason = Ui.Field(body, "Motivo obrigatório para ajuste ou estorno");
        body.Children.Add(Button("Ajustar créditos", AdjustAsync)); body.Children.Add(_entries); body.Children.Add(Button("Estornar débito selecionado", RefundAsync));
    }

    private Button Button(string title, Func<Task> action)
    {
        var button = Ui.Button(title, async () => { if (Current && !_loading) await action(); });
        _actionButtons.Add(button); return button;
    }
    internal async Task LoadAsync(string search = "", Guid? focus = null)
    {
        if (!Current) return; var version = ++_version;
        _querySearch = search.Trim(); _nextOffset = 0; _total = 0; _complete = false; _loading = false;
        _loadedIds.Clear(); _rows.Clear();
        if (!await LoadNextAsync(version)) return;
        while (Current && version == _version && focus is { } target && !_loadedIds.Contains(target) && !_complete)
            if (!await LoadNextAsync(version)) break;
        if (Current && version == _version && focus is { } user && _rows.FirstOrDefault(row => row.Account.UserId == user) is { } selected)
        { _accounts.SelectedItem = selected; _accounts.ScrollIntoView(selected); }
    }
    private async Task<bool> LoadNextAsync(long version)
    {
        if (!Current || version != _version || _loading || _complete) return false;
        _loading = true; _tools.IsEnabled = false; foreach (var button in _actionButtons) button.IsEnabled = false;
        var session = Ui.Model.Session!.SessionId; var offset = _nextOffset; var search = _querySearch;
        try
        {
            var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.BrowseAccountsAsync(session, new(search, offset, 50), token));
            if (_reviewBatchPublication is { } gate) await gate().WaitAsync(TimeSpan.FromSeconds(10));
            if (!Current || version != _version) return false;
            if (result.Code != ResultCode.Succeeded || result.Value is not { } batch) { _notice.Text = MarketplaceViewModel.Explain(result.Code); return false; }
            _total = batch.TotalCount;
            foreach (var account in batch.Accounts) if (_loadedIds.Add(account.UserId)) _rows.Add(new Row(account));
            _nextOffset = batch.Offset + batch.Accounts.Count; _complete = !batch.HasNext || batch.Accounts.Count == 0;
            if (_accounts.SelectedItem is null && _rows.Count > 0) _accounts.SelectedItem = _rows[0];
            _summary.Text = _total == 0 ? "Nenhuma conta encontrada." : _total + (_querySearch.Length == 0 ? " contas cadastradas" : " contas encontradas");
            _notice.Text = ""; return true;
        }
        catch (Exception)
        { if (Current && version == _version) _notice.Text = "Não foi possível carregar mais contas. Use Atualizar lista para tentar novamente."; return false; }
        finally { if (Current && version == _version) { _loading = false; _tools.IsEnabled = true; foreach (var button in _actionButtons) button.IsEnabled = true; } }
    }
    internal Task<bool> LoadMoreForQualificationAsync() => LoadNextAsync(_version);
    internal DataGrid AccountsGrid => _accounts;
    private bool _creating;
    internal bool BeginCreateForQualification()
    {
        if (!Current || _creating) return false;
        _ = Ui.Model.Run(CreateAsync); return true;
    }
    private async Task CreateAsync()
    {
        if (!Current || _creating) return;
        _creating = true;
        try
        {
        var request = new AccountCreationDialogContext(() => Current);
        if (await NavigationService.ShowDialogAsync<StaffAccountDialog>(request) && Current && request.CreatedUserId is { } user)
        { _search.Clear(); await LoadAsync("", user); if (Current) _notice.Text = "Conta cadastrada. A sessão da equipe foi preservada."; }
        }
        finally { _creating = false; }
    }
    private async Task ReadFlowAsync()
    {
        if (_selectedUser is not { } user) { _notice.Text = "Selecione uma conta."; return; }
        var selection = _selection; var session = Ui.Model.Session!.SessionId;
        var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.GetCreditFlowAsync(session, new(user, DateTimeOffset.UtcNow.AddDays(-30), DateTimeOffset.UtcNow.AddMinutes(1), 200), token));
        if (!Current || selection != _selection) return; _entries.ItemsSource = result.Value?.Select(entry => new CreditRow(entry)).ToArray(); _entries.SelectedIndex = 0; _notice.Text = MarketplaceViewModel.Explain(result.Code);
    }
    private async Task AdjustAsync()
    {
        if (_selectedUser is not { } user) { _notice.Text = "Selecione uma conta."; return; }
        var amount = Ui.Number(_amount); var reason = await NavigationService.ShowPromptAsync<ReasonPrompt, string>(_reason.Text);
        if (!Current || string.IsNullOrWhiteSpace(reason)) return;
        var result = await _adjust(user, amount, reason); if (!Current) return; await LoadAsync(_search.Text, user); if (Current) _notice.Text = MarketplaceViewModel.Explain(result.Code);
    }
    private async Task RefundAsync()
    {
        if (_entries.SelectedItem is not CreditRow selected) { _notice.Text = "Selecione o débito original no extrato."; return; }
        var entry = selected.Entry;
        var result = await _refund(entry.EntryId, Ui.Number(_amount), _reason.Text); if (!Current) return;
        await LoadAsync(_search.Text, entry.UserId); if (Current) _notice.Text = MarketplaceViewModel.Explain(result.Code);
    }
    internal object Evidence() => new { Total = _total, Loaded = _rows.Count, Complete = _complete, Accounts = _rows.Select(row => new { row.Account.UserId, row.Account.PersonalName, row.Account.Username, row.Account.Role, row.Account.Enabled }), Selected = _selectedUser, Summary = _summary.Text };
    public void Dispose() { _disposed = true; _reviewBatchPublication = null; ++_version; _search.Clear(); _amount.Clear(); _reason.Clear(); _accounts.ItemsSource = null; _rows.Clear(); _loadedIds.Clear(); _entries.ItemsSource = null; }
}
