using System.Windows.Controls;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

public abstract partial class StaffAreaPage
{
    private TextBox? _qualificationReason;
    private Button? _clientAvailability;
    internal bool SetQualificationReason(string value)
    { if (!Current || Area != "Qualificação" || Ui.Model.Session?.Role != Role.Superuser || !Ui.Model.Runtime.DevelopmentToolsEnabled || _qualificationReason is null || value.Length > 256) return false; _qualificationReason.Text = value; return true; }
    internal async Task ToggleClientAvailabilityAsync()
    {
        if (!Current || Area != "Qualificação" || Ui.Model.Session?.Role != Role.Superuser || !Ui.Model.Runtime.DevelopmentToolsEnabled || _clientAvailability is not { IsVisible: true, IsEnabled: true } || _qualificationReason is null) return;
        var model = Ui.Model; var context = model.Context(_qualificationReason.Text); var kind = model.Runtime.Offline ? "ClientOnline" : "ClientOffline";
        var permission = await model.Work(token => model.Runtime.Market.AdmitDevelopmentFaultAsync(context, kind, token));
        if (!Current) return; if (permission.Code == ResultCode.Succeeded) model.Runtime.Offline = !model.Runtime.Offline;
        model.Status = MarketplaceViewModel.Explain(permission.Code); await RefreshAsync();
    }
    private void RenderQualification()
    {
        var model = Ui.Model; var session = model.Session!;
        if (session.Role == Role.Superuser && model.Runtime.DevelopmentToolsEnabled)
        {
            var development = new StackPanel(); development.Children.Add(Ui.Heading("Qualificação • ambiente sintético"));
            var faultReason = Ui.Field(development, "Motivo e referência da execução");
            _qualificationReason = faultReason; faultReason.MaxLength = 256;
            foreach(var indication in new[]{(IndicatorSignalKind.Waiting,"Sinal laranja de espera • 5 segundos"),(IndicatorSignalKind.ConfirmedError,"Sinal vermelho de erro • 5 segundos")})
                development.Children.Add(ActionButton(indication.Item2,async()=>{if(await SelectedStockSlotAsync() is not SlotSnapshot slot)return;var context=model.Context(faultReason.Text);var requested=DateTimeOffset.UtcNow;var request=new IndicatorSignalRequest(slot.SlotId,slot.Revision,indication.Item1,requested,requested.AddMilliseconds(DispensingTiming.ErrorSignalMs));var result=await model.Work(token=>model.Runtime.Market.SignalIndicatorAsync(context,request,token));if(Current){model.Status=result.Value is { } observed?observed.Delivery==IndicatorDelivery.Accepted?"Sinalização emulada enviada por 5 segundos. Não realiza uma compra.":observed.Delivery==IndicatorDelivery.Uncertain?"Sinal sem confirmação. Verifique a conexão.":"Sinal não enviado: conexão indisponível.":MarketplaceViewModel.Explain(result.Code);await RefreshAsync();}}));
            _clientAvailability = ActionButton(model.Runtime.Offline ? "Reconectar envio SQL" : "Suspender envio SQL no cliente", ToggleClientAvailabilityAsync); development.Children.Add(_clientAvailability);
            foreach (var fault in new[] { ("DispatcherFatal", "Exceção fatal da interface"), ("WorkerFatal", "Exceção fatal de thread"), ("ForcedExit", "Encerramento forçado"), ("DispatcherHang", "Travamento sustentado"), ("BriefStall", "Pausa breve de 3 segundos") })
            {
                development.Children.Add(ActionButton(fault.Item2, async () =>
                {
                    if (!await NavigationService.ShowDialogAsync<ConfirmDialog>("Executar falha sintética? A sessão será encerrada.")) return;
                    var context = model.Context(faultReason.Text); var permission = await model.Work(token => model.Runtime.Market.AdmitDevelopmentFaultAsync(context, fault.Item1, token));
                    if (!Current) return; if (permission.Code != ResultCode.Succeeded) { model.Status = MarketplaceViewModel.Explain(permission.Code); return; }
                    model.ClearSession(); DevelopmentFaults.Trigger(fault.Item1);
                }));
            }
            AddSection("Qualificação", development);
        }
    }
}
