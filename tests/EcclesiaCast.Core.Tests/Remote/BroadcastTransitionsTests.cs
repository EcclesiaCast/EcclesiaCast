using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.Core.Tests.Remote;

public class BroadcastTransitionsTests
{
    private static readonly BroadcastLayerTransitions Fancy = new(
        new(BroadcastTextEffect.Rise, 0.7), new(BroadcastTextEffect.Zoom, 0.4), new(BroadcastTextEffect.Slide, 1.25));

    [Fact]
    public void As_they_come_the_stream_does_what_it_always_did()
    {
        var factory = BroadcastTransitions.Default;

        foreach (var channel in new[] { OutputChannel.Bible, OutputChannel.Songs, OutputChannel.Announcements })
        {
            var layer = factory.For(channel);
            Assert.Equal(new BroadcastMove(BroadcastTextEffect.Fade, 0.2), layer.Enter);
            Assert.Equal(new BroadcastMove(BroadcastTextEffect.Fade, 0.2), layer.Change);
            Assert.Equal(new BroadcastMove(BroadcastTextEffect.Fade, 0.2), layer.Exit);
        }

        Assert.Equal(0, factory.MediaSeconds);
        Assert.Equal(0, factory.OverlaySeconds);
        Assert.Equal(factory, BroadcastTransitions.Parse(null));
    }

    [Fact]
    public void What_is_saved_reads_back_the_same()
    {
        var chosen = BroadcastTransitions.Default
            .With(OutputChannel.Songs, Fancy)
            .With(OutputChannel.Bible, BroadcastLayerTransitions.Same(BroadcastTextEffect.Cut, 0)) with
            {
                MediaSeconds = 1.5,
                OverlaySeconds = 0.3,
            };

        var read = BroadcastTransitions.Parse(chosen.ToSetting());

        Assert.Equal(chosen, read);
        Assert.Equal(BroadcastLayerTransitions.Default, read.Announcements);
    }

    [Fact]
    public void What_the_window_of_before_saved_goes_to_the_three_layers()
    {
        // Tanda 3: one effect and one time for all the words, and the exit was a plain fade.
        var read = BroadcastTransitions.Parse("effect=slide;text=0.7;media=1.5;overlay=0.3");

        var expected = new BroadcastLayerTransitions(
            new(BroadcastTextEffect.Slide, 0.7), new(BroadcastTextEffect.Slide, 0.7), new(BroadcastTextEffect.Fade, 0.7));
        Assert.Equal(expected, read.Bible);
        Assert.Equal(expected, read.Songs);
        Assert.Equal(expected, read.Announcements);
        Assert.Equal(1.5, read.MediaSeconds);
        Assert.Equal(0.3, read.OverlaySeconds);
    }

    [Fact]
    public void A_broken_part_costs_only_itself()
    {
        var read = BroadcastTransitions.Parse("songs.enter=girar:0.9;songs.exit=rise:mucho;media=1.5;otra=3;;overlay;bible.change=7");

        Assert.Equal(new BroadcastMove(BroadcastTextEffect.Fade, 0.9), read.Songs.Enter);
        Assert.Equal(new BroadcastMove(BroadcastTextEffect.Rise, 0.2), read.Songs.Exit);
        Assert.Equal(BroadcastLayerTransitions.Default.Change, read.Bible.Change);
        Assert.Equal(1.5, read.MediaSeconds);
        Assert.Equal(0, read.OverlaySeconds);
    }

    [Fact]
    public void Times_are_held_inside_their_limits()
    {
        var read = BroadcastTransitions.Parse("bible.enter=rise:-2;media=90;overlay=NaN");

        Assert.Equal(new BroadcastMove(BroadcastTextEffect.Rise, 0), read.Bible.Enter);
        Assert.Equal(BroadcastTransitions.MaxSeconds, read.MediaSeconds);
        Assert.Equal(0, read.OverlaySeconds);
    }

    [Fact]
    public void Each_layer_is_set_apart()
    {
        var set = BroadcastTransitions.Default.With(OutputChannel.Songs, Fancy);

        Assert.Equal(Fancy, set.For(OutputChannel.Songs));
        Assert.Equal(BroadcastLayerTransitions.Default, set.For(OutputChannel.Bible));
        Assert.Equal(BroadcastLayerTransitions.Default, set.For(OutputChannel.Announcements));
        // The page with everything and the plates take the announcements'.
        Assert.Equal(set.Announcements, set.For(OutputChannel.All));
    }

    [Fact]
    public void Every_preset_has_its_own_name_and_movements()
    {
        var presets = BroadcastTransitionPresets.All;

        Assert.True(presets.Count >= 5);
        Assert.Equal(presets.Count, presets.Select(p => p.Name).Distinct().Count());
        Assert.Equal(presets.Count, presets.Select(p => p.Moves).Distinct().Count());
        Assert.Contains(presets, p => p.Matches(BroadcastLayerTransitions.Default));
        Assert.All(presets, p => Assert.Equal(p.Moves, p.Moves.Clamp()));
    }
}
