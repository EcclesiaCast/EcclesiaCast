namespace EcclesiaCast.Core.Themes;

/// <summary>
/// A ready-made look for the projector (songs or Bible): lettering, colours,
/// shadow, background and where the words and the caption sit, put on a theme
/// in one click and touched up after. It leaves alone what belongs to the
/// theme rather than to the look: its name, whether it is for songs or the
/// Bible, the transition and the Bible options (verse numbers, version name).
/// <para>
/// Since 10/12/2026 (tanda I) the looks come without the caption of the
/// song's title and author (nobody used it; Temas → Leyenda turns it back on)
/// and the plain colours became gradients that hold the eye without fighting
/// the words.
/// </para>
/// </summary>
public sealed record ThemePreset(string Name, string Description, Func<SlideTheme, SlideTheme> Change)
{
    /// <summary>A copy of the theme wearing this look.</summary>
    public SlideTheme ApplyTo(SlideTheme theme) => Change(theme.Clone());
}

/// <summary>The looks that come with the program, in the order the editor shows them.</summary>
public static class ThemePresets
{
    public static IReadOnlyList<ThemePreset> All { get; } =
    [
        new("Clásico", "Letra blanca y gruesa sobre un degradé azul noche, con sombra",
            t => Look(t, "Segoe UI", 92, bold: true, "#FFFFFF", "#0E1320",
                outline: 0, shadow: 0.75, to: "#1F2D4A", angle: 90)),

        new("Aurora", "Letra blanca sobre un degradé de azul a violeta, centrada",
            t => Look(t, "Segoe UI Semibold", 92, bold: false, "#FFFFFF", "#13294B",
                outline: 0, shadow: 0.6, to: "#5B2A86", angle: 30)),

        new("Claro", "Letra oscura sobre un papel cálido, para salas con luz",
            t => Look(t, "Georgia", 88, bold: false, "#1B1F2A", "#FBF8F1",
                outline: 0, shadow: 0, caption: "#5B6475", to: "#E9E0CC", angle: 90)),

        new("Sobre video", "Sin fondo y con letra contorneada, para poner un video o una foto detrás",
            t => Look(t, "Segoe UI", 100, bold: true, "#FFFFFF", "#000000",
                outline: 4, shadow: 0.8, transparent: true)),

        new("Tercio inferior", "Sólo una franja abajo, para dejar libre el resto de la imagen",
            t =>
            {
                var look = Look(t, "Segoe UI", 64, bold: true, "#FFFFFF", "#000000",
                    outline: 3, shadow: 0.85, transparent: true);
                look.AlignV = VAlign.Bottom;
                look.BoxX = 160;
                look.BoxY = 720;
                look.BoxWidth = 1600;
                look.BoxHeight = 280;
                look.MinFontSize = 28;
                look.CaptionPosition = CaptionPosition.TopRight;
                return look;
            }),

        // Asked for on 11/12/2026 (tanda M): the same strip, at the top, to leave
        // free the bottom of the picture (the preacher, the band, a caption of its own).
        new("Tercio superior", "Sólo una franja arriba, para dejar libre la parte de abajo de la imagen",
            t =>
            {
                var look = Look(t, "Segoe UI", 64, bold: true, "#FFFFFF", "#000000",
                    outline: 3, shadow: 0.85, transparent: true);
                look.AlignV = VAlign.Top;
                look.BoxX = 160;
                look.BoxY = 80;
                look.BoxWidth = 1600;
                look.BoxHeight = 280;
                look.MinFontSize = 28;
                look.CaptionPosition = CaptionPosition.BottomRight;
                return look;
            }),

        new("Elegante", "Serifa clara y delgada sobre un degradé casi negro con un toque ciruela",
            t => Look(t, "Georgia", 84, bold: false, "#F5EFE0", "#0D0F14",
                outline: 0, shadow: 0.6, caption: "#C8B98A", to: "#2C2032", angle: 135)),

        new("Alto contraste", "Letra amarilla sobre negro: se lee desde el fondo de la sala",
            t => Look(t, "Arial", 96, bold: true, "#FFE45C", "#000000",
                outline: 0, shadow: 0, caption: "#FFFFFF")),

        new("A la izquierda", "Texto a la izquierda y arriba, sobre un degradé azul petróleo",
            t =>
            {
                var look = Look(t, "Segoe UI", 80, bold: true, "#FFFFFF", "#0F1E2A",
                    outline: 0, shadow: 0.7, to: "#1F4256", angle: 0);
                look.AlignH = HAlign.Left;
                look.AlignV = VAlign.Top;
                look.CaptionPosition = CaptionPosition.BottomLeft;
                return look;
            }),

        new("Franjas negras", "Cada renglón sobre una franja negra, como un subtítulo: se lee sobre cualquier video o foto",
            t => Bands(t, LineBand.Text, "#000000", "#FFFFFF")),

        new("Franjas blancas", "Letra negra sobre una franja blanca por renglón, encima del video o la foto",
            t => Bands(t, LineBand.Text, "#FFFFFF", "#111111")),

        new("Franja negra de borde a borde", "Cada renglón sobre una franja negra que cruza toda la pantalla",
            t => Bands(t, LineBand.FullWidth, "#000000", "#FFFFFF")),

        new("Franja blanca de borde a borde", "Letra negra sobre franjas blancas que cruzan toda la pantalla",
            t => Bands(t, LineBand.FullWidth, "#FFFFFF", "#111111")),

        new("Franjas abajo", "Franjas negras en el tercio de abajo, para dejar ver el resto del video",
            t =>
            {
                var look = Bands(t, LineBand.Text, "#000000", "#FFFFFF");
                look.MaxFontSize = 60;
                look.MinFontSize = 28;
                look.AlignV = VAlign.Bottom;
                look.BoxX = 160;
                look.BoxY = 700;
                look.BoxWidth = 1600;
                look.BoxHeight = 300;
                look.CaptionPosition = CaptionPosition.TopRight;
                return look;
            }),

        new("Moderno", "Mayúsculas rectas y espaciosas sobre un degradé azul profundo",
            t =>
            {
                var look = Look(t, "Bahnschrift SemiBold", 86, bold: false, "#FFFFFF", "#0B1626",
                    outline: 0, shadow: 0.6, caption: "#8FB3D9", to: "#23406B", angle: 45);
                look.TextCase = TextCase.Upper;
                return look;
            }),

        new("Cálido", "Serifa crema sobre un degradé marrón que se enciende hacia abajo",
            t => Look(t, "Cambria", 86, bold: false, "#FFF4E0", "#24160F",
                outline: 0, shadow: 0.55, caption: "#E3B778", to: "#5A2E1A", angle: 90)),

        new("Pizarra", "Letra clara y redonda sobre gris pizarra, sin sombra",
            t => Look(t, "Calibri", 90, bold: true, "#F2F2F2", "#2E353D",
                outline: 0, shadow: 0, caption: "#A9B4C0", to: "#1B2026", angle: 90)),
    ];

    /// <summary>Puts the common parts of a look on a theme that is already a copy.</summary>
    private static SlideTheme Look(
        SlideTheme t, string font, double size, bool bold, string text, string background,
        double outline, double shadow, bool transparent = false, string caption = "#B9C6DE",
        string? to = null, double angle = 90)
    {
        t.FontFamily = font;
        t.MaxFontSize = size;
        t.MinFontSize = 36;
        t.Bold = bold;
        t.Italic = false;
        t.TextCase = TextCase.None;
        t.TextColor = text;
        t.Shadow = shadow > 0;
        t.ShadowOpacity = shadow > 0 ? shadow : 0.75;
        t.ShadowBlur = 18;
        t.OutlineWidth = outline;
        t.OutlineColor = "#000000";
        t.AlignH = HAlign.Center;
        t.AlignV = VAlign.Center;
        t.MarginHorizontal = 110;
        t.MarginVertical = 80;
        t.BoxX = t.BoxY = t.BoxWidth = t.BoxHeight = null;
        t.FitToWidth = false;
        t.BackgroundColor = background;
        t.BackgroundColor2 = to;
        t.BackgroundAngle = angle;
        t.BackgroundImagePath = null;
        t.TransparentBackground = transparent;
        t.BackgroundDim = 0;
        t.DesignJson = null;
        // The song's title and author are left out; the Bible keeps its reference.
        t.ShowCaption = t.Kind == ThemeKind.Bible;
        t.CaptionPosition = CaptionPosition.BottomRight;
        t.CaptionFontSize = 40;
        t.CaptionFontFamily = null;
        t.EmphasisFontFamily = null;
        t.EmphasisColor = null;
        t.CaptionColor = caption;
        t.SecondaryColor = caption;
        t.LineBand = LineBand.None;
        t.LineBandColor = "#000000";
        t.LineBandOpacity = 1;
        return t;
    }

    /// <summary>
    /// A look of bands behind each line: no shadow and no outline (the band
    /// already makes the words readable), over a transparent background so the
    /// video or the photo shows around the bands.
    /// </summary>
    private static SlideTheme Bands(SlideTheme t, LineBand kind, string band, string text)
    {
        var look = Look(t, "Segoe UI", 76, bold: true, text, "#000000",
            outline: 0, shadow: 0, transparent: true, caption: "#FFFFFF");
        look.LineBand = kind;
        look.LineBandColor = band;
        look.LineBandOpacity = 1;
        // The second Bible version sits on bands too: it takes the letter's
        // colour, or a white band would carry white words.
        look.SecondaryColor = text;
        return look;
    }
}
