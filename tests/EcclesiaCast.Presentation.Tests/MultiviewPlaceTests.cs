using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

public sealed class MultiviewPlaceTests
{
    [Fact]
    public void A_place_is_written_in_whole_numbers_and_read_back()
    {
        var text = new MultiviewPlace(10.4, -20, 1100, 560.6, Maximized: false).Format();

        Assert.Equal("10;-20;1100;561", text);
        Assert.Equal(new MultiviewPlace(10, -20, 1100, 561, false), MultiviewPlace.Parse(text, 520, 300));
    }

    [Fact]
    public void A_maximized_window_is_written_with_max_at_the_end()
    {
        var text = new MultiviewPlace(0, 0, 900, 500, Maximized: true).Format();

        Assert.Equal("0;0;900;500;max", text);
        Assert.True(MultiviewPlace.Parse(text, 520, 300)!.Maximized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1;2;3")]
    [InlineData("a;2;900;500")]
    [InlineData("0;0;400;500")]
    [InlineData("0;0;900;200")]
    public void What_cannot_be_used_is_left_aside(string? saved) =>
        Assert.Null(MultiviewPlace.Parse(saved, 520, 300));

    [Fact]
    public void The_title_strip_has_to_fall_on_the_desktop()
    {
        var onScreen = new MultiviewPlace(100, 100, 900, 500, false);
        var gone = new MultiviewPlace(3000, 100, 900, 500, false);
        var above = new MultiviewPlace(100, -300, 900, 500, false);

        Assert.True(onScreen.FallsOn(0, 0, 1920, 1080));
        Assert.False(gone.FallsOn(0, 0, 1920, 1080));
        Assert.False(above.FallsOn(0, 0, 1920, 1080));
        // A second monitor to the right brings it back.
        Assert.True(gone.FallsOn(0, 0, 5000, 1080));
    }
}
