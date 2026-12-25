using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Tests.Presentation;

/// <summary>What happens to the output (or the stage) when the test pattern of «Pantalla LED» comes off.</summary>
public class PatternScreenTests
{
    public static TheoryData<ScreenEvent, bool> Events => new()
    {
        // The operator did it: the screen is in use, and stays on.
        { ScreenEvent.Projected, false },
        { ScreenEvent.PlaybackMoved, false },
        { ScreenEvent.LogoChosen, false },
        { ScreenEvent.BackgroundTakenOff, false },
        { ScreenEvent.NotesShown, false },

        // It went on by itself: nobody asked for the screen, and it goes off.
        { ScreenEvent.MediaFollowed, true },
        { ScreenEvent.CountdownEnded, true },
        { ScreenEvent.SongFollowed, true },
        { ScreenEvent.LiveSlideRedrawn, true },
        { ScreenEvent.Moved, true },
    };

    [Fact]
    public void Every_event_is_in_the_table() =>
        Assert.Equal(Enum.GetValues<ScreenEvent>(), Events.Select(row => (ScreenEvent)row[0]));

    [Theory]
    [MemberData(nameof(Events))]
    public void A_screen_the_pattern_turned_on(ScreenEvent what, bool goesOff)
    {
        var screen = new PatternScreen();
        screen.TurnedOn();

        // Whatever goes up passes by the same place as what the operator projects.
        screen.Happens(what, () => screen.Happens(ScreenEvent.Projected));

        Assert.Equal(goesOff, screen.GoesOff(isOn: true));
    }

    [Theory]
    [MemberData(nameof(Events))]
    public void A_screen_that_was_on_before_never_goes_off(ScreenEvent what, bool _)
    {
        var screen = new PatternScreen();

        screen.Happens(what);

        Assert.False(screen.GoesOff(isOn: true));
    }

    [Theory]
    [MemberData(nameof(Events))]
    public void Once_the_operator_uses_it_nothing_gives_it_back_to_the_pattern(ScreenEvent what, bool _)
    {
        var screen = new PatternScreen();
        screen.TurnedOn();
        screen.Happens(ScreenEvent.Projected);

        screen.Happens(what);

        Assert.False(screen.GoesOff(isOn: true));
    }

    [Fact]
    public void In_doubt_the_screen_stays_on() => Assert.False(PatternScreen.IsByItself((ScreenEvent)999));

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)] // only on the stream: turning the output off would stop it
    [InlineData(true, true, false)]
    [InlineData(false, false, true)] // it shows nowhere
    public void A_countdown_the_operator_started_or_resumed(bool onScreen, bool onStream, bool goesOff)
    {
        var screen = new PatternScreen();
        screen.TurnedOn();

        screen.CountdownTouched(onScreen, onStream);

        Assert.Equal(goesOff, screen.GoesOff(isOn: true));
    }
}
