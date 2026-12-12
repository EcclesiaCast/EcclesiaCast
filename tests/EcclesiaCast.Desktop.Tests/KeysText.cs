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

    /// <summary>The text of an attribute value, from inside the extension when it is one.</summary>
    public static string Unwrap(string value) =>
        Wrapped().Match(value) is { Success: true } match ? match.Groups["text"].Value : value;
}
