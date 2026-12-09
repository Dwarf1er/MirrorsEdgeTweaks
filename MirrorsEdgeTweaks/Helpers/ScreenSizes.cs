using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace MirrorsEdgeTweaks.Helpers
{
    // Reads the connected screens' sizes in physical pixels from Avalonia.
    internal static class ScreenSizes
    {
        // Returns an empty list before the main window exists, such as in tests.
        public static IReadOnlyCollection<(int Width, int Height)> Get()
        {
            try
            {
                return UiThread.Invoke(() =>
                {
                    Window? window = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
                    if (window?.Screens is not { } screens)
                        return (IReadOnlyCollection<(int, int)>)Array.Empty<(int, int)>();

                    return screens.All.Select(screen => (screen.Bounds.Width, screen.Bounds.Height)).Distinct().ToList();
                });
            }
            catch (InvalidOperationException)
            {
                return Array.Empty<(int, int)>();
            }
        }
    }
}
