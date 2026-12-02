using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EcclesiaCast.Core.Songs.Web;

/// <summary>One hymn or chorus of the "Himnos y Cánticos del Evangelio" hymnal.</summary>
public sealed record HymnalEntry(int Number, bool IsChorus, string Title, string Url);

/// <summary>
/// Reads himnosycanticosdelevangelio.org: the list of its hymns (the public
/// WordPress API the site itself offers) and the page of one hymn.
///
/// Nothing from the site is stored or shipped with the program: the operator
/// looks a hymn up, reads it and saves it to their own library, the same way
/// the musica.com search works.
/// </summary>
public static partial class HymnalParser
{
    public const string BaseUrl = "https://www.himnosycanticosdelevangelio.org/";

    /// <summary>The artist shown for every hymn: it is the name of the book.</summary>
    public const string BookName = "Himnos y Cánticos del Evangelio";

    /// <summary>What a result says about itself: "Himno · Himnos y Cánticos del Evangelio" or "Coro · …".</summary>
    public static string Describe(HymnalEntry entry) =>
        $"{(entry.IsChorus ? "Coro" : "Himno")} · {BookName}";

    /// <summary>The site's own list of pages, 100 at a time (hymns and choruses).</summary>
    public static string IndexUrl(int page) =>
        $"{BaseUrl}wp-json/wp/v2/posts?per_page=100&page={page}&_fields=link,title";

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreak();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"<p\b[^>]*>(?<inner>.*?)</p>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Paragraph();

    [GeneratedRegex(@"<title>(?<title>.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex PageTitle();

    [GeneratedRegex(@"^\s*(?<number>\d+)\s*[-–—]\s*(?<name>.+)$")]
    private static partial Regex NumberedTitle();

    /// <summary>The entries of one page of the site's list; empty if it is not what we expect.</summary>
    public static IReadOnlyList<HymnalEntry> ParseIndex(string json)
    {
        var entries = new List<HymnalEntry>();

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                return entries;

            foreach (var item in doc.RootElement.EnumerateArray())
            {
                var url = item.TryGetProperty("link", out var link) ? link.GetString() : null;
                var raw = item.TryGetProperty("title", out var title)
                          && title.TryGetProperty("rendered", out var rendered)
                    ? rendered.GetString()
                    : null;
                if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(raw))
                    continue;

                var isHymn = url.Contains("/himnos/", StringComparison.OrdinalIgnoreCase);
                var isChorus = url.Contains("/coros/", StringComparison.OrdinalIgnoreCase);
                if (!isHymn && !isChorus)
                    continue;

                var text = Clean(raw);
                var match = NumberedTitle().Match(text);
                if (!match.Success)
                    continue;

                entries.Add(new HymnalEntry(
                    int.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture),
                    isChorus,
                    $"{match.Groups["number"].Value} - {match.Groups["name"].Value.Trim()}",
                    url));
            }
        }
        catch (JsonException)
        {
            // Not the list: the site changed or answered with an error page.
        }

        return entries;
    }

    /// <summary>
    /// What the operator typed against the list: a number finds that hymn (and
    /// the chorus with the same number); words find the titles that have all of
    /// them, without caring about accents or capitals. Hymns come before choruses.
    /// </summary>
    public static IReadOnlyList<HymnalEntry> Filter(IReadOnlyList<HymnalEntry> entries, string query, int max = 40)
    {
        var text = query.Trim();
        if (text.Length == 0)
            return [];

        IEnumerable<HymnalEntry> found;

        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            found = entries.Where(e => e.Number == number);
        }
        else
        {
            var words = Normalize(text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            found = entries
                .Select(e => (Entry: e, Name: Normalize(e.Title)))
                .Where(x => words.All(w => x.Name.Contains(w, StringComparison.Ordinal)))
                .OrderBy(x => x.Name.Contains(" " + words[0], StringComparison.Ordinal) ? 0 : 1)
                .Select(x => x.Entry);
        }

        return found
            .OrderBy(e => e.IsChorus)
            .ThenBy(e => e.Number)
            .Take(max)
            .ToList();
    }

    /// <summary>The hymn on a page of the site, or null if the page has no lyrics.</summary>
    public static WebSong? ParseHymnPage(string html)
    {
        var body = LyricsBlock(html);
        if (body is null)
            return null;

        var paragraphs = Paragraph().Matches(body)
            .Select(p => string.Join("\n", LineBreak().Split(p.Groups["inner"].Value).Select(Text)))
            .Where(p => p.Trim().Length > 0);

        var lyrics = WebLyricsFormatter.FromParagraphs(paragraphs);
        if (lyrics.Length == 0)
            return null;

        return new WebSong(ReadTitle(html), BookName, lyrics);
    }

    /// <summary>The text box the site keeps the lyrics in (the only one of the page).</summary>
    private static string? LyricsBlock(string html)
    {
        const string marker = "elementor-text-editor";

        var at = html.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (at < 0)
            return null;

        var start = html.IndexOf('>', at);
        if (start < 0)
            return null;

        var end = html.IndexOf("</div>", start, StringComparison.OrdinalIgnoreCase);
        return end < 0 ? html[(start + 1)..] : html[(start + 1)..end];
    }

    /// <summary>"001 - A casa vete - Himnos y Cánticos del Evangelio" → "001 - A casa vete".</summary>
    private static string ReadTitle(string html)
    {
        var match = PageTitle().Match(html);
        if (!match.Success)
            return "";

        var text = Clean(match.Groups["title"].Value);
        var suffix = " - " + BookName;
        if (text.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            text = text[..^suffix.Length];
        return text.Trim();
    }

    /// <summary>Decodes entities and writes the dash the site uses as a plain one.</summary>
    private static string Clean(string html) =>
        WebUtility.HtmlDecode(Tag().Replace(html, "")).Replace('–', '-').Replace('—', '-').Trim();

    private static string Text(string html) =>
        WebUtility.HtmlDecode(Tag().Replace(html, "")).Replace(' ', ' ').Trim();

    /// <summary>Lowercase, no accents, single spaces: what titles and queries are compared as.</summary>
    internal static string Normalize(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(char.ToLowerInvariant(c));
        }

        return string.Join(' ', builder.ToString().Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries));
    }
}
