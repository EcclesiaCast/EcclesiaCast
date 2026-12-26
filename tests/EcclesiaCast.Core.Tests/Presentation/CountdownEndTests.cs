using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Tests.Presentation;

public class CountdownEndTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null, CountdownEndAction.Nothing)]
    [InlineData("", CountdownEndAction.Nothing)]
    [InlineData("basura", CountdownEndAction.Nothing)]
    [InlineData("99", CountdownEndAction.Nothing)]
    [InlineData("Video", CountdownEndAction.Video)]
    [InlineData("Black", CountdownEndAction.Black)]
    public void The_saved_action_is_read_and_unknown_means_nothing(string? saved, CountdownEndAction expected) =>
        Assert.Equal(expected, CountdownEnd.Parse(saved));

    [Fact]
    public void Every_action_round_trips_through_its_setting()
    {
        foreach (var action in Enum.GetValues<CountdownEndAction>())
            Assert.Equal(action, CountdownEnd.Parse(action.ToString()));
    }

    [Theory]
    [InlineData(CountdownEndAction.Video, true)]
    [InlineData(CountdownEndAction.Background, true)]
    [InlineData(CountdownEndAction.Announcement, true)]
    [InlineData(CountdownEndAction.Logo, false)]
    [InlineData(CountdownEndAction.Black, false)]
    [InlineData(CountdownEndAction.Nothing, false)]
    public void Only_media_actions_need_a_media(CountdownEndAction action, bool needs) =>
        Assert.Equal(needs, action.NeedsMedia());

    [Fact]
    public void A_media_action_without_its_media_does_nothing()
    {
        Assert.Equal(CountdownEndAction.Nothing, CountdownEnd.Effective(CountdownEndAction.Video, hasMedia: false));
        Assert.Equal(CountdownEndAction.Video, CountdownEnd.Effective(CountdownEndAction.Video, hasMedia: true));
        Assert.Equal(CountdownEndAction.Black, CountdownEnd.Effective(CountdownEndAction.Black, hasMedia: false));
    }

    [Fact]
    public void It_fires_only_once_the_countdown_is_at_zero()
    {
        var countdown = Countdown.ForMinutes(5, Now, "Empezamos en", "Bienvenidos");

        Assert.False(CountdownEnd.ShouldFire(countdown, Now.AddMinutes(4), alreadyRan: false));
        Assert.True(CountdownEnd.ShouldFire(countdown, Now.AddMinutes(5), alreadyRan: false));
        Assert.True(CountdownEnd.ShouldFire(countdown, Now.AddMinutes(9), alreadyRan: false));
    }

    [Fact]
    public void It_does_not_fire_twice_or_without_a_countdown()
    {
        var countdown = Countdown.ForMinutes(5, Now, "x", "y");

        Assert.False(CountdownEnd.ShouldFire(countdown, Now.AddMinutes(6), alreadyRan: true));
        Assert.False(CountdownEnd.ShouldFire(null, Now, alreadyRan: false));
    }

    [Fact]
    public void More_time_added_after_zero_puts_the_countdown_back_before_the_end()
    {
        var countdown = Countdown.ForMinutes(1, Now, "x", "y");
        var later = Now.AddMinutes(2);
        var extended = countdown.AddTime(TimeSpan.FromMinutes(1), later);

        Assert.False(CountdownEnd.ShouldFire(extended, later, alreadyRan: false));
        Assert.True(CountdownEnd.ShouldFire(extended, later.AddMinutes(1), alreadyRan: false));
    }

    /// <summary>A countdown to an hour of the clock goes on with the output off, and must not turn it on.</summary>
    [Theory]
    [InlineData(CountdownEndAction.Video, false, true)]
    [InlineData(CountdownEndAction.Background, false, true)]
    [InlineData(CountdownEndAction.Announcement, false, true)]
    [InlineData(CountdownEndAction.Logo, false, false)]
    [InlineData(CountdownEndAction.Black, false, false)]
    [InlineData(CountdownEndAction.Video, true, false)]
    public void With_the_output_off_no_media_is_put(CountdownEndAction action, bool outputOn, bool waits) =>
        Assert.Equal(waits, CountdownEnd.NeedsTheOutputOn(action, outputOn));

    [Fact]
    public void A_paused_countdown_does_not_fire()
    {
        var countdown = Countdown.ForMinutes(5, Now, "x", "y").Pause(Now.AddMinutes(1));

        Assert.False(CountdownEnd.ShouldFire(countdown, Now.AddMinutes(30), alreadyRan: false));
    }
}
