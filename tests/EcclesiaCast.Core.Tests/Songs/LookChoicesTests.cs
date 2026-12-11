using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Tests.Songs;

public class LookChoicesTests
{
    private static SlideTheme Theme(int id, string name, ThemeKind kind = ThemeKind.Song, int? owner = null) =>
        new() { Id = id, Name = name, Kind = kind, OwnerSongId = owner, BackgroundColor = "#202020" };

    // ── Sermones ─────────────────────────────────────────────────

    [Fact]
    public void A_sermon_without_a_design_shows_itself_first_and_then_the_ten_designs()
    {
        var cards = LookChoices.ForSermon(Theme(1, "Principal"), followsMain: true);

        Assert.Equal(11, cards.Count);
        Assert.Equal(LookKind.AsItIs, cards[0].Kind);
        Assert.Equal("Tema principal", cards[0].Name);
        Assert.True(cards[0].IsSaved);
        Assert.True(cards[0].IsOn);
        Assert.All(cards.Skip(1), c => Assert.Equal(LookKind.Design, c.Kind));
        Assert.Single(cards, c => c.IsOn);
    }

    [Fact]
    public void A_sermon_wearing_a_design_has_that_card_marked_and_drawn_with_its_own_theme()
    {
        var design = SermonDesigns.All[4];
        var saved = design.ApplyTo(Theme(1, "Propio"));
        saved.MaxFontSize = 70; // retocado sin cambiar colores ni letra

        var cards = LookChoices.ForSermon(saved, followsMain: false);

        Assert.Equal(10, cards.Count);
        var mine = Assert.Single(cards, c => c.IsSaved);
        Assert.Equal(design, mine.Design);
        Assert.True(mine.IsOn);
        Assert.Same(saved, mine.Theme);
    }

    [Fact]
    public void A_design_chosen_and_not_saved_is_the_one_on()
    {
        var chosen = SermonDesigns.All[2];

        var cards = LookChoices.ForSermon(Theme(1, "Principal"), followsMain: true, pending: chosen);

        Assert.Equal(chosen, Assert.Single(cards, c => c.IsOn).Design);
        Assert.True(cards[0].IsSaved);
        Assert.False(cards[0].IsOn);
    }

    [Fact]
    public void Every_design_card_wears_its_design_over_the_saved_theme()
    {
        var saved = Theme(1, "Principal");
        saved.MaxFontSize = 77;

        foreach (var card in LookChoices.ForSermon(saved, followsMain: true).Where(c => c.Kind == LookKind.Design))
        {
            Assert.Equal(card.Design, SermonDesign.Of(card.Theme));
            Assert.Equal(77, card.Theme.MaxFontSize);
        }
    }

    // ── Canciones ────────────────────────────────────────────────

    [Fact]
    public void A_song_following_the_main_theme_has_it_marked_and_no_own_card()
    {
        var main = Theme(1, "Clásico");
        var shared = new[] { main, Theme(2, "Navidad"), Theme(3, "Biblia", ThemeKind.Bible), Theme(4, "De otra", owner: 99) };

        var cards = LookChoices.ForSong(SongThemeState.FollowsMain, main, main, shared);

        Assert.DoesNotContain(cards, c => c.Kind == LookKind.AsItIs);
        var on = Assert.Single(cards, c => c.IsOn);
        Assert.Equal(LookKind.MainTheme, on.Kind);
        Assert.Equal(["Navidad"], cards.Where(c => c.Kind == LookKind.SharedTheme).Select(c => c.Name));
        Assert.Equal(ThemePresets.All.Count, cards.Count(c => c.Kind == LookKind.Preset));
        Assert.Contains("«Clásico»", cards.Single(c => c.Kind == LookKind.MainTheme).Description);
    }

    [Fact]
    public void A_song_with_its_own_theme_shows_it_first_and_marked()
    {
        var own = Theme(9, "Tema propio de «Cristo vive»", owner: 5);
        own.TextColor = "#ABCDEF";

        var cards = LookChoices.ForSong(SongThemeState.Own, own, Theme(1, "Clásico"), [Theme(1, "Clásico")]);

        Assert.Equal(LookKind.AsItIs, cards[0].Kind);
        Assert.True(cards[0].IsOn);
        Assert.Same(own, cards[0].Theme);
        Assert.False(cards.Single(c => c.Kind == LookKind.MainTheme).IsSaved);
    }

    [Fact]
    public void A_song_using_another_theme_has_it_marked_even_if_it_is_a_bible_theme()
    {
        var bible = Theme(3, "Biblia grande", ThemeKind.Bible);

        var cards = LookChoices.ForSong(SongThemeState.Chosen, bible, Theme(1, "Clásico"), [Theme(1, "Clásico"), bible]);

        var on = Assert.Single(cards, c => c.IsOn);
        Assert.Equal(LookKind.SharedTheme, on.Kind);
        Assert.Equal(3, on.ThemeId);
    }

    [Fact]
    public void A_preset_is_a_song_theme_built_on_the_song_s_and_the_pending_one_is_on()
    {
        var saved = Theme(1, "Clásico");
        saved.Transition = SlideTransition.Zoom;
        var first = LookChoices.ForSong(SongThemeState.FollowsMain, saved, saved, [saved]);
        var pending = first.First(c => c.Kind == LookKind.Preset && c.Name == "Elegante");

        var cards = LookChoices.ForSong(SongThemeState.FollowsMain, saved, saved, [saved], pending);

        var on = Assert.Single(cards, c => c.IsOn);
        Assert.True(on.SameAs(pending));
        Assert.Equal(ThemeKind.Song, on.Theme.Kind);
        Assert.Equal(SlideTransition.Zoom, on.Theme.Transition);
        Assert.Equal("Plantillas listas", on.Group);
    }

    // ── Cómo queda cada diapositiva ──────────────────────────────

    [Fact]
    public void A_design_puts_the_titles_on_its_side_and_the_reference_on_the_other()
    {
        var right = SermonDesigns.All.First(d => d.Layout == SermonLayout.Right);
        var points = SermonSlides.Create(SermonFormat.TitlePointsAndText, "#FFFFFF", "La fe");
        var verse = SermonSlides.Create(SermonFormat.Verse, "#FFFFFF");

        var dressedPoints = SermonSlides.Restyle(points.GetOverride(), points.Label, right)!;
        var dressedVerse = SermonSlides.Restyle(verse.GetOverride(), verse.Label, right)!;

        Assert.Equal(HAlign.Right, dressedPoints.AlignH);
        Assert.All(dressedPoints.TextBoxes, b => Assert.Equal(HAlign.Right, b.AlignH));
        Assert.Equal(right.Part(SermonPartKind.Heading).Color, dressedPoints.TextBoxes[0].Color);
        Assert.Equal(HAlign.Right, dressedVerse.AlignH);
        Assert.Equal(HAlign.Left, dressedVerse.TextBoxes[0].AlignH);

        // Since tanda I the design also places and letters each block; what is written stays.
        var heading = right.Part(SermonPartKind.Heading);
        Assert.Equal(["La fe", "Texto"], dressedPoints.TextBoxes.Select(b => b.Text));
        Assert.Equal((heading.X, heading.Y, heading.Size, heading.Fill),
            (dressedPoints.TextBoxes[0].X, dressedPoints.TextBoxes[0].Y, dressedPoints.TextBoxes[0].FontSize,
                dressedPoints.TextBoxes[0].Fill));
    }

    [Fact]
    public void Restyle_leaves_a_bible_verse_and_the_boxes_added_by_hand_alone()
    {
        var centred = SermonDesigns.All.First(d => d.Layout == SermonLayout.Centered);
        var bible = new SlideOverride(Verses: new SlideVerses("p", 43, "Juan", 3, 16, 16, 1, VerseLook.Bible, "RVR"));
        var title = SermonSlides.Create(SermonFormat.TitleAndText, "#FFFFFF", "La fe").GetOverride()!;
        var extra = new SlideTextBox("a mano", 0, 0, 100, 100, AlignH: HAlign.Left);
        var withExtra = title with { Boxes = [.. title.TextBoxes, extra] };

        Assert.Same(bible, SermonSlides.Restyle(bible, "Versículo", centred));
        var dressed = SermonSlides.Restyle(withExtra, "Texto", centred)!;
        Assert.Equal(HAlign.Center, dressed.TextBoxes[0].AlignH);
        Assert.Equal(HAlign.Left, dressed.TextBoxes[1].AlignH);
        Assert.Equal(centred.TextColor, dressed.TextBoxes[1].Color);
    }

    [Fact]
    public void Going_back_takes_the_saved_colours_and_sides_and_keeps_what_was_written()
    {
        var saved = SermonSlides.Create(SermonFormat.TitleAndPoints, "#FFFFFF", "La fe").GetOverride()!;
        var other = SermonSlides.Restyle(saved, "Puntos", SermonDesigns.All.First(d => d.Layout == SermonLayout.Right))!;
        var written = other with { Boxes = [other.TextBoxes[0] with { Text = "La esperanza" }] };

        var back = SermonSlides.TakeLookFrom(written, saved)!;

        Assert.Equal("La esperanza", back.TextBoxes[0].Text);
        Assert.Equal(saved.TextBoxes[0].Color, back.TextBoxes[0].Color);
        Assert.Equal(saved.TextBoxes[0].AlignH, back.TextBoxes[0].AlignH);
        Assert.Equal(saved.AlignH, back.AlignH);
        Assert.Same(written, SermonSlides.TakeLookFrom(written, null));
    }

    [Fact]
    public void A_card_dresses_a_slide_by_its_kind()
    {
        var over = SermonSlides.Create(SermonFormat.TitleAndText, "#FFFFFF", "La fe").GetOverride();
        var cards = LookChoices.ForSermon(Theme(1, "Principal"), followsMain: true);
        var design = cards.First(c => c.Kind == LookKind.Design);
        var song = LookChoices.ForSong(SongThemeState.FollowsMain, Theme(1, "P"), Theme(1, "P"), []);

        Assert.Equal(design.Design!.Part(SermonPartKind.Heading).Color, design.Dress(over, over, "Texto")!.TextBoxes[0].Color);
        Assert.Same(over, cards[0].Dress(over, over, "Texto"));
        Assert.All(song, c => Assert.Same(over, c.Dress(over, null, "Coro")));
    }

    // ── Las diapositivas de muestra ──────────────────────────────

    [Fact]
    public void A_sermon_shows_the_first_slide_of_each_kind()
    {
        string?[] labels = ["Título", "Puntos", "Puntos y texto", "Versículo", "Versículo", "Título", "Texto"];

        Assert.Equal([0, 1, 3, 6], LookSamples.Pick(labels, selected: 0, sermon: true));
    }

    [Fact]
    public void The_slide_chosen_in_the_editor_is_always_shown()
    {
        string?[] labels = ["Título", "Puntos", "Versículo", "Texto", "Versículo", "Título"];

        Assert.Equal([0, 1, 2, 5], LookSamples.Pick(labels, selected: 5, sermon: true));
    }

    [Fact]
    public void A_song_shows_each_part_once()
    {
        string?[] labels = ["Verso 1", "Coro", "Verso 2", "Coro", "Puente", "Final"];

        Assert.Equal([0, 1, 4, 5], LookSamples.Pick(labels, selected: 0, sermon: false));
        Assert.Equal([0, 1, 2], LookSamples.Pick(labels, selected: 2, sermon: false, max: 3));
    }

    [Fact]
    public void A_new_sermon_is_judged_on_examples_of_what_it_lacks()
    {
        Assert.Equal([SermonFormat.TitleAndPoints, SermonFormat.Verse], LookSamples.MissingKinds(["Título"]));
        Assert.Empty(LookSamples.MissingKinds(["Título", "Puntos y texto", "Versículo"]));

        var verse = LookSamples.Example(SermonFormat.Verse, "#FFFFFF", "El buen pastor");
        var title = LookSamples.Example(SermonFormat.Title, "#FFFFFF", "El buen pastor");
        Assert.Equal("Salmo 23:1", verse.GetOverride()!.TextBoxes[0].Text);
        Assert.Equal("Versículo", verse.Label);
        Assert.Equal("El buen pastor", title.Text);
    }
}
