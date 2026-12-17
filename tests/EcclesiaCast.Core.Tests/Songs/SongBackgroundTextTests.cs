using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Tests.Songs;

public class SongBackgroundTextTests
{
    [Fact]
    public void A_sermon_with_a_gradient_design_does_not_say_it_has_no_background()
    {
        var theme = SermonDesigns.All[0].ApplyTo(new SlideTheme());
        Assert.NotNull(theme.BackgroundColor2);

        var (label, hint) = SongBackgroundText.WithoutMedia(theme, isSermon: true, SongThemeState.Own);

        Assert.Equal("🎨 Fondo del diseño: degradé", label);
        Assert.Contains("Este sermón", hint);
        Assert.DoesNotContain("Sin fondo", label);
    }

    [Fact]
    public void A_plain_colour_and_a_picture_are_told_apart()
    {
        var colour = new SlideTheme { BackgroundColor = "#202020" };
        var picture = new SlideTheme { BackgroundColor = "#202020", BackgroundImagePath = "C:\\fondo.jpg" };

        Assert.Equal("color", SongBackgroundText.KindOf(colour));
        Assert.Equal("imagen", SongBackgroundText.KindOf(picture));
        Assert.Equal("🎨 Fondo de su tema: color",
            SongBackgroundText.WithoutMedia(colour, isSermon: false, SongThemeState.Own).Label);
    }

    [Fact]
    public void Without_a_background_or_without_a_look_of_its_own_it_has_no_background_of_its_own()
    {
        var clear = SermonDesigns.All[0] with { Transparent = true };
        var transparent = new SlideTheme { BackgroundColor = "#00000000" };
        var main = new SlideTheme { Name = "Principal", BackgroundColor = "#202020" };

        Assert.Equal("🖼 Sin fondo propio",
            SongBackgroundText.WithoutMedia(clear.ApplyTo(new SlideTheme()), true, SongThemeState.Own).Label);
        Assert.Null(SongBackgroundText.KindOf(transparent));
        Assert.Equal("🖼 Sin fondo propio",
            SongBackgroundText.WithoutMedia(main, false, SongThemeState.FollowsMain).Label);
        Assert.Equal("🖼 Sin fondo propio",
            SongBackgroundText.WithoutMedia(main, true, SongThemeState.Chosen).Label);
    }
}
