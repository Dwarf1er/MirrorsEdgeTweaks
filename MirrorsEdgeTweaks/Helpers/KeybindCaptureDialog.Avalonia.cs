using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace MirrorsEdgeTweaks.Helpers
{
    public class KeybindCaptureDialog : DialogContent
    {
        private readonly Dictionary<string, string> _ue3KeyMap;

        public KeybindCaptureDialog(Dictionary<string, string> ue3KeyMap)
        {
            _ue3KeyMap = ue3KeyMap;
            Focusable = true;

            var buttonPanel = CreateButtonPanel();
            buttonPanel.Children.Add(CreateButton("Clear", ""));
            buttonPanel.Children.Add(CreateButton("Cancel", null, outlined: true));

            var stack = new StackPanel();
            stack.Children.Add(CreateTitle("Set Keybind"));
            stack.Children.Add(CreateMessage(
                "Press any key, mouse button, or scroll wheel.\n\nPress Escape to cancel.\n\nPress Backspace or Delete to clear the binding."));
            stack.Children.Add(buttonPanel);

            Content = CreateCard(stack);

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        // The handlers tunnel from the window, so input anywhere is captured while the dialog is open,
        // including clicks on the overlay outside the card.
        private TopLevel? _topLevel;

        private void OnLoaded(object? sender, RoutedEventArgs e)
        {
            _topLevel = TopLevel.GetTopLevel(this);
            if (_topLevel != null)
            {
                _topLevel.AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
                _topLevel.AddHandler(PointerPressedEvent, OnPreviewPointerPressed, RoutingStrategies.Tunnel);
                _topLevel.AddHandler(PointerWheelChangedEvent, OnPreviewPointerWheelChanged, RoutingStrategies.Tunnel);
            }
            Dispatcher.UIThread.Post(() => Focus(), DispatcherPriority.Input);
        }

        private void OnUnloaded(object? sender, RoutedEventArgs e)
        {
            if (_topLevel == null)
                return;

            _topLevel.RemoveHandler(KeyDownEvent, OnPreviewKeyDown);
            _topLevel.RemoveHandler(PointerPressedEvent, OnPreviewPointerPressed);
            _topLevel.RemoveHandler(PointerWheelChangedEvent, OnPreviewPointerWheelChanged);
            _topLevel = null;
        }

        private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
        {
            e.Handled = true;

            var key = e.Key;

            if (key == Key.Escape)
            {
                Close(null);
                return;
            }

            if (key == Key.Back || key == Key.Delete)
            {
                Close("");
                return;
            }

            if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
                or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
            {
                return;
            }

            // Upstream's Ue3KeyMap uses WPF's key names, which Avalonia's match except for Caps Lock, which WPF names Capital.
            string keyString = key == Key.CapsLock ? "Capital" : key.ToString();
            string ue3Key;

            if (_ue3KeyMap.TryGetValue(keyString, out ue3Key!))
            {
            }
            else if (keyString.Length == 1 && char.IsLetter(keyString[0]))
            {
                ue3Key = keyString.ToUpperInvariant();
            }
            else
            {
                return;
            }

            Close(ue3Key);
        }

        private void OnPreviewPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (IsWithinButton(e.Source as Visual))
                return;

            e.Handled = true;

            string? ue3Key = e.GetCurrentPoint(this).Properties.PointerUpdateKind switch
            {
                PointerUpdateKind.LeftButtonPressed => "LeftMouseButton",
                PointerUpdateKind.RightButtonPressed => "RightMouseButton",
                PointerUpdateKind.MiddleButtonPressed => "MiddleMouseButton",
                PointerUpdateKind.XButton1Pressed => "ThumbMouseButton",
                PointerUpdateKind.XButton2Pressed => "ThumbMouseButton2",
                _ => null
            };

            if (ue3Key != null)
                Close(ue3Key);
        }

        private void OnPreviewPointerWheelChanged(object? sender, PointerWheelEventArgs e)
        {
            e.Handled = true;
            Close(e.Delta.Y > 0 ? "MouseScrollUp" : "MouseScrollDown");
        }

        private static bool IsWithinButton(Visual? source)
        {
            for (var current = source; current != null; current = current.GetVisualParent())
            {
                if (current is Button)
                    return true;
            }
            return false;
        }
    }
}
