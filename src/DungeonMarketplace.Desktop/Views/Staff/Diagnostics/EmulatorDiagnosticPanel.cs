using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Desktop;

internal sealed class EmulatorDiagnosticPanel : UserControl, IDisposable
{
    private readonly Func<bool> _current;
    private readonly Action<EmulatorDiagnosticSnapshot?>? _finished;
    private readonly StackPanel _commands = new();
    private readonly TextBlock _result = Ui.Text("Escolha um botão para acender o indicador correspondente no emulador.", 16);
    private readonly Button _cancel;
    private CancellationTokenSource? _stop;
    private long _run;
    internal EmulatorDiagnosticPanel(Func<bool> current, Action<EmulatorDiagnosticSnapshot?>? finished = null)
    {
        _current = current; _finished = finished; var body = new StackPanel();
        body.Children.Add(Ui.Text("Somente emulador verificado • sem compra, sem alterar estoque ou saldo. Spring: 5 segundos. Locker: 7,5 segundos. Os indicadores acendem no emulador.", 16));
        if (!Ui.Model.Runtime.Serial?.IsVerifiedEmulator ?? true) body.Children.Add(Ui.Text("Emulador verificado indisponível. Abra o terminal pela rota com emulador para habilitar os testes.", 16));
        var all = Targets(DispensingKind.Spring).Concat(Targets(DispensingKind.Locker)).ToArray();
        _commands.Children.Add(Ui.Button("Testar todos • 41 posições", () => RunAsync(all)));
        foreach (var kind in new[] { DispensingKind.Spring, DispensingKind.Locker })
        {
            var targets = Targets(kind); _commands.Children.Add(Ui.Text(kind == DispensingKind.Spring ? "Spring • 16 canais" : "Locker • 25 portas", 22));
            var grid = new UniformGrid { Columns = kind == DispensingKind.Spring ? 4 : 5 };
            foreach (var target in targets) { var button = Ui.Button(target.Label, () => RunAsync([target])); button.HorizontalAlignment = HorizontalAlignment.Stretch; grid.Children.Add(button); }
            _commands.Children.Add(grid); _commands.Children.Add(Ui.Button(kind == DispensingKind.Spring ? "Testar todas as Springs" : "Testar todas as portas Locker", () => RunAsync(targets)));
        }
        _commands.IsEnabled = Ui.Model.Session?.Role == Role.Superuser && Ui.Model.Runtime.Serial is { IsVerifiedEmulator: true };
        body.Children.Add(_commands); body.Children.Add(_result);
        _cancel = Ui.Button("Cancelar próximos testes", () => { _stop?.Cancel(); _result.Text += "\nCancelamento solicitado. O pulso atual termina normalmente."; return Task.CompletedTask; });
        _cancel.IsEnabled = false; body.Children.Add(_cancel);
        body.Children.Add(Ui.Text("Uma falha interrompe o restante. Não há repetição automática. Aguarde o fim dos pulsos antes de iniciar outra operação. Posições sem cadastro de estoque também podem ser diagnosticadas no emulador.", 14));
        Content = body;
    }
    internal static EmulatorDiagnosticTarget[] Targets(DispensingKind kind) => Enumerable.Range(0, kind == DispensingKind.Spring ? 16 : 25).Select(address => new EmulatorDiagnosticTarget(kind, address)).ToArray();
    internal async Task<Result<EmulatorDiagnosticSnapshot>> RunAsync(IReadOnlyList<EmulatorDiagnosticTarget> targets)
    {
        if (!_current() || _stop is not null) return new(ResultCode.Busy, null);
        var model = Ui.Model; var generation = model.Generation; var run = ++_run;
        _stop = new CancellationTokenSource(); _commands.IsEnabled = false; _cancel.IsEnabled = true;
        _result.Text = "Teste em andamento • 0 de " + targets.Count;
        var completed = 0; var lines = new List<string>();
        try
        {
            var context = model.Context("Superuser requested verified emulator light diagnostic; targets=" + string.Join(",", targets.Select(target => target.Label)));
            var result = await model.Work(_ => model.Runtime.Market.DiagnoseEmulatorAsync(context, targets, pulse =>
            {
                Interlocked.Increment(ref completed); var line = pulse.Target.Label + ": " + (pulse.Delivery == IndicatorDelivery.Accepted ? "pulso aceito" : pulse.Delivery == IndicatorDelivery.RefusedBeforeSend ? "não enviado" : "sem confirmação • interrompido");
                lock (lines) lines.Add(line);
                Dispatcher.BeginInvoke(() => { if (_current() && generation == model.Generation && run == _run) _result.Text = "Teste em andamento • " + completed + " de " + targets.Count + "\n" + line; });
            }, _stop.Token));
            if (_current() && generation == model.Generation && run == _run)
            {
                var accepted = result.Value?.Pulses.Count(pulse => pulse.Delivery == IndicatorDelivery.Accepted) ?? 0;
                _result.Text = result.Value is { } snapshot ? (snapshot.Cancelled ? "Teste cancelado" : accepted == targets.Count ? "Teste concluído" : "Teste interrompido") + " • " + accepted + " de " + targets.Count + " pulsos aceitos. Nenhum saldo ou estoque alterado.\n" + string.Join(" • ", lines) : result.Code == ResultCode.Busy ? "Controlador ocupado ou com uma retirada pendente. Aguarde, confira as retiradas e atualize." : MarketplaceViewModel.Explain(result.Code);
                model.Status = _result.Text.Split('\n')[0];
                _finished?.Invoke(result.Value);
            }
            return result;
        }
        finally { _stop?.Dispose(); _stop = null; if (_current() && run == _run) { _commands.IsEnabled = model.Session?.Role == Role.Superuser && model.Runtime.Serial is { IsVerifiedEmulator: true }; _cancel.IsEnabled = false; } }
    }
    internal object Evidence() => new { Running = _stop is not null, Result = _result.Text, CommandsEnabled = _commands.IsEnabled };
    public void Dispose() { _run++; _stop?.Cancel(); }
}
