using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Tests.Songs;

/// <summary>The sermon designs redone in tanda I (10/12/2026) and what the design editor leaves.</summary>
public class SermonDesignTests
{
    private static SlideTheme Theme() => new() { Id = 1, Name = "Propio", Transition = SlideTransition.Zoom };

    // ── Los diez diseños ─────────────────────────────────────────

    [Fact]
    public void The_ten_designs_are_different_from_one_another()
    {
        var all = SermonDesigns.All;

        Assert.Equal(10, all.Count);
        Assert.Equal(all.Count, all.Select(d => d.Name).Distinct().Count());
        Assert.Equal(all.Count, all.Select(d => (d.Background, d.Background2)).Distinct().Count());
        Assert.True(all.Count(d => d.Background2 is not null) >= 8, "casi todos con degradé");
        Assert.True(all.Select(d => d.TitleFont ?? d.Font).Distinct().Count() >= 6, "letras distintas");
        Assert.Contains(all, d => d.Layout == SermonLayout.Centered);
        Assert.Contains(all, d => d.Layout == SermonLayout.Right);
        Assert.Contains(all, d => SermonDesign.IsLight(d.Background));
    }

    [Fact]
    public void Every_design_sets_its_titles_apart_with_a_card_or_a_stroke()
    {
        foreach (var design in SermonDesigns.All.Where(d => d.Name != "Alto contraste"))
        {
            var title = design.Part(SermonPartKind.Title);
            var heading = design.Part(SermonPartKind.Heading);
            Assert.True(title.Fill is not null || title.BarPlace != BarPlace.None
                        || heading.Fill is not null || heading.BarPlace != BarPlace.None, design.Name);
        }
    }

    [Fact]
    public void Every_design_reads_from_the_back_of_the_room()
    {
        foreach (var design in SermonDesigns.All)
        {
            var backgrounds = new[] { design.Background, design.Background2 ?? design.Background };
            foreach (var kind in Enum.GetValues<SermonPartKind>())
            {
                var part = design.Part(kind);
                var needed = kind is SermonPartKind.Body or SermonPartKind.Verse ? 4.5 : 3.0;
                if (part.Fill is { Length: 9 } fill && fill.StartsWith("#FF", StringComparison.OrdinalIgnoreCase))
                {
                    Assert.True(Contrast(part.Color, "#" + fill[3..]) >= needed, $"{design.Name} {kind} sobre su cuadro");
                    continue;
                }
                if (part.Fill is not null && part.Fill.Length == 7)
                {
                    Assert.True(Contrast(part.Color, part.Fill) >= needed, $"{design.Name} {kind} sobre su cuadro");
                    continue;
                }
                if (part.Fill is not null)
                    continue; // a see-through card: it only darkens or lightens what is behind

                foreach (var background in backgrounds)
                    Assert.True(Contrast(part.Color, background) >= needed,
                        $"{design.Name} {kind}: {part.Color} sobre {background} = {Contrast(part.Color, background):0.00}");
            }
        }
    }

    [Fact]
    public void Every_block_of_every_design_fits_the_screen()
    {
        foreach (var design in SermonDesigns.All)
        foreach (var kind in Enum.GetValues<SermonPartKind>())
        {
            var part = design.Part(kind);
            Assert.InRange(part.X, 0, 1920);
            Assert.InRange(part.Y, 0, 1080);
            Assert.True(part.X + part.Width <= 1920 && part.Y + part.Height <= 1080, $"{design.Name} {kind}");
            Assert.InRange(part.Size, 40, 200);
        }
    }

    // ── El tema que lleva el diseño ──────────────────────────────

    [Fact]
    public void A_theme_wearing_a_design_knows_it_and_keeps_what_belongs_to_the_theme()
    {
        foreach (var design in SermonDesigns.All)
        {
            var theme = design.ApplyTo(Theme());

            Assert.Same(design, SermonDesign.Of(theme));
            Assert.Equal(design.Background2, theme.BackgroundColor2);
            Assert.Equal(SlideTransition.Zoom, theme.Transition);
            Assert.Equal(1, theme.Id);
        }
    }

    [Fact]
    public void A_retouched_design_comes_back_as_it_was_saved()
    {
        var start = SermonDesigns.All[4];
        var retouched = start.With(SermonPartKind.Title, start.Part(SermonPartKind.Title) with { Size = 99, Color = "#ABCDEF" })
            with { Name = "Vino (retocado)", Transparent = true };

        var theme = retouched.ApplyTo(Theme());
        var back = SermonDesign.Of(theme);

        Assert.Equal(retouched, back);
        Assert.Equal(99, back!.Part(SermonPartKind.Title).Size);
        Assert.True(theme.TransparentBackground);
        Assert.DoesNotContain(back, SermonDesigns.All);
    }

    [Fact]
    public void A_design_touched_up_in_Temas_is_no_longer_known()
    {
        var theme = SermonDesigns.All[1].ApplyTo(Theme());
        theme.BackgroundColor = "#123456";

        Assert.Null(SermonDesign.Of(theme));
        Assert.Null(SermonDesign.FromJson("{ no es un diseño"));
    }

    [Fact]
    public void An_old_sermon_without_the_design_written_is_known_by_its_letter_and_colours()
    {
        var plain = SermonDesigns.All.Single(d => d.Background2 is null);
        var theme = plain.ApplyTo(Theme());
        theme.DesignJson = null;

        Assert.Same(plain, SermonDesign.Of(theme));
    }

    // ── Las diapositivas ─────────────────────────────────────────

    [Fact]
    public void Restyle_puts_each_block_where_the_design_says_and_keeps_the_words()
    {
        var design = SermonDesigns.All.Single(d => d.Name == "Cartel");
        var slide = SermonSlides.Create(SermonFormat.TitleAndPoints, "#FFFFFF", "La fe");
        var written = slide.GetOverride()! with
        {
            Boxes = [slide.GetOverride()!.TextBoxes[0] with { Text = "La esperanza" }, new SlideTextBox("a mano", 10, 10, 300, 80, Bold: true)],
        };

        var dressed = SermonSlides.Restyle(written, "Puntos", design)!;
        var body = design.Part(SermonPartKind.Body);
        var heading = design.Part(SermonPartKind.Heading);

        Assert.Equal((body.X, body.Y, body.Width, body.Height, body.Size), (dressed.BoxX, dressed.BoxY, dressed.BoxWidth, dressed.BoxHeight, dressed.FontSize));
        Assert.Equal("La esperanza", dressed.TextBoxes[0].Text);
        Assert.Equal(heading.Fill, dressed.TextBoxes[0].Fill);
        Assert.Equal(TextCase.Upper, dressed.TextBoxes[0].Case);
        Assert.Equal((10.0, 10.0, "a mano"), (dressed.TextBoxes[1].X, dressed.TextBoxes[1].Y, dressed.TextBoxes[1].Text));
        Assert.Equal(design.Accent, dressed.TextBoxes[1].Color);
    }

    [Fact]
    public void The_title_slide_takes_the_card_and_the_stroke_of_the_design()
    {
        var bosque = SermonDesigns.All.Single(d => d.Name == "Bosque");

        var title = SermonSlides.Create(SermonFormat.Title, "#FFFFFF", "Hola", bosque).GetOverride()!;

        Assert.Equal(BarPlace.Left, title.BarPlace);
        Assert.Equal(bosque.Accent, title.Bar);
        Assert.Equal(bosque.Part(SermonPartKind.Title).Size, title.FontSize);
    }

    [Fact]
    public void Points_and_text_keep_the_text_box_under_the_points_inside_the_screen()
    {
        foreach (var design in SermonDesigns.All)
        {
            var over = SermonSlides.Create(SermonFormat.TitlePointsAndText, "#FFFFFF", "La fe", design).GetOverride()!;
            var note = over.TextBoxes[1];

            Assert.True(note.Y >= over.BoxY + over.BoxHeight - 1, design.Name);
            Assert.True(note.Y + note.Height <= 1080, design.Name);
            Assert.Null(note.Fill);
        }
    }

    [Fact]
    public void Going_back_brings_back_the_whole_look_of_the_slide_as_saved()
    {
        var saved = SermonSlides.Create(SermonFormat.Verse, "#FFFFFF").GetOverride()!;
        var other = SermonSlides.Restyle(saved, "Versículo", SermonDesigns.All[1])!;
        var written = other with { Boxes = [other.TextBoxes[0] with { Text = "Juan 3:16" }, SlideTextBox.Fresh("nuevo")] };

        var back = SermonSlides.TakeLookFrom(written, saved)!;

        Assert.Equal((saved.BoxX, saved.FontSize, saved.Fill), (back.BoxX, back.FontSize, back.Fill));
        Assert.Equal(saved.TextBoxes[0] with { Text = "Juan 3:16" }, back.TextBoxes[0]);
        Assert.Equal("nuevo", back.TextBoxes[1].Text);
    }

    // ── «Sin fondo» en la galería ────────────────────────────────

    [Fact]
    public void Without_background_off_leaves_the_cards_as_they_are()
    {
        var cards = LookChoices.ForSermon(Theme(), followsMain: true);

        Assert.Same(cards, LookChoices.WithoutBackground(cards, on: false));
    }

    [Fact]
    public void Without_background_takes_every_background_off_and_a_design_remembers_it()
    {
        var saved = SermonDesigns.All[2].ApplyTo(Theme());
        var cards = LookChoices.ForSermon(saved, followsMain: false);

        var clear = LookChoices.WithoutBackground(cards, on: true);

        Assert.All(clear, c => Assert.True(c.Theme.TransparentBackground));
        var mine = clear.Single(c => c.IsOn);
        Assert.False(mine.IsSaved);
        Assert.True(mine.Design!.Transparent);
        Assert.Equal(mine.Design, SermonDesign.Of(mine.Theme));
        Assert.All(clear, c => Assert.False(c.Retouched));
    }

    [Fact]
    public void Without_background_on_a_shared_theme_makes_it_the_song_s_own()
    {
        var main = new SlideTheme { Id = 1, Name = "Clásico" };
        var cards = LookChoices.ForSong(SongThemeState.FollowsMain, main, main, [main]);

        var clear = LookChoices.WithoutBackground(cards, on: true);

        var mainCard = clear.Single(c => c.Kind == LookKind.MainTheme);
        Assert.True(mainCard.Retouched);
        Assert.False(mainCard.IsSaved);
        Assert.False(main.TransparentBackground);
        Assert.All(clear.Where(c => c.Kind == LookKind.Preset), c => Assert.False(c.Retouched));

        // A look already without background is the very same card.
        var sobreVideo = cards.Single(c => c.Name == "Sobre video");
        Assert.Same(sobreVideo, clear.Single(c => c.Name == "Sobre video"));
    }

    [Fact]
    public void A_sermon_with_a_retouched_design_shows_it_first_as_it_is()
    {
        var retouched = SermonDesigns.All[0] with { Name = "Amanecer (retocado)", Accent = "#00FF00" };

        var cards = LookChoices.ForSermon(retouched.ApplyTo(Theme()), followsMain: false);

        Assert.Equal(11, cards.Count);
        Assert.Equal(LookKind.AsItIs, cards[0].Kind);
        Assert.Equal("Amanecer (retocado)", cards[0].Name);
        Assert.True(cards[0].IsOn);
        Assert.False(cards.Single(c => c.Name == "Amanecer").IsSaved);
    }

    // ── Las diapositivas del editor ──────────────────────────────

    [Fact]
    public void The_design_editor_shows_the_first_title_points_and_verse()
    {
        string?[] labels = ["Título", "Versículo", "Puntos y texto", "Versículo", "Título"];

        Assert.Equal([0, 2, 3], LookSamples.ForDesign(labels, i => i == 1));
        Assert.Equal([0, -1, -1], LookSamples.ForDesign(["Título"]));
    }

    // ── Plantillas de canciones ──────────────────────────────────

    [Fact]
    public void The_song_templates_come_without_the_caption_and_the_bible_keeps_it()
    {
        foreach (var preset in ThemePresets.All)
        {
            Assert.False(preset.ApplyTo(new SlideTheme { Kind = ThemeKind.Song }).ShowCaption, preset.Name);
            Assert.True(preset.ApplyTo(new SlideTheme { Kind = ThemeKind.Bible }).ShowCaption, preset.Name);
        }

        Assert.True(ThemePresets.All.Count(p => p.ApplyTo(new SlideTheme()).BackgroundColor2 is not null) >= 6);
    }

    [Fact]
    public void A_template_takes_off_the_design_of_a_sermon()
    {
        var sermon = SermonDesigns.All[0].ApplyTo(Theme());

        var song = ThemePresets.All[0].ApplyTo(sermon);

        Assert.Null(song.DesignJson);
        Assert.Null(SermonDesign.Of(song));
    }

    // ── Contraste (WCAG) ─────────────────────────────────────────

    private static double Contrast(string a, string b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminance(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length == 8)
            hex = hex[2..];
        double Channel(int i)
        {
            var c = Convert.ToInt32(hex.Substring(i, 2), 16) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(0) + 0.7152 * Channel(2) + 0.0722 * Channel(4);
    }
}
