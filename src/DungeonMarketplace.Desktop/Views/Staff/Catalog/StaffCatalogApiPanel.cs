using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Desktop;

internal sealed class StaffCatalogApiState
{
    internal int Route;
    internal string Language = "pt-BR", Filter = "";
    internal readonly Dictionary<string, IReadOnlyList<CatalogMemberSnapshot>> Searches = [];
    internal readonly Dictionary<string, HashSet<string>> Selected = [];
    internal readonly Dictionary<string, CatalogImportProgress> Imports = [];
}
internal sealed class CatalogImportProgress
{
    internal Guid ImportOperation = Guid.NewGuid(), ApprovalOperation = Guid.NewGuid();
    internal ProductSnapshot? Product;
    internal ResultCode? ImportResult, ApprovalResult;
    internal bool Started, Completed;
}

internal sealed class StaffCatalogApiPanel : UserControl, IDisposable
{
    private readonly StaffCatalogApiState _state;
    private readonly Func<bool> _current;
    private readonly Guid _session;
    private readonly StackPanel _body = new(), _members = new(), _results = new();
    private readonly SmoothScrollViewer _membersScroll;
    private readonly IReadOnlyList<ProductSnapshot> _products;
    internal ScrollViewer MembersScroll => _membersScroll;
    private readonly ComboBox _route = new() { FontSize = 18, MinHeight = 44 }, _language = new() { FontSize = 18, MinHeight = 44 };
    private readonly TextBox _filter = new() { FontSize = 18, MinHeight = 44 };
    private readonly TextBlock _notice = Ui.Text("Selecione o tipo, busque e marque um ou vários itens.", 16);
    private readonly List<Control> _controls = [];
    private bool _busy, _disposed, _setting;
    private long _version;
    private string SearchKey => _state.Route + ":" + _state.Language;
    private HashSet<string> Selection => _state.Selected.TryGetValue(SearchKey, out var rows) ? rows : _state.Selected[SearchKey] = [];
    private bool Current => !_disposed && _current() && Ui.Model.Session?.SessionId == _session && Ui.Model.Session.Role == Role.Superuser;
    private bool Actionable => Current && !_busy && !((MainWindow)Application.Current.MainWindow).IsChromeBlocked;
    private static string ResourceKey(ExternalResourceKey key) => string.Join('|', key.Provider, key.Ruleset, key.Collection, key.Index);
    internal StaffCatalogApiPanel(StaffCatalogApiState state, IReadOnlyList<ProductSnapshot> products, Func<bool> current)
    {
        _state = state; _products = products; _current = current; _session = Ui.Model.Session!.SessionId; Content = _body; _setting = true;
        _body.Children.Add(Ui.Text("Importar e aprovar cadastra os itens com zero unidades. A compatibilidade física é conferida em Alocação; feitiços não são vendidos pelo terminal.", 16));
        _route.ItemsSource = new[] { "Poções", "Feitiços de nível 1", "Monstros", "Equipamentos" }; _route.SelectedIndex = state.Route;
        _language.ItemsSource = new[] { "pt-BR", "en" }; _language.SelectedItem = state.Language;
        Field("Tipo de item", _route); Field("Idioma preferido • a fonte pode responder em inglês", _language);
        AddButton("Buscar na API", DiscoverAsync); _filter.Text = state.Filter; Field("Filtrar os resultados pelo nome", _filter);
        _membersScroll = new SmoothScrollViewer { Content = _members, MaxHeight = 480, MinHeight = 44, VerticalContentAlignment = VerticalAlignment.Top, ClipToBounds = true }; _body.Children.Add(_membersScroll);
        AddButton("Importar e aprovar selecionados • zero unidades", ImportSelectedAsync);
        _body.Children.Add(_notice); _body.Children.Add(_results);
        _body.Children.Add(Ui.Text("Receba nesta instalação os itens do catálogo compartilhado. Esta ação não busca novos itens na API.", 14));
        AddButton("Receber catálogo compartilhado", DownloadAsync);
        _route.SelectionChanged += (_, _) => { if (!_setting && Actionable) { _state.Route = _route.SelectedIndex; ChangedSearch(); } };
        _language.SelectionChanged += (_, _) => { if (!_setting && Actionable) { _state.Language = (string)_language.SelectedItem; ChangedSearch(); } };
        _filter.TextChanged += (_, _) => { if (!_setting && Actionable) { _state.Filter = _filter.Text; RenderMembers(); } };
        _setting = false; RenderMembers(); RenderResults();
    }
    private void Field(string label, Control control) { _body.Children.Add(Ui.Text(label, 15)); control.Margin = new Thickness(0, 4, 0, 12); _body.Children.Add(control); _controls.Add(control); }
    private void AddButton(string label, Func<Task> action)
    { var button = TerminalDesign.Button(label, () => Actionable ? action() : Task.CompletedTask); button.Margin = new Thickness(0, 5, 0, 9); _body.Children.Add(button); _controls.Add(button); }
    private void Enable() { foreach (var control in _controls) control.IsEnabled = Current && !_busy; _members.IsEnabled = Current && !_busy; }
    private void Notice(string message) { if (Current) { _notice.Text = message; Ui.Model.Status = message; } }
    private void ChangedSearch() { ++_version; RenderMembers(); RenderResults(); Notice("Busca alterada. Os resultados e a seleção pertencem a este tipo e idioma."); }
    private void RenderMembers()
    {
        _members.Children.Clear();
        if (!_state.Searches.TryGetValue(SearchKey, out var rows)) { _members.Children.Add(Ui.Text("Faça uma busca para ver os itens disponíveis.", 15)); return; }
        var key = SearchKey; var version = _version; var selection = Selection;
        foreach (var member in rows.Where(row => row.Name.Contains(_state.Filter, StringComparison.CurrentCultureIgnoreCase)))
        {
            var resource = ResourceKey(member.Resource); var selected = selection.Contains(resource);
            var button = TerminalDesign.Button((selected ? "✓ " : "○ ") + member.Name, () =>
            {
                if (Actionable && key == SearchKey && version == _version) { if (!selection.Add(resource)) selection.Remove(resource); RenderMembers(); }
                return Task.CompletedTask;
            });
            var row = new Grid(); row.ColumnDefinitions.Add(new()); row.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
            var label = TerminalDesign.Text((selected ? "✓ " : "○ ") + member.Name, 16); label.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(label); button.Content = row;
            button.HorizontalContentAlignment = HorizontalAlignment.Stretch; button.Margin = new Thickness(0, 3, 0, 3); button.BorderBrush = TerminalDesign.Brush(selected ? "#EDAF3C" : "#9B713D"); _members.Children.Add(button);
            var product = _state.Imports.GetValueOrDefault(key + "|" + resource)?.Product ?? _products.FirstOrDefault(item => ResourceKey(item.Source) == resource);
            if (product is not null)
            {
                var image = new Image { Width = 56, Height = 56, Stretch = Stretch.Uniform, Margin = new Thickness(16, 0, 0, 0), Visibility = Visibility.Collapsed };
                Grid.SetColumn(image, 1); row.Children.Add(image); _ = LoadImageAsync();
                async Task LoadImageAsync()
                {
                    try
                    {
                        var bitmap = await TerminalDesign.ImageAsync(product, CancellationToken.None);
                        if (Current && key == SearchKey && _members.Children.Contains(button) && bitmap is not null) { image.Source = bitmap; image.Visibility = Visibility.Visible; }
                    }
                    catch { /* Cached verified images are optional; discovery never fetches every member's details. */ }
                }
            }
        }
    }
    private void RenderResults()
    {
        _results.Children.Clear(); var prefix = SearchKey + "|";
        foreach (var pair in _state.Imports.Where(pair => pair.Key.StartsWith(prefix, StringComparison.Ordinal)))
        {
            var progress = pair.Value; var name = progress.Product?.Name ?? pair.Key[(pair.Key.LastIndexOf('|') + 1)..];
            var body = new StackPanel(); body.Children.Add(TerminalDesign.Text(name, 18, "#FFF1D4", true));
            body.Children.Add(Ui.Text("Importação: " + ResultLabel(progress.ImportResult) + " • Aprovação: " + ResultLabel(progress.ApprovalResult), 15));
            if (progress.Product is { } product) body.Children.Add(Ui.Text(Eligibility(product), 14));
            body.Children.Add(Ui.Text("Zero unidades adicionadas.", 14)); _results.Children.Add(Ui.Card(body));
        }
    }
    private static string ResultLabel(ResultCode? code) => code is null ? "pendente" : code == ResultCode.Succeeded ? "concluída" : MarketplaceViewModel.Explain(code.Value);
    private static string Eligibility(ProductSnapshot product) => product.Source.Collection switch
    { "spells" => "Cadastrado no catálogo. Feitiços não têm alocação física neste terminal.", "monsters" => "Produto aprovado pode ser alocado em Locker; Spring não aceita monstros.", _ => "A alocação verifica o perfil da posição. Defina o preço físico e depois reponha em Estoque." };
    private async Task RunAsync(Func<long, Task> action)
    {
        if (!Actionable) return; var version = ++_version; _busy = true; Enable();
        try { await action(version); }
        catch { if (Current && version == _version) Notice("Não foi possível concluir. Os resultados e a seleção foram preservados; confira cada item antes de tentar novamente."); }
        finally { _busy = false; if (Current) { Enable(); RenderMembers(); RenderResults(); } }
    }
    internal Task DiscoverAsync() => RunAsync(async version =>
    {
        var key = SearchKey; var query = _state.Route switch { 0 => new CatalogQuery("equipment-categories", "potion"), 1 => new CatalogQuery("spells", null, 1), 2 => new CatalogQuery("monsters"), _ => new CatalogQuery("equipment") };
        var language = _state.Language; Notice("Buscando itens na API...");
        var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.DiscoverCatalogAsync(_session, query, language, token));
        if (!Current || version != _version || key != SearchKey) return;
        if (result is { Code: ResultCode.Succeeded, Value: { } rows }) { _state.Searches[key] = rows; Notice(rows.Count + " itens encontrados. Marque os que deseja importar."); }
        else Notice(MarketplaceViewModel.Explain(result.Code));
    });
    internal Task ImportSelectedAsync() => RunAsync(async version =>
    {
        var key = SearchKey; var language = _state.Language;
        var selected = _state.Searches.TryGetValue(key, out var rows) ? rows.Where(row => Selection.Contains(ResourceKey(row.Resource))).ToArray() : [];
        if (selected.Length == 0) { Notice("Marque pelo menos um item da busca para importar."); return; }
        foreach (var member in selected)
        {
            if (!Current || version != _version || key != SearchKey) return;
            var operationKey = key + "|" + ResourceKey(member.Resource);
            if (!_state.Imports.TryGetValue(operationKey, out var progress)) _state.Imports[operationKey] = progress = new();
            if (progress.Completed) continue;
            Notice("Importando " + member.Name + "...");
            if (progress.ImportResult != ResultCode.Succeeded)
            {
                progress.Started = true;
                var context = new CommandContext(progress.ImportOperation, _session, "Superuser imported selected SRD resource " + member.Resource.Collection + "/" + member.Resource.Index);
                var imported = await Ui.Model.Work(token => Ui.Model.Runtime.Market.ImportAsync(context, member.Resource, language, token));
                progress.ImportResult = imported.Code; if (imported.Code == ResultCode.Succeeded) progress.Product = imported.Value;
            }
            if (!Current || version != _version || key != SearchKey) return;
            if (progress.ImportResult == ResultCode.Succeeded && progress.Product is { } product)
            {
                if (product.Approved) progress.ApprovalResult = ResultCode.Succeeded;
                else
                {
                    var context = new CommandContext(progress.ApprovalOperation, _session, "Superuser explicitly approved imported catalog product " + product.ProductId.ToString("D"));
                    var approved = await Ui.Model.Work(token => Ui.Model.Runtime.Market.ApproveAsync(context, product.ProductId, token));
                    progress.ApprovalResult = approved.Code; if (approved.Code == ResultCode.Succeeded) progress.Product = approved.Value;
                }
                progress.Completed = progress.ApprovalResult == ResultCode.Succeeded;
            }
            if (Current) RenderResults();
        }
        if (Current && version == _version) Notice("Importação concluída. Confira o resultado de cada item; estoque e preços por posição não foram alterados.");
    });
    internal Task DownloadAsync() => RunAsync(async version =>
    {
        var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.RefreshCatalogAsync(_session, token));
        if (Current && version == _version) Notice(result.Code == ResultCode.Succeeded ? "Catálogo local atualizado. Alocações, preços e unidades preservados." : MarketplaceViewModel.Explain(result.Code));
    });
    internal bool ChooseQuery(int route, string language)
    { if (!Actionable || route is < 0 or > 3 || language is not ("pt-BR" or "en")) return false; _route.SelectedIndex = route; _language.SelectedItem = language; return true; }
    internal bool SelectMember(string index, bool selected)
    {
        if (!Actionable || !_state.Searches.TryGetValue(SearchKey, out var rows)) return false;
        var member = rows.SingleOrDefault(row => row.Resource.Index == index && row.Name.Contains(_state.Filter, StringComparison.CurrentCultureIgnoreCase)); if (member is null) return false;
        if (selected) Selection.Add(ResourceKey(member.Resource)); else Selection.Remove(ResourceKey(member.Resource)); RenderMembers(); return true;
    }
    internal bool SetFilter(string text) { if (!Actionable) return false; _filter.Text = text; return true; }
    internal void WheelMembersForQualification()
    {
        if (!Actionable) return;
        _members.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120) { RoutedEvent = Mouse.PreviewMouseWheelEvent, Source = _members });
    }
    internal object Evidence() => new { _state.Route, _state.Language, _state.Filter, SearchKey, Busy = _busy, Notice = _notice.Text, Selected = Selection.Order().ToArray(), TotalMembers = _state.Searches.TryGetValue(SearchKey, out var rows) ? rows.Count : 0, Members = rows?.Where(row => row.Name.Contains(_state.Filter, StringComparison.CurrentCultureIgnoreCase)).Take(40).ToArray(), Outcomes = _state.Imports.Where(pair => pair.Key.StartsWith(SearchKey + "|", StringComparison.Ordinal)).Take(40).Select(pair => new { Key = pair.Key, Product = pair.Value.Product is { } product ? new { product.ProductId, product.Name, product.Approved, product.Source } : null, pair.Value.ImportResult, pair.Value.ApprovalResult, pair.Value.Completed }).ToArray(), List = new { _membersScroll.VerticalOffset, _membersScroll.ScrollableHeight, _membersScroll.ViewportHeight, Rows = _members.Children.Count }, Scope = "Bounded first40 query evidence; the UI retains all returned members/outcomes and continuous hidden-bar scrolling." };
    public void Dispose() { _disposed = true; ++_version; _route.IsDropDownOpen = _language.IsDropDownOpen = false; _body.Children.Clear(); }
}
