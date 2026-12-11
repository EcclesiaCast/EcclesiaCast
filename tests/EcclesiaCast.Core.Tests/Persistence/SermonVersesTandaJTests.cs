using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Core.Tests.Persistence;

/// <summary>Tanda J: two versions on a verse slide, and the slide «Versículo» known as a verse.</summary>
public class SermonVersesTandaJTests
{
    private static List<BibleVerseResult> John2(int from, int to, string word = "texto") =>
        Enumerable.Range(from, to - from + 1).Select(v => new BibleVerseResult(43, "Juan", 2, v, $"{word} {v}")).ToList();

    [Fact]
    public void Each_slide_carries_the_same_verses_of_the_second_version()
    {
        var slides = SermonSlides.FromVerses(John2(3, 6), 2, "#FFFFFF", version: "RV1909",
            secondVersion: "BLM", secondVerses: John2(1, 10, "otra"));

        var first = slides[0].GetOverride()!.Verses!;
        Assert.Equal("BLM", first.SecondVersion);
        Assert.Equal("otra 3 otra 4", first.SecondText);
        Assert.Equal("otra 5 otra 6", slides[1].GetOverride()!.Verses!.SecondText);
        Assert.Equal("texto 3 texto 4", slides[0].Text);
    }

    [Fact]
    public void Two_versions_are_shown_as_the_bible_tab_shows_them()
    {
        var slide = SermonSlides.FromVerses(John2(3, 3), 1, "#FFFFFF", version: "RV1909",
            secondVersion: "BLM", secondVerses: John2(3, 3, "otra"))[0];

        var (main, second) = SermonVerses.Shown(slide.Text, slide.GetOverride());

        Assert.Equal("[RV1909] texto 3", main);

        // Since the tanda N the second version has its own box.
        Assert.Null(second);
        Assert.Equal("[BLM] otra 3", SermonVerses.SecondBoxOf(slide.GetOverride())!.Text);
    }

    [Fact]
    public void One_version_is_shown_as_it_is()
    {
        var slide = SermonSlides.FromVerses(John2(3, 3), 1, "#FFFFFF", version: "RV1909")[0];

        Assert.Equal(("texto 3", (string?)null), SermonVerses.Shown(slide.Text, slide.GetOverride()));
        Assert.Null(slide.GetOverride()!.Verses!.SecondVersion);
    }

    [Fact]
    public void The_second_version_works_in_the_bible_look_too_and_the_caption_drops_the_version()
    {
        var slide = SermonSlides.FromVerses(John2(3, 4), 2, "#FFFFFF", look: VerseLook.Bible, version: "RV1909",
            secondVersion: "BLM", secondVerses: John2(3, 4, "otra"))[0];
        var over = slide.GetOverride()!;

        Assert.Equal("[BLM] otra 3 otra 4", SermonVerses.SecondBoxOf(over)!.Text);
        Assert.Equal("Juan 2:3-4", SermonVerses.CaptionOf(over, showVersion: true));
    }

    [Fact]
    public void The_second_version_survives_the_database_and_a_change_of_look()
    {
        var slide = SermonSlides.FromVerses(John2(3, 3), 1, "#FFFFFF", version: "RV1909",
            secondVersion: "BLM", secondVerses: John2(3, 3, "otra"))[0];
        var again = new SongSection { StyleJson = slide.StyleJson }.GetOverride();

        Assert.Equal("otra 3", again!.Verses!.SecondText);
        var bible = SermonVerses.Relook(again, VerseLook.Bible, "#FFFFFF")!;
        Assert.Equal("[BLM] otra 3", SermonVerses.SecondBoxOf(bible)!.Text);
        var back = SermonVerses.Relook(bible, VerseLook.Sermon, "#FFFFFF")!;
        Assert.Equal("BLM", back.Verses!.SecondVersion);
    }

    [Fact]
    public void The_passage_lists_both_versions()
    {
        var slides = SermonSlides.FromVerses(John2(3, 5), 1, "#FFFFFF", version: "RV1909",
            secondVersion: "BLM", secondVerses: John2(3, 5, "otra"));

        var passage = Assert.Single(SermonVerses.Passages(slides.Select(s => s.GetOverride()).ToList()));

        Assert.Equal("BLM", passage.SecondVersion);
        Assert.Equal("RV1909 + BLM", passage.Versions);
    }

    [Fact]
    public void Verses_the_second_bible_does_not_have_show_only_the_first()
    {
        var slides = SermonSlides.FromVerses(John2(3, 4), 1, "#FFFFFF", version: "RV1909",
            secondVersion: "BLM", secondVerses: John2(3, 3, "otra"));

        Assert.Equal("[BLM] otra 3", SermonVerses.SecondBoxOf(slides[0].GetOverride())!.Text);
        Assert.Null(SermonVerses.SecondBoxOf(slides[1].GetOverride()));
        Assert.Null(SermonVerses.Shown(slides[1].Text, slides[1].GetOverride()).Secondary);
    }

    [Fact]
    public void The_card_of_the_grid_shows_both_versions_in_order()
    {
        var slide = SermonSlides.FromVerses(John2(3, 3), 1, "#FFFFFF", version: "RV1909",
            secondVersion: "BLM", secondVerses: John2(3, 3, "otra"))[0];

        Assert.Equal("[RV1909] texto 3\n[BLM] otra 3\nJuan 2:3", SermonSlides.CardText(slide.Text, slide.GetOverride()));
    }

    [Fact]
    public void A_slide_of_the_format_verse_is_a_verse_slide_even_without_its_passage()
    {
        var empty = SermonSlides.Create(SermonFormat.Verse, "#FFFFFF");
        var title = SermonSlides.Create(SermonFormat.Title, "#FFFFFF");
        var verses = SermonSlides.FromVerses(John2(3, 3), 1, "#FFFFFF")[0];

        Assert.True(SermonVerses.IsVerseSlide(empty.Label, empty.GetOverride()));
        Assert.True(SermonVerses.IsVerseSlide(verses.Label, verses.GetOverride()));
        Assert.False(SermonVerses.IsVerseSlide(title.Label, title.GetOverride()));
    }

    [Fact]
    public void Only_a_verse_slide_with_nothing_written_waits_for_its_passage()
    {
        var empty = SermonSlides.Create(SermonFormat.Verse, "#FFFFFF");
        var verses = SermonSlides.FromVerses(John2(3, 3), 1, "#FFFFFF")[0];

        Assert.True(SermonVerses.IsUnfilled(empty.Label, empty.Text, empty.GetOverride()));
        Assert.True(SermonVerses.IsUnfilled(empty.Label, "  ", empty.GetOverride()));
        Assert.False(SermonVerses.IsUnfilled(empty.Label, "Porque de tal manera…", empty.GetOverride()));
        Assert.False(SermonVerses.IsUnfilled(verses.Label, verses.Text, verses.GetOverride()));
    }

    [Fact]
    public void The_format_verse_is_offered_as_the_search_of_verses()
    {
        Assert.Contains(SermonSlides.Formats, f => f is { Format: SermonFormat.Verse, Name: "Versículos de la Biblia…" });
        Assert.Equal(SermonFormat.Verse, SermonSlides.FormatOf(SermonSlides.FromVerses(John2(3, 3), 1, "#FFFFFF")[0].Label));
    }
}
