using System.Globalization;

namespace EcclesiaCast.Core.Localization;

/// <summary>
/// A message of Core (or of Data and the platforms) that reaches the screen.
/// It is written here in Spanish, which is what it says unless the interface
/// of the program gives its own translator: WPF gives none and stays the same.
/// The Spanish text is what a translation is looked up by.
/// </summary>
public static class Say
{
    /// <summary>The translation of a Spanish text, or null to leave it.</summary>
    public static Func<string, string?>? Translator { get; set; }

    /// <summary>
    /// How dates and numbers are written when the program is in another
    /// language; null in Spanish, where each place writes them as it always did.
    /// </summary>
    public static CultureInfo? Formats { get; set; }

    public static string T(string spanish) => Translator?.Invoke(spanish) ?? spanish;

    /// <summary>A sentence with gaps: «No existe «{0}».».</summary>
    public static string F(string spanish, params object?[] values) =>
        string.Format(CultureInfo.CurrentCulture, T(spanish), values);
}
