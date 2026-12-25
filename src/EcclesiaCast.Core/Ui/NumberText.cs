using System.Globalization;

namespace EcclesiaCast.Core.Ui;

/// <summary>What is typed in a numeric field.</summary>
public static class NumberText
{
    /// <summary>Accepts both decimal separators, so "1.15" and "1,15" both work. «NaN» is no number to keep.</summary>
    public static bool TryParse(string text, out double value)
    {
        text = text.Trim();
        return (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value)
                || double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
               && !double.IsNaN(value);
    }
}
