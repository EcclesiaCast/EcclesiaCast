using EcclesiaCast.Core.Bible;

namespace EcclesiaCast.Core.Tests.Bible;

public class BibleBookLanguagesTests
{
    private static readonly string[] Others = ["pt-BR", "en", "it"];

    private static IReadOnlyList<BibleBookInfo> Books(string language) =>
        BibleBookLanguages.Localize(BibleBookCatalog.Books, language);

    /// <summary>Every name and abbreviation in Spanish, written every way, means what it always did.</summary>
    [Fact]
    public void In_Spanish_every_reference_reads_as_before()
    {
        var read = 0;
        foreach (var book in BibleBookCatalog.Books)
        {
            foreach (var name in book.Aliases.Prepend(book.Name))
            {
                (string Text, int Chapter, int? First, int? Last)[] written =
                [
                    ($"{name} 3", 3, null, null),
                    ($"{name} 3 16", 3, 16, 16),
                    ($"{name} 3:16", 3, 16, 16),
                    ($"{name} 3.16-18", 3, 16, 18),
                    ($"{name} 8 del 5 al 10", 8, 5, 10),
                    ($"{name.ToUpperInvariant()} 3,16", 3, 16, 16),
                ];
                foreach (var (text, chapter, first, last) in written)
                {
                    var expected = new BibleReference(book.Number, chapter, first, last);
                    Assert.Equal(expected, BibleReferenceParser.TryParse(text));
                    Assert.Equal(expected, BibleReferenceParser.TryParse(text, BibleBookCatalog.Books, "es"));
                    read++;
                }
            }
        }

        Assert.True(read > 1000);
        foreach (var other in new[] { "john 3 16", "juan 8 from 5 to 10", "juan 8 do 5 ao 10", "giovanni 3", "amor", "" })
            Assert.Null(BibleReferenceParser.TryParse(other, BibleBookCatalog.Books, "es"));

        Assert.Same(BibleBookCatalog.Books, Books("es"));
    }

    [Theory]
    [InlineData("en", "john 8 from 5 to 10", 43, 8, 5, 10)]
    [InlineData("pt-BR", "joão 8 do 5 ao 10", 43, 8, 5, 10)]
    [InlineData("it", "giovanni 8 dal 5 al 10", 43, 8, 5, 10)]
    [InlineData("pt-BR", "JOAO 3 16", 43, 3, 16, 16)]
    [InlineData("pt-BR", "jo 3:16", 43, 3, 16, 16)]
    [InlineData("pt-BR", "jó 3:16", 18, 3, 16, 16)]
    [InlineData("pt-BR", "jn 1:1", 32, 1, 1, 1)]
    [InlineData("es", "jn 1:1", 43, 1, 1, 1)]
    [InlineData("en", "jn 1:1", 43, 1, 1, 1)]
    [InlineData("en", "juan 3 16", 43, 3, 16, 16)]
    [InlineData("it", "gv 3,16", 43, 3, 16, 16)]
    [InlineData("it", "apocalipsis 3,16", 66, 3, 16, 16)]
    [InlineData("en", "song of songs 2:1", 22, 2, 1, 1)]
    public void Each_language_reads_its_own_names_and_Spanish(string language, string text, int book, int chapter, int first, int last) =>
        Assert.Equal(new BibleReference(book, chapter, first, last), BibleReferenceParser.TryParse(text, Books(language), language));

    [Fact]
    public void Each_of_the_66_books_is_found_by_its_name_and_short_form()
    {
        foreach (var language in Others)
        {
            var books = Books(language);
            Assert.Equal(66, books.Select(b => b.Name).Distinct().Count());
            foreach (var book in books)
            {
                Assert.Equal(book.Number, BibleBookLanguages.Find(book.Name, language)?.Number);
                Assert.Equal(book.Number, BibleBookLanguages.Find(book.Aliases[0], language)?.Number);
            }
        }
    }

    [Fact]
    public void Italian_writes_the_comma_and_reads_it_back()
    {
        var text = BibleReferenceFormatter.Format(new BibleReference(43, 3, 16, 18), Books("it"), BibleBookLanguages.Separator("it"));

        Assert.Equal("Giovanni 3,16-18", text);
        Assert.Equal(new BibleReference(43, 3, 16, 18), BibleReferenceParser.TryParse(text, Books("it"), "it"));
    }
}
