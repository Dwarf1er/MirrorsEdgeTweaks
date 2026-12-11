using MirrorsEdgeTweaks.Helpers;

namespace System.Windows
{
    // Fork: upstream code only reaches WPF's Application for its Dispatcher and theme resources (see Compat/README.md).
    // Current is never null, so it also works in unit tests, where no Avalonia application runs and work runs inline.
    public sealed class Application
    {
        // WPF MaterialDesign resource keys that upstream code looks up, and their Material.Avalonia equivalents.
        private static readonly Dictionary<string, string> ResourceKeys = new()
        {
            ["MaterialDesignBodyLight"] = "MaterialBodyLightBrush",
        };

        public static Application Current { get; } = new();

        public Threading.Dispatcher Dispatcher { get; } = new();

        // Returns the Avalonia resource for the key, with brushes and colours converted to their WPF stand-ins.
        public object? TryFindResource(object resourceKey)
        {
            if (Avalonia.Application.Current is not { } app)
                return null;

            object key = resourceKey is string name && ResourceKeys.TryGetValue(name, out string? mapped) ? mapped : resourceKey;
            object? resource = UiThread.Invoke(() => app.TryGetResource(key, app.ActualThemeVariant, out object? found) ? found : null);

            return resource switch
            {
                Avalonia.Media.IBrush brush => new Media.Brush(brush),
                Avalonia.Media.Color color => Media.Color.FromAvalonia(color),
                _ => resource,
            };
        }
    }
}
