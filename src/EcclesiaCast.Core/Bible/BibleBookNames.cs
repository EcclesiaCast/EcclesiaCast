namespace EcclesiaCast.Core.Bible;

/// <summary>
/// The books of one version as the operator sees them. A Bible in another
/// language (Italian, English…) shows the names its file brought («Genesi»,
/// «Giovanni»), each with its own short form for the grid («Gen», «Giov»),
/// and still answers to the Spanish names and abbreviations, so «juan 3 16»
/// keeps working. A Spanish Bible keeps the catalog names as before, even
/// when its file wrote them otherwise («GENESIS», «Genesis»).
/// </summary>
public static class BibleBookNames
{
    /// <summary>Share of names that must be the Spanish ones for the version to count as Spanish.</summary>
    private const double SpanishShare = 0.8;

    private const int ShortestAbbreviation = 3;

    public static IReadOnlyList<BibleBookInfo> ForVersion(IEnumerable<(int Number, string Name)> stored)
    {
        var books = stored
            .Where(b => BibleBookCatalog.FindByNumber(b.Number) is not null)
            .GroupBy(b => b.Number)
            .Select(g => g.First())
            .OrderBy(b => b.Number)
            .ToList();

        if (books.Count == 0 || IsSpanish(books))
            return books.Select(b => BibleBookCatalog.FindByNumber(b.Number)!).ToList();

        var own = books
            .Where(b => HasOwnName(b.Name))
            .Select(b => (b.Number, Name: b.Name.Trim()))
            .ToList();
        var abbreviations = Abbreviations(own);

        return books.Select(b =>
        {
            var catalog = BibleBookCatalog.FindByNumber(b.Number)!;
            if (!abbreviations.TryGetValue(b.Number, out var abbreviation))
                return catalog;

            var name = b.Name.Trim();
            return catalog with
            {
                Name = name,
                Aliases = [abbreviation, .. catalog.Aliases, catalog.Name],
            };
        }).ToList();
    }

    private static bool IsSpanish(IReadOnlyList<(int Number, string Name)> books)
    {
        var spanish = books.Count(b =>
            !HasOwnName(b.Name) || BibleBookCatalog.FindByName(b.Name)?.Number == b.Number);
        return spanish >= books.Count * SpanishShare;
    }

    /// <summary>A blank name or a bare number («1») is no name: the catalog's is shown.</summary>
    private static bool HasOwnName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && !int.TryParse(name.Trim(), out _);

    /// <summary>
    /// The shortest start of each name, three letters at least, that no other
    /// book of the version shares: «Giosuè», «Giobbe», «Giona» and «Giovanni»
    /// become «Gios», «Giob», «Gion» and «Giov». A leading number stays
    /// («1 Samuele» → «1 Sam»).
    /// </summary>
    private static Dictionary<int, string> Abbreviations(IReadOnlyList<(int Number, string Name)> books)
    {
        var parts = books.ToDictionary(b => b.Number, b => Split(b.Name));
        var result = new Dictionary<int, string>();

        foreach (var (number, (prefix, letters)) in parts)
        {
            var length = Math.Min(ShortestAbbreviation, letters.Length);
            while (length < letters.Length && parts.Any(other =>
                       other.Key != number
                       && other.Value.Prefix == prefix
                       && Key(other.Value.Letters, length) == Key(letters, length)))
                length++;

            var start = letters[..length];
            var shown = start.Length == 0 ? start : char.ToUpperInvariant(start[0]) + start[1..].ToLowerInvariant();
            result[number] = prefix.Length > 0 ? $"{prefix} {shown}" : shown;
        }

        return result;
    }

    private static string Key(string letters, int length) =>
        BibleBookCatalog.Normalize(letters[..Math.Min(length, letters.Length)]);

    /// <summary>«1 Samuele» → («1», «Samuele»); «II Re» → («II», «Re»); «Atti degli Apostoli» → («», «Atti»).</summary>
    private static (string Prefix, string Letters) Split(string name)
    {
        var text = name.Trim();
        var roman = System.Text.RegularExpressions.Regex.Match(text, @"^(I{1,3})[\s.]+(?=\p{L})");
        var digits = roman.Success
            ? roman.Groups[1].Value
            : new string(text.TakeWhile(char.IsAsciiDigit).ToArray());
        var rest = text[(roman.Success ? roman.Length : digits.Length)..].TrimStart(' ', '.');
        var word = new string(rest.TakeWhile(char.IsLetter).ToArray());
        return (digits, word.Length > 0 ? word : rest);
    }
}
