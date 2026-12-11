namespace EcclesiaCast.Core.Bible;

/// <summary>
/// Says in words why a passage brought no verses: the book has fewer
/// chapters, the chapter has fewer verses, or this Bible does not have it.
/// «Salmo 170» answers «Salmos tiene 150 capítulos: no hay capítulo 170.»
/// </summary>
public static class MissingPassage
{
    /// <param name="reference">The passage asked for.</param>
    /// <param name="bookName">The book's name in the Bible in use.</param>
    /// <param name="chapters">The chapters this Bible has of the book (none when it lacks the book).</param>
    /// <param name="versesInChapter">The last verse of the chapter asked for, or 0 when it is not there.</param>
    public static string Explain(BibleReference reference, string bookName, IReadOnlyList<int> chapters, int versesInChapter)
    {
        if (chapters.Count == 0)
            return $"Esta Biblia no trae el libro {bookName}.";

        if (!chapters.Contains(reference.Chapter))
        {
            var last = chapters.Max();
            if (reference.Chapter > last)
            {
                return last == 1
                    ? $"{bookName} tiene un solo capítulo: escribilo como «{bookName} 1:{Math.Max(1, reference.Chapter)}»."
                    : $"{bookName} tiene {last} capítulos: no hay capítulo {reference.Chapter}.";
            }

            return $"Esta Biblia no trae el capítulo {reference.Chapter} de {bookName}.";
        }

        if (reference.VerseStart is int start && versesInChapter > 0 && start > versesInChapter)
        {
            return versesInChapter == 1
                ? $"{bookName} {reference.Chapter} tiene un solo versículo: no hay versículo {start}."
                : $"{bookName} {reference.Chapter} tiene {versesInChapter} versículos: no hay versículo {start}.";
        }

        return $"Esta Biblia no trae versículos en {bookName} {reference.Chapter}.";
    }
}
