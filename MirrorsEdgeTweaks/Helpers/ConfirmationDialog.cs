using Avalonia.Controls;

namespace MirrorsEdgeTweaks.Helpers
{
    public class ConfirmationDialog : DialogContent
    {
        public ConfirmationDialog(string title, string message)
        {
            var buttonPanel = CreateButtonPanel();
            buttonPanel.Children.Add(CreateButton("Yes", true));
            buttonPanel.Children.Add(CreateButton("No", false));

            var stackPanel = new StackPanel();
            stackPanel.Children.Add(CreateTitle(title));
            stackPanel.Children.Add(CreateMessage(message));
            stackPanel.Children.Add(buttonPanel);

            Content = CreateCard(stackPanel);
        }
    }
}
