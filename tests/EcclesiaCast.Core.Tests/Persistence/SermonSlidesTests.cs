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
            if (format != SermonFormat.Title)
                Assert.Equal(design.Accent, over.TextBoxes.First().Color);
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
}
