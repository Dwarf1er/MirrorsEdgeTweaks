using Avalonia.Data;
using Avalonia.Data.Converters;
using System.Globalization;

namespace MirrorsEdgeTweaks.Helpers
{
    // Returns true when a graphics toggle's index is 0, its Enabled choice.
    // Returns false for every other index, including an unread -1.
    public class IndexEnabledConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is 0;

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => BindingOperations.DoNothing;
    }

    public class InverseBooleanConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is not true;

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => BindingOperations.DoNothing;
    }

    // True when a graphics toggle's index is 1, its Disabled choice.
    public class DisabledIndexConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is 1;

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => BindingOperations.DoNothing;
    }
}
