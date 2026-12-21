using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Tests.Presentation;

public class QuickTextBesidePlateTests
{
    private static readonly SlideTheme Songs = new() { MarginHorizontal = 110, MarginVertical = 80 };

    private static SlideContent Quick(string text = "La fe que vence", SlideOverride? over = null) =>
        new(text, Theme: Songs, Override: over, BesideNamePlate: true);

    [Fact]
    public void Songs_and_verses_hide_under_a_plate_and_the_quick_text_does_not()
    {
        Assert.True(QuickTextBesidePlate.HiddenByPlate(new SlideContent("Cuán grande es Él", Theme: Songs)));
        Assert.True(QuickTextBesidePlate.HiddenByPlate(null));
        Assert.False(QuickTextBesidePlate.HiddenByPlate(Quick()));
    }

    [Fact]
    public void The_words_end_above_the_plate()
    {
        var shown = QuickTextBesidePlate.Room(Quick(), plateTop: 800);

        var box = QuickTextBesidePlate.AreaOf(shown);
        Assert.Equal(110, box.X);
        Assert.Equal(80, box.Y);
        Assert.Equal(1700, box.W);
        Assert.Equal(800 - QuickTextBesidePlate.Gap, box.Bottom);
    }

    [Fact]
    public void Keeps_the_rest_of_the_quick_text_design()
    {
        var shown = QuickTextBesidePlate.Room(Quick(over: new SlideOverride(FontFamily: "Georgia")), 800);

        Assert.Equal("Georgia", shown.Override?.FontFamily);
        Assert.Equal("La fe que vence", shown.MainText);
        Assert.True(shown.BesideNamePlate);
    }

    [Fact]
    public void Cuts_the_theme_box_too()
    {
        var boxed = new SlideTheme { BoxX = 200, BoxY = 300, BoxWidth = 1500, BoxHeight = 700 };
        var shown = QuickTextBesidePlate.Room(new SlideContent("x", Theme: boxed, BesideNamePlate: true), 850);

        Assert.Equal(new BoxRect(200, 300, 1500, 850 - QuickTextBesidePlate.Gap - 300), QuickTextBesidePlate.AreaOf(shown));
    }

    [Fact]
    public void A_plate_below_the_words_changes_nothing()
    {
        var slide = Quick();

        Assert.Same(slide, QuickTextBesidePlate.Room(slide, 1040));
        Assert.Same(slide, QuickTextBesidePlate.Room(slide, QuickTextBesidePlate.CanvasHeight));
    }

    [Fact]
    public void A_very_tall_plate_still_leaves_some_room()
    {
        var shown = QuickTextBesidePlate.Room(Quick(), plateTop: 100);

        Assert.Equal(QuickTextBesidePlate.MinHeight, QuickTextBesidePlate.AreaOf(shown).H);
    }

    [Fact]
    public void A_song_is_never_moved()
    {
        var song = new SlideContent("Cuán grande es Él", Theme: Songs);

        Assert.Same(song, QuickTextBesidePlate.Room(song, 700));
    }
}
