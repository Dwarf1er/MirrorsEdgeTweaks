using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using MirrorsEdgeTweaks.Services;
using System.Text.RegularExpressions;

namespace MirrorsEdgeTweaks.Helpers
{
    public class MessageDialog : DialogContent
    {
        public MessageDialog(string title, string message, DialogMessageType messageType, string? details = null)
        {
            var messageText = CreateMessage();
            ParseAndAddInlines(messageText, message);

            var okButton = CreateButton("OK", null);
            okButton.HorizontalAlignment = HorizontalAlignment.Right;

            var stackPanel = new StackPanel();
            stackPanel.Children.Add(CreateTitle(title));
            stackPanel.Children.Add(messageText);
            if (!string.IsNullOrEmpty(details))
                stackPanel.Children.Add(CreateDetailsExpander(details));
            stackPanel.Children.Add(okButton);

            Content = CreateCard(stackPanel);
        }

        // A read-only text box lets players select and copy the details into a bug report.
        private static Expander CreateDetailsExpander(string details)
        {
            var detailsText = new TextBox
            {
                Text = details,
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                FontSize = 11,
                MaxHeight = 150
            };
            ScrollViewer.SetVerticalScrollBarVisibility(detailsText, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);

            return new Expander
            {
                Header = new TextBlock { Text = "Technical details", FontSize = 12 },
                Content = detailsText,
                Background = Brushes.Transparent,
                Padding = new Thickness(0),
                MaxWidth = 450,
                Margin = new Thickness(0, 0, 0, 16),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
        }

        private static void ParseAndAddInlines(TextBlock textBlock, string message)
        {
            string urlPattern = @"(https?://[^\s]+)";
            var matches = Regex.Matches(message, urlPattern);

            if (matches.Count == 0)
            {
                textBlock.Text = message;
                return;
            }

            var inlines = textBlock.Inlines ??= new InlineCollection();
            int lastIndex = 0;
            foreach (Match match in matches)
            {
                if (match.Index > lastIndex)
                {
                    inlines.Add(new Run(message.Substring(lastIndex, match.Index - lastIndex)));
                }

                inlines.Add(CreateHyperlink(match.Value));
                lastIndex = match.Index + match.Length;
            }

            if (lastIndex < message.Length)
            {
                inlines.Add(new Run(message.Substring(lastIndex)));
            }
        }

        // TextBlock inlines cannot take input, so the link is a clickable text block hosted inline.
        private static InlineUIContainer CreateHyperlink(string url)
        {
            var link = new TextBlock
            {
                Text = url,
                Foreground = Application.Current?.TryGetResource("MaterialHyperlinkBrush", null, out object? brush) == true
                    ? brush as IBrush
                    : Brushes.RoyalBlue,
                TextDecorations = TextDecorations.Underline,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            link.PointerReleased += (_, e) =>
            {
                UnelevatedLauncher.OpenUrl(url);
                e.Handled = true;
            };
            return new InlineUIContainer(link) { BaselineAlignment = BaselineAlignment.TextBottom };
        }
    }
}
