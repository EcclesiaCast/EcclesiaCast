using System.Text.Json;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Songs;

/// <summary>Where the titles and the words sit on the slides of a design.</summary>
public enum SermonLayout
{
    Left,
    Centered,
    Right,
}

/// <summary>Where the QR code goes on an announcement: beside the words, or under them.</summary>
public enum QrPlace
{
    Right,
    Left,
    Below,
}

/// <summary>A rectangle over the 1920×1080 canvas.</summary>
public readonly record struct QrRect(double X, double Y, double Width, double Height);

/// <summary>Where the title, the text and the code of an announcement go (tanda X).</summary>
public sealed record QrLayout(QrRect Title, QrRect Text, QrRect Code)
{
    public static QrLayout For(QrPlace place, bool hasText)
    {
        if (place == QrPlace.Below)
        {
            return hasText
                ? new QrLayout(new(160, 30, 1600, 180), new(160, 220, 1600, 180), new(650, 420, 620, 620))
                : new QrLayout(new(160, 50, 1600, 250), new(160, 310, 1600, 80), new(610, 340, 700, 700));
        }

        var words = place == QrPlace.Right ? 110 : 850;
        var code = place == QrPlace.Right ? 1140 : 100;
        return new QrLayout(
            hasText ? new(words, 100, 960, 510) : new(words, 140, 960, 800),
            new(words, 650, 960, 320),
            new(code, 200, 680, 680));
    }
}

/// <summary>The blocks of words a sermon design styles, one per place they take on a kind of slide.</summary>
public enum SermonPartKind
{
    /// <summary>The words of a «Título» slide.</summary>
    Title,

    /// <summary>The title at the top of a «Puntos» or «Texto» slide.</summary>
    Heading,

    /// <summary>The points (or the text) under that title.</summary>
    Body,

    /// <summary>The words of a «Versículo» slide.</summary>
    Verse,

    /// <summary>The reference under a verse («Juan 3:16»).</summary>
    Reference,
}

/// <summary>
/// How one block of words of a design looks and where it goes, over the
/// 1920×1080 canvas: its box, its lettering, its colour, its side, and what
/// goes with it (a card behind, an accent stroke).
/// </summary>
public sealed record SermonPart(
    double X,
    double Y,
    double Width,
    double Height,
    double Size,
    string Color,
    string? Font = null,
    HAlign Align = HAlign.Left,
    VAlign AlignV = VAlign.Center,
    bool Bold = false,
    bool Italic = false,
    TextCase Case = TextCase.None,
    string? Fill = null,
    string? Bar = null,
    BarPlace BarPlace = BarPlace.None)
{
    /// <summary>The same block with its box moved to <paramref name="align"/>'s side, as wide as it was.</summary>
    public SermonPart Aligned(HAlign align) => this with { Align = align };
}

/// <summary>
/// A ready-made look for a whole sermon: the background (a colour or a
/// gradient, or none to go over the camera or a video), the lettering, and
/// how each kind of slide (title, points, verse) places and letters its
/// words. It sets the sermon's own theme, and on the slides already written
/// it changes the look of the titles, points, verses and references without
/// touching the words. The slides added afterwards come out in the same
/// design. The sermon design editor retouches any of it (tanda I, 10/12/2026).
/// </summary>
public sealed record SermonDesign(
    string Name,
    string Description,
    string Font,
    string TextColor,
    string Background,
    string Accent,
    SermonLayout Layout,
    bool Bold = true)
{
    /// <summary>The end colour of a gradient background; null for a plain colour.</summary>
    public string? Background2 { get; init; }

    /// <summary>Which way the gradient runs, in degrees (see <see cref="SlideTheme.BackgroundAngle"/>).</summary>
    public double Angle { get; init; } = 90;

    /// <summary>No background at all: the words go over the camera or a video.</summary>
    public bool Transparent { get; init; }

    /// <summary>The lettering of the titles, when it is not <see cref="Font"/>.</summary>
    public string? TitleFont { get; init; }

    /// <summary>Where the code of an announcement goes, when the design says (see <see cref="QrSide"/>).</summary>
    public QrPlace? Qr { get; init; }

    public SermonPart? TitleStyle { get; init; }
    public SermonPart? HeadingStyle { get; init; }
    public SermonPart? BodyStyle { get; init; }
    public SermonPart? VerseStyle { get; init; }
    public SermonPart? ReferenceStyle { get; init; }

    /// <summary>The side the words of this design go to.</summary>
    public HAlign Align => Layout switch
    {
        SermonLayout.Centered => HAlign.Center,
        SermonLayout.Right => HAlign.Right,
        _ => HAlign.Left,
    };

    /// <summary>
    /// Where this design puts the code of an announcement: what it says, or
    /// else opposite its words (under them when they are centred).
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public QrPlace QrSide => Qr ?? Layout switch
    {
        SermonLayout.Centered => QrPlace.Below,
        SermonLayout.Right => QrPlace.Left,
        _ => QrPlace.Right,
    };

    /// <summary>The block of words <paramref name="kind"/> as this design draws it.</summary>
    public SermonPart Part(SermonPartKind kind) => kind switch
    {
        SermonPartKind.Title => TitleStyle,
        SermonPartKind.Heading => HeadingStyle,
        SermonPartKind.Body => BodyStyle,
        SermonPartKind.Verse => VerseStyle,
        _ => ReferenceStyle,
    } ?? DefaultPart(kind);

    /// <summary>The same design with the block <paramref name="kind"/> changed.</summary>
    public SermonDesign With(SermonPartKind kind, SermonPart part) => kind switch
    {
        SermonPartKind.Title => this with { TitleStyle = part },
        SermonPartKind.Heading => this with { HeadingStyle = part },
        SermonPartKind.Body => this with { BodyStyle = part },
        SermonPartKind.Verse => this with { VerseStyle = part },
        _ => this with { ReferenceStyle = part },
    };

    /// <summary>Every block written out, so a design saved keeps them as they are seen.</summary>
    public SermonDesign Complete() => this with
    {
        TitleStyle = Part(SermonPartKind.Title),
        HeadingStyle = Part(SermonPartKind.Heading),
        BodyStyle = Part(SermonPartKind.Body),
        VerseStyle = Part(SermonPartKind.Verse),
        ReferenceStyle = Part(SermonPartKind.Reference),
    };

    /// <summary>
    /// Where each block goes when the design does not say: the titles in its
    /// accent colour at the top, the points under them, the verse in the
    /// middle and its reference under it, on the other side.
    /// </summary>
    private SermonPart DefaultPart(SermonPartKind kind)
    {
        var align = Align;
        var (x, width) = Layout == SermonLayout.Centered ? (160.0, 1600.0) : (140.0, 1640.0);
        return kind switch
        {
            SermonPartKind.Title => new SermonPart(x, 300, width, 440, 130, TextColor, TitleFont, align,
                VAlign.Center, Bold: Bold),
            SermonPartKind.Heading => new SermonPart(x, 80, width, 180, 80, Accent, TitleFont ?? Font, align,
                VAlign.Bottom, Bold: true),
            SermonPartKind.Body => new SermonPart(x, 310, width, 660, 64, TextColor, null, align,
                VAlign.Top, Bold: Bold),
            SermonPartKind.Verse => new SermonPart(x + 40, 150, width - 80, 640, 78, TextColor, null, align,
                VAlign.Center, Bold: Bold),
            _ => new SermonPart(x + 40, 830, width - 80, 110, 50, Accent, TitleFont ?? Font,
                align switch { HAlign.Left => HAlign.Right, HAlign.Right => HAlign.Left, _ => HAlign.Center },
                VAlign.Center, Bold: true),
        };
    }

    /// <summary>A copy of the theme wearing this design (its picture is taken off, so the design shows).</summary>
    public SlideTheme ApplyTo(SlideTheme theme)
    {
        var look = theme.Clone();
        look.FontFamily = Font;
        look.Bold = Bold;
        look.Italic = false;
        look.TextCase = TextCase.None;
        look.TextColor = TextColor;
        look.BackgroundColor = Background;
        look.BackgroundColor2 = Background2;
        look.BackgroundAngle = Angle;
        look.BackgroundImagePath = null;
        look.TransparentBackground = Transparent;
        look.BackgroundDim = 0;
        look.LineBand = LineBand.None;
        look.Shadow = Transparent || !IsLight(Background);
        look.ShadowOpacity = Transparent ? 0.85 : 0.55;
        look.OutlineWidth = Transparent ? 3 : 0;
        look.OutlineColor = "#000000";
        look.AlignH = Align;
        look.DesignJson = ToJson();
        return look;
    }

    /// <summary>The design written out, for <see cref="SlideTheme.DesignJson"/>.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    /// <summary>A design read back from <see cref="ToJson"/>; null when the text is not one.</summary>
    public static SermonDesign? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        try
        {
            return JsonSerializer.Deserialize<SermonDesign>(json, JsonOptions);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or ArgumentException)
        {
            return null;
        }
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>
    /// The design a theme is wearing, or null when it was touched up in Temas
    /// (its letter or colours are no longer the design's) or never had one.
    /// One of the designs of the program comes back as itself, so its card
    /// is marked; a retouched one comes back as it was saved.
    /// </summary>
    public static SermonDesign? Of(SlideTheme theme)
    {
        if (FromJson(theme.DesignJson) is { } saved)
        {
            if (!Wears(theme, saved))
                return null;
            return SermonDesigns.Known.FirstOrDefault(d => d == saved) ?? saved;
        }

        // Sermons from before the designs were written out: known by their letter and colours.
        return SermonDesigns.All.FirstOrDefault(d => d.Background2 is null && Wears(theme, d));
    }

    private static bool Wears(SlideTheme theme, SermonDesign design) =>
        string.Equals(design.Font, theme.FontFamily, StringComparison.OrdinalIgnoreCase)
        && string.Equals(design.TextColor, theme.TextColor, StringComparison.OrdinalIgnoreCase)
        && string.Equals(design.Background, theme.BackgroundColor, StringComparison.OrdinalIgnoreCase)
        && string.Equals(design.Background2 ?? string.Empty, theme.BackgroundColor2 ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);

    /// <summary>True for a background light enough to want dark letters.</summary>
    public static bool IsLight(string hex)
    {
        hex = hex.Trim();
        if (hex.Length == 9 && hex[0] == '#')
            hex = "#" + hex[3..];
        if (hex.Length != 7 || hex[0] != '#')
            return false;
        try
        {
            var r = Convert.ToInt32(hex[1..3], 16);
            var g = Convert.ToInt32(hex[3..5], 16);
            var b = Convert.ToInt32(hex[5..7], 16);
            return 0.299 * r + 0.587 * g + 0.114 * b > 140;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

/// <summary>
/// The designs that come with the program, in the order they are offered
/// (redone on 10/12/2026 with gradients, cards and accent strokes). Each one
/// reads from the back of the room: big letters, strong contrast, and the
/// titles set apart by colour, a card or a stroke.
/// </summary>
public static class SermonDesigns
{
    public static IReadOnlyList<SermonDesign> All { get; } =
    [
        Amanecer(),
        Cartel(),
        MarProfundo(),
        Bosque(),
        Vino(),
        AltoContraste(),
        Atardecer(),
        Pizarra(),
        Pergamino(),
        Luz(),
    ];

    /// <summary>
    /// The designs made for announcements with a QR code (tanda X): offered in
    /// the gallery of the sermons that have one.
    /// </summary>
    public static IReadOnlyList<SermonDesign> ForQr => QrDesigns.Value;

    /// <summary>Every design that comes with the program.</summary>
    public static IReadOnlyList<SermonDesign> Known => KnownDesigns.Value;

    private static readonly Lazy<IReadOnlyList<SermonDesign>> QrDesigns =
        new(() => [Ofrenda(), Bienvenida(), AvisoClaro(), Noche()]);

    private static readonly Lazy<IReadOnlyList<SermonDesign>> KnownDesigns = new(() => [.. All, .. ForQr]);

    private static SermonDesign Ofrenda()
    {
        const string gold = "#FFC857";
        var d = new SermonDesign("QR · Ofrenda",
            "Degradé verde, título con raya dorada y el QR grande a la derecha",
            "Segoe UI", "#FFFFFF", "#12503B", gold, SermonLayout.Left, Bold: false)
        {
            Background2 = "#08241B",
            Angle = 45,
            TitleFont = "Segoe UI Semibold",
            Qr = QrPlace.Right,
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with { Size = 130, Bold = true, Bar = gold, BarPlace = BarPlace.Under },
        };
    }

    private static SermonDesign Bienvenida()
    {
        var d = new SermonDesign("QR · Bienvenida",
            "Azul con todo centrado: el título arriba y el QR grande abajo",
            "Segoe UI", "#FFFFFF", "#173B7A", "#8FD8FF", SermonLayout.Centered, Bold: false)
        {
            Background2 = "#0B1C42",
            Angle = 90,
            TitleFont = "Segoe UI Semibold",
            Qr = QrPlace.Below,
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with { Size = 110, Bold = true },
        };
    }

    private static SermonDesign AvisoClaro()
    {
        const string blue = "#1F5FD1";
        var d = new SermonDesign("QR · Aviso claro",
            "Fondo claro, letra azul noche y el QR a la izquierda: para salas con luz",
            "Segoe UI", "#10213A", "#FFFFFF", blue, SermonLayout.Left, Bold: false)
        {
            Background2 = "#D9E4F5",
            Angle = 90,
            TitleFont = "Segoe UI Semibold",
            Qr = QrPlace.Left,
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with { Size = 130, Bold = true, Bar = blue, BarPlace = BarPlace.Under },
        };
    }

    private static SermonDesign Noche()
    {
        const string yellow = "#FFE45C";
        var d = new SermonDesign("QR · Noche",
            "Negro con título amarillo bien grueso y el QR a la derecha: el de más contraste",
            "Segoe UI", "#FFFFFF", "#000000", yellow, SermonLayout.Left)
        {
            TitleFont = "Segoe UI Black",
            Qr = QrPlace.Right,
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with { Size = 130, Color = yellow, Bold = false },
        };
    }

    /// <summary>Indigo going into plum, titles in a serif of posters with an amber rule under them.</summary>
    private static SermonDesign Amanecer()
    {
        var d = new SermonDesign("Amanecer",
            "Degradé índigo a ciruela, títulos con serifa y una raya ámbar debajo, a la izquierda",
            "Segoe UI", "#FFF6EC", "#1B1D4A", "#FFB547", SermonLayout.Left, Bold: false)
        {
            Background2 = "#4B1E52",
            Angle = 45,
            TitleFont = "Sitka Banner",
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with { Size = 150, Bold = true, Bar = "#FFB547", BarPlace = BarPlace.Under },
            HeadingStyle = d.Part(SermonPartKind.Heading) with { Bar = "#FFB547", BarPlace = BarPlace.Under, Color = "#FFFFFF" },
            ReferenceStyle = d.Part(SermonPartKind.Reference) with { Italic = true },
        };
    }

    /// <summary>A poster: condensed capitals, a yellow block for the titles, black and white for the rest.</summary>
    private static SermonDesign Cartel()
    {
        const string yellow = "#FFD400";
        var d = new SermonDesign("Cartel",
            "Letra angosta en mayúsculas, títulos en un bloque amarillo, fondo grafito",
            "Bahnschrift", "#FFFFFF", "#151515", yellow, SermonLayout.Left)
        {
            Background2 = "#2B2B2B",
            Angle = 90,
            TitleFont = "Bahnschrift SemiBold Condensed",
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with
            {
                Size = 170, Case = TextCase.Upper, Bar = yellow, BarPlace = BarPlace.Left,
            },
            HeadingStyle = new SermonPart(120, 90, 1180, 150, 86, "#111111", "Bahnschrift SemiBold Condensed",
                HAlign.Left, VAlign.Center, Bold: false, Case: TextCase.Upper, Fill: yellow),
            BodyStyle = d.Part(SermonPartKind.Body) with { Y = 320, Size = 66 },
            ReferenceStyle = new SermonPart(1180, 840, 620, 110, 50, "#111111", "Bahnschrift SemiBold Condensed",
                HAlign.Center, VAlign.Center, Case: TextCase.Upper, Fill: yellow),
        };
    }

    /// <summary>Navy into deep teal, centred, the titles on a frosted band.</summary>
    private static SermonDesign MarProfundo()
    {
        var d = new SermonDesign("Mar profundo",
            "Degradé azul marino a verde agua, centrado, títulos sobre una franja translúcida",
            "Segoe UI Semibold", "#FFFFFF", "#0A2342", "#9BE7F0", SermonLayout.Centered, Bold: false)
        {
            Background2 = "#0E5E6F",
            Angle = 90,
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with { Y = 360, Height = 360, Size = 132, Fill = "#26FFFFFF" },
            HeadingStyle = new SermonPart(0, 80, 1920, 190, 80, "#FFFFFF", "Segoe UI Semibold", HAlign.Center,
                VAlign.Center, Fill: "#2EFFFFFF"),
            BodyStyle = d.Part(SermonPartKind.Body) with { Y = 330 },
        };
    }

    /// <summary>Forest greens, a serif for reading, a leaf-green bar beside the titles.</summary>
    private static SermonDesign Bosque()
    {
        const string leaf = "#B5E48C";
        var d = new SermonDesign("Bosque",
            "Degradé verde bosque, serifa clara y una barra verde hoja al lado de los títulos",
            "Georgia", "#F1F7EC", "#0F2A1D", leaf, SermonLayout.Left, Bold: false)
        {
            Background2 = "#1F4D2C",
            Angle = 120,
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with { Size = 128, Bar = leaf, BarPlace = BarPlace.Left },
            HeadingStyle = d.Part(SermonPartKind.Heading) with { Bar = leaf, BarPlace = BarPlace.Left },
            VerseStyle = d.Part(SermonPartKind.Verse) with { Italic = true },
        };
    }

    /// <summary>Wine into near black, an old-style serif, gold rules, all centred.</summary>
    private static SermonDesign Vino()
    {
        const string gold = "#E9B872";
        var d = new SermonDesign("Vino",
            "Borravino que se oscurece hacia abajo, serifa clásica, rayas doradas, centrado",
            "Palatino Linotype", "#FFF4EA", "#5A1428", gold, SermonLayout.Centered, Bold: false)
        {
            Background2 = "#1A060D",
            Angle = 90,
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with { Size = 136, Bar = gold, BarPlace = BarPlace.Under },
            HeadingStyle = d.Part(SermonPartKind.Heading) with { Bar = gold, BarPlace = BarPlace.Under },
            ReferenceStyle = d.Part(SermonPartKind.Reference) with { Bold = false, Italic = true, Size = 54 },
        };
    }

    /// <summary>Black, white and yellow, the heaviest letters: for big rooms and weak projectors.</summary>
    private static SermonDesign AltoContraste()
    {
        const string yellow = "#FFE45C";
        var d = new SermonDesign("Alto contraste",
            "Blanco sobre negro con títulos amarillos bien gruesos: se lee desde el fondo de la sala",
            "Segoe UI", "#FFFFFF", "#000000", yellow, SermonLayout.Left)
        {
            TitleFont = "Segoe UI Black",
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with { Size = 140, Color = yellow, Bold = false },
            HeadingStyle = d.Part(SermonPartKind.Heading) with { Size = 88, Bold = false, Bar = yellow, BarPlace = BarPlace.Left },
            BodyStyle = d.Part(SermonPartKind.Body) with { Size = 70 },
            VerseStyle = d.Part(SermonPartKind.Verse) with { Size = 84 },
        };
    }

    /// <summary>Violet into coral, everything to the right, the titles on a dark card.</summary>
    private static SermonDesign Atardecer()
    {
        var d = new SermonDesign("Atardecer",
            "Degradé violeta a coral, todo a la derecha, títulos sobre un cuadro oscuro",
            "Segoe UI", "#FFFFFF", "#2B1055", "#FFD6A5", SermonLayout.Right)
        {
            Background2 = "#C4504A",
            Angle = 20,
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with { Size = 136, Fill = "#59000000" },
            HeadingStyle = new SermonPart(560, 80, 1240, 180, 78, "#FFD6A5", "Segoe UI", HAlign.Right,
                VAlign.Center, Bold: true, Fill: "#59000000"),
        };
    }

    /// <summary>A slate board, a rounded engineering sans, a teal bar.</summary>
    private static SermonDesign Pizarra()
    {
        const string teal = "#4DD0E1";
        var d = new SermonDesign("Pizarra",
            "Gris pizarra, letra recta y espaciosa, barra turquesa al lado de los títulos",
            "Bahnschrift", "#ECEFF1", "#2A353C", teal, SermonLayout.Left, Bold: false)
        {
            Background2 = "#182025",
            Angle = 90,
            TitleFont = "Bahnschrift SemiBold",
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with { Size = 136, Bar = teal, BarPlace = BarPlace.Left },
            HeadingStyle = d.Part(SermonPartKind.Heading) with { Bold = false, Bar = teal, BarPlace = BarPlace.Left },
        };
    }

    /// <summary>For rooms with light: warm paper, dark brown letters, a brick-red rule, centred.</summary>
    private static SermonDesign Pergamino()
    {
        const string brick = "#8C2F1B";
        var d = new SermonDesign("Pergamino",
            "Papel cálido con letra marrón y una raya color ladrillo: para salas con luz",
            "Constantia", "#2B2118", "#F7F1E3", brick, SermonLayout.Centered, Bold: false)
        {
            Background2 = "#E6D8BB",
            Angle = 90,
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with { Size = 132, Color = "#2B2118", Bar = brick, BarPlace = BarPlace.Under },
            HeadingStyle = d.Part(SermonPartKind.Heading) with { Bar = brick, BarPlace = BarPlace.Under },
            ReferenceStyle = d.Part(SermonPartKind.Reference) with { Italic = true, Bold = false },
        };
    }

    /// <summary>White and cool grey, navy letters, a blue bar: clean and bright.</summary>
    private static SermonDesign Luz()
    {
        const string blue = "#1F5FD1";
        var d = new SermonDesign("Luz",
            "Blanco a gris frío, letra azul noche y una barra azul: limpio y luminoso",
            "Segoe UI", "#0F1B2D", "#FFFFFF", blue, SermonLayout.Left, Bold: false)
        {
            Background2 = "#DDE5F0",
            Angle = 90,
            TitleFont = "Segoe UI Semibold",
        };
        return d with
        {
            TitleStyle = d.Part(SermonPartKind.Title) with { Size = 136, Bar = blue, BarPlace = BarPlace.Under },
            HeadingStyle = d.Part(SermonPartKind.Heading) with { Bold = false, Bar = blue, BarPlace = BarPlace.Left },
            ReferenceStyle = d.Part(SermonPartKind.Reference) with { Color = blue },
        };
    }
}
