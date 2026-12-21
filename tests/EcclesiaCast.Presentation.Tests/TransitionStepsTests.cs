using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Rendering;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// The numbers of the movements the Avalonia screens draw (batch 28j), set
/// against the animations of WPF's SlideView and OutputWindow.Carousel: the
/// same start, end, travel, sizes and curves.
/// </summary>
public sealed class TransitionStepsTests
{
    private const double W = 1920, H = 1080;

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.5, 0.75)]
    [InlineData(1.0, 1.0)]
    public void The_ease_out_is_wpfs_quadratic_ease(double t, double expected) =>
        Assert.Equal(expected, Easings.QuadraticOut(t), 9);

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.5, 0.25)]
    [InlineData(1.0, 1.0)]
    public void The_ease_in_is_wpfs_quadratic_ease_in(double t, double expected) =>
        Assert.Equal(expected, Easings.QuadraticIn(t), 9);

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.25, 0.0625)]
    [InlineData(0.5, 0.5)]
    [InlineData(0.75, 0.9375)]
    [InlineData(1.0, 1.0)]
    public void The_carousel_eases_in_and_out_like_wpfs_cubic_ease(double t, double expected) =>
        Assert.Equal(expected, Easings.CubicInOut(t), 9);

    [Fact]
    public void Out_of_range_times_stay_at_the_ends()
    {
        Assert.Equal(0, Easings.QuadraticOut(-1));
        Assert.Equal(1, Easings.QuadraticIn(2));
        Assert.Equal(1, Easings.CubicInOut(double.NaN));
    }

    [Theory]
    [InlineData(SlideTransition.Fade, 0, 0, 1)]
    [InlineData(SlideTransition.SlideLeft, W * 0.06, 0, 1)]
    [InlineData(SlideTransition.SlideUp, 0, H * 0.06, 1)]
    [InlineData(SlideTransition.Zoom, 0, 0, 1.06)]
    public void Arriving_words_start_invisible_and_away_and_end_in_place(
        SlideTransition kind, double x, double y, double scale)
    {
        var start = TextTransitionSteps.Arrive(kind, 0, W, H);
        Assert.Equal(new LayerPose(0, x, y, scale), start);

        Assert.Equal(LayerPose.Still, TextTransitionSteps.Arrive(kind, 1, W, H));
        Assert.True(TextTransitionSteps.Arrive(kind, 1, W, H).IsInPlace);
    }

    [Fact]
    public void Halfway_the_words_have_done_three_quarters_of_their_way_in()
    {
        var pose = TextTransitionSteps.Arrive(SlideTransition.SlideLeft, 0.5, W, H);
        Assert.Equal(0.75, pose.Opacity, 9);
        Assert.Equal(W * 0.06 * 0.25, pose.OffsetX, 9);
    }

    [Theory]
    [InlineData(SlideTransition.Fade, 0, 0, 1)]
    [InlineData(SlideTransition.SlideLeft, -W * 0.06, 0, 1)]
    [InlineData(SlideTransition.SlideUp, 0, -H * 0.06, 1)]
    [InlineData(SlideTransition.Zoom, 0, 0, 0.94)]
    public void Leaving_words_start_where_they_were_and_end_invisible_and_away(
        SlideTransition kind, double x, double y, double scale)
    {
        Assert.Equal(new LayerPose(0.6), TextTransitionSteps.Leave(kind, 0, 0.6, W, H));

        var end = TextTransitionSteps.Leave(kind, 1, 0.6, W, H);
        Assert.Equal(0, end.Opacity, 9);
        Assert.Equal(x, end.OffsetX, 9);
        Assert.Equal(y, end.OffsetY, 9);
        Assert.Equal(scale, end.Scale, 9);
    }

    [Fact]
    public void A_cut_never_moves_the_words() =>
        Assert.Equal(LayerPose.Still, TextTransitionSteps.Arrive(SlideTransition.None, 0, W, H));

    [Theory]
    [InlineData(MediaTransition.Fade, 0.0, 1, 0, 1, 0)]
    [InlineData(MediaTransition.Fade, 1.0, 0, 0, 1, 0)]
    [InlineData(MediaTransition.Slide, 0.0, 1, 0, 1, W)]
    [InlineData(MediaTransition.Slide, 0.5, 1, -W / 2, 1, W / 2)]
    [InlineData(MediaTransition.Slide, 1.0, 1, -W, 1, 0)]
    [InlineData(MediaTransition.Zoom, 0.0, 1, 0, 1, 0)]
    [InlineData(MediaTransition.Zoom, 0.5, 0.5, 0, 1.06, 0)]
    [InlineData(MediaTransition.Zoom, 1.0, 0, 0, 1.12, 0)]
    public void A_step_of_a_carrusel_moves_the_copy_as_wpf_does(
        MediaTransition kind, double t, double opacity, double copyX, double scale, double layersX)
    {
        var (copy, layers) = CarouselSteps.At(kind, t, W);
        Assert.Equal(opacity, copy.Opacity, 9);
        Assert.Equal(copyX, copy.OffsetX, 9);
        Assert.Equal(scale, copy.Scale, 9);
        Assert.Equal(layersX, layers, 9);
    }

    [Theory]
    [InlineData(MediaTransition.Fade, false, true, MediaType.Image, true)]
    [InlineData(MediaTransition.Slide, false, true, MediaType.Video, true)]
    [InlineData(MediaTransition.None, false, true, MediaType.Image, false)]
    [InlineData(MediaTransition.Fade, true, true, MediaType.Image, false)]
    [InlineData(MediaTransition.Fade, false, false, MediaType.Image, false)]
    [InlineData(MediaTransition.Zoom, false, true, MediaType.YouTube, false)]
    public void Only_a_real_animation_between_pictures_or_videos_on_a_shown_screen_is_drawn(
        MediaTransition kind, bool low, bool visible, MediaType next, bool animates) =>
        Assert.Equal(animates, CarouselSteps.Animates(kind, low, visible, next));
}
