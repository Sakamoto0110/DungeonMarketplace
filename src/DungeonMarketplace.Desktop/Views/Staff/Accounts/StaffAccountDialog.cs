using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using DungeonMarketplace.Core;
using NekoLib.Navigation.Metadata.Attributes;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

internal sealed class AccountCreationDialogContext(Func<bool> current)
{
    internal bool Current => current();
    internal Guid? CreatedUserId;
}

[RequireRole("Administrator")]
public sealed class StaffAccountDialog : DialogViewBase
{
    private IDisposable? _chromeLease;
    private MainWindow? _owner;
    private AccountCreationDialogContext? _context;
    private StaffWorkspace? _workspace;
    private long _generation;
    private readonly CancellationTokenSource _lifetime = new();
    private TextBox? _name, _username, _email, _credits;
    private PasswordBox? _password;
    private Role? _selectedRole;
    private readonly List<RadioButton> _roleButtons = [];
    private StackPanel? _form;
    private TextBlock? _notice;
    private Border? _card;
    private ScrollViewer? _scroll;
    private bool _busy;
    private Guid _operation = Guid.NewGuid();
    private bool Current => !IsDisposed && !_lifetime.IsCancellationRequested && _context?.Current == true && _generation == Ui.Model.Generation
        && ReferenceEquals(_workspace, Ui.Model.StaffWorkspace) && Ui.Model.Session?.Role >= Role.Administrator;

    protected override Task OnShownAsync(object? payload)
    {
        _context = payload as AccountCreationDialogContext;
        if (_context?.Current != true || Ui.Model.Session?.Role < Role.Administrator) { Cancel(); return Task.CompletedTask; }
        _workspace = Ui.Model.StaffWorkspace; _generation = Ui.Model.Generation;
        _owner = (MainWindow)Application.Current.MainWindow; _chromeLease = _owner.AcquireModalChrome(this); _owner.SizeChanged += OwnerSizeChanged;
        var body = new StackPanel(); _form = new StackPanel();
        body.Children.Add(Ui.Heading("Cadastrar conta")); body.Children.Add(Ui.Text("Crie uma nova conta. O perfil de contas existentes não é alterado aqui.", 16));
        _name = Ui.Field(_form, "Nome"); _username = Ui.Field(_form, "Usuário para entrar"); _email = Ui.Field(_form, "E-mail"); _password = Ui.Password(_form);
        _name.MaxLength = 100; _username.MaxLength = 64; _email.MaxLength = 254;
        _form.Children.Add(Ui.Text("Perfil", 14));
        var choices = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
        var group = "NewAccountRole" + Guid.NewGuid().ToString("N");
        foreach (var role in Enum.GetValues<Role>().Where(role => role <= Ui.Model.Session!.Role))
        {
            var choice = new RadioButton { Content = StaffAccountsPanel.RoleName(role), Tag = role, Style = StaffAccountControls.RoleChoice, GroupName = group, IsChecked = role == Role.Common };
            System.Windows.Automation.AutomationProperties.SetName(choice, "Perfil " + StaffAccountsPanel.RoleName(role));
            choice.Checked += (_, _) => { if (Current && !_busy) _selectedRole = role; };
            _roleButtons.Add(choice); choices.Children.Add(choice);
        }
        _selectedRole = Role.Common; _form.Children.Add(choices); _credits = Ui.Field(_form, "Créditos iniciais • alteração opcional", "1000");
        System.Windows.Automation.AutomationProperties.SetName(_credits, "Créditos iniciais");
        System.Windows.Automation.AutomationProperties.SetName(_password, "Senha");
        _form.Children.Add(Ui.Text("O valor começa em 1.000 créditos para qualquer perfil. Você pode escolher outro número inteiro, incluindo 0.", 14));
        body.Children.Add(_form); _notice = Ui.Text("", 15); body.Children.Add(_notice);
        var actions = new WrapPanel(); actions.Children.Add(Ui.Button("Cancelar", () => { Cancel(); return Task.CompletedTask; })); actions.Children.Add(Ui.Button("Cadastrar conta", SubmitAsync)); body.Children.Add(actions);
        _scroll = new SmoothScrollViewer { Content = body, VerticalContentAlignment = VerticalAlignment.Top }; _card = Ui.Card(_scroll); Content = _card;
        HorizontalAlignment = HorizontalAlignment.Center; VerticalAlignment = VerticalAlignment.Center; Fit();
        Loaded += (_, _) => _name.Focus(); return Task.CompletedTask;
    }
    private void OwnerSizeChanged(object sender, SizeChangedEventArgs args) => Fit();
    private void Fit()
    {
        if (_owner is null || _card is null || _scroll is null) return;
        _card.Width = Math.Min(620, Math.Max(300, _owner.ModalViewport.Width - 48));
        _card.MaxHeight = Math.Max(180, _owner.ModalViewport.Height - 36); _scroll.MaxHeight = Math.Max(120, _owner.ModalViewport.Height - 100);
    }
    internal async Task SubmitAsync()
    {
        if (!Current || _busy) return;
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(_name!.Text)) errors.Add("Informe o nome.");
        if (string.IsNullOrWhiteSpace(_username!.Text)) errors.Add("Informe o usuário para entrar.");
        if (!_email!.Text.Contains('@') || !_email.Text.Contains(".com", StringComparison.OrdinalIgnoreCase)) errors.Add("Informe um e-mail com @ e .com.");
        if (string.IsNullOrEmpty(_password!.Password)) errors.Add("Informe a senha.");
        if (_selectedRole is null) errors.Add("Selecione o perfil.");
        if (!long.TryParse(_credits!.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var initial) || initial < 0) errors.Add("Informe os créditos iniciais como número inteiro a partir de 0.");
        if (errors.Count > 0) { _notice!.Text = string.Join("\n", errors.Select(error => "• " + error)); return; }
        var request = new AccountRegistrationRequest { PersonalName = _name.Text, Username = _username.Text, Email = _email.Text, Password = _password.Password, Role = _selectedRole!.Value, InitialCredits = initial };
        _busy = true; _form!.IsEnabled = false; _notice!.Text = "Cadastrando conta…";
        try
        {
            var context = new CommandContext(_operation, Ui.Model.Session!.SessionId, "Staff requested new account registration");
            var result = await Ui.Model.Work(async token =>
            {
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, _lifetime.Token);
                return await Ui.Model.Runtime.Market.CreateAccountAsync(context, request, linked.Token);
            });
            if (!Current) return;
            if (result.Code == ResultCode.Succeeded && result.Value is { } account) { _password.Clear(); _context!.CreatedUserId = account.UserId; Confirm(); }
            else _notice.Text = MarketplaceViewModel.Explain(result.Code);
        }
        finally { _busy = false; if (Current) _form.IsEnabled = true; }
    }
    internal void FillForQualification(string name, string username, string email, string password, Role role, string? initialCredits = null)
    {
        if (!Current || _busy || !System.IO.File.Exists(System.IO.Path.Combine(Ui.Model.Runtime.DirectoryPath, "functional-fixture.json"))) throw new InvalidOperationException("Explicit active marked qualification required");
        _name!.Text = name; _username!.Text = username; _email!.Text = email; _password!.Password = password;
        var choice = _roleButtons.FirstOrDefault(button => button.Tag is Role value && value == role);
        if (choice is not null) choice.IsChecked = true; else _selectedRole = null;
        if (initialCredits is not null) _credits!.Text = initialCredits;
    }
    internal bool CancelForQualification() { if (!Current || _busy) return false; Cancel(); return true; }
    internal object QualificationFields() => new
    {
        InitialCredits = Current ? _credits?.Text : null, SelectedRole = Current ? _selectedRole?.ToString() : null, IsLoaded, Current,
        Choices = Current ? _roleButtons.Select(button => new { Label = button.Content?.ToString(), Height = button.ActualHeight, Minimum = button.MinHeight, Role = button.Tag?.ToString() }).ToArray() : [],
        PasswordValueOmitted = true, EmailValueOmitted = true, CardWidth = _card?.ActualWidth, CardHeight = _card?.ActualHeight
    };
    internal object Evidence() => new
    {
        InitialCredits = _credits?.Text, SelectedRole = _selectedRole?.ToString(), Notice = _notice?.Text,
        Choices = _roleButtons.Select(button => new { Label = button.Content?.ToString(), Height = button.ActualHeight, Minimum = button.MinHeight, Role = button.Tag?.ToString() }),
        ActorSessionId = Ui.Model.Session?.SessionId, CardWidth = _card?.ActualWidth, CardHeight = _card?.ActualHeight
    };
    public override void Dispose()
    {
        if (IsDisposed) return; _lifetime.Cancel(); _password?.Clear(); _name?.Clear(); _username?.Clear(); _email?.Clear(); _credits?.Clear();
        if (_owner is not null) _owner.SizeChanged -= OwnerSizeChanged; _roleButtons.Clear(); _selectedRole = null; Content = null; _context = null;
        _chromeLease?.Dispose(); _chromeLease = null; _lifetime.Dispose(); base.Dispose();
    }
}
