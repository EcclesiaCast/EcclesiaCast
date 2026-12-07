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
}
