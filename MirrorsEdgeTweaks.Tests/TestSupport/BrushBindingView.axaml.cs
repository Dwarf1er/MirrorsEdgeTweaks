using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace MirrorsEdgeTweaks.Tests.TestSupport
{
    public partial class BrushBindingView : UserControl
    {
        public BrushBindingView() => AvaloniaXamlLoader.Load(this);

        public TextBlock BoundText => this.FindControl<TextBlock>("Text")!;
    }
}
