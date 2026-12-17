using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Tests.Presentation;

public class CountdownTests
{
    private static readonly DateTimeOffset Sunday =
        new(2026, 9, 13, 10, 0, 0, TimeSpan.FromHours(-3));

    [Fact]
    public void It_reads_the_full_time_the_moment_it_starts()
    {
        var countdown = Countdown.ForMinutes(5, Sunday, "Empezamos en", "");

        // Not 4:59: the congregation would see the number drop before it settled.
        Assert.Equal("5:00", countdown.Format(Sunday));
    }

    [Fact]
    public void It_counts_down_by_the_clock()
    {
        var countdown = Countdown.ForMinutes(5, Sunday, "Empezamos en", "");

        Assert.Equal("4:00", countdown.Format(Sunday.AddMinutes(1)));
        Assert.Equal("0:30", countdown.Format(Sunday.AddSeconds(270)));
        Assert.Equal("0:01", countdown.Format(Sunday.AddSeconds(299)));
    }

    [Fact]
    public void Long_countdowns_show_the_hours()
    {
        var countdown = Countdown.ForMinutes(65, Sunday, "Empezamos en", "");

        Assert.Equal("1:05:00", countdown.Format(Sunday));
    }

    [Fact]
    public void At_zero_it_says_what_the_operator_wrote()
    {
        var countdown = Countdown.ForMinutes(5, Sunday, "Empezamos en", "¡Bienvenidos!");

        Assert.True(countdown.HasFinished(Sunday.AddMinutes(5)));
        Assert.Equal("¡Bienvenidos!", countdown.Format(Sunday.AddMinutes(5)));
        // And it stays there rather than counting into the negatives.
        Assert.Equal("¡Bienvenidos!", countdown.Format(Sunday.AddHours(2)));
    }

    [Fact]
    public void Without_a_closing_message_it_rests_at_zero()
    {
        var countdown = Countdown.ForMinutes(5, Sunday, "Empezamos en", "");

        Assert.Equal("0:00", countdown.Format(Sunday.AddMinutes(6)));
        Assert.Equal(TimeSpan.Zero, countdown.Remaining(Sunday.AddMinutes(6)));
    }

    [Fact]
    public void Counting_to_a_time_on_the_clock()
    {
        var countdown = Countdown.UntilClock(new TimeOnly(10, 30), Sunday, "Empezamos en", "");

        Assert.Equal("30:00", countdown.Format(Sunday));
    }

    [Fact]
    public void A_clock_time_already_gone_by_means_tomorrow()
    {
        // Setting up at 23:50 for a service that starts at 00:15.
        var lateNight = new DateTimeOffset(2026, 9, 13, 23, 50, 0, TimeSpan.FromHours(-3));

        var countdown = Countdown.UntilClock(new TimeOnly(0, 15), lateNight, "Empezamos en", "");

        Assert.Equal("25:00", countdown.Format(lateNight));
    }

    [Fact]
    public void Blacking_the_screen_does_not_pause_it()
    {
        // The countdown is a moment in time, not a ticking number: whatever
        // happens to the output, everyone reads the same thing.
        var countdown = Countdown.ForMinutes(5, Sunday, "Empezamos en", "");

        Assert.Equal(countdown.Format(Sunday.AddMinutes(3)), countdown.Format(Sunday.AddMinutes(3)));
        Assert.Equal("2:00", countdown.Format(Sunday.AddMinutes(3)));
    }

    [Fact]
    public void A_paused_countdown_holds_its_number()
    {
        var countdown = Countdown.ForMinutes(5, Sunday, "Empezamos en", "")
            .Pause(Sunday.AddMinutes(1));

        Assert.True(countdown.IsPaused);
        Assert.Equal("4:00", countdown.Format(Sunday.AddMinutes(1)));
        Assert.Equal("4:00", countdown.Format(Sunday.AddMinutes(30)));
        Assert.False(countdown.HasFinished(Sunday.AddMinutes(30)));
    }

    [Fact]
    public void Resuming_goes_on_from_where_it_was_frozen()
    {
        var countdown = Countdown.ForMinutes(5, Sunday, "Empezamos en", "")
            .Pause(Sunday.AddMinutes(1))
            .Resume(Sunday.AddMinutes(10));

        Assert.False(countdown.IsPaused);
        Assert.Equal("4:00", countdown.Format(Sunday.AddMinutes(10)));
        Assert.Equal("3:00", countdown.Format(Sunday.AddMinutes(11)));
    }

    [Fact]
    public void Adding_time_pushes_the_end_back()
    {
        var countdown = Countdown.ForMinutes(5, Sunday, "Empezamos en", "")
            .AddTime(TimeSpan.FromSeconds(30), Sunday.AddMinutes(1));

        Assert.Equal("4:30", countdown.Format(Sunday.AddMinutes(1)));
    }

    [Fact]
    public void Adding_time_while_paused_changes_the_frozen_number()
    {
        var countdown = Countdown.ForMinutes(5, Sunday, "Empezamos en", "")
            .Pause(Sunday)
            .AddTime(TimeSpan.FromMinutes(1), Sunday.AddMinutes(3));

        Assert.True(countdown.IsPaused);
        Assert.Equal("6:00", countdown.Format(Sunday.AddMinutes(3)));
    }

    [Fact]
    public void Adding_time_after_zero_counts_again_from_now()
    {
        var countdown = Countdown.ForMinutes(1, Sunday, "Empezamos en", "¡Bienvenidos!");
        var later = Sunday.AddMinutes(5);

        var extended = countdown.AddTime(TimeSpan.FromSeconds(30), later);

        Assert.Equal("0:30", extended.Format(later));
    }

    [Fact]
    public void Taking_time_away_never_goes_below_zero()
    {
        var countdown = Countdown.ForMinutes(1, Sunday, "Empezamos en", "")
            .AddTime(TimeSpan.FromMinutes(-5), Sunday);

        Assert.True(countdown.HasFinished(Sunday));
        Assert.Equal("0:00", countdown.Format(Sunday));
    }

    [Fact]
    public void Pausing_one_that_ended_changes_nothing()
    {
        var countdown = Countdown.ForMinutes(1, Sunday, "Empezamos en", "¡Bienvenidos!");

        Assert.Same(countdown, countdown.Pause(Sunday.AddMinutes(2)));
    }
}
