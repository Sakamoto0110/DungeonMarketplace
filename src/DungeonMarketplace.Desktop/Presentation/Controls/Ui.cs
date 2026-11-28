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

internal static class Ui
{
    internal static MarketplaceViewModel Model => ((App)Application.Current).Model!;
    internal static TextBlock Text(string text, double size = 18) => new() { Text = text, FontSize = size, Margin = new Thickness(0, 0, 0, 12), TextWrapping = TextWrapping.Wrap };
    internal static TextBlock Heading(string text) => new() { Text = text, FontSize = 31, TextAlignment = TextAlignment.Center, FontFamily = new FontFamily("Georgia"), Foreground = new SolidColorBrush(Color.FromRgb(230, 174, 76)), Margin = new Thickness(0, 0, 0, 18) };
    internal static Button Button(string text, Func<Task> action) => new() { Content = text, Margin = new Thickness(6), HorizontalAlignment = HorizontalAlignment.Center, Command = new RelayCommand(() => _ = Model.Run(action)), MinHeight = 52, FontSize = 17, Padding = new Thickness(22, 11, 22, 11) };
    internal static TextBox Field(Panel panel, string label, string initial = "")
    { panel.Children.Add(Text(label, 14)); var box = new TextBox { Text = initial, FontSize = 18, Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 12), MaxLength = 256 }; panel.Children.Add(box); return box; }
    internal static PasswordBox Password(Panel panel)
    { panel.Children.Add(Text("Senha", 14)); var box = new PasswordBox { FontSize = 18, Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 12), MaxLength = 256 }; panel.Children.Add(box); return box; }
    internal static Border Card(UIElement child) => new() { Child = child, Background = new SolidColorBrush(Color.FromRgb(35, 27, 19)), BorderBrush = new SolidColorBrush(Color.FromRgb(106, 79, 42)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(26), Margin = new Thickness(8, 8, 8, 16) };
    internal static ScrollViewer Scroll(UIElement child)
    {
        var frame = new Grid { MaxWidth = 1160, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 28, 20, 28) }; frame.Children.Add(child);
        var scroll = new SmoothScrollViewer { Content = frame }; scroll.Loaded += (_, _) => InteractionDesign.Reveal(frame); return scroll;
    }
    internal static long Number(TextBox field) => long.TryParse(field.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : long.MinValue;
    internal static string PurchaseStateText(PurchaseState state) => state switch { PurchaseState.Fulfilled => "Retirada confirmada", PurchaseState.InProgress or PurchaseState.Reserved => "Retirada em andamento", PurchaseState.RequiresAttention => "Precisa de atendimento", PurchaseState.PartiallyFulfilled => "Retirada parcial", PurchaseState.Failed => "Sem retirada confirmada", _ => "Cancelada" };
    internal static string HardwareMessage(UnitSnapshot unit)
    {
        var severity=HardwareDiagnostics.Classify(unit.HardwareReasonCode);
        var prefix=severity==DiagnosticSeverity.CommunicationWarning?"Sem resposta do controlador.":severity==DiagnosticSeverity.Waiting?"Confirmação pendente.":unit.HardwareReasonCode?.Contains("Protocol",StringComparison.Ordinal)==true||unit.HardwareReasonCode is "UncorrelatedBinaryBatch" or "UncorrelatedAsciiBatch" or "ReplyDoesNotEstablishEffect"?"Falha de protocolo.":"Falha confirmada na operação ou conexão.";
        return prefix+(unit.State==UnitState.Unknown?" Resultado físico incerto. Reserva mantida para conferência.":" Nenhuma retirada confirmada. Reserva liberada.");
    }
}

