using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Tests.Persistence;

/// <summary>
/// Tanda N: the main version of a passage chosen like the second, and each
/// version of a verse in a box of its own, with its own letter.
/// </summary>
public class SermonVersesTandaNTests
{
    private static List<BibleVerseResult> Psalm1(int from, int to, string word = "texto") =>
        Enumerable.Range(from, to - from + 1).Select(v => new BibleVerseResult(19, "Salmos", 1, v, $"{word} {v}")).ToList();

    private static SongSection TwoVersions(VerseLook look = VerseLook.Sermon, SermonDesign? design = null) =>
        SermonSlides.FromVerses(Psalm1(1, 1), 1, "#FFFFFF", design, look, version: "NTV",
            secondVersion: "PDT", secondVerses: Psalm1(1, 1, "otra"))[0];

    /// <summary>A verse in two versions as the 1.6.1-prueba.8 saved it: the second under the first, no box.</summary>
    private static SlideOverride OldTwoVersions()
    {
        var one = SermonSlides.FromVerses(Psalm1(1, 1), 1, "#FFFFFF", version: "NTV")[0].GetOverride()!;
        return one with { Verses = one.Verses! with { SecondVersion = "PDT", SecondText = "otra 1" } };
    }

    [Fact]
    public void The_main_version_is_the_one_chosen()
    {
        var slides = SermonSlides.FromVerses(Psalm1(1, 2), 1, "#FFFFFF", version: "NVI",
            secondVersion: "TLA", secondVerses: Psalm1(1, 2, "otra"));

        var passage = Assert.Single(SermonVerses.Passages(slides.Select(s => s.GetOverride()).ToList()));
        Assert.Equal("NVI", passage.Version);
        Assert.Equal("NVI + TLA", passage.Versions);
        Assert.Equal("[NVI] texto 1", SermonVerses.Shown(slides[0].Text, slides[0].GetOverride()).Main);
    }

    [Fact]
    public void The_second_version_goes_in_a_box_of_its_own_under_the_first()
    {
        var over = TwoVersions().GetOverride()!;
        var box = SermonVerses.SecondBoxOf(over)!;

        Assert.True(over.Verses!.SecondInBox);
        Assert.Equal("[PDT] otra 1", box.Text);
        Assert.True(box.Italic);
        Assert.True(box.FontSize < over.FontSize);
        Assert.True(box.Y >= over.BoxY + over.BoxHeight, "la segunda va debajo de la primera");
        Assert.Equal(over.BoxX, box.X);
        Assert.Equal(over.BoxWidth, box.Width);

        // The reference stays the first box, as always.
        Assert.False(over.TextBoxes[0].SecondVersion);
        Assert.Equal("Salmos 1:1", over.TextBoxes[0].Text);
    }

    [Fact]
    public void A_verse_in_one_version_has_no_box_for_a_second()
    {
        var over = SermonSlides.FromVerses(Psalm1(1, 1), 1, "#FFFFFF", version: "NTV")[0].GetOverride()!;

        Assert.Null(SermonVerses.SecondBoxOf(over));
        Assert.False(over.Verses!.SecondInBox);
        Assert.Single(over.TextBoxes);
    }

    [Fact]
    public void In_the_bible_look_the_second_version_also_has_its_box()
    {
        var over = TwoVersions(VerseLook.Bible).GetOverride()!;

        var box = Assert.Single(over.TextBoxes);
        Assert.True(box.SecondVersion);
        Assert.Equal("[PDT] otra 1", box.Text);
        Assert.Equal(SermonVerses.BibleSecondColor, box.Color);
        Assert.Null(SermonVerses.Shown("texto 1", over).Secondary);
    }

    [Fact]
    public void The_editor_names_each_block_by_its_version()
    {
        var over = TwoVersions().GetOverride()!;
        var second = over.TextBoxes.ToList().FindIndex(b => b.SecondVersion);

        Assert.Equal("Versión NTV", SermonVerses.VersionNameOf(over, -1));
        Assert.Equal("Versión PDT", SermonVerses.VersionNameOf(over, second));
        Assert.Null(SermonVerses.VersionNameOf(over, 0));
        Assert.Null(SermonVerses.VersionNameOf(OldTwoVersions(), -1));
    }

    [Fact]
    public void The_box_of_the_second_version_survives_the_database()
    {
        var slide = TwoVersions();
        var again = new SongSection { StyleJson = slide.StyleJson }.GetOverride()!;

        Assert.True(again.Verses!.SecondInBox);
        Assert.Equal("[PDT] otra 1", SermonVerses.SecondBoxOf(again)!.Text);
    }

    [Fact]
    public void A_verse_of_the_prueba_8_still_shows_both_versions_and_unfolds_into_a_box()
    {
        var old = OldTwoVersions();
        Assert.Equal("[PDT] otra 1", SermonVerses.Shown("texto 1", old).Secondary);

        var unfolded = SermonVerses.Unfold(old, "#FFFFFF")!;

        Assert.True(unfolded.Verses!.SecondInBox);
        Assert.Equal("[PDT] otra 1", SermonVerses.SecondBoxOf(unfolded)!.Text);
        Assert.Null(SermonVerses.Shown("texto 1", unfolded).Secondary);
        Assert.Equal("[NTV] texto 1", SermonVerses.Shown("texto 1", unfolded).Main);
        Assert.Equal("Salmos 1:1", unfolded.TextBoxes[0].Text);
    }

    [Fact]
    public void Unfolding_leaves_alone_what_is_not_an_old_verse_in_two_versions()
    {
        var now = TwoVersions().GetOverride();
        var one = SermonSlides.FromVerses(Psalm1(1, 1), 1, "#FFFFFF")[0].GetOverride();

        Assert.Same(now, SermonVerses.Unfold(now, "#FFFFFF"));
        Assert.Same(one, SermonVerses.Unfold(one, "#FFFFFF"));
        Assert.Null(SermonVerses.Unfold(null, "#FFFFFF"));
    }

    [Fact]
    public void A_box_of_the_second_version_taken_out_by_hand_does_not_come_back_under_the_first()
    {
        var over = TwoVersions().GetOverride()!;
        var without = over with { Boxes = over.TextBoxes.Where(b => !b.SecondVersion).ToList() };

        Assert.Null(SermonVerses.Shown("texto 1", without).Secondary);
        Assert.Same(without, SermonVerses.Unfold(without, "#FFFFFF"));
    }

    [Fact]
    public void Pasting_a_format_passes_the_letter_of_each_version_and_keeps_the_words()
    {
        var source = TwoVersions().GetOverride()!;
        var second = SermonVerses.SecondBoxOf(source)!;
        source = source with
        {
            FontFamily = "Georgia",
            Boxes = source.TextBoxes.Select(b => b.SecondVersion
                ? b with { FontFamily = "Arial", Color = "#FFCC00", Italic = false, FontSize = 40 }
                : b).ToList(),
        };
        var target = SermonSlides.FromVerses(Psalm1(2, 2), 1, "#FFFFFF", version: "NTV",
            secondVersion: "PDT", secondVerses: Psalm1(2, 2, "otra"))[0].GetOverride()!;

        var pasted = SlideFormats.CopyFormat(source, target)!;
        var box = SermonVerses.SecondBoxOf(pasted)!;

        Assert.Equal("Georgia", pasted.FontFamily);
        Assert.Equal("Arial", box.FontFamily);
        Assert.Equal("#FFCC00", box.Color);
        Assert.False(box.Italic);
        Assert.Equal("[PDT] otra 2", box.Text);
        Assert.Equal("Salmos 1:2", pasted.TextBoxes[0].Text);
        Assert.Equal(2, pasted.TextBoxes.Count);
        Assert.NotEqual(second.FontFamily, box.FontFamily);
    }

    [Fact]
    public void Pasting_a_format_finds_the_second_version_whatever_its_place()
    {
        var source = TwoVersions().GetOverride()!;
        var target = TwoVersions().GetOverride()!;

        // On the target the second version comes first and a box was added by hand.
        var reordered = target with
        {
            Boxes = [SermonVerses.SecondBoxOf(target)!, target.TextBoxes[0], SlideTextBox.Fresh("Nota")],
        };
        var pasted = SlideFormats.CopyFormat(source with
        {
            Boxes = source.TextBoxes.Select(b => b.SecondVersion ? b with { Color = "#00FF00" } : b).ToList(),
        }, reordered)!;

        Assert.Equal("#00FF00", SermonVerses.SecondBoxOf(pasted)!.Color);
        Assert.Equal("[PDT] otra 1", SermonVerses.SecondBoxOf(pasted)!.Text);
        Assert.Contains(pasted.TextBoxes, b => b.Text == "Nota");
        Assert.Contains(pasted.TextBoxes, b => b.Text == "Salmos 1:1");
    }

    [Fact]
    public void Pasting_on_a_verse_of_the_prueba_8_gives_it_the_box_with_its_own_words()
    {
        var source = TwoVersions().GetOverride()!;

        var pasted = SlideFormats.CopyFormat(source, OldTwoVersions())!;

        Assert.True(pasted.Verses!.SecondInBox);
        Assert.Equal("[PDT] otra 1", SermonVerses.SecondBoxOf(pasted)!.Text);
        Assert.Null(SermonVerses.Shown("texto 1", pasted).Secondary);
    }

    [Fact]
    public void A_verse_in_one_version_does_not_take_the_place_left_for_a_second()
    {
        var source = TwoVersions().GetOverride()!;
        var one = SermonSlides.FromVerses(Psalm1(2, 2), 1, "#FFFFFF", version: "NTV")[0].GetOverride()!;

        var pasted = SlideFormats.CopyFormat(source, one)!;

        Assert.Null(SermonVerses.SecondBoxOf(pasted));
        Assert.Equal(one.BoxHeight, pasted.BoxHeight);
        Assert.Equal(one.BoxY, pasted.BoxY);
    }

    [Fact]
    public void A_change_of_look_keeps_the_words_of_the_second_version()
    {
        var over = TwoVersions().GetOverride()!;
        over = over with
        {
            Boxes = over.TextBoxes.Select(b => b.SecondVersion ? b with { Text = "[PDT] corregido" } : b).ToList(),
        };

        var bible = SermonVerses.Relook(over, VerseLook.Bible, "#FFFFFF")!;
        var back = SermonVerses.Relook(bible, VerseLook.Sermon, "#FFFFFF")!;

        Assert.Equal("[PDT] corregido", SermonVerses.SecondBoxOf(bible)!.Text);
        Assert.Equal("[PDT] corregido", SermonVerses.SecondBoxOf(back)!.Text);
        Assert.Equal("Salmos 1:1", back.TextBoxes[0].Text);
        Assert.Single(back.TextBoxes, b => b.SecondVersion);
    }

    [Fact]
    public void A_design_lays_the_second_version_out_again_under_the_words()
    {
        var design = SermonDesigns.All.First(d => d.Layout == SermonLayout.Right);
        var over = TwoVersions().GetOverride()!;
        over = over with
        {
            Boxes = over.TextBoxes.Select(b => b.SecondVersion ? b with { Text = "[PDT] corregido", Y = 10 } : b).ToList(),
        };

        var dressed = SermonSlides.Restyle(over, "Versículo", design)!;
        var box = SermonVerses.SecondBoxOf(dressed)!;

        Assert.Equal("[PDT] corregido", box.Text);
        Assert.True(box.Y >= dressed.BoxY + dressed.BoxHeight);
        Assert.Equal(dressed.AlignH ?? HAlign.Center, box.AlignH);
        Assert.Single(dressed.TextBoxes, b => b.SecondVersion);
    }

    [Fact]
    public void Restoring_the_slide_keeps_the_words_of_the_second_version()
    {
        var over = TwoVersions().GetOverride()!;
        over = over with
        {
            BoxY = 0,
            Boxes = over.TextBoxes.Select(b => b.SecondVersion ? b with { Text = "[PDT] corregido", X = 0 } : b).ToList(),
        };

        var restored = SermonSlides.Restore("Versículo", over, "#FFFFFF")!;

        Assert.Equal("[PDT] corregido", SermonVerses.SecondBoxOf(restored)!.Text);
        Assert.Equal(TwoVersions().GetOverride()!.BoxY, restored.BoxY);
        Assert.Equal(2, restored.TextBoxes.Count);
    }

    [Fact]
    public void The_card_shows_the_versions_in_order()
    {
        var slide = TwoVersions();

        Assert.Equal("[NTV] texto 1\n[PDT] otra 1\nSalmos 1:1", SermonSlides.CardText(slide.Text, slide.GetOverride()));
    }
}
