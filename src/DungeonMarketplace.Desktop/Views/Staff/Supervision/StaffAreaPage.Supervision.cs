using System.Windows;
using System.Windows.Controls;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

public abstract partial class StaffAreaPage
{
    private readonly List<Button> _supervisionButtons = [];
    internal object? SupervisionEvidence() => Current && Area == "Supervisão" ? _supervisionButtons.Select(button => new
    {
        Label = (button.Content as TextBlock)?.Text, Width = button.ActualWidth, Height = button.ActualHeight,
        Horizontal = button.HorizontalContentAlignment.ToString(), Vertical = button.VerticalContentAlignment.ToString(),
        TextCentered = (button.Content as TextBlock)?.TextAlignment == TextAlignment.Center,
        TextHeight = (button.Content as TextBlock)?.DesiredSize.Height, button.IsEnabled, button.IsVisible
    }).ToArray() : null;

    private void RenderSupervision()
    {
        var model = Ui.Model; var session = model.Session!; _supervisionButtons.Clear();
        var actions = new StackPanel { MaxWidth = 720, HorizontalAlignment = HorizontalAlignment.Stretch };
        var supervisor = Ui.Text("Consulte o estado do processo.", 15); actions.Children.Add(supervisor);
        Add("Verificar supervisão", async () => { var result = await ReadSupervisorAsync(); if (Current) supervisor.Text = result.Available ? "Supervisor ativo • processo " + result.HostPid + " • terminal " + result.ChildPid + " • reinícios " + result.RestartCount : "Supervisão indisponível. Feche e reabra o terminal pela rota preparada."; });
        actions.Children.Add(Ui.Text(model.Runtime.HardwareStatus, 15));
        Add("Verificar conexão dos controladores", async () => { var readiness = await model.Work(token => model.Runtime.RefreshHardwareAsync(token)); if (Current) { model.Status = readiness.Count == 2 && readiness.All(board => board.Ready) ? "Controladores prontos para retiradas." : "Controlador indisponível. Verifique a conexão e tente novamente."; await RefreshAsync(); } });
        Add("Abrir posição selecionada no Estoque", () => SelectSectionAsync("Estoque"));
        if (session.Role >= Role.Administrator) Add("Histórico", () => SelectSectionAsync("Histórico"));
        if (session.Role == Role.Superuser)
        {
            Add("Testes do emulador", () => SelectSectionAsync("Testes do emulador"));
            Add("Manutenção de Springs", () => SelectSectionAsync("Manutenção de Springs"));
            Add("Manutenção de Lockers", () => SelectSectionAsync("Manutenção de Lockers"));
            actions.Children.Add(Ui.Text("Testes do emulador acendem indicadores. A manutenção física pode acionar motores ou fechaduras.", 14));
            if (model.Runtime.DevelopmentToolsEnabled) Add("Qualificação • ambiente sintético", () => SelectSectionAsync("Qualificação"));
        }
        actions.SizeChanged += (_, _) => FitActions(); actions.Loaded += (_, _) => FitActions(); _body.Children.Add(actions);
        void Add(string title, Func<Task> action)
        {
            var button = ActionButton(title, action); button.Content = new TextBlock { Text = title, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            button.HorizontalAlignment = HorizontalAlignment.Stretch; button.HorizontalContentAlignment = HorizontalAlignment.Center; button.VerticalContentAlignment = VerticalAlignment.Center;
            button.Padding = new Thickness(18, 12, 18, 12); button.Height = 64; button.MinHeight = 64; _supervisionButtons.Add(button); actions.Children.Add(button);
        }
        void FitActions()
        {
            if (!Current || actions.ActualWidth <= 0) return;
            var width = Math.Max(80, actions.ActualWidth - 12 - 36); var height = 64d;
            foreach (var button in _supervisionButtons) if (button.Content is TextBlock text) { text.MaxWidth = width; text.Measure(new Size(width, double.PositiveInfinity)); height = Math.Max(height, Math.Ceiling(text.DesiredSize.Height) + 26); }
            foreach (var button in _supervisionButtons) if (Math.Abs(button.Height - height) > .5) button.Height = height;
        }
    }
}
