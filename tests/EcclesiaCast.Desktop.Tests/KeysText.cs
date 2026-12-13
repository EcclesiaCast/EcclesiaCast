using System.Text.RegularExpressions;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// A text of an Avalonia screen can be written as <c>{controls:Keys 'Ctrl+K busca'}</c>
/// (what a Mac shows as ⌘K). The content tests compare the written text with
/// WPF's: that is what is inside the quotes.
/// </summary>
internal static partial class KeysText
{
    [GeneratedRegex(@"^\{\w+:Keys '(?<text>.*)'\}$", RegexOptions.Singleline)]
    private static partial Regex Wrapped();

    [GeneratedRegex(@"^\{\w+:T '?(?<key>[^'}]+)'?\}$")]
    private static partial Regex Text();

    /// <summary>
    /// The text of an attribute value, from inside the extension when it is
    /// one. A text taken to Textos.resx (<c>{t:T Ajustes.General}</c>) is its
    /// Spanish text, so the comparison with WPF keeps working as the texts
    /// leave the screens.
    /// </summary>
    public static string Unwrap(string value)
    {
        if (Text().Match(value) is { Success: true } text)
            return Spanish(text.Groups["key"].Value.Trim());

        return Wrapped().Match(value) is { Success: true } match ? match.Groups["text"].Value : value;
    }

    /// <summary>The Spanish text of a key of Textos.resx, or the key between ⟦ ⟧.</summary>
    public static string Spanish(string key) =>
        Presentation.Strings.Textos.ResourceManager.GetString(key, System.Globalization.CultureInfo.GetCultureInfo("es"))
        ?? Presentation.Strings.TextLookup.Missing(key);
}
