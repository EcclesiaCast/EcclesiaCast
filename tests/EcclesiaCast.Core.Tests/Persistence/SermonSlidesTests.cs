using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Core.Tests.Persistence;

public class SermonSlidesTests
{
    [Fact]
    public void Blank_slide_has_no_words_and_no_design()
    {
        var slide = SermonSlides.Create(SermonFormat.Blank, "#FFFFFF");

        Assert.Equal(string.Empty, slide.Text);
        Assert.Null(slide.GetOverride());
    }

    [Fact]
    public void Every_other_format_fits_the_canvas_and_uses_the_theme_colour()
    {
        foreach (var (format, _) in SermonSlides.Formats.Where(f => f.Format != SermonFormat.Blank))
        {
            var over = SermonSlides.Create(format, "#112233").GetOverride()!;

            Assert.True(over.HasBox);
            Assert.True(over.BoxX + over.BoxWidth <= 1920 && over.BoxY + over.BoxHeight <= 1080);
            Assert.All(over.TextBoxes, b =>
            {
                Assert.True(b.X + b.Width <= 1920 && b.Y + b.Height <= 1080);
                Assert.Equal("#112233", b.Color);
            });
        }
    }

    [Fact]
    public void The_card_reads_from_top_to_bottom()
    {
        var slide = SermonSlides.Create(SermonFormat.TitlePointsAndText, "#FFFFFF", "La fe");

        var card = SermonSlides.CardText(slide.Text, slide.GetOverride());

        Assert.StartsWith("La fe\n• Primer punto", card);
        Assert.EndsWith("Texto", card);
    }

    [Fact]
    public void Toggle_marks_the_touched_lines_and_unmarks_them_again()
    {
        var marked = Bullets.Toggle("uno\n\ndos\ntres", 0, 8);

        Assert.Equal("• uno\n\n• dos\ntres", marked.Text);
        Assert.Equal("uno\n\ndos\ntres", Bullets.Toggle(marked.Text, marked.Start, marked.Length).Text);
    }

    [Fact]
    public void Toggle_on_an_empty_text_starts_a_list() =>
        Assert.Equal("• ", Bullets.Toggle("", 0, 0).Text);

    [Fact]
    public void Enter_continues_the_list_and_an_empty_bullet_ends_it()
    {
        var next = Bullets.Enter("• uno", 5)!.Value;
        Assert.Equal(("• uno\n• ", 8), next);

        var ended = Bullets.Enter(next.Text, next.Caret)!.Value;
        Assert.Equal(("• uno\n", 6), ended);

        Assert.Null(Bullets.Enter("sin viñeta", 3));
        Assert.Null(Bullets.Enter("• uno", 0));
    }

    [Fact]
    public void Points_are_the_bulleted_lines() =>
        Assert.Equal(["uno", "dos"], Bullets.Points("Título\r\n• uno\r\n• \r\n• dos"));

    [Fact]
    public void Numbers_count_from_one_skip_empty_lines_and_come_off_again()
    {
        var numbered = Bullets.Toggle("uno\n\ndos\ntres", 0, 13, numbered: true);

        Assert.Equal("1. uno\n\n2. dos\n3. tres", numbered.Text);
        Assert.Equal("uno\n\ndos\ntres",
            Bullets.Toggle(numbered.Text, numbered.Start, numbered.Length, numbered: true).Text);
    }

    [Fact]
    public void A_bulleted_list_turns_into_a_numbered_one_and_back()
    {
        var numbered = Bullets.Toggle("• uno\n• dos", 0, 11, numbered: true);
        Assert.Equal("1. uno\n2. dos", numbered.Text);

        Assert.Equal("• uno\n• dos", Bullets.Toggle(numbered.Text, 0, numbered.Text.Length).Text);
    }

    [Fact]
    public void Enter_on_a_numbered_line_gives_the_next_number_and_an_empty_one_ends_the_list()
    {
        var next = Bullets.Enter("1. uno", 6)!.Value;
        Assert.Equal(("1. uno\n2. ", 10), next);

        Assert.Equal(("1. uno\n", 7), Bullets.Enter(next.Text, next.Caret)!.Value);
        Assert.Equal(["uno", "dos"], Bullets.Points("Título\n1. uno\n2) dos"));
    }

    [Fact]
    public void Title_and_text_has_a_heading_and_a_text_box()
    {
        var slide = SermonSlides.Create(SermonFormat.TitleAndText, "#FFFFFF", "La fe");
        var over = slide.GetOverride()!;

        Assert.Equal("La fe", over.TextBoxes.Single().Text);
        Assert.Equal("La fe\nEscribí o pegá el texto", SermonSlides.CardText(slide.Text, over));
    }

    [Fact]
    public void Every_design_fits_the_canvas_and_gives_the_titles_its_accent()
    {
        Assert.Equal(10, SermonDesigns.All.Count);
        foreach (var design in SermonDesigns.All)
        foreach (var (format, _) in SermonSlides.Formats.Where(f => f.Format != SermonFormat.Blank))
        {
            var over = SermonSlides.Create(format, design.TextColor, "Título", design).GetOverride()!;

            Assert.True(over.BoxX + over.BoxWidth <= 1920 && over.BoxY + over.BoxHeight <= 1080);
            Assert.All(over.TextBoxes, b => Assert.True(b.X + b.Width <= 1920 && b.Y + b.Height <= 1080));
            // An announcement with a QR has its own places and no heading box.
            if (format is not (SermonFormat.Title or SermonFormat.QrAnnouncement))
                Assert.Equal(design.Part(format == SermonFormat.Verse ? SermonPartKind.Reference : SermonPartKind.Heading).Color,
                    over.TextBoxes.First().Color);
        }
    }

    [Fact]
    public void A_theme_wearing_a_design_is_known_by_it()
    {
        var design = SermonDesigns.All[3];
        var theme = design.ApplyTo(Core.Themes.SlideTheme.Fallback);

        Assert.Equal(design, SermonDesign.Of(theme));
        var touched = theme.Clone();
        touched.TextColor = "#123456";
        Assert.Null(SermonDesign.Of(touched));
    }

    [Fact]
    public void Recolor_changes_titles_and_leaves_the_words_and_places()
    {
        var design = SermonDesigns.All[1];
        var slide = SermonSlides.Create(SermonFormat.TitlePointsAndText, "#FFFFFF", "La fe");
        var before = slide.GetOverride()!;

        var after = SermonSlides.Recolor(before, design)!;

        Assert.Equal(design.Accent, after.TextBoxes[0].Color);
        Assert.Equal(design.TextColor, after.TextBoxes[1].Color);
        Assert.Equal(before.TextBoxes.Select(b => (b.Text, b.X, b.Y)), after.TextBoxes.Select(b => (b.Text, b.X, b.Y)));
    }

    [Fact]
    public void Verses_make_one_slide_each_or_are_joined_in_pairs()
    {
        var verses = Enumerable.Range(3, 5)
            .Select(v => new Core.Abstractions.BibleVerseResult(43, "Juan", 2, v, $"texto {v}"))
            .ToList();

        var each = SermonSlides.FromVerses(verses, 1, "#FFFFFF");
        Assert.Equal(5, each.Count);
        Assert.Equal("texto 3", each[0].Text);
        Assert.Equal("Juan 2:3", each[0].GetOverride()!.TextBoxes.Single().Text);

        var pairs = SermonSlides.FromVerses(verses, 2, "#FFFFFF");
        Assert.Equal(3, pairs.Count);
        Assert.Equal("texto 3 texto 4", pairs[0].Text);
        Assert.Equal("Juan 2:3-4", pairs[0].GetOverride()!.TextBoxes.Single().Text);
        Assert.Equal("Juan 2:7", pairs[2].GetOverride()!.TextBoxes.Single().Text);
    }

    [Fact]
    public void A_point_becomes_a_title_slide()
    {
        var slide = SermonSlides.PointAsTitle("Primer punto", "#FFFFFF");

        Assert.Equal("Primer punto", slide.Text);
        Assert.Equal("Título", slide.Label);
    }

    // ── Separar puntos en orden ──────────────────────────────────

    private static List<SongSection> SermonWithPoints(string text = "• Uno\n• Dos\n• Tres") =>
    [
        SermonSlides.Create(SermonFormat.Title, "#FFFFFF", "La fe"),
        new SongSection { Label = "Puntos", Text = text },
        SermonSlides.Create(SermonFormat.Verse, "#FFFFFF"),
    ];

    /// <summary>Separates a point as the program does: at the place it gets.</summary>
    private static void Separate(List<SongSection> sections, string point)
    {
        var pointsIndex = sections.FindIndex(s => s.Label == "Puntos");
        sections.Insert(SermonSlides.WhereToSeparate(sections, pointsIndex, point),
            SermonSlides.PointAsTitle(point, "#FFFFFF"));
    }

    private static string[] Texts(List<SongSection> sections) => sections.Select(s => s.Text).ToArray();

    [Fact]
    public void Separating_the_third_then_the_second_keeps_the_order_of_the_points()
    {
        var sections = SermonWithPoints();

        Separate(sections, "Tres");
        Separate(sections, "Dos");

        Assert.Equal(["La fe", "• Uno\n• Dos\n• Tres", "Dos", "Tres", "Escribí o pegá el versículo"], Texts(sections));
    }

    [Fact]
    public void Separating_in_any_order_ends_in_the_order_of_the_points()
    {
        var sections = SermonWithPoints();

        Separate(sections, "Uno");
        Separate(sections, "Tres");
        Separate(sections, "Dos");

        Assert.Equal(["Uno", "Dos", "Tres"], Texts(sections)[2..5]);
    }

    [Fact]
    public void A_point_goes_right_after_its_slide_when_nothing_was_separated()
    {
        var sections = SermonWithPoints("1. Uno\n2. Dos");

        Assert.Equal(2, SermonSlides.WhereToSeparate(sections, 1, "Dos"));
    }

    [Fact]
    public void A_title_that_is_not_one_of_the_points_is_not_skipped()
    {
        var sections = SermonWithPoints();
        sections.Insert(2, SermonSlides.Create(SermonFormat.Title, "#FFFFFF", "Otra cosa"));

        Assert.Equal(2, SermonSlides.WhereToSeparate(sections, 1, "Tres"));
    }

    // ── Restablecer diapositiva ──────────────────────────────────

    [Theory]
    [InlineData("Título", SermonFormat.Title)]
    [InlineData("Texto", SermonFormat.TitleAndText)]
    [InlineData("Puntos", SermonFormat.TitleAndPoints)]
    [InlineData("Puntos y texto", SermonFormat.TitlePointsAndText)]
    [InlineData("Versículo", SermonFormat.Verse)]
    public void The_label_says_the_format(string label, SermonFormat format)
    {
        Assert.Equal(format, SermonSlides.FormatOf(label));
        Assert.Equal(label, SermonSlides.Create(format, "#FFFFFF").Label);
    }

    [Fact]
    public void A_slide_without_a_format_has_nothing_to_go_back_to()
    {
        Assert.Null(SermonSlides.FormatOf("Diapositiva"));
        Assert.Null(SermonSlides.Restore("Diapositiva", null, "#FFFFFF"));
        Assert.Null(SermonSlides.Restore("Coro", null, "#FFFFFF"));
    }

    [Fact]
    public void Restoring_a_moved_title_slide_puts_its_boxes_back_and_keeps_the_words()
    {
        var slide = SermonSlides.Create(SermonFormat.TitleAndText, "#FFFFFF", "La gracia");
        var original = slide.GetOverride()!;
        var moved = original with
        {
            BoxX = 0, BoxY = 0, FontSize = 20,
            Boxes = [original.TextBoxes[0] with { X = 900, Y = 900, FontSize = 30, Text = "La gracia de Dios" }],
        };

        var restored = SermonSlides.Restore(slide.Label, moved, "#FFFFFF")!;

        Assert.Equal(original.BoxX, restored.BoxX);
        Assert.Equal(original.BoxY, restored.BoxY);
        Assert.Equal(original.FontSize, restored.FontSize);
        var title = Assert.Single(restored.TextBoxes);
        Assert.Equal(original.TextBoxes[0] with { Text = "La gracia de Dios" }, title);
    }

    [Fact]
    public void Restoring_a_verse_keeps_its_reference_and_a_points_slide_its_text_box()
    {
        var verse = SermonSlides.Create(SermonFormat.Verse, "#FFFFFF");
        var verseOver = verse.GetOverride()!;
        var restoredVerse = SermonSlides.Restore("Versículo",
            verseOver with { Boxes = [verseOver.TextBoxes[0] with { Text = "Juan 3:16", Y = 0 }] }, "#FFFFFF")!;
        Assert.Equal("Juan 3:16", restoredVerse.TextBoxes.Single().Text);
        Assert.Equal(verseOver.TextBoxes[0].Y, restoredVerse.TextBoxes.Single().Y);

        var points = SermonSlides.Create(SermonFormat.TitlePointsAndText, "#FFFFFF", "Tema");
        var pointsOver = points.GetOverride()!;
        var restoredPoints = SermonSlides.Restore("Puntos y texto",
            pointsOver with { Boxes = [pointsOver.TextBoxes[0], pointsOver.TextBoxes[1] with { Text = "Mi nota", FontSize = 10 }] },
            "#FFFFFF")!;
        Assert.Equal(["Tema", "Mi nota"], restoredPoints.TextBoxes.Select(b => b.Text));
        Assert.Equal(pointsOver.TextBoxes[1].FontSize, restoredPoints.TextBoxes[1].FontSize);
    }

    [Fact]
    public void Restoring_a_slide_turned_into_plain_text_brings_back_its_title_box()
    {
        // «Restablecer» used to leave it as text alone: the title box comes back with its sample words.
        var restored = SermonSlides.Restore("Puntos", null, "#FFFFFF")!;

        Assert.True(restored.HasBox);
        Assert.Equal("Título", restored.TextBoxes.Single().Text);
    }

    [Fact]
    public void Restoring_keeps_boxes_added_by_hand_and_follows_the_design()
    {
        var design = SermonDesigns.All.First(d => d.Layout == SermonLayout.Right);
        var slide = SermonSlides.Create(SermonFormat.Title, "#FFFFFF", "Hola");
        var extra = new Core.Presentation.SlideTextBox("Serie: Romanos", 10, 10, 400, 80);
        var restored = SermonSlides.Restore("Título", slide.GetOverride()! with { Boxes = [extra] }, "#FFFFFF", design)!;

        Assert.Equal(extra, restored.TextBoxes.Single());
        Assert.Equal(Core.Themes.HAlign.Right, restored.AlignH);
    }
}
