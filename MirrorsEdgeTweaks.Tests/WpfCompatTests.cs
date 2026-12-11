using Avalonia.Controls;
using Avalonia.Data;
using MirrorsEdgeTweaks.Tests.TestSupport;
using Xunit;

namespace MirrorsEdgeTweaks.Tests
{
    public class WpfCompatTests
    {
        public sealed class BrushSource
        {
            public System.Windows.Media.Brush Foreground { get; set; } = System.Windows.Media.Brushes.Green;
        }

        [Fact]
        public async Task WpfBrushProperty_BindsToAvaloniaForeground()
        {
            Avalonia.Media.IBrush? bound = null;
            await HeadlessAvalonia.Session.Dispatch(() =>
            {
                var text = new TextBlock { DataContext = new BrushSource() };
                text.Bind(TextBlock.ForegroundProperty, new Binding(nameof(BrushSource.Foreground)));
                bound = text.Foreground;
            }, TestContext.Current.CancellationToken);

            var solid = Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(bound);
            Assert.Equal(Avalonia.Media.Colors.Green, solid.Color);
        }

        // MainWindow.axaml uses compiled bindings, which convert values on their own path.
        [Fact]
        public async Task WpfBrushProperty_CompiledBindingSetsAvaloniaForeground()
        {
            Avalonia.Media.IBrush? bound = null;
            await HeadlessAvalonia.Session.Dispatch(() =>
            {
                var view = new BrushBindingView { DataContext = new BrushSource { Foreground = System.Windows.Media.Brushes.OrangeRed } };
                bound = view.BoundText.Foreground;
            }, TestContext.Current.CancellationToken);

            var solid = Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(bound);
            Assert.Equal(Avalonia.Media.Colors.OrangeRed, solid.Color);
        }
    }
}
