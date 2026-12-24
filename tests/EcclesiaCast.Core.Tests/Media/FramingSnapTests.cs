using EcclesiaCast.Core.Media;
using Hold = EcclesiaCast.Core.Media.FramingSnap.Hold;

namespace EcclesiaCast.Core.Tests.Media;

public class FramingSnapTests
{
    [Fact]
    public void A_picture_fitted_inside_goes_against_each_edge()
    {
        // A square fitted in a 1920×1080 screen is 1080 wide: 420 free at each side.
        var size = FramingSnap.Measure(500, 500, 1920, 1080, null, null, MediaScaling.Fit, 1);

        Assert.Equal((1080d, 1080d, 1920d, 1080d), size);
        Assert.Equal(-420d / 1920, FramingSnap.Offset(Hold.Start, size.PictureWidth, size.AreaWidth, 1920), 6);
        Assert.Equal(420d / 1920, FramingSnap.Offset(Hold.End, size.PictureWidth, size.AreaWidth, 1920), 6);
    }

    [Fact]
    public void A_covering_picture_shows_the_side_that_was_asked_for()
    {
        // A 4:1 strip covering the screen: its left edge at the screen's left edge
        // means moving it to the right.
        var size = FramingSnap.Measure(4000, 1000, 1920, 1080, null, null, MediaScaling.Fill, 1);

        Assert.Equal(4320, size.PictureWidth, 6);
        Assert.Equal((4320d - 1920) / 2 / 1920, FramingSnap.Offset(Hold.Start, size.PictureWidth, size.AreaWidth, 1920), 6);
    }

    [Fact]
    public void A_fixed_size_under_fill_is_a_window_the_picture_moves_behind()
    {
        var size = FramingSnap.Measure(1000, 1000, 1920, 1080, 960, 540, MediaScaling.Fill, 1);

        Assert.Equal((960d, 960d, 960d, 540d), size);
        Assert.Equal(0.25, FramingSnap.Guide(Hold.Start, size.AreaWidth, 1920), 6);
        Assert.Equal(0.75, FramingSnap.Guide(Hold.End, size.AreaWidth, 1920), 6);
    }

    [Fact]
    public void A_fixed_size_under_fit_goes_to_the_edges_of_the_screen()
    {
        var size = FramingSnap.Measure(960, 540, 1920, 1080, 960, 540, MediaScaling.Fit, 1);

        Assert.Equal((960d, 540d, 1920d, 1080d), size);
    }

    [Theory]
    [InlineData(0.004, 0, Hold.Center)]
    [InlineData(-0.246, -0.25, Hold.Start)]
    [InlineData(0.252, 0.25, Hold.End)]
    [InlineData(0.1, 0.1, Hold.None)]
    public void The_magnet_holds_only_close_by(double offset, double expected, Hold hold)
    {
        // Half the screen wide: the edges are at ∓0.25.
        var (snapped, by) = FramingSnap.Snap(offset, 960, 1920, 1920, 0.01);

        Assert.Equal(expected, snapped, 6);
        Assert.Equal(hold, by);
    }

    [Fact]
    public void A_picture_as_wide_as_the_screen_holds_at_the_middle() =>
        Assert.Equal(Hold.Center, FramingSnap.Snap(0.003, 1920, 1920, 1920, 0.01).Hold);
}
