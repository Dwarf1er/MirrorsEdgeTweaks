using Avalonia;
using MirrorsEdgeTweaks.Helpers;

namespace MirrorsEdgeTweaks
{
    internal static class Program
    {
        // Avalonia, third-party APIs and SynchronizationContext-reliant code must not run before AppMain is called.
        [STAThread]
        public static int Main(string[] args)
        {
            UserDataFolders.EnsureExist();
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        // Also used by the visual designer.
        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .LogToTrace();
    }
}
