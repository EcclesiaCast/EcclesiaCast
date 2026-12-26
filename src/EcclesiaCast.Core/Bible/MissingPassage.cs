using EcclesiaCast.Core.Localization;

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
            return Say.F("Esta Biblia no trae el libro {0}.", bookName);

        if (!chapters.Contains(reference.Chapter))
        {
            var last = chapters.Max();
            if (reference.Chapter > last)
            {
                return last == 1
                    ? Say.F("{0} tiene un solo capítulo: escribilo como «{1} 1:{2}».", bookName, bookName, Math.Max(1, reference.Chapter))
                    : Say.F("{0} tiene {1} capítulos: no hay capítulo {2}.", bookName, last, reference.Chapter);
            }

            return Say.F("Esta Biblia no trae el capítulo {0} de {1}.", reference.Chapter, bookName);
        }

        if (reference.VerseStart is int start && versesInChapter > 0 && start > versesInChapter)
        {
            return versesInChapter == 1
                ? Say.F("{0} {1} tiene un solo versículo: no hay versículo {2}.", bookName, reference.Chapter, start)
                : Say.F("{0} {1} tiene {2} versículos: no hay versículo {3}.", bookName, reference.Chapter, versesInChapter, start);
        }

        return Say.F("Esta Biblia no trae versículos en {0} {1}.", bookName, reference.Chapter);
    }
}
