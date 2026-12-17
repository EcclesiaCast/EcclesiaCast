using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using EcclesiaCast.Core.Bible;

namespace EcclesiaCast.App.Converters;

/// <summary>
/// The colour of a book's group, for the list of books (the same colours as
/// the grid's tiles). The parameter picks «Accent» (solid, for the bar) or
/// «Fill» (see-through, for the background of the row).
/// </summary>
public sealed class BibleBookBrushConverter : IValueConverter
{
    private static readonly Dictionary<(BibleBookGroup Group, bool Fill), Brush> Cache = [];

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not BibleBookInfo book)
            return Brushes.Transparent;

        var fill = string.Equals(parameter as string, "Fill", StringComparison.OrdinalIgnoreCase);
        var group = BibleBookGroups.GroupOf(book.Number);
        if (Cache.TryGetValue((group, fill), out var cached))
            return cached;

        var color = (Color)ColorConverter.ConvertFromString(BibleBookGroups.ColorHex(group));
        var brush = new SolidColorBrush(fill ? Color.FromArgb(0x30, color.R, color.G, color.B) : color);
        brush.Freeze();
        Cache[(group, fill)] = brush;
        return brush;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
