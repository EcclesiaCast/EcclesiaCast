using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.Core.Tests.Remote;

public class BroadcastTransitionsTests
{
    [Fact]
    public void As_they_come_the_stream_does_what_it_always_did()
    {
        var factory = BroadcastTransitions.Default;

        Assert.Equal(BroadcastTextEffect.Fade, factory.TextEffect);
        Assert.Equal(0.2, factory.TextSeconds);
        Assert.Equal(0, factory.MediaSeconds);
        Assert.Equal(0, factory.OverlaySeconds);
        Assert.Equal(factory, BroadcastTransitions.Parse(null));
    }

    [Fact]
    public void What_is_saved_reads_back_the_same()
    {
        var chosen = new BroadcastTransitions(BroadcastTextEffect.Slide, 0.7, 1.5, 0.3);

        Assert.Equal(chosen, BroadcastTransitions.Parse(chosen.ToSetting()));
    }

    [Fact]
    public void A_broken_part_costs_only_itself()
    {
        var read = BroadcastTransitions.Parse("effect=girar;text=mucho;media=1.5;otra=3;;overlay");

        Assert.Equal(new BroadcastTransitions(MediaSeconds: 1.5), read);
    }

    [Fact]
    public void Times_are_held_inside_their_limits()
    {
        var read = BroadcastTransitions.Parse("effect=rise;text=-2;media=90;overlay=NaN");

        Assert.Equal(new BroadcastTransitions(BroadcastTextEffect.Rise, 0, BroadcastTransitions.MaxSeconds, 0), read);
    }
}
