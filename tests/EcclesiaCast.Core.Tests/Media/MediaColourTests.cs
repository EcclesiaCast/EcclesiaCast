using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Core.Tests.Media;

public class MediaColourTests
{
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(-30, -20, -50)]
    [InlineData(-30, 30, 0)]
    [InlineData(-80, -60, -100)]
    [InlineData(70, 70, 100)]
    public void The_media_adds_its_brightness_to_the_tabs(int tab, int own, int expected) =>
        Assert.Equal(expected, MediaColour.Brightness(tab, new MediaItem { Brightness = own }));

    [Fact]
    public void Without_a_media_only_the_tab_counts() =>
        Assert.Equal(-30, MediaColour.Brightness(-30, null));

    [Theory]
    [InlineData(null, 50, 0)]
    [InlineData("#FF0000", 0, 0)]
    [InlineData("#FF0000", 100, MediaColour.MaxTintOpacity)]
    [InlineData("#FF0000", 250, MediaColour.MaxTintOpacity)]
    public void A_tint_needs_a_colour_and_a_strength(string? tint, double strength, double expected) =>
        Assert.Equal(expected, MediaColour.TintOpacity(new MediaItem { Tint = tint, TintStrength = strength }), 6);
}
