using System.Windows;
using System.Windows.Controls;
using NekoLib.Navigation;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

internal sealed record AuthenticationReviewDraft(string PersonalName, string Username, string Email);

public abstract class AuthenticationDialog(bool register) : DialogViewBase
{
    private readonly CancellationTokenSource _lifetime = new();
    private IDisposable? _chromeLease;
    private MainWindow? _owner;
    private Border? _frame;
    private ScrollViewer? _fields;
    private TextBlock? _description, _heading, _message;
    private TextBox? _name, _username, _email;
    private PasswordBox? _password;
    private bool _reviewOnly;
    protected override Task OnShownAsync(object? payload)
    {
        _owner = (MainWindow)Application.Current.MainWindow; _chromeLease = _owner.AcquireModalChrome(this); _owner.SizeChanged += OnOwnerSizeChanged;
        _reviewOnly = payload is AuthenticationReviewDraft;
        var root = new Grid(); root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); root.RowDefinitions.Add(new RowDefinition()); root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var header = new StackPanel(); var titleBar = new DockPanel(); var close = TerminalDesign.Button("×", () => { Cancel(); return Task.CompletedTask; }); close.Width = 44; close.MinHeight = 44; close.Padding = new Thickness(4); close.FontSize = 23; DockPanel.SetDock(close, Dock.Right); titleBar.Children.Add(close);
        var titles = new StackPanel(); titles.Children.Add(TerminalDesign.Text(register ? "CADASTRO DE CLIENTE" : "CONTA", 12, "#EDAF3C", true)); _heading = TerminalDesign.Heading(register ? "Crie sua conta." : "Entre na sua conta.", 30); _heading.Margin = new Thickness(0, 6, 0, 0); titles.Children.Add(_heading); titleBar.Children.Add(titles); header.Children.Add(titleBar);
        _description = TerminalDesign.Text("Sua seleção será mantida após entrar.", 14, "#E4C391"); _description.Margin = new Thickness(0, 18, 0, 18); header.Children.Add(_description); root.Children.Add(header);
        var fields = new StackPanel(); if (register) _name = Field(fields, "Nome pessoal", 100);
        _username = Field(fields, "Nome de usuário", 64); if (register) _email = Field(fields, "E-mail", 254);
        fields.Children.Add(TerminalDesign.Text("Senha", 14, "#E8C997")); _password = new PasswordBox { FontSize = 18, Padding = new Thickness(12), MinHeight = 46, Margin = new Thickness(0, 7, 0, 14), MaxLength = 256 }; fields.Children.Add(_password);
        System.Windows.Automation.AutomationProperties.SetName(_password, "Senha");
        _fields = new SmoothScrollViewer { Content = fields, VerticalContentAlignment = VerticalAlignment.Top }; Grid.SetRow(_fields, 1); root.Children.Add(_fields);
        var actions = new StackPanel { Margin = new Thickness(0, 10, 0, 0) }; var buttons = new Grid(); buttons.ColumnDefinitions.Add(new ColumnDefinition()); buttons.ColumnDefinitions.Add(new ColumnDefinition());
        var cancel = TerminalDesign.Button(register ? "Já tenho conta" : "Cancelar", () => { Cancel(); return Task.CompletedTask; }); cancel.Margin = new Thickness(0, 0, 6, 0); buttons.Children.Add(cancel);
        var operation = Guid.NewGuid(); var submitting = false; Button? submit = null;
        submit = TerminalDesign.Button(register ? "Criar e entrar" : "Entrar", async () =>
        {
            if (submitting || IsDisposed || _reviewOnly) return; submitting = true; submit!.IsEnabled = false; submit.Content = register ? "Criando conta…" : "Entrando…";
            try
            {
                var success = await Ui.Model.AuthenticateAsync(register, _name?.Text ?? "", _username.Text, _email?.Text ?? "", _password.Password, operation, _lifetime.Token);
                _password.Clear(); if (IsDisposed || _lifetime.IsCancellationRequested) return;
                if (success) Confirm(); else { _message!.Text = Ui.Model.Status; _message.Visibility = Visibility.Visible; }
            }
            finally { submitting = false; if (!IsDisposed) { submit.IsEnabled = true; submit.Content = register ? "Criar e entrar" : "Entrar"; } }
        }, true); submit.Margin = new Thickness(6, 0, 0, 0); Grid.SetColumn(submit, 1); buttons.Children.Add(submit); actions.Children.Add(buttons);
        if (!register)
        {
            var create = TerminalDesign.Button("Criar conta", async () => { if (await NavigationService.ShowDialogAsync<RegistrationDialog>(_reviewOnly ? payload : null) && !IsDisposed) Confirm(); }); create.Margin = new Thickness(0, 16, 0, 0); create.Background = TerminalDesign.Brush("#301D0D"); actions.Children.Add(create);
        }
        else { var bonus = TerminalDesign.Text("Ao criar sua conta, você recebe 1.000 créditos.", 13, "#E5C18B"); bonus.Margin = new Thickness(0, 14, 0, 0); actions.Children.Add(bonus); }
        _message = TerminalDesign.Text("", 13, "#F0BB66"); _message.Margin = new Thickness(0, 12, 0, 0); _message.Visibility = Visibility.Collapsed; actions.Children.Add(_message); Grid.SetRow(actions, 2); root.Children.Add(actions);
        _frame = new Border { Child = root, Background = TerminalDesign.Brush("#301D0D"), BorderBrush = TerminalDesign.Brush("#A5763B"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(24) }; Content = _frame; HorizontalAlignment = HorizontalAlignment.Center; VerticalAlignment = VerticalAlignment.Center;
        if (payload is AuthenticationReviewDraft draft) { if (_name is not null) _name.Text = draft.PersonalName; _username.Text = draft.Username; if (_email is not null) _email.Text = draft.Email; _password.Password = "visual-only-draft"; }
        UpdateBounds(); Loaded += OnLoaded; return Task.CompletedTask;
    }
    private static TextBox Field(Panel panel, string label, int maximum)
    { panel.Children.Add(TerminalDesign.Text(label, 14, "#E8C997")); var field = new TextBox { FontSize = 18, Padding = new Thickness(12), MinHeight = 46, Margin = new Thickness(0, 7, 0, 14), MaxLength = maximum }; System.Windows.Automation.AutomationProperties.SetName(field, label); panel.Children.Add(field); return field; }
    private void OnLoaded(object sender, RoutedEventArgs args) { if (register) _name?.Focus(); else _username?.Focus(); InteractionDesign.Reveal(this); }
    private void OnOwnerSizeChanged(object sender, SizeChangedEventArgs args) => UpdateBounds();
    private void UpdateBounds()
    {
        if (_owner is null) return; Width = Math.Min(720, Math.Max(300, _owner.ModalViewport.Width - 64)); MaxHeight = Math.Max(240, _owner.ModalViewport.Height - 32);
        var compact = _owner.ModalViewport.Height < 520; if (_frame is not null) _frame.Padding = new Thickness(compact ? 16 : 24); if (_heading is not null) _heading.FontSize = compact ? 26 : 30;
        if (_description is not null) _description.Visibility = compact ? Visibility.Collapsed : Visibility.Visible; if (_fields is not null) _fields.MaxHeight = Math.Max(80, MaxHeight - (compact ? 210 : 250));
    }
    public object ReviewEvidence() => new { Kind = register ? "Registration" : "Login", Width = ActualWidth, Height = ActualHeight, ReviewOnlyUnsentDraft = _reviewOnly, Fields = register ? new[] { "PersonalName", "Username", "Email", "Password" } : new[] { "Username", "Password" }, PasswordMasked = true, ChromeBlocked = _owner?.IsChromeBlocked, UnderlyingSlotId = Ui.Model.SelectedSlot, Quantity = Ui.Model.Quantity };
    public override void Dispose()
    {
        if (IsDisposed) return; _lifetime.Cancel(); _password?.Clear(); if (_name is not null) _name.Clear(); _username?.Clear(); _email?.Clear();
        if (_owner is not null) _owner.SizeChanged -= OnOwnerSizeChanged; Loaded -= OnLoaded; Content = null; _chromeLease?.Dispose(); _chromeLease = null; _lifetime.Dispose(); base.Dispose();
    }
}
public sealed class LoginDialog() : AuthenticationDialog(false);
public sealed class RegistrationDialog() : AuthenticationDialog(true);
