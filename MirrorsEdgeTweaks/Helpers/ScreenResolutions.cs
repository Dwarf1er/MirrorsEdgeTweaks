using Resolution = MirrorsEdgeTweaks.Helpers.ResolutionHelper.Resolution;

namespace MirrorsEdgeTweaks.Helpers
{
    // Fork: the resolutions offered outside Windows, where no list of the display's modes is available.
    // ResolutionHelper.GetAvailableResolutions calls GetAvailable there.
    internal static class ScreenResolutions
    {
        private static readonly (int Width, int Height)[] CommonResolutions =
        {
            (800, 600), (1024, 768), (1152, 864), (1280, 720), (1280, 800), (1280, 1024), (1360, 768), (1366, 768),
            (1440, 900), (1600, 900), (1600, 1200), (1680, 1050), (1920, 1080), (1920, 1200), (2560, 1080),
            (2560, 1440), (2560, 1600), (3440, 1440), (3840, 1600), (3840, 2160), (5120, 1440), (5120, 2160),
            (5120, 2880), (7680, 4320),
        };

        // The current resolution, such as the one in the game's config, is always offered so it can stay selected.
        public static List<Resolution> GetAvailable(Resolution? current)
        {
            List<Resolution> resolutions = ForScreens(ScreenSizes.Get());

            if (current is { Width: > 0, Height: > 0 } && !resolutions.Any(r => r.Width == current.Width && r.Height == current.Height))
                resolutions.Add(new Resolution { Width = current.Width, Height = current.Height });

            return resolutions.OrderBy(r => r.Width).ThenBy(r => r.Height).ToList();
        }

        // Offers each screen's own size and the common sizes that fit the largest screen.
        // Without any screen size, every common size up to 4K is offered.
        internal static List<Resolution> ForScreens(IReadOnlyCollection<(int Width, int Height)> screens)
        {
            int maxWidth = screens.Count > 0 ? screens.Max(s => s.Width) : 3840;
            int maxHeight = screens.Count > 0 ? screens.Max(s => s.Height) : 2160;

            return CommonResolutions
                .Where(r => r.Width <= maxWidth && r.Height <= maxHeight)
                .Concat(screens.Where(s => s.Width >= 800 && s.Height >= 600))
                .Distinct()
                .Select(r => new Resolution { Width = r.Width, Height = r.Height })
                .ToList();
        }
    }
}
