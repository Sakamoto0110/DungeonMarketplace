using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace DungeonMarketplace.Desktop;

internal static class InteractionDesign
{
    internal static bool AnimationsEnabled => SystemParameters.ClientAreaAnimation;
    internal static void Reveal(FrameworkElement element)
    {
        if (!AnimationsEnabled) { element.Opacity = 1; return; }
        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }
}

internal sealed class SmoothScrollViewer : ScrollViewer
{
    internal event Action<int>? NativeWheelObserved;
    internal event Action<string>? NativeTouchObserved;
    private double _target;
    private bool _animating;
    private bool _rebasing;
    private long _animationGeneration;
    private static readonly DependencyProperty AnimatedOffsetProperty = DependencyProperty.Register("AnimatedOffset", typeof(double), typeof(SmoothScrollViewer), new PropertyMetadata(0d, (owner, args) => { var viewer = (SmoothScrollViewer)owner; if (!viewer._rebasing) viewer.ScrollToVerticalOffset((double)args.NewValue); }));
    internal SmoothScrollViewer()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        PanningMode = PanningMode.VerticalFirst; PanningDeceleration = 0.002; CanContentScroll = false;
        HorizontalContentAlignment = HorizontalAlignment.Stretch; VerticalContentAlignment = VerticalAlignment.Center;
    }
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        // Preview input reaches the page before its nested lists. Let the nearest
        // scrollable child consume the wheel, and chain to the page at its edges.
        for (var node = e.OriginalSource as DependencyObject; node is not null && !ReferenceEquals(node, this); node = ParentOf(node))
            if (node is ScrollViewer child && child.ScrollableHeight > 0
                && (e.Delta > 0 ? child.VerticalOffset > 0 : child.VerticalOffset < child.ScrollableHeight))
                return;
        NativeWheelObserved?.Invoke(e.Delta);
        if (!InteractionDesign.AnimationsEnabled || ScrollableHeight <= 0) { CancelWheelAnimation(); base.OnPreviewMouseWheel(e); return; }
        if (!_animating) _target = VerticalOffset;
        _target = Math.Clamp(_target - e.Delta * 0.85, 0, ScrollableHeight);
        var generation = ++_animationGeneration; var destination = _target; _animating = true;
        var animation = new DoubleAnimation(VerticalOffset, _target, TimeSpan.FromMilliseconds(150)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        animation.Completed += (_, _) => { if (generation == _animationGeneration) CancelWheelAnimation(destination); };
        BeginAnimation(AnimatedOffsetProperty, animation);
        e.Handled = true;
    }
    private static DependencyObject? ParentOf(DependencyObject node) => node is Visual or System.Windows.Media.Media3D.Visual3D
        ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
    private void CancelWheelAnimation(double? completedTarget = null)
    {
        _animationGeneration++;
        var offset = completedTarget ?? (_animating ? (double)GetValue(AnimatedOffsetProperty) : VerticalOffset);
        _rebasing = true;
        try { BeginAnimation(AnimatedOffsetProperty, null); SetValue(AnimatedOffsetProperty, offset); }
        finally { _rebasing = false; }
        _target = offset; _animating = false; ScrollToVerticalOffset(offset);
    }
    internal object WheelEvidence() => new { Animating = _animating, Target = _target, HasAnimatedProperties, Offset = VerticalOffset, AnimationsEnabled = InteractionDesign.AnimationsEnabled };
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e) { CancelWheelAnimation(); base.OnPreviewMouseDown(e); }
    protected override void OnPreviewTouchDown(TouchEventArgs e) { NativeTouchObserved?.Invoke("NativeTouchDownRoutedEvent"); CancelWheelAnimation(); base.OnPreviewTouchDown(e); }
    protected override void OnPreviewKeyDown(KeyEventArgs e) { CancelWheelAnimation(); base.OnPreviewKeyDown(e); }
}
