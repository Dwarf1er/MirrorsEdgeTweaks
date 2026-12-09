using CommunityToolkit.Mvvm.ComponentModel;

namespace MirrorsEdgeTweaks.ViewModels
{
    public partial class TweaksScriptsViewModel : ObservableObject
    {
        [ObservableProperty] private string _tweaksScriptsStatus = "Not Installed";
        [ObservableProperty] private Avalonia.Media.IBrush _tweaksScriptsStatusForeground = Avalonia.Media.Brushes.Gray;
        [ObservableProperty] private string _tweaksScriptsUIStatus = "N/A";
        [ObservableProperty] private Avalonia.Media.IBrush _tweaksScriptsUIStatusForeground = Avalonia.Media.Brushes.Gray;
        [ObservableProperty] private bool _isTweaksScriptsUIInstallEnabled = false;
        [ObservableProperty] private string _tweaksScriptsUIInstallTooltip = "Install Tweaks Scripts first to enable this option.";
        [ObservableProperty] private bool _isTweaksScriptsUIDependencyTextVisible = false;
    }
}
