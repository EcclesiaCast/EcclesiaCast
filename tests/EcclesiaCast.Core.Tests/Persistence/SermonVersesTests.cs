using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Tests.Persistence;

public class SermonVersesTests
{
    private static List<BibleVerseResult> John2(int from, int to) =>
        Enumerable.Range(from, to - from + 1).Select(v => new BibleVerseResult(43, "Juan", 2, v, $"texto {v}")).ToList();

    private static List<SlideOverride?> Overrides(IEnumerable<SongSection> slides) =>
        slides.Select(s => s.GetOverride()).ToList();

    [Fact]
    public void Verse_slides_remember_their_passage_and_list_as_one()
    {
        var slides = SermonSlides.FromVerses(John2(3, 7), 2, "#FFFFFF", version: "RVR");
        var all = new List<SongSection> { SermonSlides.Create(SermonFormat.Title, "#FFFFFF", "Bodas") };
        all.AddRange(slides);

        var passage = Assert.Single(SermonVerses.Passages(Overrides(all)));

        Assert.Equal("Juan 2:3-7", passage.Reference);
        Assert.Equal([1, 2, 3], passage.Slides);
        Assert.Equal(2, passage.PerSlide);
        Assert.Equal(VerseLook.Sermon, passage.Look);
        Assert.Equal((3, 4), (all[1].GetOverride()!.Verses!.First, all[1].GetOverride()!.Verses!.Last));
    }

    [Fact]
    public void Two_passages_of_the_same_chapter_are_listed_apart()
    {
        var all = SermonSlides.FromVerses(John2(1, 2), 1, "#FFFFFF")
            .Concat(SermonSlides.FromVerses(John2(10, 11), 1, "#FFFFFF"))
            .ToList();

        Assert.Equal(["Juan 2:1-2", "Juan 2:10-11"], SermonVerses.Passages(Overrides(all)).Select(p => p.Reference));
    }

    [Fact]
    public void The_verses_survive_the_trip_through_the_database_text()
    {
        var slide = SermonSlides.FromVerses(John2(3, 3), 1, "#FFFFFF", look: VerseLook.Bible, version: "NTV")[0];
        var again = new SongSection { StyleJson = slide.StyleJson };

        Assert.Equal(slide.GetOverride()!.Verses, again.GetOverride()!.Verses);
        Assert.Equal(VerseLook.Bible, again.GetOverride()!.Verses!.Look);
    }

    [Fact]
    public void In_the_bible_look_the_slide_has_no_boxes_and_the_reference_is_the_caption()
    {
        var slide = SermonSlides.FromVerses(John2(3, 4), 2, "#FFFFFF", look: VerseLook.Bible, version: "NTV")[0];
        var over = slide.GetOverride()!;

        Assert.Empty(over.TextBoxes);
        Assert.False(over.HasBox);
        Assert.Equal("Juan 2:3-4 · NTV", SermonVerses.CaptionOf(over, showVersion: true));
        Assert.Equal("Juan 2:3-4", SermonVerses.CaptionOf(over, showVersion: false));
        Assert.Equal("texto 3 texto 4\nJuan 2:3-4", SermonSlides.CardText(slide.Text, over));
    }

    [Fact]
    public void Extending_asks_for_the_verses_before_and_after()
    {
        var all = SermonSlides.FromVerses(John2(3, 7), 1, "#FFFFFF");
        var overrides = Overrides(all);
        var passage = SermonVerses.Passages(overrides)[0];

        var change = SermonVerses.Change(passage, overrides, new BibleReference(43, 2, 1, 10))!;

        Assert.Equal(new BibleReference(43, 2, 1, 2), change.Before);
        Assert.Equal(new BibleReference(43, 2, 8, 10), change.After);
        Assert.Empty(change.Remove);
        Assert.Equal(0, passage.StartsAt);
        Assert.Equal(5, passage.EndsAfter);
    }

    [Fact]
    public void One_verse_more_on_each_side_never_goes_under_verse_one()
    {
        var passage = SermonVerses.Passages(Overrides(SermonSlides.FromVerses(John2(1, 3), 1, "#FFFFFF")))[0];

        Assert.Equal(new BibleReference(43, 2, 1, 4), passage.Widened(1, 1));
    }

    [Fact]
    public void Narrowing_takes_out_only_the_slides_left_without_verses()
    {
        var all = SermonSlides.FromVerses(John2(3, 8), 2, "#FFFFFF"); // 3-4, 5-6, 7-8
        var overrides = Overrides(all);
        var passage = SermonVerses.Passages(overrides)[0];

        var change = SermonVerses.Change(passage, overrides, new BibleReference(43, 2, 4, 6))!;

        Assert.Null(change.Before);
        Assert.Null(change.After);
        Assert.Equal([2], change.Remove);
    }

    [Fact]
    public void A_whole_chapter_extends_to_its_end_and_another_chapter_is_not_this_passage()
    {
        var overrides = Overrides(SermonSlides.FromVerses(John2(3, 7), 1, "#FFFFFF"));
        var passage = SermonVerses.Passages(overrides)[0];

        var whole = SermonVerses.Change(passage, overrides, new BibleReference(43, 2, null, null))!;
        Assert.Equal(new BibleReference(43, 2, 1, 2), whole.Before);
        Assert.Equal(new BibleReference(43, 2, 8, SermonVerses.EndOfChapter), whole.After);

        Assert.Null(SermonVerses.Change(passage, overrides, new BibleReference(43, 3, 1, 5)));
    }

    [Fact]
    public void Added_verses_join_the_passage_they_extend()
    {
        var all = SermonSlides.FromVerses(John2(3, 4), 1, "#FFFFFF").ToList();
        var key = all[0].GetOverride()!.Verses!.Passage;
        all.AddRange(SermonSlides.FromVerses(John2(5, 6), 1, "#FFFFFF", passage: key));

        Assert.Equal("Juan 2:3-6", Assert.Single(SermonVerses.Passages(Overrides(all))).Reference);
    }

    [Fact]
    public void Changing_the_look_keeps_the_verses_and_a_corrected_reference()
    {
        var design = SermonDesigns.All[0];
        var slide = SermonSlides.FromVerses(John2(3, 3), 1, "#FFFFFF", design)[0];
        var over = slide.GetOverride()!;
        var corrected = over with { Boxes = [over.TextBoxes[0] with { Text = "Juan 2:3 (NVI)" }] };

        var bible = SermonVerses.Relook(corrected, VerseLook.Bible, "#FFFFFF", design)!;
        Assert.Equal(VerseLook.Bible, bible.Verses!.Look);
        Assert.Empty(bible.TextBoxes);

        var back = SermonVerses.Relook(bible, VerseLook.Sermon, "#FFFFFF", design)!;
        Assert.Equal("Juan 2:3", back.TextBoxes.Single().Text);
        Assert.Equal(over.BoxY, back.BoxY);
        Assert.Equal(over.Verses! with { Look = VerseLook.Sermon }, back.Verses);

        var kept = SermonVerses.Relook(corrected, VerseLook.Sermon, "#FFFFFF", design);
        Assert.Same(corrected, kept);
    }

    [Fact]
    public void Restoring_a_verse_keeps_its_passage_and_its_look()
    {
        var sermon = SermonSlides.FromVerses(John2(3, 3), 1, "#FFFFFF")[0].GetOverride()!;
        var moved = sermon with { BoxY = 0 };
        Assert.Equal(sermon.Verses, SermonSlides.Restore("Versículo", moved, "#FFFFFF")!.Verses);

        var bible = SermonSlides.FromVerses(John2(3, 3), 1, "#FFFFFF", look: VerseLook.Bible)[0].GetOverride()!;
        var restored = SermonSlides.Restore("Versículo", bible with { FontSize = 30 }, "#FFFFFF")!;
        Assert.Null(restored.FontSize);
        Assert.Equal(bible.Verses, restored.Verses);
    }

    [Fact]
    public void Verse_slides_of_before_are_read_back_from_their_reference()
    {
        // As the 1.6.1 tests made them: the reference only in the box.
        var old = SermonSlides.FromVerses(John2(3, 6), 2, "#FFFFFF")
            .Select(s => s.GetOverride()! with { Verses = null })
            .Cast<SlideOverride?>()
            .Append(SermonSlides.Create(SermonFormat.Title, "#FFFFFF", "Juan 2:3").GetOverride())
            .ToList();
        var labels = new[] { "Versículo", "Versículo", "Título" };

        var adopted = SermonVerses.Adopt(labels, old);
        var passage = Assert.Single(SermonVerses.Passages(adopted));

        Assert.Equal("Juan 2:3-6", passage.Reference);
        Assert.Equal(2, passage.PerSlide);
        Assert.Null(adopted[2]!.Verses);
    }

    // ── Copiar formato ───────────────────────────────────────────

    [Theory]
    [InlineData("Título", "Título", true)]
    [InlineData("Versículo", "Versículo", true)]
    [InlineData("Puntos", "Puntos", true)]
    [InlineData("Título", "Puntos", false)]
    [InlineData("Puntos", "Puntos y texto", false)]
    [InlineData("Mi placa", "mi placa", true)]
    public void The_kind_comes_from_the_label(string one, string other, bool same) =>
        Assert.Equal(same, SlideFormats.SameKind(one, other));

    [Fact]
    public void Pasting_a_title_format_keeps_the_words_of_the_title()
    {
        var source = SermonSlides.Create(SermonFormat.TitleAndPoints, "#FFFFFF", "Primero").GetOverride()!;
        source = source with
        {
            FontSize = 50,
            TextColor = "#FF0000",
            BoxY = 400,
            Boxes = [source.TextBoxes[0] with { Color = "#00FF00", FontSize = 100, Y = 20 }],
        };
        var target = SermonSlides.Create(SermonFormat.TitleAndPoints, "#FFFFFF", "Segundo").GetOverride()!;

        var pasted = SlideFormats.CopyFormat(source, target)!;

        Assert.Equal(50, pasted.FontSize);
        Assert.Equal("#FF0000", pasted.TextColor);
        Assert.Equal(400, pasted.BoxY);
        var title = pasted.TextBoxes.Single();
        Assert.Equal("Segundo", title.Text);
        Assert.Equal(("#00FF00", 100.0, 20.0), (title.Color, title.FontSize, title.Y));
    }

    [Fact]
    public void Pasting_on_a_verse_keeps_its_reference_and_its_passage()
    {
        var verses = SermonSlides.FromVerses(John2(3, 4), 1, "#FFFFFF");
        var source = verses[0].GetOverride()!;
        source = source with { Boxes = [source.TextBoxes[0] with { FontSize = 30, X = 0 }], AlignH = HAlign.Left };
        var target = verses[1].GetOverride()!;

        var pasted = SlideFormats.CopyFormat(source, target)!;

        Assert.Equal(HAlign.Left, pasted.AlignH);
        Assert.Equal(("Juan 2:4", 30.0, 0.0), (pasted.TextBoxes[0].Text, pasted.TextBoxes[0].FontSize, pasted.TextBoxes[0].X));
        Assert.Equal(target.Verses, pasted.Verses);
    }

    [Fact]
    public void A_box_the_target_lacks_is_not_added_but_its_own_extra_boxes_stay()
    {
        var source = SermonSlides.Create(SermonFormat.TitlePointsAndText, "#FFFFFF", "Uno").GetOverride()!;
        var target = SermonSlides.Create(SermonFormat.Title, "#FFFFFF", "Dos").GetOverride()! with
        {
            Boxes = [new SlideTextBox("Serie", 0, 0, 300, 80)],
        };

        var pasted = SlideFormats.CopyFormat(source, target)!;

        Assert.Equal(["Serie"], pasted.TextBoxes.Select(b => b.Text));
        Assert.Equal(source.TextBoxes[0].Y, pasted.TextBoxes[0].Y);
    }

    [Fact]
    public void A_verse_takes_the_look_of_the_verse_it_copies()
    {
        var sermon = SermonSlides.FromVerses(John2(3, 3), 1, "#FFFFFF")[0].GetOverride()!;
        var bible = SermonSlides.FromVerses(John2(9, 9), 1, "#FFFFFF", look: VerseLook.Bible)[0].GetOverride()!;

        var toBible = SlideFormats.CopyFormat(bible, sermon)!;
        Assert.Equal(VerseLook.Bible, toBible.Verses!.Look);
        Assert.Equal(3, toBible.Verses.First);
        Assert.Empty(toBible.TextBoxes);

        var toSermon = SlideFormats.CopyFormat(sermon, bible)!;
        Assert.Equal(VerseLook.Sermon, toSermon.Verses!.Look);
        Assert.Equal("Juan 2:9", toSermon.TextBoxes.Single().Text);
    }

    [Fact]
    public void A_slide_without_format_puts_the_other_back_on_the_theme_with_its_words()
    {
        var target = new SlideOverride(FontSize: 20, Boxes: [new SlideTextBox("Nota", 0, 0, 300, 80)]);

        var pasted = SlideFormats.CopyFormat(null, target)!;

        Assert.Null(pasted.FontSize);
        Assert.Equal("Nota", pasted.TextBoxes.Single().Text);
        Assert.Null(SlideFormats.CopyFormat(null, new SlideOverride(FontSize: 20)));
    }

    // ── Huecos del pasaje ────────────────────────────────────────

    /// <summary>Juan 2:1-6, one verse a slide, after a title, without the slides of <paramref name="without"/>.</summary>
    private static List<SlideOverride?> WithHoles(params int[] without)
    {
        var all = new List<SongSection> { SermonSlides.Create(SermonFormat.Title, "#FFFFFF", "Bodas") };
        all.AddRange(SermonSlides.FromVerses(John2(1, 6), 1, "#FFFFFF")
            .Where(s => !without.Contains(s.GetOverride()!.Verses!.First)));
        return Overrides(all);
    }

    [Fact]
    public void One_after_fills_the_hole_next_to_the_chosen_slide()
    {
        // 1, 3, 5, 6 at places 1 to 4: Alexis took out 2 and 4 and stands on 1.
        var overrides = WithHoles(2, 4);
        var passage = SermonVerses.Passages(overrides)[0];

        var gap = SermonVerses.NearestGap(passage, overrides, fromSlide: 1, after: true)!;

        Assert.Equal(new BibleReference(43, 2, 2, 2), gap.Verses);
        Assert.Equal(2, gap.At); // before the slide of 3
    }

    [Fact]
    public void One_before_fills_the_closest_hole_before_the_chosen_slide()
    {
        var overrides = WithHoles(2, 4);
        var passage = SermonVerses.Passages(overrides)[0];

        // On 6 (place 4): the closest hole before it is 4, which goes before 5 (place 3).
        var gap = SermonVerses.NearestGap(passage, overrides, fromSlide: 4, after: false)!;

        Assert.Equal(new BibleReference(43, 2, 4, 4), gap.Verses);
        Assert.Equal(3, gap.At);
    }

    [Fact]
    public void With_no_hole_on_that_side_the_verse_comes_from_outside()
    {
        var overrides = WithHoles(2);
        var passage = SermonVerses.Passages(overrides)[0];

        Assert.Null(SermonVerses.NearestGap(passage, overrides, fromSlide: 2, after: true)); // from 3: 4, 5, 6 are there
        Assert.NotNull(SermonVerses.NearestGap(passage, overrides, fromSlide: -1, after: true)); // the passage: 2 is missing
    }

    [Fact]
    public void Reshaping_fills_the_holes_and_keeps_the_slides_there()
    {
        var overrides = WithHoles(2, 4);
        var passage = SermonVerses.Passages(overrides)[0];

        var edit = SermonVerses.Reshape(passage, overrides, new BibleReference(43, 2, 1, 8))!;

        Assert.Equal(
            [(new BibleReference(43, 2, 2, 2), 2), (new BibleReference(43, 2, 4, 4), 3), (new BibleReference(43, 2, 7, 8), 5)],
            edit.Add.Select(g => (g.Verses, g.At)));
        Assert.Empty(edit.Remove);
    }

    [Fact]
    public void Reshaping_to_a_shorter_passage_takes_out_the_slides_left_outside()
    {
        var overrides = WithHoles(2);
        var passage = SermonVerses.Passages(overrides)[0];

        var edit = SermonVerses.Reshape(passage, overrides, new BibleReference(43, 2, 1, 4))!;

        Assert.Equal([4, 5], edit.Remove); // 5 and 6
        Assert.Equal(new BibleReference(43, 2, 2, 2), Assert.Single(edit.Add).Verses);
        Assert.Null(SermonVerses.Reshape(passage, overrides, new BibleReference(43, 3, 1, 4)));
    }

    [Fact]
    public void The_same_passage_with_no_holes_changes_nothing()
    {
        var overrides = WithHoles();
        var passage = SermonVerses.Passages(overrides)[0];

        Assert.True(SermonVerses.Reshape(passage, overrides, new BibleReference(43, 2, 1, 6))!.IsNothing);
    }
}
