namespace EcclesiaCast.Core.Bible;

/// <summary>
/// Writes a reference the way <see cref="BibleReferenceParser"/> reads it
/// («Juan 8:5-10», «Salmos 23»), so a text box can be pre-filled with what
/// would be added and the operator edits it from there.
/// </summary>
public static class BibleReferenceFormatter
{
    /// <param name="books">The books of the version in use, to write its own names; null writes the Spanish ones.</param>
    public static string Format(BibleReference reference, IEnumerable<BibleBookInfo>? books = null, string separator = ":")
    {
        var book = books?.FirstOrDefault(b => b.Number == reference.BookNumber)?.Name
            ?? BibleBookCatalog.FindByNumber(reference.BookNumber)?.Name
            ?? $"Libro {reference.BookNumber}";
        if (reference.VerseStart is not int start)
            return $"{book} {reference.Chapter}";

        return reference.VerseEnd is int end && end != start
            ? $"{book} {reference.Chapter}{separator}{start}-{end}"
            : $"{book} {reference.Chapter}{separator}{start}";
    }
}
