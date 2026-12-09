using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(MirrorsEdgeTweaks.Tests.TestSupport.HeadlessAvalonia))]

namespace MirrorsEdgeTweaks.Tests.TestSupport
{
    // Runs the app headlessly, so tests get a real Avalonia UI thread and dispatcher.
    // The tests share one session that lives as long as the test process, because disposing a session hangs.
    public static class HeadlessAvalonia
    {
        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());

        public static HeadlessUnitTestSession Session =>
            HeadlessUnitTestSession.GetOrStartForAssembly(typeof(HeadlessAvalonia).Assembly);
    }
}
