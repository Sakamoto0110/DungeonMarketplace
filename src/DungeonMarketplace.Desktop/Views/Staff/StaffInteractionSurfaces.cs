using System.Windows;
using System.Windows.Controls;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

/// <summary>Staff reason entry, operational help and bounded outcome feedback.</summary>
public sealed class ReasonPrompt : PromptViewBase<string>
{
    private IDisposable? _lease;
    private TextBox? _reason;
    protected override Task OnShownAsync(object? payload)
    {
        _lease = ((MainWindow)Application.Current.MainWindow).AcquireModalChrome(this);
        var body = new StackPanel { Width = 440 }; body.Children.Add(Ui.Text("Confirme o motivo da operação"));
        _reason = new TextBox { Text = payload as string ?? "", MinHeight = 44, MaxLength = 256 }; body.Children.Add(_reason);
        body.Children.Add(Ui.Button("Continuar", () => { if (!string.IsNullOrWhiteSpace(_reason.Text)) Finish(); return Task.CompletedTask; }));
        body.Children.Add(Ui.Button("Cancelar", () => { CompletePrompt(null!); return Task.CompletedTask; })); Content = Ui.Card(body); return Task.CompletedTask;
    }
    internal void Finish() => CompletePrompt(_reason?.Text.Trim() ?? "");
    public override void Dispose() { _lease?.Dispose(); _lease = null; _reason?.Clear(); Content = null; base.Dispose(); }
}
public sealed class StaffHelpPopover : AutoDismissPopoverBase
{
    protected override Task OnShownAsync(object? payload)
    {
        var body = new StackPanel { Width = 400 }; body.Children.Add(Ui.Text(payload as string ?? "Retiradas incertas preservam a reserva. Registre evidência e motivo antes de reconciliar. Atualizar ou sincronizar não repete uma retirada."));
        body.Children.Add(Ui.Button("Fechar detalhes", () => { Finish(); return Task.CompletedTask; })); Content = Ui.Card(body); Loaded += (_, _) => Focus(); Focusable = true; return Task.CompletedTask;
    }
    internal void Finish() => Complete(false);
}
public sealed class OperationToast : ToastViewBase
{
    protected override void OnShown(object? payload)
    {
        var body = new StackPanel { Width = 360 }; body.Children.Add(Ui.Text(payload as string ?? "Operação concluída."));
        body.Children.Add(Ui.Button("Fechar aviso", () => { Finish(); return Task.CompletedTask; })); Content = Ui.Card(body);
    }
    internal void Finish() => Dismiss();
}

