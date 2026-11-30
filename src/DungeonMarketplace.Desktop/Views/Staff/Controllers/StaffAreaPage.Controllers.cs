using System.Windows;
using System.Windows.Controls;
using DungeonMarketplace.Core;
using DungeonMarketplace.Integrations;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

public abstract partial class StaffAreaPage
{
    private ControllerConnectionEditor? _controllerSpring, _controllerLocker;
    private TextBlock? _controllerNotice;
    private Func<Task>? _saveControllerConfiguration;
    private Func<Task>? _probeControllerConnections;
    internal object? ControllerConfigurationEvidence() => Current && Area == "Configurar controladores"
        ? new { Spring = _controllerSpring?.Read(), Locker = _controllerLocker?.Read(), Notice = _controllerNotice?.Text, ApplyOnReopen = true, Active = Ui.Model.Runtime.ActiveControllerConnections, Readiness = Ui.Model.Runtime.BoardReadiness } : null;
    internal bool SetControllerConfigurationField(string target, string field, string value) => Current && Area == "Configurar controladores"
        && (target == "controller-spring" ? _controllerSpring : _controllerLocker)?.Set(field, value) == true;
    internal Task SaveControllerConfigurationForQualificationAsync() => Current && Area == "Configurar controladores"
        ? _saveControllerConfiguration?.Invoke() ?? Task.CompletedTask : Task.CompletedTask;
    internal Task ProbeControllerConnectionsForQualificationAsync() => Current && Area == "Configurar controladores"
        ? _probeControllerConnections?.Invoke() ?? Task.CompletedTask : Task.CompletedTask;

    private void RenderControllerConfiguration(ControllerConnectionSettings settings)
    {
        var form = new StackPanel { MaxWidth = 720, HorizontalAlignment = HorizontalAlignment.Stretch };
        form.Children.Add(Ui.Text("Escolha a conexão de cada controlador. As alterações serão aplicadas ao reabrir o Marketplace.", 16));
        var spring = new ControllerConnectionEditor("Spring • PCB-A", settings.Spring);
        var locker = new ControllerConnectionEditor("Locker • PCB-B", settings.Locker);
        _controllerSpring = spring; _controllerLocker = locker;
        form.Children.Add(Ui.Card(spring)); form.Children.Add(Ui.Card(locker));
        var notice = Ui.Text("", 15); _controllerNotice = notice; form.Children.Add(notice);
        _probeControllerConnections = async () =>
        {
            if (!Current || Ui.Model.Session is not { Role: >= Role.Operator } actor) return;
            if (new ControllerConnectionSettings(1, spring.Read(), locker.Read()) != Ui.Model.Runtime.ActiveControllerConnections)
            { notice.Text = "Há alterações na conexão. Salve e reabra o Marketplace para aplicá-las antes de testar."; return; }
            var authorization = await Ui.Model.Work(token => Ui.Model.Runtime.Market.AuthorizeControllerConfigurationAsync(actor.SessionId, token));
            if (authorization.Code != ResultCode.Succeeded) { if (Current) notice.Text = MarketplaceViewModel.Explain(authorization.Code); return; }
            var readiness = await Ui.Model.Work(token => Ui.Model.Runtime.RefreshHardwareAsync(token));
            if (Current) notice.Text = string.Join(" • ", readiness.Select(board => (board.BoardId == "PCB-A" ? "Spring: " : "Locker: ") + (board.Ready ? "conectado" : "sem conexão (" + board.SafeError + ")")));
        };
        form.Children.Add(ActionButton("Testar conexões", _probeControllerConnections));
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        actions.Children.Add(ActionButton("Cancelar", () => NavigationService.GoBackAsync()));
        _saveControllerConfiguration = async () =>
        {
            if (!Current || Ui.Model.Session?.Role < Role.Operator) return;
            var selected = new ControllerConnectionSettings(1, spring.Read(), locker.Read());
            foreach (var connection in new[] { selected.Spring, selected.Locker })
            {
                if (connection.ValidationError is not { } error) continue;
                var field = error switch
                {
                    "AddressRequired" when connection.Kind == ControllerConnectionKind.Serial => "informe a porta COM.",
                    "AddressRequired" when connection.Kind == ControllerConnectionKind.NamedPipe => "informe o nome do pipe.",
                    "AddressRequired" => "informe o servidor TCP.",
                    "SerialPortInvalid" => "informe uma porta COM válida, por exemplo COM6.",
                    "TcpPortInvalid" => "informe uma porta TCP entre 1 e 65535.",
                    "TcpHostInvalid" => "informe um endereço de servidor válido, sem protocolo ou porta.",
                    "PipeNameInvalid" => "use um nome de pipe com letras, números, ponto, hífen ou sublinhado.",
                    _ => "escolha um tipo de conexão válido."
                };
                notice.Text = (connection.BoardId == "PCB-A" ? "Spring: " : "Locker: ") + field; return;
            }
            if (string.Equals(selected.Spring.Endpoint, selected.Locker.Endpoint, StringComparison.OrdinalIgnoreCase))
            { notice.Text = "Spring e Locker precisam de portas ou nomes de pipe diferentes."; return; }
            var saved = await Ui.Model.Work(async token =>
            {
                if (!Current || Ui.Model.Session is not { Role: >= Role.Operator } actor) return ResultCode.Forbidden;
                var authorization = await Ui.Model.Runtime.Market.AuthorizeControllerConfigurationAsync(actor.SessionId, token);
                if (authorization.Code != ResultCode.Succeeded) return authorization.Code;
                token.ThrowIfCancellationRequested();
                await selected.SaveAsync(Ui.Model.Runtime.DirectoryPath, token); return ResultCode.Succeeded;
            });
            if (Current) notice.Text = saved == ResultCode.Succeeded
                ? "Configuração salva. Feche e reabra o Marketplace para aplicar. O emulador deve usar o mesmo tipo de conexão."
                : MarketplaceViewModel.Explain(saved);
        };
        actions.Children.Add(ActionButton("Salvar", _saveControllerConfiguration));
        form.Children.Add(actions); _body.Children.Add(form);
    }

    private sealed class ControllerConnectionEditor : StackPanel
    {
        private sealed record TransportChoice(ControllerConnectionKind Kind, string Label);
        private readonly string _board;
        private readonly ComboBox _kind;
        private readonly TextBox _serial, _host, _port, _pipe;

        internal ControllerConnectionEditor(string title, ControllerConnection connection)
        {
            _board = connection.BoardId;
            Children.Add(TerminalDesign.Heading(title, 23)); Children.Add(Ui.Text("Tipo de conexão", 14));
            var choices = new[] { new TransportChoice(ControllerConnectionKind.Tcp, "TCP"), new TransportChoice(ControllerConnectionKind.NamedPipe, "Named pipe"), new TransportChoice(ControllerConnectionKind.Serial, "Serial (COM)") };
            _kind = new ComboBox { ItemsSource = choices, DisplayMemberPath = "Label", SelectedItem = choices.Single(row => row.Kind == connection.Kind), MinHeight = 44, FontSize = 18, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 0, 0, 18) };
            Children.Add(_kind);
            var serialFields = new StackPanel(); var tcpFields = new StackPanel(); var pipeFields = new StackPanel();
            _serial = Ui.Field(serialFields, "Porta COM", connection.Kind == ControllerConnectionKind.Serial ? connection.Address : _board == "PCB-A" ? "COM6" : "COM3");
            serialFields.Children.Add(Ui.Text("115200 baud • 8N1", 14));
            _host = Ui.Field(tcpFields, "Servidor", connection.Kind == ControllerConnectionKind.Tcp ? connection.Address : "127.0.0.1");
            _port = Ui.Field(tcpFields, "Porta TCP", connection.Kind == ControllerConnectionKind.Tcp ? connection.Port.ToString() : _board == "PCB-A" ? "5001" : "5002");
            _pipe = Ui.Field(pipeFields, "Nome do pipe", connection.Kind == ControllerConnectionKind.NamedPipe ? connection.Address : _board == "PCB-A" ? "pcb-a" : "pcb-b");
            Children.Add(serialFields); Children.Add(tcpFields); Children.Add(pipeFields);
            _kind.SelectionChanged += (_, _) => UpdateVisibility(); UpdateVisibility();
            void UpdateVisibility()
            {
                serialFields.Visibility = Kind == ControllerConnectionKind.Serial ? Visibility.Visible : Visibility.Collapsed;
                tcpFields.Visibility = Kind == ControllerConnectionKind.Tcp ? Visibility.Visible : Visibility.Collapsed;
                pipeFields.Visibility = Kind == ControllerConnectionKind.NamedPipe ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private ControllerConnectionKind Kind => ((TransportChoice)_kind.SelectedItem).Kind;
        internal bool Set(string field, string value)
        {
            if (value.Length > 256) return false;
            if (field == "kind" && Enum.TryParse<ControllerConnectionKind>(value, out var kind) && Enum.IsDefined(kind))
            { _kind.SelectedItem = _kind.Items.Cast<TransportChoice>().Single(row => row.Kind == kind); return true; }
            var box = field switch { "serial" => _serial, "host" => _host, "port" => _port, "pipe" => _pipe, _ => null };
            if (box is null) return false;
            box.Text = value; return true;
        }
        internal ControllerConnection Read() => Kind switch
        {
            ControllerConnectionKind.Serial => new(_board, Kind, _serial.Text.Trim()),
            ControllerConnectionKind.NamedPipe => new(_board, Kind, _pipe.Text.Trim()),
            _ => new(_board, Kind, _host.Text.Trim(), int.TryParse(_port.Text, out var port) ? port : 0)
        };
    }
}
