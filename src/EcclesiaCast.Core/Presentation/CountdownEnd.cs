namespace EcclesiaCast.Core.Presentation;

/// <summary>What happens when the countdown reaches zero.</summary>
public enum CountdownEndAction
{
    /// <summary>As always: the closing words stay on the countdown screen.</summary>
    Nothing,

    /// <summary>A video of the library, full screen.</summary>
    Video,

    /// <summary>A picture or video of the library as the background.</summary>
    Background,

    /// <summary>An announcement of the library (picture or video), full screen.</summary>
    Announcement,

    /// <summary>The logo.</summary>
    Logo,

    /// <summary>The screen goes black.</summary>
    Black,
}

/// <summary>Rules for the action at zero: what each needs, how it is saved, and when it fires.</summary>
public static class CountdownEnd
{
    public const string ActionKey = "countdown.endAction";
    public const string MediaKey = "countdown.endMedia";

    /// <summary>True for the actions that need a picture or video of the library chosen.</summary>
    public static bool NeedsMedia(this CountdownEndAction action) =>
        action is CountdownEndAction.Video or CountdownEndAction.Background or CountdownEndAction.Announcement;

    /// <summary>The action saved last time. Anything unknown or missing is «do nothing», as before.</summary>
    public static CountdownEndAction Parse(string? saved) =>
        Enum.TryParse<CountdownEndAction>(saved, out var action) && Enum.IsDefined(action)
            ? action
            : CountdownEndAction.Nothing;

    /// <summary>
    /// The action to run, or <see cref="CountdownEndAction.Nothing"/> when it
    /// needs a media that is no longer in the library: better to leave the
    /// closing words up than to put the wrong thing on the screen.
    /// </summary>
    public static CountdownEndAction Effective(CountdownEndAction action, bool hasMedia) =>
        action.NeedsMedia() && !hasMedia ? CountdownEndAction.Nothing : action;

    /// <summary>
    /// The clock never turns the output on by itself (a countdown to an hour
    /// goes on with it off): a media waits for the operator, who may have put
    /// it off on purpose. The logo and the black only say how the screen will be.
    /// </summary>
    public static bool NeedsTheOutputOn(CountdownEndAction action, bool outputOn) => action.NeedsMedia() && !outputOn;

    /// <summary>
    /// True once, the first time the countdown is seen at zero. <paramref name="alreadyRan"/>
    /// is what the caller remembers; more time added (the countdown is not
    /// finished any more) clears it so the action fires again at the new zero.
    /// </summary>
    public static bool ShouldFire(Countdown? countdown, DateTimeOffset now, bool alreadyRan) =>
        countdown is not null && !alreadyRan && countdown.HasFinished(now);

    /// <summary>The name the operator sees in the countdown window.</summary>
    public static string Name(CountdownEndAction action) => action switch
    {
        CountdownEndAction.Video => "Poner un video",
        CountdownEndAction.Background => "Poner un fondo",
        CountdownEndAction.Announcement => "Poner un anuncio",
        CountdownEndAction.Logo => "Poner el logo",
        CountdownEndAction.Black => "Ir a negro",
        _ => "No hacer nada (queda el mensaje de cierre)",
    };
}
