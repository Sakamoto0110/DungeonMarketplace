using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Desktop;

internal sealed class StaffCatalogState
{
    internal int Route;
    internal string Language = "pt-BR", Notice = "Busque um item na API ou selecione um produto já cadastrado.";
    internal Guid? ProductId;
    internal readonly Dictionary<Guid, string> PriceDrafts = [];
    internal readonly Dictionary<string, IReadOnlyList<CatalogMemberSnapshot>> Searches = [];
    internal readonly Dictionary<string, ExternalResourceKey> Members = [];
}

internal sealed class StaffCatalogPanel : UserControl
{
    private readonly StaffCatalogState _state;
    private readonly Func<bool> _current;
    private readonly Func<ExternalResourceKey, string, Task<Result<ProductSnapshot>>> _import;
    private readonly Func<Guid, Func<bool>, Task> _useStock;
    private readonly ComboBox _routes = new() { FontSize = 18 }, _locale = new() { FontSize = 18 }, _members = new() { FontSize = 18, DisplayMemberPath = "Name" }, _local = new() { FontSize = 18, DisplayMemberPath = "Label" };
    private readonly TextBox _price = new();
    private readonly TextBlock _details = Ui.Text("", 18), _eligibility = Ui.Text("", 17), _notice = Ui.Text("", 17), _searchLabel = Ui.Text("", 15);
    private readonly Button _approve, _stock;
    private readonly List<Control> _controls = [];
    private IReadOnlyList<ProductSnapshot> _products;
    private long _version;
    private bool _busy, _setting;
    internal long SelectionVersion => _version;
    private Guid? _displayedProduct;
    internal ProductSnapshot? SelectedProduct => _products.FirstOrDefault(product => product.ProductId == _state.ProductId);
    internal string Notice => _notice.Text;
    internal string PriceDraft { get => _price.Text; set => _price.Text = value; }
    private string SearchKey => _state.Route + ":" + _state.Language;
    private bool Allowed => _current() && Ui.Model.Session?.Role >= Role.Administrator;
    private bool Accept(long version) => Allowed && version == _version;
    private sealed record ProductChoice(ProductSnapshot Product)
    { public string Label => Product.Name + " • " + (Product.Approved ? "aprovado" : "aguarda aprovação") + " • " + (Product.PriceCredits > 0 ? Product.PriceCredits + " créditos" : "sem preço"); }

    internal StaffCatalogPanel(StaffCatalogState state, IReadOnlyList<ProductSnapshot> products, Func<bool> current, Func<ExternalResourceKey, string, Task<Result<ProductSnapshot>>> import, Func<Guid, Func<bool>, Task> useStock)
    {
        _state = state; _products = products; _current = current; _import = import; _useStock = useStock;
        var body = new StackPanel(); Content = body;
        body.Children.Add(Ui.Heading("Catálogo • cadastrar e preparar itens"));
        body.Children.Add(Ui.Text("Importar cadastra o produto, sem adicionar unidades. Depois aprove, defina o preço e escolha uma posição vazia em Estoque.", 17));
        AddButton("Atualizar catálogo do servidor", DownloadAsync);
        body.Children.Add(Ui.Text("1. Buscar e importar da API", 23));
        _routes.ItemsSource = new[] { "Poções", "Feitiços de nível 1", "Monstros", "Equipamentos" }; _routes.SelectedIndex = state.Route;
        _locale.ItemsSource = new[] { "pt-BR", "en" }; _locale.SelectedItem = state.Language;
        AddField("Tipo de item", _routes); AddField("Idioma preferido • a fonte pode responder em inglês", _locale);
        AddButton("Buscar itens na API", DiscoverAsync); body.Children.Add(_searchLabel); AddField("Item da API", _members);
        AddButton("Importar item selecionado • zero unidades", ImportSelectedAsync);
        body.Children.Add(Ui.Text("2. Aprovar e definir o preço do mesmo produto", 23)); AddField("Produto cadastrado", _local); body.Children.Add(_details);
        _approve = AddButton("Aprovar produto selecionado", ApproveSelectedAsync);
        _price.FontSize = 18; AddField("Preço do produto selecionado • créditos inteiros", _price); AddButton("Salvar preço do produto selecionado", SavePriceAsync);
        body.Children.Add(_eligibility); body.Children.Add(_notice);
        body.Children.Add(Ui.Text("3. Escolher posição e adicionar unidades", 23));
        _stock = AddButton("Usar produto no Estoque • escolher posição", UseStockAsync);
        _routes.SelectionChanged += (_, _) => { if (_setting || !Allowed) return; _state.Route = _routes.SelectedIndex; ++_version; LoadSearch(); SetNotice("Busca alterada. Selecione um resultado desta busca ou clique em Buscar itens na API."); };
        _locale.SelectionChanged += (_, _) => { if (_setting || !Allowed) return; _state.Language = (string)_locale.SelectedItem; ++_version; LoadSearch(); SetNotice("Idioma alterado. Busque novamente ou escolha um resultado anterior deste idioma."); };
        _members.SelectionChanged += (_, _) => { if (_setting || !Allowed) return; ++_version; if (_members.SelectedItem is CatalogMemberSnapshot member) _state.Members[SearchKey] = member.Resource; else _state.Members.Remove(SearchKey); };
        _local.SelectionChanged += (_, _) => { if (_setting || !Allowed) return; SaveDraft(); _state.ProductId = (_local.SelectedItem as ProductChoice)?.Product.ProductId; ++_version; DisplayProduct(); };
        _price.TextChanged += (_, _) => { if (!_setting && Allowed && _displayedProduct is { } id) _state.PriceDrafts[id] = _price.Text; };
        ApplyProducts(products); LoadSearch(); SetNotice(state.Notice); EnableControls();
        void AddField(string label, Control control) { body.Children.Add(Ui.Text(label, 15)); control.Margin = new Thickness(0, 0, 0, 12); body.Children.Add(control); _controls.Add(control); }
        Button AddButton(string label, Func<Task> action) { var button = Ui.Button(label, action); body.Children.Add(button); _controls.Add(button); return button; }
    }
    private void SaveDraft() { if (_displayedProduct is { } id) _state.PriceDrafts[id] = _price.Text; }
    internal void ApplyProducts(IReadOnlyList<ProductSnapshot> products, Guid? select = null)
    {
        SaveDraft(); _products = products; if (select is not null) _state.ProductId = select;
        _setting = true; _local.ItemsSource = products.Select(product => new ProductChoice(product)).ToArray();
        _local.SelectedItem = _local.Items.Cast<ProductChoice>().FirstOrDefault(choice => choice.Product.ProductId == _state.ProductId); _setting = false; DisplayProduct();
    }
    internal void SelectImported(ProductSnapshot product)
        => ApplyProducts(_products.Where(existing => existing.ProductId != product.ProductId).Append(product).ToArray(), product.ProductId);
    private void DisplayProduct()
    {
        var product = SelectedProduct; _displayedProduct = product?.ProductId; _setting = true;
        _price.Text = product is null ? "" : _state.PriceDrafts.GetValueOrDefault(product.ProductId, product.PriceCredits > 0 ? product.PriceCredits.ToString(CultureInfo.InvariantCulture) : ""); _setting = false;
        _details.Text = product is null ? "Selecione um produto cadastrado. Se ele ainda não aparece, busque e importe o item acima." : product.Name + "\n" + (product.Approved ? "Aprovado" : "Aprovação pendente") + " • " + (product.PriceCredits > 0 ? product.PriceCredits + " créditos" : "Preço ainda não definido");
        _eligibility.Text = product is null ? "" : product.Source.Collection == "spells" ? "Cadastrado somente no catálogo. Feitiços ainda não podem ser alocados no terminal." : !product.Approved || product.PriceCredits <= 0 ? "Para liberar no Estoque: " + string.Join(" e ", new[] { product.Approved ? null : "aprovar este produto", product.PriceCredits > 0 ? null : "salvar um preço inteiro maior que zero" }.Where(text => text is not null)) + "." : product.Source.Collection == "monsters" ? "Pronto para uma porta vazia do Locker. Monstros não usam Spring." : "Pronto para uma posição vazia compatível em Spring ou Locker.";
        EnableControls();
    }
    private void LoadSearch()
    {
        _setting = true; var rows = _state.Searches.GetValueOrDefault(SearchKey) ?? [];
        _members.ItemsSource = rows; _members.SelectedItem = rows.FirstOrDefault(member => member.Resource == _state.Members.GetValueOrDefault(SearchKey)); _setting = false;
        _searchLabel.Text = rows.Count == 0 ? "Nenhum resultado desta busca. Clique em Buscar itens na API." : rows.Count + " itens da última busca de " + _routes.SelectedItem + " • " + _state.Language + ". Selecione o item desejado.";
    }
    private void EnableControls()
    {
        foreach (var control in _controls) control.IsEnabled = !_busy && Allowed;
        if (_approve is not null) _approve.IsEnabled = !_busy && Allowed && SelectedProduct is { Approved: false };
        if (_stock is not null) _stock.IsEnabled = !_busy && Allowed && SelectedProduct is { Approved: true, PriceCredits: > 0 } selected && selected.Source.Collection != "spells";
    }
    private void SetNotice(string text) { _state.Notice = text; _notice.Text = text; if (Allowed) Ui.Model.Status = text; }
    private static string Failure(ResultCode code) => code switch
    { ResultCode.Forbidden => "Esta ação exige Administrador ou Superuser.", ResultCode.RemoteUnavailable => "A API ou o servidor não respondeu. Verifique a conexão e tente novamente; sua seleção foi preservada.", ResultCode.QuoteChanged => "O produto mudou. Atualize o catálogo, confira o preço e confirme novamente.", _ => MarketplaceViewModel.Explain(code) };
    private async Task RunAsync(Func<long, Task> action)
    {
        if (!Allowed) return;
        if (_busy) return; var version = ++_version; _busy = true; EnableControls();
        try { await action(version); }
        catch (Exception) { if (Accept(version)) SetNotice("Não foi possível concluir. Seus campos foram preservados; verifique a conexão e tente novamente."); }
        finally { _busy = false; if (Allowed) EnableControls(); }
    }
    internal Task DiscoverAsync() => RunAsync(async version =>
    {
        var route = _state.Route; var language = _state.Language; var key = SearchKey;
        var query = route switch { 0 => new CatalogQuery("equipment-categories", "potion"), 1 => new CatalogQuery("spells", null, 1), 2 => new CatalogQuery("monsters"), _ => new CatalogQuery("equipment") };
        if (Ui.Model.Session?.Role != Role.Superuser) { SetNotice("O acesso à API exige Superuser."); return; }
        var session = Ui.Model.Session.SessionId;
        SetNotice("Buscando itens na API..."); var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.DiscoverCatalogAsync(session, query, language, token));
        if (!Accept(version) || SearchKey != key) return;
        if (result.Value is { } rows && result.Code == ResultCode.Succeeded) { _state.Searches[key] = rows; LoadSearch(); SetNotice(rows.Count == 0 ? "A busca não retornou itens. Escolha outro tipo e busque novamente." : rows.Count + " itens encontrados. Selecione um Item da API e clique em Importar."); }
        else SetNotice(Failure(result.Code) + (_state.Searches.ContainsKey(key) ? " Exibindo os resultados anteriores desta mesma busca." : ""));
    });
    internal Task ImportSelectedAsync() => RunAsync(async version =>
    {
        if (_members.SelectedItem is not CatalogMemberSnapshot member) { SetNotice("Selecione um Item da API. Se a lista estiver vazia, clique em Buscar itens na API."); _members.Focus(); return; }
        var resource = member.Resource; var language = _state.Language; SetNotice("Importando " + member.Name + "...");
        var result = await _import(resource, language); if (!Accept(version)) return;
        if (result.Code == ResultCode.Succeeded && result.Value is { } product) { SelectImported(product); SetNotice(product.Name + " cadastrado e selecionado abaixo. Importação adicionou zero unidades. Confira aprovação e preço."); }
        else SetNotice(Failure(result.Code));
    });
    internal Task ApproveSelectedAsync() => RunAsync(async version =>
    {
        if (SelectedProduct is not { } product) { SetNotice("Selecione o Produto cadastrado que deseja aprovar."); _local.Focus(); return; }
        SetNotice("Aprovando " + product.Name + "..."); var context = Ui.Model.Context("Administrator approved selected catalog product " + product.ProductId.ToString("D"));
        var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.ApproveAsync(context, product.ProductId, token)); if (!Accept(version)) return;
        if (result.Value is { } updated && result.Code == ResultCode.Succeeded) { SelectImported(updated); SetNotice(updated.Name + " aprovado. Confira e salve o preço deste mesmo produto."); } else SetNotice(Failure(result.Code));
    });
    internal Task SavePriceAsync() => RunAsync(async version =>
    {
        var product = SelectedProduct; var errors = new List<string>();
        if (product is null) errors.Add("Selecione o Produto cadastrado que receberá este preço.");
        if (!long.TryParse(_price.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var price) || price <= 0) errors.Add(string.IsNullOrWhiteSpace(_price.Text) ? "Informe o preço em créditos inteiros." : "O preço deve ser um número inteiro maior que zero.");
        if (errors.Count > 0 || product is null) { SetNotice(string.Join("\n", errors)); if (product is null) _local.Focus(); else _price.Focus(); return; }
        SetNotice("Salvando preço de " + product.Name + "..."); var context = Ui.Model.Context("Administrator priced selected catalog product " + product.ProductId.ToString("D"));
        var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.SetPriceAsync(context, product.ProductId, price, product.Revision, token)); if (!Accept(version)) return;
        if (result.Value is { } updated && result.Code == ResultCode.Succeeded) { SelectImported(updated); SetNotice(updated.Name + ": preço salvo em " + updated.PriceCredits + " créditos. Nenhuma unidade adicionada."); }
        else { if (result.Code == ResultCode.QuoteChanged) { var rows = await Ui.Model.Work(token => Ui.Model.Runtime.Market.GetProductsAsync(token)); if (Accept(version)) ApplyProducts(rows); } if (Accept(version)) SetNotice(Failure(result.Code)); }
    });
    internal Task DownloadAsync() => RunAsync(async version =>
    {
        var session = Ui.Model.Session!.SessionId; SetNotice("Atualizando produtos do servidor..."); var result = await Ui.Model.Work(token => Ui.Model.Runtime.Market.RefreshCatalogAsync(session, token)); if (!Accept(version)) return;
        if (result.Code != ResultCode.Succeeded) { SetNotice(Failure(result.Code)); return; }
        var rows = await Ui.Model.Work(token => Ui.Model.Runtime.Market.GetProductsAsync(token)); if (!Accept(version)) return;
        ApplyProducts(rows); SetNotice("Catálogo atualizado. Seleção e rascunhos preservados; estoque e alocações não mudaram.");
    });
    internal Task RefreshProductsAsync() => RunAsync(async version =>
    { var rows = await Ui.Model.Work(token => Ui.Model.Runtime.Market.GetProductsAsync(token)); if (Accept(version)) ApplyProducts(rows); });
    internal Task UseStockAsync() => RunAsync(async version =>
    {
        if (SelectedProduct is not { Approved: true, PriceCredits: > 0 } product || product.Source.Collection == "spells") { SetNotice("Selecione um produto aprovado, com preço salvo e compatível com o terminal."); return; }
        var id = product.ProductId;
        await _useStock(id, () => Accept(version) && SelectedProduct?.ProductId == id);
    });
    internal void ChooseRoute(int route, string language) { _routes.SelectedIndex = route; _locale.SelectedItem = language; }
    internal void ChooseMember(string? index) => _members.SelectedItem = _members.Items.Cast<CatalogMemberSnapshot>().FirstOrDefault(member => member.Resource.Index == index);
    internal void ChooseProduct(Guid id) => _local.SelectedItem = _local.Items.Cast<ProductChoice>().FirstOrDefault(choice => choice.Product.ProductId == id);
    internal bool TryChooseProductForNavigation(Guid id)
    {
        if (!Allowed || _busy || !_local.IsVisible || !_local.IsEnabled || !_local.Items.Cast<ProductChoice>().Any(choice => choice.Product.ProductId == id)) return false;
        ChooseProduct(id); return SelectedProduct?.ProductId == id;
    }
    internal IReadOnlyList<CatalogMemberSnapshot> Members => _members.Items.Cast<CatalogMemberSnapshot>().ToArray();
    internal object Evidence() => new { _state.Route, _state.Language, SelectedMember = (_members.SelectedItem as CatalogMemberSnapshot)?.Resource, SelectedProduct, PriceDraft = _price.Text, Details = _details.Text, Eligibility = _eligibility.Text, Notice = _notice.Text, ReadyForStock = _stock.IsEnabled, Busy = _busy };
}
