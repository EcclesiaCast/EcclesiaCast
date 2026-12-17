using EcclesiaCast.Core.Bible;

namespace EcclesiaCast.Core.Tests.Bible;

public class BibleBookNamesTests
{
    private static readonly string[] Italian =
    [
        "Genesi", "Esodo", "Levitico", "Numeri", "Deuteronomio", "Giosuè", "Giudici", "Rut",
        "1 Samuele", "2 Samuele", "1 Re", "2 Re", "1 Cronache", "2 Cronache", "Esdra", "Neemia",
        "Ester", "Giobbe", "Salmi", "Proverbi", "Ecclesiaste", "Cantico dei Cantici", "Isaia",
        "Geremia", "Lamentazioni", "Ezechiele", "Daniele", "Osea", "Gioele", "Amos", "Abdia",
        "Giona", "Michea", "Naum", "Abacuc", "Sofonia", "Aggeo", "Zaccaria", "Malachia",
        "Matteo", "Marco", "Luca", "Giovanni", "Atti degli Apostoli", "Romani", "1 Corinzi",
        "2 Corinzi", "Galati", "Efesini", "Filippesi", "Colossesi", "1 Tessalonicesi",
        "2 Tessalonicesi", "1 Timoteo", "2 Timoteo", "Tito", "Filemone", "Ebrei", "Giacomo",
        "1 Pietro", "2 Pietro", "1 Giovanni", "2 Giovanni", "3 Giovanni", "Giuda", "Apocalisse",
    ];

    private static IReadOnlyList<BibleBookInfo> ItalianBooks() =>
        BibleBookNames.ForVersion(Italian.Select((name, i) => (i + 1, name)));

    [Fact]
    public void A_bible_in_another_language_shows_its_own_names()
    {
        var books = ItalianBooks();

        Assert.Equal(66, books.Count);
        Assert.Equal("Genesi", books[0].Name);
        Assert.Equal("Giovanni", books[42].Name);
        Assert.Equal("Apocalisse", books[65].Name);
    }

    [Fact]
    public void A_spanish_bible_keeps_the_catalog_names_however_its_file_wrote_them()
    {
        var stored = BibleBookCatalog.Books.Select(b => (b.Number, b.Name.ToUpperInvariant().Replace("É", "E")));

        var books = BibleBookNames.ForVersion(stored);

        Assert.Equal(BibleBookCatalog.Books, books);
    }

    [Fact]
    public void Books_without_a_name_in_the_file_fall_back_to_spanish()
    {
        var books = BibleBookNames.ForVersion([(1, "Genesi"), (2, "Esodo"), (3, ""), (4, "4"), (5, "Deuteronomio"), (6, "Giosuè")]);

        Assert.Equal("Genesi", books[0].Name);
        Assert.Equal("Levítico", books[2].Name);
        Assert.Equal("Números", books[3].Name);
    }

    [Fact]
    public void Each_book_gets_a_short_form_no_other_book_shares()
    {
        var books = ItalianBooks();
        var shortForms = books.Select(b => b.Aliases[0]).ToList();

        Assert.Equal(shortForms.Count, shortForms.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal("Gen", books[0].Aliases[0]);
        Assert.Equal("Gios", books[5].Aliases[0]);
        Assert.Equal("Giob", books[17].Aliases[0]);
        Assert.Equal("Giov", books[42].Aliases[0]);
        Assert.Equal("1 Sam", books[8].Aliases[0]);
        Assert.Equal("1 Re", books[10].Aliases[0]);
    }

    [Fact]
    public void Roman_numbers_stay_in_front()
    {
        var books = BibleBookNames.ForVersion([(9, "I Samuele"), (10, "II Samuele"), (11, "I Re"), (12, "II Re")]);

        Assert.Equal(["I Sam", "II Sam", "I Re", "II Re"], books.Select(b => b.Aliases[0]));
    }

    [Theory]
    [InlineData("Giovanni 3:16", 43)]
    [InlineData("giov 3 16", 43)]
    [InlineData("Juan 3:16", 43)]
    [InlineData("jn 3:16", 43)]
    [InlineData("1 Giovanni 1:9", 62)]
    [InlineData("Atti degli Apostoli 2", 44)]
    [InlineData("Giuda 1", 65)]
    [InlineData("Giudici 1", 7)]
    [InlineData("Genesi 1:1", 1)]
    public void References_are_read_in_the_bibles_language_and_in_spanish(string typed, int book)
    {
        var reference = BibleReferenceParser.TryParse(typed, ItalianBooks());

        Assert.NotNull(reference);
        Assert.Equal(book, reference!.BookNumber);
    }

    [Fact]
    public void References_are_written_in_the_bibles_language()
    {
        Assert.Equal("Giovanni 3:16", BibleReferenceFormatter.Format(new BibleReference(43, 3, 16, 16), ItalianBooks()));
        Assert.Equal("Juan 3:16", BibleReferenceFormatter.Format(new BibleReference(43, 3, 16, 16)));
    }

    [Fact]
    public void The_book_list_narrows_with_the_bibles_names()
    {
        var fits = ItalianBooks().Where(b => BibleBookCatalog.StartsWith(b, "giov")).Select(b => b.Number);

        Assert.Equal([43], fits);
    }
}
