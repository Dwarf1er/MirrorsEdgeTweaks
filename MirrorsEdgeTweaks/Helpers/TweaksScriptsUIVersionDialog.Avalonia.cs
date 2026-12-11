using Avalonia.Controls;

namespace MirrorsEdgeTweaks.Helpers
{
    // Asks which Tweaks Scripts UI variant to install.
    // The dialog result is true for MEMM-Compatible.
    // It is false for Regular.
    // It is null when the dialog is cancelled.
    public class TweaksScriptsUIVersionDialog : DialogContent
    {
        public TweaksScriptsUIVersionDialog()
        {
            var buttonPanel = CreateButtonPanel();
            buttonPanel.Children.Add(CreateButton("Regular", false));
            buttonPanel.Children.Add(CreateButton("MEMM-Compatible", true));
            buttonPanel.Children.Add(CreateButton("Cancel", null, outlined: true));

            var stackPanel = new StackPanel();
            stackPanel.Children.Add(CreateTitle("Select Version"));
            stackPanel.Children.Add(CreateMessage("Which version of Tweaks Scripts UI do you want to install?"));
            stackPanel.Children.Add(buttonPanel);

            Content = CreateCard(stackPanel);
        }
    }
}
