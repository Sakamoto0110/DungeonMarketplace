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

[RequireAuthenticated]
[PageReuse(PageReusePolicy.Transient)]
public sealed class WalletPage : PageView
{
    public override async Task OnNavigatedToAsync(NavigationArgs args) { await RefreshAsync(); }
    private async Task RefreshAsync()
    {
        var model = Ui.Model; var generation = model.Generation; var session = model.Session; if (session is null) return;
        var data = await model.Work(async token => (await model.Runtime.Market.GetOwnAsync(session.SessionId, token), await model.Runtime.Market.GetOwnHistoryAsync(session.SessionId, token)));
        if (generation != model.Generation || IsDisposed) return;
        var body = new StackPanel(); body.Children.Add(Ui.Heading("Minha conta"));
        body.Children.Add(Ui.Text(session.PersonalName + " • " + session.Username, 23));
        body.Children.Add(Ui.Button("Sair da conta", model.SignOutAsync));
        if (data.Item1.Value is { } wallet) { body.Children.Add(Ui.Text(wallet.AvailableCredits + " créditos disponíveis", 32)); body.Children.Add(Ui.Text(wallet.PostedCredits + " créditos de saldo • " + wallet.HeldCredits + " reservados", 17)); }
        body.Children.Add(Ui.Button("Atualizar retiradas", RefreshAsync));
        foreach (var purchase in data.Item2.OrderByDescending(row => row.CreatedUtc))
        {
            var card = new StackPanel(); card.Children.Add(Ui.Text(Ui.PurchaseStateText(purchase.State), 23)); card.Children.Add(Ui.Text(purchase.CreatedUtc.ToLocalTime().ToString("g") + " • " + purchase.RequestedQuantity + " unidade(s)\nDebitado: " + purchase.PostedTotalCredits + " • reservado: " + purchase.HeldTotalCredits + " créditos", 16));
            card.Children.Add(Ui.Text("Compra " + purchase.PurchaseId, 11));
            foreach (var unit in purchase.Units)
            {
                card.Children.Add(Ui.Text("Unidade " + unit.UnitIndex + ": " + UnitText(unit.State) + " • " + unit.UnitPriceCredits + " créditos (preço original)", 14));
                if(unit.State is UnitState.Unknown or UnitState.FailedNoEffect){var diagnostic=Ui.Text(Ui.HardwareMessage(unit),14);diagnostic.Foreground=HardwareDiagnostics.Classify(unit.HardwareReasonCode)==DiagnosticSeverity.ConfirmedError?Brushes.OrangeRed:Brushes.Orange;card.Children.Add(diagnostic);}
            }
            body.Children.Add(Ui.Card(card));
        }
        if (data.Item2.Count == 0) body.Children.Add(Ui.Text("Você ainda não fez compras neste terminal.")); Content = Ui.Scroll(body);
    }
    private static string UnitText(UnitState state) => state switch { UnitState.Fulfilled => "Retirada confirmada", UnitState.Unknown => "Aguardando conciliação da operação", UnitState.DispatchStarted => "Comando enviado", UnitState.Reserved => "Reservada", UnitState.FailedNoEffect => "Falha sem retirada", _ => "Reserva liberada" };
}

