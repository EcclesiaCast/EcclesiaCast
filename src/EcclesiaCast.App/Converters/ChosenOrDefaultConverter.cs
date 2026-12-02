using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace EcclesiaCast.App.Converters;

/// <summary>
/// Three bound values: when the first is set, the second; otherwise the
/// third. The PREVIEW fills the screen behind a media waiting to be put on
/// with that media's own fill (even none), not with the one of the screen.
/// </summary>
public sealed class ChosenOrDefaultConverter : IMultiValueConverter
{
    public object? Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        static object? Value(object?[] values, int index) =>
            index < values.Length && values[index] != DependencyProperty.UnsetValue ? values[index] : null;

        return Value(values, 0) is not null ? Value(values, 1) : Value(values, 2);
    }

    public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
