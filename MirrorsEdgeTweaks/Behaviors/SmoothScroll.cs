using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace MirrorsEdgeTweaks.Behaviors
{
    // Eases a ScrollViewer towards each mouse wheel step instead of jumping,
    // and reports whether content is hidden above or below, so the view can fade those edges.
    public static class SmoothScroll
    {
        // One wheel notch scrolls 60 pixels, as upstream's WPF behaviour does with its 120-unit notches.
        private const double PixelsPerWheelUnit = 60;
        private const double LerpPerFrame = 0.18;
        private const double ReferenceFps = 60.0;

        public static readonly AttachedProperty<bool> IsEnabledProperty =
            AvaloniaProperty.RegisterAttached<ScrollViewer, bool>("IsEnabled", typeof(SmoothScroll));

        public static readonly AttachedProperty<bool> FadeEdgesProperty =
            AvaloniaProperty.RegisterAttached<ScrollViewer, bool>("FadeEdges", typeof(SmoothScroll));

        public static readonly AttachedProperty<bool> ShowTopFadeProperty =
            AvaloniaProperty.RegisterAttached<ScrollViewer, bool>("ShowTopFade", typeof(SmoothScroll));

        public static readonly AttachedProperty<bool> ShowBottomFadeProperty =
            AvaloniaProperty.RegisterAttached<ScrollViewer, bool>("ShowBottomFade", typeof(SmoothScroll));

        private sealed class State
        {
            public double Target;
            public bool IsAnimating;
            public TimeSpan? LastFrame;
        }

        private static readonly AttachedProperty<State?> StateProperty =
            AvaloniaProperty.RegisterAttached<ScrollViewer, State?>("State", typeof(SmoothScroll));

        static SmoothScroll()
        {
            IsEnabledProperty.Changed.AddClassHandler<ScrollViewer>(OnIsEnabledChanged);
            FadeEdgesProperty.Changed.AddClassHandler<ScrollViewer>(OnFadeEdgesChanged);
        }

        public static bool GetIsEnabled(ScrollViewer element) => element.GetValue(IsEnabledProperty);
        public static void SetIsEnabled(ScrollViewer element, bool value) => element.SetValue(IsEnabledProperty, value);
        public static bool GetFadeEdges(ScrollViewer element) => element.GetValue(FadeEdgesProperty);
        public static void SetFadeEdges(ScrollViewer element, bool value) => element.SetValue(FadeEdgesProperty, value);
        public static bool GetShowTopFade(ScrollViewer element) => element.GetValue(ShowTopFadeProperty);
        public static void SetShowTopFade(ScrollViewer element, bool value) => element.SetValue(ShowTopFadeProperty, value);
        public static bool GetShowBottomFade(ScrollViewer element) => element.GetValue(ShowBottomFadeProperty);
        public static void SetShowBottomFade(ScrollViewer element, bool value) => element.SetValue(ShowBottomFadeProperty, value);

        private static void OnIsEnabledChanged(ScrollViewer scrollViewer, AvaloniaPropertyChangedEventArgs e)
        {
            scrollViewer.RemoveHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged);
            scrollViewer.ScrollChanged -= OnScrollChangedForSmoothScroll;
            scrollViewer.SetValue(StateProperty, null);

            if (e.NewValue is true)
            {
                // Tunnelling sees the wheel before the ScrollViewer's own handler scrolls a whole step.
                scrollViewer.AddHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged, RoutingStrategies.Tunnel);
                scrollViewer.ScrollChanged += OnScrollChangedForSmoothScroll;
            }
        }

        private static void OnFadeEdgesChanged(ScrollViewer scrollViewer, AvaloniaPropertyChangedEventArgs e)
        {
            scrollViewer.ScrollChanged -= OnScrollChangedForFade;
            scrollViewer.SizeChanged -= OnSizeChangedForFade;

            if (e.NewValue is true)
            {
                scrollViewer.ScrollChanged += OnScrollChangedForFade;
                scrollViewer.SizeChanged += OnSizeChangedForFade;
                UpdateFade(scrollViewer);
            }
            else
            {
                SetShowTopFade(scrollViewer, false);
                SetShowBottomFade(scrollViewer, false);
            }
        }

        private static void OnScrollChangedForFade(object? sender, ScrollChangedEventArgs e)
        {
            if (sender is ScrollViewer scrollViewer)
                UpdateFade(scrollViewer);
        }

        private static void OnSizeChangedForFade(object? sender, SizeChangedEventArgs e)
        {
            if (sender is ScrollViewer scrollViewer)
                UpdateFade(scrollViewer);
        }

        private static double ScrollableHeight(ScrollViewer scrollViewer) =>
            Math.Max(0, scrollViewer.Extent.Height - scrollViewer.Viewport.Height);

        private static void UpdateFade(ScrollViewer scrollViewer)
        {
            double scrollable = ScrollableHeight(scrollViewer);
            if (scrollable <= 0)
            {
                SetShowTopFade(scrollViewer, false);
                SetShowBottomFade(scrollViewer, false);
                return;
            }

            SetShowTopFade(scrollViewer, scrollViewer.Offset.Y > 0.1);
            SetShowBottomFade(scrollViewer, scrollViewer.Offset.Y < scrollable - 0.1);
        }

        // Scrolling by other means, such as dragging the scroll bar, moves the target with it.
        private static void OnScrollChangedForSmoothScroll(object? sender, ScrollChangedEventArgs e)
        {
            if (sender is ScrollViewer scrollViewer && scrollViewer.GetValue(StateProperty) is { IsAnimating: false } state)
                state.Target = scrollViewer.Offset.Y;
        }

        private static void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
        {
            if (sender is not ScrollViewer scrollViewer || e.Delta.Y == 0 || ShouldIgnoreWheel(e.Source as Visual, scrollViewer))
                return;

            State state = scrollViewer.GetValue(StateProperty) ?? new State { Target = scrollViewer.Offset.Y };
            scrollViewer.SetValue(StateProperty, state);

            state.Target = Math.Clamp(state.Target - e.Delta.Y * PixelsPerWheelUnit, 0, ScrollableHeight(scrollViewer));
            e.Handled = true;

            if (!state.IsAnimating)
            {
                state.IsAnimating = true;
                state.LastFrame = null;
                RequestFrame(scrollViewer, state);
            }
        }

        private static void RequestFrame(ScrollViewer scrollViewer, State state)
        {
            if (TopLevel.GetTopLevel(scrollViewer) is not { } topLevel)
            {
                state.IsAnimating = false;
                return;
            }

            topLevel.RequestAnimationFrame(time => OnFrame(scrollViewer, state, time));
        }

        private static void OnFrame(ScrollViewer scrollViewer, State state, TimeSpan time)
        {
            if (scrollViewer.GetValue(StateProperty) != state)
            {
                state.IsAnimating = false;
                return;
            }

            double deltaSeconds = state.LastFrame is { } last ? Math.Min((time - last).TotalSeconds, 0.1) : 1.0 / ReferenceFps;
            state.LastFrame = time;

            double current = scrollViewer.Offset.Y;
            double difference = state.Target - current;
            if (Math.Abs(difference) < 0.5)
            {
                scrollViewer.Offset = scrollViewer.Offset.WithY(state.Target);
                state.IsAnimating = false;
                return;
            }

            // The same easing at any frame rate as at 60 frames per second.
            double factor = 1.0 - Math.Pow(1.0 - LerpPerFrame, deltaSeconds * ReferenceFps);
            scrollViewer.Offset = scrollViewer.Offset.WithY(current + difference * factor);
            RequestFrame(scrollViewer, state);
        }

        // A nested scrollable area, other than a text box, scrolls itself.
        private static bool ShouldIgnoreWheel(Visual? source, ScrollViewer mainScrollViewer)
        {
            for (Visual? current = source; current != null && current != mainScrollViewer; current = current.GetVisualParent())
            {
                if (current is ScrollViewer nested && ScrollableHeight(nested) > 0 && nested.TemplatedParent is not TextBox)
                    return true;
            }
            return false;
        }
    }
}
