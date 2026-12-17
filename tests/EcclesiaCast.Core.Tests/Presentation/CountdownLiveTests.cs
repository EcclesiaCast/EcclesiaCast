using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Tests.Presentation;

public class CountdownLiveTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

    private static Countdown Five(bool onScreen = true) =>
        Countdown.ForMinutes(5, DateTimeOffset.Now, "Empezamos en", "Ya") with { OnScreen = onScreen };

    [Fact]
    public void A_held_countdown_keeps_its_time_and_goes_on_from_there()
    {
        var held = Countdown.ForMinutes(5, Now, "", "").Hold(Now.AddMinutes(1));

        Assert.Equal(TimeSpan.FromMinutes(4), held.Remaining(Now.AddHours(1)));
        Assert.False(held.HasFinished(Now.AddHours(1)));

        var released = held.Release(Now.AddHours(1));
        Assert.False(released.IsHeld);
        Assert.Equal(TimeSpan.FromMinutes(3), released.Remaining(Now.AddHours(1).AddMinutes(1)));
    }

    [Fact]
    public void A_countdown_to_a_clock_time_is_never_held()
    {
        var countdown = Countdown.UntilClock(new TimeOnly(10, 30), Now, "", "");

        Assert.False(countdown.Hold(Now).IsHeld);
    }

    [Fact]
    public void Releasing_does_not_resume_one_the_operator_paused()
    {
        var countdown = Countdown.ForMinutes(5, Now, "", "").Hold(Now).Pause(Now).Release(Now);

        Assert.True(countdown.IsPaused);
        Assert.False(countdown.IsHeld);
    }

    [Fact]
    public void Turning_the_output_off_stops_it_and_on_again_lets_it_run()
    {
        var service = new PresentationService();
        service.StartCountdown(Five());
        Assert.False(service.Countdown!.IsHeld);

        service.SetCountdownOutputs(outputOn: false, streamsCountdown: true);
        Assert.True(service.Countdown!.IsHeld);

        service.SetCountdownOutputs(outputOn: true, streamsCountdown: false);
        Assert.False(service.Countdown!.IsHeld);
    }

    [Fact]
    public void Started_with_the_output_off_it_waits()
    {
        var service = new PresentationService();
        service.SetCountdownOutputs(outputOn: false, streamsCountdown: false);

        service.StartCountdown(Five());

        Assert.True(service.Countdown!.IsHeld);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void A_stream_only_countdown_runs_only_while_the_stream_carries_it(bool streams, bool held)
    {
        var service = new PresentationService();
        service.SetCountdownOutputs(outputOn: true, streamsCountdown: streams);

        service.StartCountdown(Five(onScreen: false));

        Assert.Equal(held, service.Countdown!.IsHeld);
    }

    [Fact]
    public void Time_can_be_added_to_a_held_one()
    {
        var held = Countdown.ForMinutes(5, Now, "", "").Hold(Now);

        Assert.Equal(TimeSpan.FromMinutes(6), held.AddTime(TimeSpan.FromMinutes(1), Now).Remaining(Now));
    }
}
