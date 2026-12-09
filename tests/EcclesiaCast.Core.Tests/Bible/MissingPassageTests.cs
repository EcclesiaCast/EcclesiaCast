using EcclesiaCast.Core.Bible;

namespace EcclesiaCast.Core.Tests.Bible;

public class MissingPassageTests
{
    private static readonly int[] Psalms = Enumerable.Range(1, 150).ToArray();

    [Fact]
    public void A_chapter_past_the_last_says_how_many_there_are()
    {
        var message = MissingPassage.Explain(new BibleReference(19, 170, null, null), "Salmos", Psalms, 0);

        Assert.Equal("Salmos tiene 150 capítulos: no hay capítulo 170.", message);
    }

    [Fact]
    public void A_verse_past_the_last_says_how_many_the_chapter_has()
    {
        var message = MissingPassage.Explain(new BibleReference(43, 3, 40, 42), "Juan", Enumerable.Range(1, 21).ToArray(), 36);

        Assert.Equal("Juan 3 tiene 36 versículos: no hay versículo 40.", message);
    }

    [Fact]
    public void A_book_of_one_chapter_says_so()
    {
        var message = MissingPassage.Explain(new BibleReference(65, 5, null, null), "Judas", [1], 0);

        Assert.StartsWith("Judas tiene un solo capítulo", message);
    }

    [Fact]
    public void A_book_this_Bible_does_not_have_says_so()
    {
        var message = MissingPassage.Explain(new BibleReference(40, 1, null, null), "Mateo", [], 0);

        Assert.Equal("Esta Biblia no trae el libro Mateo.", message);
    }

    [Fact]
    public void A_chapter_missing_in_the_middle_says_this_Bible_lacks_it()
    {
        var message = MissingPassage.Explain(new BibleReference(19, 3, null, null), "Salmos", [1, 2, 4], 0);

        Assert.Equal("Esta Biblia no trae el capítulo 3 de Salmos.", message);
    }
}
