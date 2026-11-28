using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DungeonMarketplace.Core;
using NekoLib.Navigation;
using NekoLib.Navigation.Contracts.Pages;
using NekoLib.Navigation.Metadata;

namespace DungeonMarketplace.Desktop;

public partial class MainWindow
{
    private readonly Canvas _systemMenuLayer = new() { Background = Brushes.Transparent, Visibility = Visibility.Collapsed };
    private readonly Border _systemMenuCard = new();
    private readonly List<Button> _systemMenuItems = [];
    private Guid? _systemMenuSession;
    private StaffWorkspace? _systemMenuWorkspace;
    private long _systemMenuGeneration;
    private long _systemMenuEpoch;
    internal bool SystemMenuOpen => _systemMenuLayer.Visibility == Visibility.Visible;

    private void InitializeSystemMenu()
    {
        // Keep the dropdown in the observed shell tree: no second native window or
        // interaction observer is needed for keyboard, pointer and touch input.
        Grid.SetRowSpan(_systemMenuLayer, 5); Panel.SetZIndex(_systemMenuLayer, 15);
        ShellRoot.Children.Add(_systemMenuLayer);
        _systemMenuCard.Background = TerminalDesign.Brush("#301D0D");
        _systemMenuCard.BorderBrush = TerminalDesign.Brush("#AB7A2B"); _systemMenuCard.BorderThickness = new Thickness(1);
        _systemMenuCard.CornerRadius = new CornerRadius(7); _systemMenuCard.Padding = new Thickness(7);
        _systemMenuLayer.Children.Add(_systemMenuCard);
        KeyboardNavigation.SetTabNavigation(_systemMenuCard, KeyboardNavigationMode.Cycle);
        _systemMenuLayer.PreviewMouseDown += (_, args) =>
        { if (ReferenceEquals(args.OriginalSource, _systemMenuLayer)) { CloseSystemMenu(); args.Handled = true; } };
        _systemMenuLayer.PreviewTouchDown += (_, args) =>
        { if (ReferenceEquals(args.OriginalSource, _systemMenuLayer)) { CloseSystemMenu(); args.Handled = true; } };
        ShellRoot.PreviewKeyDown += SystemMenuKeyDown;
        Deactivated += (_, _) => CloseSystemMenu(false);
    }

    internal void ToggleSystemMenu()
    { if (SystemMenuOpen) CloseSystemMenu(); else OpenSystemMenu(); }

    internal void OpenSystemMenu(bool rememberPublicPage = true)
    {
        var model = ((App)Application.Current).Model;
        if (model?.Session is not { Role: >= Role.Operator } session || IsChromeBlocked || !StaffButton.IsEnabled) return;
        _systemMenuSession = session.SessionId; _systemMenuWorkspace = model.StaffWorkspace; _systemMenuGeneration = model.Generation;
        var epoch = ++_systemMenuEpoch;
        _systemMenuItems.Clear();
        var body = new StackPanel();
        var currentArea = (NavigationService.Current as StaffAreaPage)?.SystemMenuArea;
        body.Children.Add(new TextBlock { Text = "SISTEMA", FontSize = 11, Foreground = TerminalDesign.Brush("#E9AC41"), Margin = new Thickness(12, 5, 12, 8) });
        foreach (var area in StaffNavigation.Destinations(session.Role))
        {
            var button = MenuButton(area, async () =>
            {
                if (!CurrentSystemMenu() || epoch != _systemMenuEpoch) return;
                CloseSystemMenu(false); await model.Run(() => StaffNavigation.OpenAsync(area));
            });
            button.Tag = area;
            if (area == currentArea)
            {
                button.Background = TerminalDesign.Brush("#4B3219"); button.BorderBrush = TerminalDesign.Brush("#EDAF3C");
                button.BorderThickness = new Thickness(1); button.FontWeight = FontWeights.SemiBold;
                System.Windows.Automation.AutomationProperties.SetItemStatus(button, "Página atual");
            }
            body.Children.Add(button);
        }
        _systemMenuCard.Child = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, PanningMode = PanningMode.VerticalOnly, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        _systemMenuLayer.Visibility = Visibility.Visible; PositionSystemMenu();
        Dispatcher.BeginInvoke(() => { if (CurrentSystemMenu()) (_systemMenuItems.FirstOrDefault(button => Equals(button.Tag, currentArea)) ?? _systemMenuItems.FirstOrDefault())?.Focus(); });
    }

    private Button MenuButton(string title, Func<Task> action)
    {
        var button = new Button
        {
            Content = title, MinHeight = 44, Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(0), FontSize = 15,
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left,
            Background = Brushes.Transparent, Foreground = TerminalDesign.Brush("#F6E4C3"), BorderThickness = new Thickness(0)
        };
        button.Click += async (_, _) => await action(); _systemMenuItems.Add(button); return button;
    }

    private bool CurrentSystemMenu()
    {
        var model = ((App)Application.Current).Model;
        return SystemMenuOpen && model?.Session?.SessionId == _systemMenuSession && model?.Session?.Role >= Role.Operator
            && model.Generation == _systemMenuGeneration && ReferenceEquals(model.StaffWorkspace, _systemMenuWorkspace) && !IsChromeBlocked;
    }

    internal void CloseSystemMenu(bool restoreFocus = true)
    {
        if (!SystemMenuOpen) return;
        ++_systemMenuEpoch; _systemMenuLayer.Visibility = Visibility.Collapsed; _systemMenuCard.Child = null; _systemMenuItems.Clear();
        if (restoreFocus && IsActive && !IsChromeBlocked && StaffButton.IsEnabled) StaffButton.Focus();
    }

    private void PositionSystemMenu()
    {
        if (!SystemMenuOpen || ShellRoot.ActualWidth <= 0 || StaffButton.ActualHeight <= 0) return;
        var anchor = StaffButton.TransformToAncestor(ShellRoot).Transform(new Point());
        var width = Math.Min(292, Math.Max(160, ShellRoot.ActualWidth - 24));
        _systemMenuCard.Width = width; _systemMenuCard.MaxHeight = Math.Max(44, anchor.Y - 20);
        _systemMenuCard.Measure(new Size(width, _systemMenuCard.MaxHeight));
        Canvas.SetLeft(_systemMenuCard, Math.Clamp(anchor.X + StaffButton.ActualWidth - width, 12, Math.Max(12, ShellRoot.ActualWidth - width - 12)));
        Canvas.SetTop(_systemMenuCard, Math.Max(12, anchor.Y - _systemMenuCard.DesiredSize.Height - 7));
    }

    private void SystemMenuKeyDown(object sender, KeyEventArgs args)
    {
        if (!SystemMenuOpen) return;
        if (args.Key == Key.Escape) { CloseSystemMenu(); args.Handled = true; return; }
        if (args.Key is not (Key.Up or Key.Down or Key.Home or Key.End)) return;
        if (_systemMenuItems.Count == 0) return;
        var index = _systemMenuItems.FindIndex(button => button.IsKeyboardFocusWithin);
        var next = args.Key switch { Key.Home => 0, Key.End => _systemMenuItems.Count - 1, Key.Up => (index - 1 + _systemMenuItems.Count) % _systemMenuItems.Count, _ => (index + 1) % _systemMenuItems.Count };
        _systemMenuItems[next].Focus(); args.Handled = true;
    }

    internal object SystemMenuEvidence() => new
    {
        Open = SystemMenuOpen, FooterVisible = StaffButton.IsVisible, FooterEnabled = StaffButton.IsEnabled,
        ReturnPage = NavigationService.History.HistoryBack.FirstOrDefault()?.PageType.Name, Items = _systemMenuItems.Select(button => button.Content?.ToString()).ToArray(),
        Left = double.IsNaN(Canvas.GetLeft(_systemMenuCard)) ? (double?)null : Canvas.GetLeft(_systemMenuCard), Top = double.IsNaN(Canvas.GetTop(_systemMenuCard)) ? (double?)null : Canvas.GetTop(_systemMenuCard), Width = _systemMenuCard.ActualWidth, Height = _systemMenuCard.ActualHeight,
        Anchor = StaffButton.TransformToAncestor(ShellRoot).Transform(new Point()), AnchorWidth = StaffButton.ActualWidth,
        CurrentPage = NavigationService.Current?.GetType().Name, InObservedShell = ReferenceEquals(_systemMenuLayer.Parent, ShellRoot),
        HighlightedArea = _systemMenuItems.FirstOrDefault(button => button.BorderThickness.Left > 0)?.Tag
    };
}
