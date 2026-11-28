using System.Windows.Controls;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

public abstract partial class StaffAreaPage
{
    private void RenderSync(SyncSnapshot sync)
    {
        var model = Ui.Model; var session = model.Session!;
        var syncPanel = new StackPanel(); syncPanel.Children.Add(Ui.Heading("Sincronização")); syncPanel.Children.Add(Ui.Text($"Pendentes: {sync.PendingCount} • conflitos: {sync.ConflictCount}\nÚltimo envio: {sync.LastSuccessUtc?.ToLocalTime().ToString("g") ?? "ainda não enviado"}", 16));
        syncPanel.Children.Add(ActionButton("Sincronizar agora", async () => { await SynchronizeNowAsync(); }));
        if (session.Role >= Role.Administrator)
        {
            var transaction = Ui.Field(syncPanel, "ID da transação em conflito"); var retryReason = Ui.Field(syncPanel, "Motivo da nova tentativa");
            syncPanel.Children.Add(ActionButton("Autorizar reenvio da transação original", async () => { if (!Guid.TryParse(transaction.Text, out var id)) { model.Status = MarketplaceViewModel.Explain(ResultCode.Validation); return; } var context = model.Context(retryReason.Text); await ShowResult(model.Work(token => model.Runtime.Market.RetrySyncConflictAsync(context, id, token))); }));
        }
        AddSection("Sincronização", syncPanel);
    }
    internal async Task<SyncSnapshot?> SynchronizeNowAsync()
    {
        if (!Current || Area != "Sincronização") return null;
        var result = await Ui.Model.Work(token => Ui.Model.Runtime.Sync.TickAsync(token)); if (Current) await RefreshAsync(); return result;
    }
}
