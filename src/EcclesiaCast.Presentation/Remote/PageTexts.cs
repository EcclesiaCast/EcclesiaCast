using System.Text.RegularExpressions;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Remote;

/// <summary>
/// Puts the texts of the program into the pages it serves. «§Key§» is a text
/// in the HTML; «¤Key¤» is one inside a JavaScript literal between single
/// quotes; «__LANG__» is the language of the page.
/// </summary>
internal static partial class PageTexts
{
    public static string Fill(string page)
    {
        page = page.Replace("__LANG__", (Textos.Culture?.Name) is { Length: > 0 } name ? name : UiLanguage.Spanish);
        page = InHtml().Replace(page, m => Html(TextLookup.Get(m.Groups["key"].Value)));
        return InScript().Replace(page, m => Script(TextLookup.Get(m.Groups["key"].Value)));
    }

    private static string Html(string text) => text
        .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
        .Replace("\"", "&quot;").Replace("'", "&#39;");

    private static string Script(string text) => text
        .Replace("\\", "\\\\").Replace("'", "\\'").Replace("<", "\\x3c")
        .Replace("\r", "").Replace("\n", "\\n");

    [GeneratedRegex("§(?<key>[A-Za-z0-9_.]+)§")]
    private static partial Regex InHtml();

    [GeneratedRegex("¤(?<key>[A-Za-z0-9_.]+)¤")]
    private static partial Regex InScript();
}
