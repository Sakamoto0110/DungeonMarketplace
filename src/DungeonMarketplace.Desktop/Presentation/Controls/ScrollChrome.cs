using System.Windows;
using System.Windows.Controls;
using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Threading;

namespace DungeonMarketplace.Desktop;

/// <summary>Hide scroll chrome while preserving the controls' scrolling ranges and input behavior.</summary>
internal static class ScrollChrome
{
    private static bool _registered;
    private static bool _scanQueued;
    private static bool _stopping;
    private static readonly List<WeakReference<ScrollViewer>> Watched = [];
    internal static int ActiveViewers { get; private set; }
    private static readonly DependencyProperty WatchingProperty = DependencyProperty.RegisterAttached("Watching", typeof(bool), typeof(ScrollChrome), new PropertyMetadata(false));
    private static readonly DependencyProperty HookedProperty = DependencyProperty.RegisterAttached("Hooked", typeof(bool), typeof(ScrollChrome), new PropertyMetadata(false));
    private static readonly DependencyPropertyDescriptor Vertical = DependencyPropertyDescriptor.FromProperty(ScrollViewer.VerticalScrollBarVisibilityProperty, typeof(ScrollViewer))!;
    private static readonly DependencyPropertyDescriptor Horizontal = DependencyPropertyDescriptor.FromProperty(ScrollViewer.HorizontalScrollBarVisibilityProperty, typeof(ScrollViewer))!;
    internal static void Initialize()
    {
        _stopping = false;
        if (_registered) return; _registered = true;
        // Native control templates can assign local Auto values that outrank implicit
        // styles. Apply the same policy when their generated viewers are loaded.
        EventManager.RegisterClassHandler(typeof(ScrollViewer), FrameworkElement.LoadedEvent, new RoutedEventHandler((sender, _) => Watch((ScrollViewer)sender)), true);
        EventManager.RegisterClassHandler(typeof(ScrollViewer), FrameworkElement.UnloadedEvent, new RoutedEventHandler((sender, _) => Unwatch((ScrollViewer)sender)), true);
    }
    private static void Watch(ScrollViewer viewer)
    {
        if (_stopping) return;
        Hook(viewer);
        if (!(bool)viewer.GetValue(WatchingProperty))
        {
            viewer.SetValue(WatchingProperty, true);
            ActiveViewers++;
            Watched.Add(new WeakReference<ScrollViewer>(viewer));
            Vertical.AddValueChanged(viewer, Changed); Horizontal.AddValueChanged(viewer, Changed);
        }
        Apply(viewer);
    }
    private static void Hook(ScrollViewer viewer)
    {
        if ((bool)viewer.GetValue(HookedProperty)) return;
        viewer.SetValue(HookedProperty, true);
        // Generated template children can inherit IsLoaded without our class hook
        // enrolling them. Instance handlers also guarantee unload cleanup/reentry.
        viewer.Loaded += Loaded; viewer.Unloaded += Unloaded;
    }
    private static void Loaded(object sender, RoutedEventArgs args) => Watch((ScrollViewer)sender);
    private static void Unloaded(object sender, RoutedEventArgs args) => Unwatch((ScrollViewer)sender);
    internal static void ObservePresentationTrees(FrameworkElement owner)
    {
        if (_stopping || _scanQueued || owner.Dispatcher.HasShutdownStarted) return; _scanQueued = true;
        owner.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            _scanQueued = false;
            if (_stopping || owner.Dispatcher.HasShutdownStarted) return;
            foreach (var reference in Watched.ToArray())
                if (reference.TryGetTarget(out var viewer) && (!viewer.IsLoaded || PresentationSource.FromVisual(viewer) is null)) Unwatch(viewer);
            foreach (var source in PresentationSource.CurrentSources.Cast<PresentationSource>().ToArray())
                if (source.RootVisual is DependencyObject root) Visit(root);
        }));
        static void Visit(DependencyObject node)
        {
            if (node is ScrollViewer viewer) { Hook(viewer); if (viewer.IsLoaded) Watch(viewer); }
            for (var index = 0; index < VisualTreeHelper.GetChildrenCount(node); index++) Visit(VisualTreeHelper.GetChild(node, index));
        }
    }
    private static void Unwatch(ScrollViewer viewer)
    {
        if (!(bool)viewer.GetValue(WatchingProperty)) return;
        Vertical.RemoveValueChanged(viewer, Changed); Horizontal.RemoveValueChanged(viewer, Changed);
        viewer.SetValue(WatchingProperty, false);
        ActiveViewers--;
        Watched.RemoveAll(reference => !reference.TryGetTarget(out var target) || ReferenceEquals(target, viewer));
    }
    internal static void Shutdown()
    {
        _stopping = true;
        foreach (var reference in Watched.ToArray()) if (reference.TryGetTarget(out var viewer)) Unwatch(viewer);
        Watched.Clear();
    }
    private static void Changed(object? sender, EventArgs args) { if (sender is ScrollViewer viewer) Apply(viewer); }
    internal static object Describe(ScrollViewer viewer) => new
    {
        Watching = (bool)viewer.GetValue(WatchingProperty), ActiveViewers,
        VerticalBound = System.Windows.Data.BindingOperations.IsDataBound(viewer, ScrollViewer.VerticalScrollBarVisibilityProperty),
        HorizontalBound = System.Windows.Data.BindingOperations.IsDataBound(viewer, ScrollViewer.HorizontalScrollBarVisibilityProperty),
        VerticalSource = DependencyPropertyHelper.GetValueSource(viewer, ScrollViewer.VerticalScrollBarVisibilityProperty).BaseValueSource.ToString(),
        HorizontalSource = DependencyPropertyHelper.GetValueSource(viewer, ScrollViewer.HorizontalScrollBarVisibilityProperty).BaseValueSource.ToString(),
        VerticalLocalType = viewer.ReadLocalValue(ScrollViewer.VerticalScrollBarVisibilityProperty)?.GetType().Name,
        HorizontalLocalType = viewer.ReadLocalValue(ScrollViewer.HorizontalScrollBarVisibilityProperty)?.GetType().Name
    };
    private static void Apply(ScrollViewer viewer)
    {
        if (viewer.VerticalScrollBarVisibility is ScrollBarVisibility.Auto or ScrollBarVisibility.Visible)
            viewer.SetCurrentValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        if (viewer.HorizontalScrollBarVisibility is ScrollBarVisibility.Auto or ScrollBarVisibility.Visible)
            viewer.SetCurrentValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
    }
}
