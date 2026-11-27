using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

public sealed class ThemePreviewBoxTests
{
    private static readonly ThemePreviewBox Box = new(100, 50, 400, 200);

    [Fact]
    public void A_dragged_box_does_not_leave_the_canvas()
    {
        Assert.Equal(new ThemePreviewBox(0, 0, 400, 200), Box.MovedTo(-30, -1));
        Assert.Equal(new ThemePreviewBox(560, 340, 400, 200), Box.MovedTo(900, 900));
        Assert.Equal(new ThemePreviewBox(12.5, 7.25, 400, 200), Box.MovedTo(12.5, 7.25));
    }

    [Theory]
    [InlineData(-1, 0, false, 96, 50)]
    [InlineData(1, 0, false, 104, 50)]
    [InlineData(0, -1, false, 100, 46)]
    [InlineData(0, 1, true, 100, 51)]
    public void An_arrow_moves_it_four_and_one_when_fine(int right, int down, bool fine, double x, double y)
    {
        Assert.Equal(new ThemePreviewBox(x, y, 400, 200), Box.Nudged(right, down, fine));
    }

    [Fact]
    public void An_arrow_stops_at_the_edge()
    {
        var atTheEdge = new ThemePreviewBox(2, 0, 400, 200);

        Assert.Equal(new ThemePreviewBox(0, 0, 400, 200), atTheEdge.Nudged(-1, 0, fine: false));
        Assert.Equal(atTheEdge, atTheEdge.Nudged(0, -1, fine: false));
    }

    [Fact]
    public void It_is_centred_one_way_at_a_time()
    {
        Assert.Equal(new ThemePreviewBox(280, 50, 400, 200), Box.CenteredAcross());
        Assert.Equal(new ThemePreviewBox(100, 170, 400, 200), Box.CenteredDown());
    }

    [Fact]
    public void A_handle_resizes_it_as_the_box_geometry_says()
    {
        Assert.Equal(new ThemePreviewBox(100, 50, 410, 220), Box.Resized("SE", 10, 20));
        Assert.Equal(new ThemePreviewBox(90, 50, 410, 200), Box.Resized("W", -10, 99));
    }
}
