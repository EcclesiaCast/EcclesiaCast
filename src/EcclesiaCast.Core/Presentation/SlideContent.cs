using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// What a slide displays: the main text, an optional caption (e.g. a Bible
/// reference like "Juan 3:16 · RVC"), an optional secondary text — the same
/// verse in a second Bible version — and the theme that styles it all.
/// A null theme renders with <see cref="SlideTheme.Fallback"/>.
/// <paramref name="BesideNamePlate"/> is true for the quick text: a name plate
/// does not hide it, it moves up to leave the plate room
/// (<see cref="QuickTextBesidePlate"/>). Songs and verses are hidden under a plate.
/// </summary>
public sealed record SlideContent(
    string MainText,
    string? Caption = null,
    string? SecondaryText = null,
    SlideTheme? Theme = null,
    SlideOverride? Override = null,
    bool BesideNamePlate = false)
{
    /// <summary>
    /// The words of <see cref="MainText"/> drawn in the second letter (the
    /// theme's «Letra para destacar»), by their place in it. The text itself
    /// never carries the asterisks that marked them, so everything else (the
    /// stage, the phone, following the song, the highlights) sees clean words.
    /// </summary>
    public IReadOnlyList<TextSpan> Emphasis { get; init; } = [];

    /// <summary>
    /// A slide from lyrics as they are written, with <c>*asterisks*</c> around
    /// the words to emphasise (see <see cref="EmphasisText"/>).
    /// </summary>
    public static SlideContent FromMarked(string marked, string? caption = null, string? secondary = null,
        SlideTheme? theme = null, SlideOverride? over = null)
    {
        var (text, spans) = EmphasisText.Parse(marked);
        return new SlideContent(text, caption, secondary, theme, over) { Emphasis = spans };
    }

    // Spans are compared by value: a record would compare the list by reference
    // and every rebuilt slide would look like a new one.
    public bool Equals(SlideContent? other) =>
        other is not null
        && MainText == other.MainText
        && Caption == other.Caption
        && SecondaryText == other.SecondaryText
        && Equals(Theme, other.Theme)
        && Equals(Override, other.Override)
        && BesideNamePlate == other.BesideNamePlate
        && Emphasis.SequenceEqual(other.Emphasis);

    public override int GetHashCode() =>
        HashCode.Combine(MainText, Caption, SecondaryText, Theme, Override, BesideNamePlate, Emphasis.Count);
}
