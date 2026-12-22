using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using EcclesiaCast.Desktop.Platform;

namespace EcclesiaCast.Desktop.Converters;

/// <summary>
/// The converters of WPF's App.xaml that Avalonia has no ready-made match
/// for. The others are not needed: a bool goes straight to IsVisible, «not»
/// is {Binding !IsOn} and «not null» is ObjectConverters.IsNotNull
/// (docs/guia-wpf-a-avalonia.md). Used as {x:Static conv:Converters.HexToBrush}.
/// </summary>
public static class Converters
{
    public static readonly IValueConverter HexToBrush = new HexToBrushConverter();
    public static readonly IValueConverter IndexIs = new IndexMatchConverter();
    public static readonly IValueConverter NonZero = new NonZeroConverter();
    public static readonly IMultiValueConverter BookBrush = new BibleBookBrushConverter();
    public static readonly IMultiValueConverter FirstNonNull = new FirstNonNullConverter();
    public static readonly IMultiValueConverter ChosenOrDefault = new ChosenOrDefaultConverter();
    public static readonly IMultiValueConverter InSet = new InSetConverter();
    public static readonly IValueConverter PathToImage = new PathToImageConverter();
    public static readonly IValueConverter SearchSign = new SearchSignConverter();
}

/// <summary>
/// The sign of a result of «Buscar en todo» (SearchHit.Icon: ♪ † ▣ ▶ 🌐) as
/// the theme's drawing, in one ink. Written, the Mac paints them as coloured
/// emoji, and WPF draws them black (batch 23: Alexis chose the drawings).
/// </summary>
public sealed class SearchSignConverter : IValueConverter
{
    /// <summary>Each sign of the search and the drawing of the theme that stands for it.</summary>
    internal static readonly IReadOnlyDictionary<string, string> Drawings = new Dictionary<string, string>
    {
        ["♪"] = "NoteSign",
        ["†"] = "BookSign",
        ["▣"] = "PictureSign",
        ["▶"] = "FilmSign",
        ["🌐"] = "GlobeSign",

        // The ones the samples of the benches write (LibrarySamples.SearchHits).
        ["🎵"] = "NoteSign",
        ["📖"] = "BookSign",
        ["🎞"] = "FilmSign",
    };

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string sign && Drawings.TryGetValue(sign, out var key)
        && Application.Current?.TryFindResource(key, out var found) == true && found is Geometry drawing
            ? drawing
            : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        BindingOperations.DoNothing;
}

/// <summary>
/// A picture's file as the picture, which WPF does by itself on an Image's
/// Source. A file that cannot be read shows nothing.
/// </summary>
public sealed class PathToImageConverter : IValueConverter
{
    private static readonly AvaloniaImageFactory Images = new();

    /// <param name="parameter">A width to decode it to (a small picture of a big one), or nothing.</param>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string { Length: > 0 } path
            ? Images.FromFile(path, int.TryParse(parameter?.ToString(), out var width) ? width : null)
            : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        BindingOperations.DoNothing;
}

/// <summary>
/// A colour written as text («#FFFFFF») as a brush, so a field can show the
/// colour it holds next to its code. Text that is not a colour yet (half
/// typed) shows nothing instead of failing.
/// </summary>
public sealed class HexToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string text && Color.TryParse(text.Trim(), out var color)
            ? new ImmutableSolidColorBrush(color)
            : Brushes.Transparent;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        BindingOperations.DoNothing;
}

/// <summary>
/// Lets a radio button stand for one number of an int property
/// (ConverterParameter=1): checked when the property is 1, and checking it
/// sets the property to 1. Unchecking writes nothing, so the radio button
/// that loses the check does not undo the one that gained it.
/// </summary>
public sealed class IndexMatchConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int current && TryIndex(parameter, out var index) && current == index;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true && TryIndex(parameter, out var index) ? index : BindingOperations.DoNothing;

    private static bool TryIndex(object? parameter, out int index)
    {
        index = 0;
        return parameter is not null
            && int.TryParse(parameter.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out index);
    }
}

/// <summary>True when the bound number is not zero: greys out the settings
/// that only matter once a value is on (an outline colour, a blur amount…).</summary>
public sealed class NonZeroConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not null
        && double.TryParse(value.ToString(), NumberStyles.Float, CultureInfo.CurrentCulture, out var number)
        && Math.Abs(number) > 1e-9;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        BindingOperations.DoNothing;
}

/// <summary>
/// Of several bound values, the first one that is not null: the PREVIEW
/// draws the next page of a presentation when there is one, and otherwise the
/// background that will be left behind the next slide.
/// </summary>
public sealed class FirstNonNullConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
        values.FirstOrDefault(v => v is not null && v != AvaloniaProperty.UnsetValue && v is not BindingNotification);
}

/// <summary>
/// The colour of a book's group for the list of books (the same as the grid's
/// tiles). Gets the book and whether «Libros de la Biblia con colores» is on;
/// the parameter picks «Accent» (solid, for the bar) or «Fill» (see-through,
/// for the row). Off, or not a book: nothing (WPF's BibleBookBrushConverter).
/// </summary>
public sealed class BibleBookBrushConverter : IMultiValueConverter
{
    private static readonly Dictionary<(Core.Bible.BibleBookGroup Group, bool Fill), IBrush> Cache = [];

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2 || values[0] is not Core.Bible.BibleBookInfo book || values[1] is not true)
            return Brushes.Transparent;

        var fill = string.Equals(parameter as string, "Fill", StringComparison.OrdinalIgnoreCase);
        var group = Core.Bible.BibleBookGroups.GroupOf(book.Number);
        lock (Cache)
        {
            if (Cache.TryGetValue((group, fill), out var cached))
                return cached;

            var color = Color.Parse(Core.Bible.BibleBookGroups.ColorHex(group));
            IBrush brush = new ImmutableSolidColorBrush(fill ? Color.FromArgb(0x30, color.R, color.G, color.B) : color);
            Cache[(group, fill)] = brush;
            return brush;
        }
    }
}

/// <summary>
/// With a first value there, the second; otherwise the third. The PREVIEW's
/// fill: a media waiting there brings its own (or none), and only without one
/// the usual fill shows (WPF's ChosenOrDefaultConverter).
/// </summary>
public sealed class ChosenOrDefaultConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        object? Value(int index) => index < values.Count
            && values[index] is { } v && v != AvaloniaProperty.UnsetValue && v is not BindingNotification
                ? v
                : null;

        return Value(0) is not null ? Value(1) : Value(2);
    }
}

/// <summary>
/// True when a name (the first value) is in a set of names (the second), not
/// minding case: the little icons of the media tabs (silenced, on top of
/// everything). It takes both so the icon follows the set the moment it
/// changes. In WPF it gave a Visibility; here it goes to IsVisible.
/// </summary>
public sealed class InSetConverter : IMultiValueConverter
{
    public object Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
        values is [string name, IEnumerable<string> set] && set.Contains(name, StringComparer.OrdinalIgnoreCase);
}
