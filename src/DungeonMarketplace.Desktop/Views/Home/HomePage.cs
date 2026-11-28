using NekoLib.Navigation.Metadata.Attributes;
using NekoLib.Navigation.Metadata;
using System.Windows;
using System.Windows.Controls;
using NekoLib.Navigation.Wpf.Hosting;

namespace DungeonMarketplace.Desktop;

[PageReuse(PageReusePolicy.StrongSingleton)]
public sealed class HomePage : PageView
{
    public HomePage()
    {
        var body = new StackPanel { Margin = new Thickness(28, 30, 28, 28), MaxWidth = 1120, HorizontalAlignment = HorizontalAlignment.Stretch };
        body.Children.Add(TerminalDesign.Text("BEM-VINDO AO POSTO DA GUILDA", 12, "#EBAE3D", true));
        var hero = TerminalDesign.Heading("Toda jornada\ncomeça com uma\nescolha.", 38); hero.Margin = new Thickness(0, 12, 0, 20); body.Children.Add(hero);
        body.Children.Add(TerminalDesign.Text("Suprimentos para seguir. Exemplares para descobrir.", 16, "#E7C78E"));
        body.Children.Add(Card("♧", "SPRING", "Abasteça a mochila.", "Poções, munição e provisões nos canais disponíveis.", () => Ui.Model.NavigateAsync<SpringPage>()));
        body.Children.Add(Card("▦", "LOCKER", "Escolha seu exemplar.", "Criaturas e equipamentos com identidade própria.", () => Ui.Model.NavigateAsync<LockerPage>()));
        var closing = TerminalDesign.Heading("Uma loja. Duas formas de encontrar\no que acompanha você.", 22); closing.TextAlignment = TextAlignment.Center; closing.Margin = new Thickness(0, 28, 0, 0); closing.Foreground = TerminalDesign.Brush("#E4BE7C"); body.Children.Add(closing);
        Content = new SmoothScrollViewer { Content = body, VerticalContentAlignment = VerticalAlignment.Top };
    }
    private static Button Card(string icon, string mode, string title, string description, Func<Task> action)
    {
        var content = new Grid(); content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54) }); content.ColumnDefinitions.Add(new ColumnDefinition());
        var mark = TerminalDesign.Text(icon, 25, "#E5AF48"); mark.VerticalAlignment = VerticalAlignment.Center; content.Children.Add(mark);
        var text = new StackPanel(); text.Children.Add(TerminalDesign.Text(mode, 12, "#F0B13A", true)); var heading = TerminalDesign.Heading(title, 26); heading.Margin = new Thickness(0, 6, 0, 8); text.Children.Add(heading); text.Children.Add(TerminalDesign.Text(description, 15, "#E2C28E")); Grid.SetColumn(text, 1); content.Children.Add(text);
        var button = TerminalDesign.Button("", action); button.Content = content; button.HorizontalContentAlignment = HorizontalAlignment.Stretch; button.Padding = new Thickness(24); button.Margin = new Thickness(0, 28, 0, 0); button.MinHeight = 156; return button;
    }
}
