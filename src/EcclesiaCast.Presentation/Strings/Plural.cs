using System.Globalization;

namespace EcclesiaCast.Presentation.Strings;

/// <summary>
/// Sentences with a count. A translation writes both words where the noun
/// goes, «{0} {0:verse|verses}», and the one that goes with the number is
/// chosen; the Spanish texts keep their «(s)» and are formatted as always.
/// Every text that has such a gap is used through here.
/// </summary>
public static class Plural
{
    private static readonly Chooser Choose = new();

    public static string Format(string text, params object?[] values) => string.Format(Choose, text, values);

    private sealed class Chooser : IFormatProvider, ICustomFormatter
    {
        public object? GetFormat(Type? formatType) => formatType == typeof(ICustomFormatter) ? this : null;

        public string Format(string? format, object? arg, IFormatProvider? formatProvider)
        {
            if (format?.Split('|') is [var one, var many])
                return Convert.ToInt64(arg, CultureInfo.InvariantCulture) == 1 ? one : many;

            return arg is IFormattable formattable
                ? formattable.ToString(format, CultureInfo.CurrentCulture)
                : arg?.ToString() ?? string.Empty;
        }
    }
}
