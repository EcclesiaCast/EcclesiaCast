using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Core.Tests.Media;

public class AfterMediaTests
{
    private static Func<bool> Yes => () => true;
    private static Func<bool> No => () => false;

    private static Func<bool> MustNotAsk =>
        () => throw new InvalidOperationException("No tenía que preguntarlo.");

    [Fact]
    public void With_the_output_off_a_carousel_stops_and_draws_nothing()
    {
        // «Apagar salida» (Esc): the image's seconds run out off the screen.
        Assert.Equal(MediaFollowUp.Nothing,
            AfterMedia.Decide(false, true, VideoEndBehavior.Stop, MustNotAsk, MustNotAsk, MustNotAsk));
        Assert.Equal(MediaFollowUp.Nothing,
            AfterMedia.Decide(false, false, VideoEndBehavior.NextMedia, MustNotAsk, MustNotAsk, MustNotAsk));
    }

    [Fact]
    public void With_the_output_on_the_carousel_goes_on()
    {
        Assert.Equal(MediaFollowUp.SlideshowNext,
            AfterMedia.Decide(true, true, VideoEndBehavior.Stop, No, Yes, MustNotAsk));
        Assert.Equal(MediaFollowUp.SlideshowNext,
            AfterMedia.Decide(true, false, VideoEndBehavior.Stop, No, Yes, MustNotAsk));
    }

    [Fact]
    public void The_media_named_in_its_properties_comes_before_the_carousel()
    {
        Assert.Equal(MediaFollowUp.NamedNext,
            AfterMedia.Decide(true, true, VideoEndBehavior.NextMedia, Yes, MustNotAsk, MustNotAsk));

        // The named one is gone: the carousel goes on.
        Assert.Equal(MediaFollowUp.SlideshowNext,
            AfterMedia.Decide(true, true, VideoEndBehavior.NextMedia, No, Yes, MustNotAsk));
    }

    [Fact]
    public void A_looping_video_never_hands_over()
    {
        Assert.Equal(MediaFollowUp.Nothing,
            AfterMedia.Decide(true, false, VideoEndBehavior.Loop, MustNotAsk, MustNotAsk, MustNotAsk));
    }

    [Fact]
    public void A_video_of_a_continuous_tab_goes_on_and_an_image_does_not()
    {
        Assert.Equal(MediaFollowUp.ContinuousNext,
            AfterMedia.Decide(true, false, VideoEndBehavior.Stop, No, No, Yes));
        Assert.Equal(MediaFollowUp.TakeOff,
            AfterMedia.Decide(true, true, VideoEndBehavior.Stop, No, No, MustNotAsk));
    }

    [Fact]
    public void Otherwise_the_logo_or_the_end()
    {
        Assert.Equal(MediaFollowUp.Logo,
            AfterMedia.Decide(true, true, VideoEndBehavior.Logo, No, No, No));
        Assert.Equal(MediaFollowUp.Logo,
            AfterMedia.Decide(true, false, VideoEndBehavior.Logo, No, No, No));
        Assert.Equal(MediaFollowUp.Nothing,
            AfterMedia.Decide(true, false, VideoEndBehavior.Stop, No, No, No));
        Assert.Equal(MediaFollowUp.TakeOff,
            AfterMedia.Decide(true, true, VideoEndBehavior.Loop, No, No, No));
    }
}
