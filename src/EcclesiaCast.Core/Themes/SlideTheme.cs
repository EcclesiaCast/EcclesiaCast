namespace EcclesiaCast.Core.Themes;

public enum ThemeKind
{
    Song,
    Bible,
}

public enum HAlign
{
    Left,
    Center,
    Right,
}

public enum VAlign
{
    Top,
    Center,
    Bottom,
}

public enum CaptionPosition
{
    TopLeft,
    TopCenter,
    TopRight,
    BottomLeft,
    BottomCenter,
    BottomRight,
}

/// <summary>How the text's casing is transformed, mirroring ProPresenter's options.</summary>
public enum TextCase
{
    None,
    Upper,
    Title,
    Sentence,

    /// <summary>Everything in lower case.</summary>
    Lower,
}

/// <summary>Bands of colour behind the lines of the text (see <see cref="SlideTheme.LineBand"/>).</summary>
public enum LineBand
{
    /// <summary>No bands.</summary>
    None,

    /// <summary>Each band as wide as its line, with a little room at the sides.</summary>
    Text,

    /// <summary>Each band from one edge of the screen to the other.</summary>
    FullWidth,
}

/// <summary>
/// How one slide gives way to the next. Churches differ on this: some want
/// the words to appear without ceremony, others want a soft fade so the
/// change is not jarring on a big screen.
/// </summary>
public enum SlideTransition
{
    /// <summary>Cut. The next slide is simply there.</summary>
    None,

    Fade,

    /// <summary>The new text comes in from the right, like turning a page.</summary>
    SlideLeft,

    /// <summary>The new text rises from below.</summary>
    SlideUp,

    /// <summary>The text settles in from slightly larger.</summary>
    Zoom,
}

/// <summary>
/// Everything configurable about how a slide looks. Sizes and margins are
/// in pixels over the virtual 1920×1080 canvas that <c>SlideView</c> renders.
/// </summary>
public sealed class SlideTheme
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ThemeKind Kind { get; set; }

    /// <summary>When the theme went to the trash (UTC); null while it is in use.</summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// The song this theme belongs to, when it is a song's own theme (one
    /// edited from the song itself); null for the shared themes the theme
    /// manager lists. An own theme follows nothing: editing the main theme
    /// leaves it as it is.
    /// </summary>
    public int? OwnerSongId { get; set; }

    // ── Texto principal ──────────────────────────────────────────
    public string FontFamily { get; set; } = "Segoe UI";

    /// <summary>Preferred size; auto-fit shrinks from here down to <see cref="MinFontSize"/>.</summary>
    public double MaxFontSize { get; set; } = 92;

    /// <summary>Floor of the auto-fit; below this the text just overflows.</summary>
    public double MinFontSize { get; set; } = 36;

    public bool Bold { get; set; } = true;
    public bool Italic { get; set; }
    /// <summary>Casing applied to the projected text (none, ALL CAPS, Title, Sentence, lower).</summary>
    public TextCase TextCase { get; set; }

    public bool Shadow { get; set; } = true;

    /// <summary>How dark the drop shadow is, 0–1. Only used when <see cref="Shadow"/> is on.</summary>
    public double ShadowOpacity { get; set; } = 0.75;

    /// <summary>How far the drop shadow spreads, in canvas pixels.</summary>
    public double ShadowBlur { get; set; } = 18;

    /// <summary>
    /// Halo drawn around every letter, in canvas pixels; 0 turns it off. It is
    /// what keeps white text readable over a white background.
    /// </summary>
    public double OutlineWidth { get; set; }

    public string OutlineColor { get; set; } = "#000000";

    public string TextColor { get; set; } = "#FFFFFF";

    // ── Letra para destacar ──────────────────────────────────────
    // The words written between asterisks (see Presentation.EmphasisText).

    /// <summary>
    /// The second letter, for the emphasised words. Null: the main letter,
    /// heavier, so marking a word does something even before choosing one.
    /// </summary>
    public string? EmphasisFontFamily { get; set; }

    /// <summary>The colour of the emphasised words; null: the text colour.</summary>
    public string? EmphasisColor { get; set; }

    // ── Franjas detrás de cada renglón ───────────────────────────

    /// <summary>
    /// A band of colour behind every line of the text (the «caption» look of
    /// a video): none, as wide as each line, or from edge to edge of the screen.
    /// </summary>
    public LineBand LineBand { get; set; }

    /// <summary>The colour of the bands: usually black (with white letters) or white (with black ones).</summary>
    public string LineBandColor { get; set; } = "#000000";

    /// <summary>How solid the bands are, 0–1: below 1 the background shows through them.</summary>
    public double LineBandOpacity { get; set; } = 1;
    public HAlign AlignH { get; set; } = HAlign.Center;
    public VAlign AlignV { get; set; } = VAlign.Center;

    // ── Márgenes (px sobre 1920×1080) ────────────────────────────
    public double MarginHorizontal { get; set; } = 110;
    public double MarginVertical { get; set; } = 80;

    // ── Caja de texto por defecto (px sobre 1920×1080) ───────────
    // Si está definida, reemplaza a los márgenes como área de texto.
    public double? BoxX { get; set; }
    public double? BoxY { get; set; }
    public double? BoxWidth { get; set; }
    public double? BoxHeight { get; set; }

    /// <summary>Achicar el texto hasta que ningún renglón se parta en dos líneas.</summary>
    public bool FitToWidth { get; set; }

    // ── Fondo ────────────────────────────────────────────────────
    public string BackgroundColor { get; set; } = "#10141E";
    public string? BackgroundImagePath { get; set; }

    /// <summary>No solid fill: lets whatever is behind (a video/image layer) show through.</summary>
    public bool TransparentBackground { get; set; }

    /// <summary>0–1: black layer over the background to keep text readable.</summary>
    public double BackgroundDim { get; set; }

    /// <summary>
    /// The second colour of a gradient background (asked for on 10/12/2026,
    /// tanda I): the background goes from <see cref="BackgroundColor"/> to this
    /// one. Null, the default, is a plain colour.
    /// </summary>
    public string? BackgroundColor2 { get; set; }

    /// <summary>
    /// Which way the gradient runs, in degrees: 0 from left to right, 90 from
    /// top to bottom, 45 from the top-left corner to the bottom-right one.
    /// </summary>
    public double BackgroundAngle { get; set; } = 90;

    /// <summary>
    /// The sermon design this theme wears, written out (see
    /// <see cref="Songs.SermonDesign"/>): how each kind of slide places and
    /// letters its title and its words. Null on the themes of songs and the
    /// Bible, and on a sermon that never had a design.
    /// </summary>
    public string? DesignJson { get; set; }

    // ── Leyenda (canciones: título/artista · Biblia: referencia) ─
    public bool ShowCaption { get; set; } = true;
    public CaptionPosition CaptionPosition { get; set; } = CaptionPosition.BottomRight;
    public double CaptionFontSize { get; set; } = 40;

    /// <summary>Caption typeface; null uses the main text font.</summary>
    public string? CaptionFontFamily { get; set; }

    public string CaptionColor { get; set; } = "#B9C6DE";

    // ── Segunda versión bíblica (proyección de dos versiones) ────
    /// <summary>The 2nd version renders with the same style as the main text.</summary>
    public bool SecondaryMatchesPrimary { get; set; }

    /// <summary>Size of the 2nd version relative to the main text (when it differs).</summary>
    public double SecondaryScale { get; set; } = 0.62;

    public string SecondaryColor { get; set; } = "#C9D4E8";

    public bool SecondaryItalic { get; set; } = true;

    // ── Solo Biblia ──────────────────────────────────────────────
    /// <summary>Include the version abbreviation in the reference caption.</summary>
    public bool ShowVersionName { get; set; } = true;

    /// <summary>Prefix each verse's text with its number.</summary>
    public bool ShowVerseNumbers { get; set; }

    /// <summary>
    /// Keep «Selah» and the headings some files put before a Psalm. Off by
    /// default: most churches read the verses and skip both.
    /// </summary>
    public bool ShowSelahAndTitles { get; set; }

    /// <summary>
    /// The most characters of a verse on one slide; a longer one goes over
    /// several (see <see cref="Bible.VerseSplitter"/>). 0, the default, is off.
    /// </summary>
    public int VerseSplitMaxChars { get; set; }

    // ── Transiciones del texto ───────────────────────────────────
    // Three of them (see Presentation.TextTransitions): the entrance on a
    // screen without words, the change between slides and the exit.

    /// <summary>How the text arrives when one slide gives way to the next.</summary>
    public SlideTransition Transition { get; set; } = SlideTransition.Fade;

    /// <summary>
    /// How long the transition takes, in milliseconds. Kept short on purpose:
    /// anything slow enough to admire is slow enough to lose the singers.
    /// </summary>
    public double TransitionMs { get; set; } = 280;

    /// <summary>How the first slide arrives, when no words were on the screen.</summary>
    public SlideTransition EnterTransition { get; set; } = SlideTransition.Fade;

    public double EnterTransitionMs { get; set; } = 280;

    /// <summary>How the words leave when nothing takes their place.</summary>
    public SlideTransition ExitTransition { get; set; } = SlideTransition.Fade;

    public double ExitTransitionMs { get; set; } = 280;

    /// <summary>Built-in look used when nothing is configured yet.</summary>
    public static SlideTheme Fallback { get; } = new() { Name = "(integrado)" };

    public SlideTheme Clone() => (SlideTheme)MemberwiseClone();
}
