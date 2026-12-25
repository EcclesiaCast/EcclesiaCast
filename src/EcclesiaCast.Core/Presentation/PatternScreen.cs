namespace EcclesiaCast.Core.Presentation;

/// <summary>What can happen to a screen while the test pattern is up.</summary>
public enum ScreenEvent
{
    // The operator (here or on the phone): the screen is in use.

    /// <summary>Something went live, or the screen was turned on.</summary>
    Projected,

    /// <summary>Play, pause, or another moment of the video or of the timed picture.</summary>
    PlaybackMoved,

    /// <summary>Another logo, with the logo already up.</summary>
    LogoChosen,

    /// <summary>The background was taken off (F4).</summary>
    BackgroundTakenOff,

    /// <summary>Notes for the platform.</summary>
    NotesShown,

    // The program: nobody asked for the screen.

    /// <summary>A video ended or a picture's seconds were up, and what follows went on.</summary>
    MediaFollowed,

    /// <summary>The countdown reached zero and ran its action.</summary>
    CountdownEnded,

    /// <summary>«Seguir la canción» moved on to another slide.</summary>
    SongFollowed,

    /// <summary>The live slide was drawn again (its theme, its song or its cut changed).</summary>
    LiveSlideRedrawn,

    /// <summary>The screen moved to another monitor.</summary>
    Moved,
}

/// <summary>
/// Who turned a screen (the output or the stage) on while the test pattern of
/// «Pantalla LED» is up. One the pattern turned on goes off with it, unless
/// the operator sent something there or turned it on in the meantime.
/// </summary>
public sealed class PatternScreen
{
    private bool _patterns;

    /// <summary>The pattern came up on a screen that was off, and turned it on.</summary>
    public void TurnedOn() => _patterns = true;

    /// <summary>The operator projected something on it, or turned it on: it is no longer the pattern's.</summary>
    public void Taken() => _patterns = false;

    /// <summary>
    /// The program goes on by itself (a video ended, the countdown reached
    /// zero): whoever had the screen still has it, whatever goes up.
    /// </summary>
    public void ByItself(Action follows)
    {
        var patterns = _patterns;
        follows();
        _patterns = patterns;
    }

    /// <summary>
    /// Whose doing it is. Anything not known to go on by itself counts as the
    /// operator's: in doubt the screen stays on.
    /// </summary>
    public static bool IsByItself(ScreenEvent what) => what
        is ScreenEvent.MediaFollowed
        or ScreenEvent.CountdownEnded
        or ScreenEvent.SongFollowed
        or ScreenEvent.LiveSlideRedrawn
        or ScreenEvent.Moved;

    /// <summary>
    /// Something happens on the screen: by itself, whoever had it still has it,
    /// even when <paramref name="does"/> goes through what the operator uses.
    /// </summary>
    public void Happens(ScreenEvent what, Action? does = null)
    {
        if (IsByItself(what))
        {
            ByItself(does ?? (() => { }));
            return;
        }

        does?.Invoke();
        Taken();
    }

    /// <summary>
    /// The operator started, changed, paused or resumed the countdown. Only on the
    /// stream it needs the output on too; one that goes nowhere takes nothing.
    /// </summary>
    public void CountdownTouched(bool onScreen, bool onStream)
    {
        if (onScreen || onStream)
            Taken();
    }

    /// <summary>The pattern comes off: true when the screen has to go off with it.</summary>
    public bool GoesOff(bool isOn)
    {
        var goes = _patterns && isOn;
        _patterns = false;
        return goes;
    }
}
