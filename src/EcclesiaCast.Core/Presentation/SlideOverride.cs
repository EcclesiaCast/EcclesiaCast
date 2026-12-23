using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// Per-slide design overrides (the ProPresenter-style slide editor): an
/// optional text box (position/size over the 1920×1080 canvas) plus optional
/// format tweaks. Null properties fall back to the slide's theme, so only the
/// things you actually change are stored.
/// </summary>
public sealed record SlideOverride(
    double? BoxX = null,
    double? BoxY = null,
    double? BoxWidth = null,
    double? BoxHeight = null,
    double? FontSize = null,
    string? FontFamily = null,
    bool? Bold = null,
    bool? Italic = null,
    bool? Underline = null,
    bool? Strikethrough = null,
    bool? Shadow = null,
    double? ShadowOpacity = null,
    double? OutlineWidth = null,
    string? OutlineColor = null,
    string? TextColor = null,
    HAlign? AlignH = null,
    VAlign? AlignV = null,
    TextCase? Case = null,
    double? LineSpacing = null,
    bool? FitToWidth = null,

    /// <summary>
    /// Extra text boxes drawn over this slide. Null or empty on almost every
    /// slide, which is why they hang off the slide's own design rather than
    /// off the theme.
    /// </summary>
    IReadOnlyList<SlideTextBox>? Boxes = null,

    /// <summary>
    /// On a sermon's verse slide, the verses it shows and the passage they
    /// came from, so the sermon editor can list, extend and redo them. Not
    /// part of the look: copying a format never carries it.
    /// </summary>
    SlideVerses? Verses = null,

    /// <summary>
    /// A card behind the main words, hugging them («#AARRGGBB» lets the
    /// background show through). Null: nothing behind.
    /// </summary>
    string? Fill = null,

    /// <summary>The colour of the accent stroke of the main words; null: none.</summary>
    string? Bar = null,

    BarPlace? BarPlace = null,

    /// <summary>
    /// A background of this slide's own (a picture, a video or a YouTube of
    /// the library): it goes on the screen by itself when the slide does, as
    /// Holyrics does for verses and choruses (asked for on 20/12/2026). Null:
    /// the song's background. Not part of the look: copying a format never
    /// carries it, and «back to the theme» keeps it.
    /// </summary>
    int? BackgroundMediaId = null,

    /// <summary>The second letter, for the words between asterisks; null: the theme's.</summary>
    string? EmphasisFontFamily = null,

    /// <summary>
    /// Pictures and shapes of this slide, drawn in this order: those
    /// <see cref="SlideElement.Behind"/> under all the words, the rest over
    /// them. Null or empty on almost every slide.
    /// </summary>
    IReadOnlyList<SlideElement>? Elements = null)
{
    public bool HasBox => BoxX is not null && BoxY is not null && BoxWidth is not null && BoxHeight is not null;

    /// <summary>The extra boxes, never null.</summary>
    public IReadOnlyList<SlideTextBox> TextBoxes => Boxes ?? [];

    /// <summary>True when the slide is designed by hand: anything other than its own background.</summary>
    public bool HasDesign => !(this with { BackgroundMediaId = null }).IsEmpty;

    /// <summary>
    /// <paramref name="over"/> with <paramref name="mediaId"/> as its own
    /// background (null takes it away); null when nothing is left.
    /// </summary>
    public static SlideOverride? WithBackground(SlideOverride? over, int? mediaId)
    {
        var result = (over ?? new SlideOverride()) with { BackgroundMediaId = mediaId };
        return result.IsEmpty ? null : result;
    }

    /// <summary>The pictures and shapes, never null.</summary>
    public IReadOnlyList<SlideElement> FreeElements => Elements ?? [];

    /// <summary>
    /// True when nothing is overridden (equivalent to null). The boxes are
    /// checked by hand: a record compares lists by reference, and an empty
    /// list means the same as none at all.
    /// </summary>
    public bool IsEmpty => TextBoxes.Count == 0 && FreeElements.Count == 0
        && (this with { Boxes = null, Elements = null }) == new SlideOverride();
}
