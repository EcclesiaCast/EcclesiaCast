using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Songs.Web;

namespace EcclesiaCast.Core.Tests.Songs;

public class HymnalParserTests
{
    // What the site's list answers (shortened): titles come with HTML entities.
    private const string Index = """
        [{"link":"https:\/\/www.himnosycanticosdelevangelio.org\/coros\/49-nunca-me-olvidare-de-ti\/","title":{"rendered":"49 &#8211; Nunca me olvidaré de ti"}},
         {"link":"https:\/\/www.himnosycanticosdelevangelio.org\/himnos\/049-santo-santo-santo\/","title":{"rendered":"049 &#8211; Santo, Santo, Santo"}},
         {"link":"https:\/\/www.himnosycanticosdelevangelio.org\/himnos\/001-a-casa-vete\/","title":{"rendered":"001 &#8211; A casa vete"}},
         {"link":"https:\/\/www.himnosycanticosdelevangelio.org\/himnos\/015-grande-es-tu-fidelidad\/","title":{"rendered":"015 &#8211; Grande es tu fidelidad"}},
         {"link":"https:\/\/www.himnosycanticosdelevangelio.org\/contacto\/","title":{"rendered":"Contacto"}}]
        """;

    private const string HymnPage = """
        <html><head><title>001 &#8211; A casa vete &#8211; Himnos y C&aacute;nticos del Evangelio</title></head><body>
        <h2>Himno</h2>
        <div class="elementor-text-editor elementor-clearfix"><p>A casa vete y cuenta allí<br />
        que Cristo te libró;<br />
        que tus amigos vean en ti<br />
        lo que Él, por gracia, obró.</p>
        <p>Coro:<br />
        A casa vete y lo que en ti<br />
        ha hecho Dios, que vean.</p>
        </div>
        <table><tr><th>Autor</th></tr><tr><td>Anónimo</td></tr></table>
        </body></html>
        """;

    private static IReadOnlyList<HymnalEntry> Entries => HymnalParser.ParseIndex(Index);

    [Fact]
    public void The_index_keeps_hymns_and_choruses_and_drops_other_pages()
    {
        var entries = Entries;

        Assert.Equal(4, entries.Count);
        Assert.Contains(entries, e => e.IsChorus && e.Number == 49);
        Assert.DoesNotContain(entries, e => e.Title.Contains("Contacto", StringComparison.Ordinal));
    }

    [Fact]
    public void Titles_are_written_with_the_number_and_a_plain_dash()
    {
        var hymn = Entries.Single(e => e.Number == 1);

        Assert.Equal("001 - A casa vete", hymn.Title);
        Assert.Equal("https://www.himnosycanticosdelevangelio.org/himnos/001-a-casa-vete/", hymn.Url);
        Assert.Equal("49 - Nunca me olvidaré de ti", Entries.Single(e => e.IsChorus).Title);
    }

    [Fact]
    public void A_broken_index_gives_nothing_instead_of_failing()
    {
        Assert.Empty(HymnalParser.ParseIndex("<html>error</html>"));
        Assert.Empty(HymnalParser.ParseIndex("{\"code\":\"rest_post_invalid_page_number\"}"));
    }

    [Fact]
    public void A_number_finds_the_hymn_before_the_chorus_with_the_same_number()
    {
        var found = HymnalParser.Filter(Entries, "49");

        Assert.Equal(["049 - Santo, Santo, Santo", "49 - Nunca me olvidaré de ti"], found.Select(e => e.Title));
    }

    [Fact]
    public void Results_say_whether_they_are_a_hymn_or_a_chorus()
    {
        var hits = Entries.Where(e => e.Number == 49)
            .Select(e => new WebSongHit(WebSongSource.Himnario, e.Title, HymnalParser.Describe(e), e.Url))
            .ToList();

        Assert.Equal(
            ["Himno · Himnos y Cánticos del Evangelio", "Coro · Himnos y Cánticos del Evangelio"],
            hits.OrderBy(h => h.Url.Contains("/coros/")).Select(h => h.Detail));
    }

    [Fact]
    public void Other_sources_keep_artist_and_site_in_the_detail()
    {
        Assert.Equal("Marcos Witt · musica.com",
            new WebSongHit(WebSongSource.MusicaCom, "Renuévame", "Marcos Witt", "u").Detail);
        Assert.Equal("lrclib.net", new WebSongHit(WebSongSource.Lrclib, "x", "", "u").Detail);
    }

    [Fact]
    public void A_number_does_not_match_inside_other_numbers()
    {
        Assert.Empty(HymnalParser.Filter(Entries, "4"));
        Assert.Single(HymnalParser.Filter(Entries, "015"));
    }

    [Fact]
    public void Words_find_titles_ignoring_accents_capitals_and_order()
    {
        Assert.Equal("015 - Grande es tu fidelidad", HymnalParser.Filter(Entries, "FIDELIDAD grande").Single().Title);
        Assert.Equal("49 - Nunca me olvidaré de ti", HymnalParser.Filter(Entries, "olvidare").Single().Title);
        Assert.Empty(HymnalParser.Filter(Entries, "renuévame"));
    }

    [Fact]
    public void A_hymn_page_gives_its_title_and_the_lyrics_as_slides()
    {
        var song = HymnalParser.ParseHymnPage(HymnPage);

        Assert.NotNull(song);
        Assert.Equal("001 - A casa vete", song.Title);
        Assert.Equal(HymnalParser.BookName, song.Artist);

        var sections = LyricsParser.Parse(song.Lyrics);
        Assert.Equal(2, sections.Count);
        Assert.Equal("Coro", sections[1].Label);
        Assert.Equal("A casa vete y lo que en ti\nha hecho Dios, que vean.", sections[1].Text);
        Assert.StartsWith("A casa vete y cuenta allí\nque Cristo te libró;", sections[0].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_page_without_the_lyrics_box_gives_null()
    {
        Assert.Null(HymnalParser.ParseHymnPage("<html><body>Página no encontrada</body></html>"));
    }
}
