using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using DialogHostAvalonia;

namespace MirrorsEdgeTweaks.Helpers
{
    // Shared card layout for the dialogs shown in the RootDialog DialogHost.
    public abstract class DialogContent : UserControl
    {
        public const string RootDialogIdentifier = "RootDialog";

        protected static Border CreateCard(Control child) => new()
        {
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Background = Brushes.White,
            Padding = new Thickness(20),
            MaxWidth = 500,
            MinWidth = 300,
            Child = child
        };

        protected static TextBlock CreateTitle(string title) => new()
        {
            Text = title,
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Margin = new Thickness(0, 0, 0, 16)
        };

        protected static TextBlock CreateMessage(string? message = null) => new()
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 16),
            MaxWidth = 450
        };

        protected static StackPanel CreateButtonPanel() => new()
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8
        };

        // Raised buttons use Material.Avalonia's default button theme.
        protected static Button CreateButton(string content, object? result, bool outlined = false)
        {
            var button = new Button { Content = content };
            if (outlined && Application.Current?.TryGetResource("MaterialOutlineButton", null, out object? theme) == true)
            {
                button.Theme = theme as ControlTheme;
            }
            button.Click += (_, _) => Close(result);
            return button;
        }

        protected static void Close(object? result)
        {
            if (DialogHost.IsDialogOpen(RootDialogIdentifier))
            {
                DialogHost.Close(RootDialogIdentifier, result);
            }
        }
    }
}
