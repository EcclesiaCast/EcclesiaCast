using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Tests.Updates;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Tests.Songs;

public class QrAnnouncementTests
{
    private const string Link = "https://example.org/ofrendas";

    private static SongSection Slide(string text = "Gracias por dar", SermonDesign? design = null) =>
        SermonSlides.QrAnnouncement("Tiempo de ofrendas", text, Link, "#FFFFFF", design);

    private static SlideTextBox Code(SlideOverride over) => Assert.Single(over.TextBoxes, b => b.Qr);

    [Fact]
    public void An_announcement_has_its_title_text_and_code()
    {
        var slide = Slide();
        var over = slide.GetOverride()!;

        Assert.Equal("Tiempo de ofrendas", slide.Text);
        Assert.Equal(SermonFormat.QrAnnouncement, SermonSlides.FormatOf(slide.Label));
        Assert.Equal("Gracias por dar", over.TextBoxes[0].Text);
        Assert.Equal(Link, Code(over).Text);
    }

    [Fact]
    public void Every_design_keeps_the_boxes_on_the_screen_and_apart()
    {
        foreach (var design in SermonDesigns.Known)
        {
            foreach (var text in new[] { "Gracias por dar", "" })
            {
                var over = Slide(text, design).GetOverride()!;
                var code = Code(over);
                var title = new SlideTextBox("t", over.BoxX!.Value, over.BoxY!.Value, over.BoxWidth!.Value,
                    over.BoxHeight!.Value);

                Assert.False(code.Overlaps(title), $"{design.Name}: el QR pisa el título");
                if (text.Length > 0)
                    Assert.False(code.Overlaps(over.TextBoxes[0]), $"{design.Name}: el QR pisa el texto");
                Assert.InRange(code.X + code.Width, 0, 1920);
                Assert.InRange(code.Y + code.Height, 0, 1080);
                Assert.True(Math.Min(code.Width, code.Height) >= 600, $"{design.Name}: QR chico");
            }
        }
    }

    [Fact]
    public void Changing_the_design_moves_the_code_and_keeps_what_is_written()
    {
        var slide = Slide(design: SermonDesigns.ForQr.Single(d => d.Qr == QrPlace.Left));
        var left = Code(slide.GetOverride()!);
        var below = SermonDesigns.ForQr.Single(d => d.Qr == QrPlace.Below);

        var restyled = SermonSlides.Restyle(slide.GetOverride(), slide.Label, below)!;

        Assert.NotEqual(left.X, Code(restyled).X);
        Assert.Equal(Link, Code(restyled).Text);
        Assert.Equal("Gracias por dar", restyled.TextBoxes[0].Text);
    }

    [Fact]
    public void Resetting_the_slide_keeps_the_link_and_the_text()
    {
        var slide = Slide();
        var over = slide.GetOverride()!;
        var moved = over with { Boxes = over.TextBoxes.Select(b => b with { X = 5 }).ToList() };

        var restored = SermonSlides.Restore(slide.Label, moved, "#FFFFFF")!;

        Assert.Equal(Link, Code(restored).Text);
        Assert.Equal(Code(over).X, Code(restored).X);
        Assert.Equal("Gracias por dar", restored.TextBoxes[0].Text);
    }

    [Fact]
    public void The_link_is_not_among_the_words_of_the_slide()
    {
        var slide = Slide();

        var words = SermonSlides.CardText(slide.Text, slide.GetOverride());

        Assert.Equal("Tiempo de ofrendas\nGracias por dar", words);
    }

    [Fact]
    public void The_code_is_saved_with_the_slide()
    {
        var back = new SongSection();
        back.SetOverride(Slide().GetOverride());

        Assert.Equal(Link, Code(back.GetOverride()!).Text);
    }

    [Fact]
    public void The_gallery_offers_the_qr_designs_only_to_a_sermon_with_a_code()
    {
        var theme = new SlideTheme();

        var plain = LookChoices.ForSermon(theme, followsMain: true);
        var withQr = LookChoices.ForSermon(theme, followsMain: true, hasQr: true);

        Assert.DoesNotContain(plain, c => SermonDesigns.ForQr.Contains(c.Design!));
        Assert.Equal(SermonDesigns.ForQr, withQr.Where(c => c.Design is not null).Take(4).Select(c => c.Design!));
    }

    [Fact]
    public void A_sermon_wearing_a_qr_design_is_marked_with_its_card()
    {
        var design = SermonDesigns.ForQr[1];
        var theme = design.ApplyTo(new SlideTheme());

        var cards = LookChoices.ForSermon(theme, followsMain: false);

        Assert.Equal(design, Assert.Single(cards, c => c.IsSaved).Design);
    }

    [Fact]
    public void Saved_codes_come_back_replace_by_name_and_are_deleted()
    {
        var settings = new MemorySettings();
        var store = new SavedQrs(settings);

        Assert.True(store.Save(" QR de ofrendas ", Link));
        Assert.True(store.Save("QR de la iglesia", "https://example.org"));
        Assert.True(store.Save("qr de ofrendas", Link + "/2"));
        Assert.False(store.Save("", Link));

        var back = new SavedQrs(settings).All;
        Assert.Equal(["QR de la iglesia", "qr de ofrendas"], back.Select(q => q.Name));
        Assert.Equal(Link + "/2", back[1].Content);
        Assert.True(store.Delete("QR de la iglesia"));
        Assert.Single(store.All);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("no es json")]
    [InlineData("[null,{\"Name\":\"\",\"Content\":\"x\"}]")]
    public void A_broken_list_of_codes_is_empty(string? json) => Assert.Empty(SavedQrs.Parse(json));
}
