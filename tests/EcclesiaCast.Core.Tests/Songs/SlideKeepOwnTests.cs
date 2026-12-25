using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Core.Tests.Songs;

public class SlideKeepOwnTests
{
    private static readonly SlideElement Circle = new(ElementKind.Circle, 10, 20, 300, 300);

    [Fact]
    public void A_format_given_to_a_slide_keeps_its_pictures_and_its_background()
    {
        var format = new SlideOverride(TextColor: "#FF0000", BackgroundMediaId: 3);
        var own = new SlideOverride(BackgroundMediaId: 7, Elements: [Circle]);

        var given = SlideFormats.KeepOwn(format, own)!;
        Assert.Equal(("#FF0000", 7, 1), (given.TextColor, given.BackgroundMediaId!.Value, given.FreeElements.Count));

        // With no background of its own, it does not take the other's.
        Assert.Null(SlideFormats.KeepOwn(format, new SlideOverride())!.BackgroundMediaId);
        Assert.Null(SlideFormats.KeepOwn(null, null));
    }

    [Fact]
    public void Resetting_a_songs_slide_keeps_what_was_put_on_it()
    {
        var own = new SlideOverride(TextColor: "#FF0000", BoxX: 10, BackgroundMediaId: 7, Elements: [Circle],
            Boxes: [new SlideTextBox("https://a.example", 1, 2, 300, 300, Qr: true), new SlideTextBox(" ", 1, 2, 300, 300)]);

        var reset = SlideFormats.Reset(own)!;

        Assert.Equal((null, null, 7), (reset.TextColor, reset.BoxX, reset.BackgroundMediaId));
        Assert.Single(reset.FreeElements);
        Assert.True(Assert.Single(reset.TextBoxes).Qr);
        Assert.Null(SlideFormats.Reset(new SlideOverride(TextColor: "#FF0000")));
    }

    [Fact]
    public void A_design_takes_pictures_away_only_when_it_does_not_bring_them()
    {
        var slide = new SlideOverride(Elements: [Circle]);

        Assert.True(OwnSlideLayouts.TakesElements(new SlideOverride(), slide));
        Assert.False(OwnSlideLayouts.TakesElements(slide, slide));
        Assert.False(OwnSlideLayouts.TakesElements(new SlideOverride(), null));
    }
}
