using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Presentation;

/// <summary>One movement of the words: how they come or go, and in how many milliseconds.</summary>
public readonly record struct TextMove(SlideTransition Kind, double Milliseconds)
{
    /// <summary>The longest a movement may take: anything longer outlasts the change it covers.</summary>
    public const double MaxMilliseconds = 5000;

    /// <summary>No movement at all: the words are simply there, or gone.</summary>
    public bool IsCut => Kind == SlideTransition.None || Milliseconds <= 0;
}

/// <summary>
/// What happens to the words on one change: how the old ones leave and how the
/// new ones arrive. Null when there is nothing to take off, or to bring in.
/// </summary>
public readonly record struct TextChange(TextMove? Leave, TextMove? Arrive);

/// <summary>
/// Which of a theme's three transitions plays: the entrance (the first slide
/// on a screen without words), the change from one slide to the next, and the
/// exit (the words leave and nothing takes their place).
/// </summary>
public static class TextTransitions
{
    public static TextMove Entrance(SlideTheme theme) => Move(theme.EnterTransition, theme.EnterTransitionMs);

    public static TextMove Change(SlideTheme theme) => Move(theme.Transition, theme.TransitionMs);

    public static TextMove Exit(SlideTheme theme) => Move(theme.ExitTransition, theme.ExitTransitionMs);

    /// <summary>
    /// The movements for going from <paramref name="shown"/> to
    /// <paramref name="next"/>; either can be null, or a slide without words,
    /// both meaning nothing is written. Going between songs and the Bible
    /// counts as one leaving and the other arriving, each with its own theme:
    /// the first verse after a song enters the way the Bible's theme says.
    /// </summary>
    public static TextChange Between(SlideContent? shown, SlideContent? next)
    {
        var from = HasWords(shown) ? ThemeOf(shown!) : null;
        var to = HasWords(next) ? ThemeOf(next!) : null;

        if (from is null)
            return new TextChange(null, to is null ? null : Entrance(to));
        if (to is null)
            return new TextChange(Exit(from), null);
        if (from.Kind != to.Kind)
            return new TextChange(Exit(from), Entrance(to));

        // One slide giving way to the next: the old words go the way the new
        // ones come.
        return new TextChange(Change(to), Change(to));
    }

    private static SlideTheme ThemeOf(SlideContent slide) => slide.Theme ?? SlideTheme.Fallback;

    private static bool HasWords(SlideContent? slide) =>
        slide is not null
        && (!string.IsNullOrWhiteSpace(slide.MainText)
            || slide.Override?.TextBoxes.Any(b => !string.IsNullOrWhiteSpace(b.Text)) == true);

    private static TextMove Move(SlideTransition kind, double milliseconds) =>
        new(kind, double.IsNaN(milliseconds) ? 0 : Math.Clamp(milliseconds, 0, TextMove.MaxMilliseconds));
}
