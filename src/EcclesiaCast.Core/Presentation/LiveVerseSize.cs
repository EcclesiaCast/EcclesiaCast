using System.Globalization;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// The A− / A+ of the live verse: a short verse can look small on the screen,
/// and the operator makes it bigger (or smaller) without touching the Bible's
/// theme. The size lasts while the verses come from the same chapter; the
/// first verse of another one goes back to the theme's size. The theme's
/// auto-fit still applies, so a long verse never spills off the screen: it
/// only shrinks back to what fits.
/// </summary>
public sealed class LiveVerseSize
{
    public const double Min = 0.5;
    public const double Max = 2.5;
    public const double Step = 0.1;
    public const double Default = 1.0;

    /// <summary>The largest and smallest letters the screen can take, as the theme editor allows.</summary>
    private const double LargestFont = 400;
    private const double SmallestFont = 10;

    private (int Book, int Chapter)? _passage;

    /// <summary>How much bigger (above 1) or smaller (below 1) than the theme the verse is drawn.</summary>
    public double Scale { get; private set; } = Default;

    public bool IsChanged => Math.Abs(Scale - Default) > 0.001;

    /// <summary>«100 %», «130 %»: what the box between the two buttons says.</summary>
    public string Label => (Scale * 100).ToString("0", CultureInfo.InvariantCulture) + " %";

    /// <summary>
    /// The chapter of the verse about to go live (or, with no verse live, of
    /// the one open). Another chapter starts again at the theme's size; the
    /// result says whether that happened, so the box can show it.
    /// </summary>
    public bool Enter(int book, int chapter)
    {
        var passage = (book, chapter);
        if (_passage == passage)
            return false;

        var hadPassage = _passage is not null;
        _passage = passage;
        if (!hadPassage || !IsChanged)
            return false;

        Scale = Default;
        return true;
    }

    /// <summary>One click of A+ (direction above zero) or A−; false when it is already at the end.</summary>
    public bool Nudge(int direction)
    {
        var next = Math.Clamp(Math.Round(Scale + Math.Sign(direction) * Step, 1), Min, Max);
        if (Math.Abs(next - Scale) < 0.001)
            return false;

        Scale = next;
        return true;
    }

    /// <summary>Back to the theme's size; false when it already was.</summary>
    public bool Reset()
    {
        if (!IsChanged)
            return false;

        Scale = Default;
        return true;
    }

    public SlideContent Apply(SlideContent slide) => Apply(slide, Scale);

    /// <summary>
    /// The slide with its letters <paramref name="scale"/> times the size the
    /// slide or its theme asks for. At 1 it is the same slide, untouched.
    /// </summary>
    public static SlideContent Apply(SlideContent slide, double scale)
    {
        if (double.IsNaN(scale) || Math.Abs(scale - Default) < 0.001)
            return slide;

        var over = slide.Override ?? new SlideOverride();
        var size = over.FontSize ?? (slide.Theme ?? SlideTheme.Fallback).MaxFontSize;
        var scaled = Math.Clamp(Math.Round(size * Math.Clamp(scale, Min, Max)), SmallestFont, LargestFont);
        return slide with { Override = over with { FontSize = scaled } };
    }
}
