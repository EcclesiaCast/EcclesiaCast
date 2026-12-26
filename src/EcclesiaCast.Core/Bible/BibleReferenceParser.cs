using System.Text.RegularExpressions;

namespace EcclesiaCast.Core.Bible;

/// <summary>
/// Parses references typed by the operator: "Juan 3:16", "jn 3:16-18",
/// "1 co 13" (whole chapter), "sal 23". Returns null for anything that
/// isn't a recognizable reference, so callers can fall back to a text
/// search instead.
/// </summary>
public static partial class BibleReferenceParser
{
    // The verse may follow the chapter after ":", "." or "," (Italian writes
    // «3,16»), or just a space
    // ("juan 3 16"), which is the fastest to type without looking. A range
    // can also be said the way it is read aloud: "juan 8 del 5 al 10".
    [GeneratedRegex(@"^\s*(?<book>.+?)\s+(?<chapter>\d{1,3})(?:(?:\s*[:.,]\s*|\s+(?:del?\s+)?)(?<vstart>\d{1,3})(?:(?:\s*[-–]\s*|\s+al?\s+)(?<vend>\d{1,3}))?)?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex Pattern();

    /// <param name="books">
    /// The books of the version in use, to read its own names too
    /// («Giovanni 3:16» in an Italian Bible); null reads the Spanish ones only.
    /// </param>
    public static BibleReference? TryParse(string? input, IEnumerable<BibleBookInfo>? books = null)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        var match = Pattern().Match(input.Trim());
        if (!match.Success)
            return null;

        var book = BibleBookCatalog.FindByName(match.Groups["book"].Value, books);
        if (book is null)
            return null;

        var chapter = int.Parse(match.Groups["chapter"].Value);
        if (chapter <= 0)
            return null;

        int? verseStart = match.Groups["vstart"].Success
            ? int.Parse(match.Groups["vstart"].Value)
            : null;
        if (verseStart is 0)
            return null;

        int? verseEnd = match.Groups["vend"].Success
            ? int.Parse(match.Groups["vend"].Value)
            : verseStart;
        if (verseEnd is not null && verseStart is not null && verseEnd < verseStart)
            return null;

        return new BibleReference(book.Number, chapter, verseStart, verseEnd);
    }
}
