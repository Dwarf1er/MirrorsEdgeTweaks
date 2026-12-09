using CommunityToolkit.Mvvm.ComponentModel;

namespace MirrorsEdgeTweaks.ViewModels
{
    public partial class ConsoleViewModel : ObservableObject
    {
        [ObservableProperty] private string _consoleStatus = "Not Installed";
        [ObservableProperty] private Avalonia.Media.IBrush _consoleStatusForeground = Avalonia.Media.Brushes.Gray;
    }
}
