namespace System.Windows.Media
{
    // Fork: WPF's brush types, each wrapping an Avalonia brush (see Compat/README.md).
    // View models keep upstream's WPF brush properties, and Avalonia bindings convert them to Avalonia brushes with BrushTypeConverter.
    [System.ComponentModel.TypeConverter(typeof(BrushTypeConverter))]
    public class Brush
    {
        public Brush(Avalonia.Media.IBrush avaloniaBrush) => AvaloniaBrush = avaloniaBrush;

        public Avalonia.Media.IBrush AvaloniaBrush { get; }

        public override string ToString() => AvaloniaBrush.ToString() ?? base.ToString()!;
    }

    public sealed class BrushTypeConverter : System.ComponentModel.TypeConverter
    {
        public override bool CanConvertTo(System.ComponentModel.ITypeDescriptorContext? context, Type? destinationType) =>
            destinationType != null && destinationType.IsAssignableFrom(typeof(Avalonia.Media.IBrush)) || base.CanConvertTo(context, destinationType);

        public override object? ConvertTo(
            System.ComponentModel.ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object? value, Type destinationType) =>
            value is Brush brush && destinationType.IsAssignableFrom(typeof(Avalonia.Media.IBrush))
                ? brush.AvaloniaBrush
                : base.ConvertTo(context, culture, value, destinationType);
    }

    public sealed class SolidColorBrush : Brush
    {
        public SolidColorBrush(Color color)
            : base(new Avalonia.Media.Immutable.ImmutableSolidColorBrush(color.ToAvalonia()))
        {
            Color = color;
        }

        public Color Color { get; }
    }

    // WPF's named brushes are shared, unchanging instances, so these are created once.
    public static class Brushes
    {
        public static SolidColorBrush DarkOrange { get; } = From(Avalonia.Media.Colors.DarkOrange);
        public static SolidColorBrush Gray { get; } = From(Avalonia.Media.Colors.Gray);
        public static SolidColorBrush Green { get; } = From(Avalonia.Media.Colors.Green);
        public static SolidColorBrush LightGray { get; } = From(Avalonia.Media.Colors.LightGray);
        public static SolidColorBrush Orange { get; } = From(Avalonia.Media.Colors.Orange);
        public static SolidColorBrush OrangeRed { get; } = From(Avalonia.Media.Colors.OrangeRed);
        public static SolidColorBrush Red { get; } = From(Avalonia.Media.Colors.Red);
        public static SolidColorBrush Transparent { get; } = From(Avalonia.Media.Colors.Transparent);
        public static SolidColorBrush White { get; } = From(Avalonia.Media.Colors.White);

        private static SolidColorBrush From(Avalonia.Media.Color color) => new(Color.FromAvalonia(color));
    }

    public readonly record struct Color(byte A, byte R, byte G, byte B)
    {
        public static Color FromArgb(byte a, byte r, byte g, byte b) => new(a, r, g, b);

        public static Color FromRgb(byte r, byte g, byte b) => new(255, r, g, b);

        public static Color FromAvalonia(Avalonia.Media.Color color) => new(color.A, color.R, color.G, color.B);

        public Avalonia.Media.Color ToAvalonia() => Avalonia.Media.Color.FromArgb(A, R, G, B);
    }

    public static class ColorConverter
    {
        // Accepts the colour strings that Avalonia's Color.Parse does, such as "#4CAF50" or "Red", and returns a boxed Color as WPF does.
        public static object ConvertFromString(string value) => Color.FromAvalonia(Avalonia.Media.Color.Parse(value));
    }
}
