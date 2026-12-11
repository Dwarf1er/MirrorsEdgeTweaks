using MirrorsEdgeTweaks.Helpers;

namespace MirrorsEdgeTweaks.Tests
{
    public class ResolutionListTests
    {
        [Fact]
        public void GetResolutionsForScreens_OffersCommonSizesThatFitTheLargestScreen_AndEachScreensOwnSize()
        {
            var sizes = ScreenResolutions.ForScreens([(1920, 1080), (1680, 1050)])
                .Select(r => (r.Width, r.Height))
                .ToList();

            Assert.Contains((1920, 1080), sizes);
            Assert.Contains((1680, 1050), sizes);
            Assert.Contains((1280, 720), sizes);
            Assert.DoesNotContain((1920, 1200), sizes);
            Assert.DoesNotContain((2560, 1440), sizes);
            Assert.Equal(sizes.Count, sizes.Distinct().Count());
        }

        [Fact]
        public void GetResolutionsForScreens_AddsAnUncommonScreenSize()
        {
            var sizes = ScreenResolutions.ForScreens([(3000, 2000)]).Select(r => (r.Width, r.Height));

            Assert.Contains((3000, 2000), sizes);
            Assert.Contains((2560, 1600), sizes);
        }

        [Fact]
        public void GetResolutionsForScreens_OffersSizesUpTo4K_WithoutAnyScreen()
        {
            var sizes = ScreenResolutions.ForScreens([]).Select(r => (r.Width, r.Height)).ToList();

            Assert.Contains((3840, 2160), sizes);
            Assert.DoesNotContain((5120, 2880), sizes);
        }

        [Fact]
        public void GetAvailableResolutions_AlwaysOffersTheCurrentResolution_InOrder()
        {
            Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows lists the display's own modes, as upstream does.");
            var current = new ResolutionHelper.Resolution { Width = 1234, Height = 777 };

            var resolutions = ResolutionHelper.GetAvailableResolutions(current);

            Assert.Contains(resolutions, r => r.Width == 1234 && r.Height == 777);
            Assert.Equal(
                resolutions.OrderBy(r => r.Width).ThenBy(r => r.Height).Select(r => (r.Width, r.Height)),
                resolutions.Select(r => (r.Width, r.Height)));
        }
    }
}
