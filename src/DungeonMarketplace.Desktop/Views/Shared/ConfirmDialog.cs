using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Text.Json;
using System.Windows.Controls.Primitives;
using DungeonMarketplace.Core;
using NekoLib.Mvvm;
using NekoLib.Navigation;
using NekoLib.Navigation.Contracts.Pages;
using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Metadata.Attributes;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

public sealed class ConfirmDialog : DialogViewBase
{
    private IDisposable? _chromeLease;
    private string _message = "";
    protected override Task OnShownAsync(object? payload)
    {
        _chromeLease = ((MainWindow)Application.Current.MainWindow).AcquireModalChrome(this);
        _message = payload as string ?? "Confirmar esta ação?";
        var body = new StackPanel { Width = 520 }; body.Children.Add(Ui.Heading("Confirmar")); body.Children.Add(Ui.Text(_message));
        body.Children.Add(Ui.Button("Confirmar", () => { Confirm(); return Task.CompletedTask; })); body.Children.Add(Ui.Button("Cancelar", () => { Cancel(); return Task.CompletedTask; }));
        Content = Ui.Card(body); HorizontalAlignment = HorizontalAlignment.Center; VerticalAlignment = VerticalAlignment.Center; return Task.CompletedTask;
    }
    public override void Dispose() { _chromeLease?.Dispose(); _chromeLease = null; base.Dispose(); }
    internal bool CompleteActual(bool confirm) { if (!IsLoaded || !IsVisible) return false; if (confirm) Confirm(); else Cancel(); return true; }
    internal object Evidence() => new { Message = _message, PositiveLabel = "Confirmar", CancelLabel = "Cancelar", IsLoaded, IsVisible };
}

