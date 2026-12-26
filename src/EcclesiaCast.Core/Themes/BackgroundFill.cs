using EcclesiaCast.Core.Localization;
using System.Globalization;
using System.Text.RegularExpressions;

namespace EcclesiaCast.Core.Themes;

/// <summary>
/// A background of colour, or of a gradient between two colours, that the
/// Bible, a song or a sermon can have as its own (tanda R, 11/12/2026). Until
/// then a background of its own could only be a picture or a video of Medios.
///
/// It is kept as a short text («#0B1A33», or «#0B1A33;#1E3A8A;90» for a
/// gradient): in the song's row (<see cref="Songs.Song.BackgroundFill"/>) and,
/// for the Bible, in the settings, beside its background of Medios. Like
/// that one, it wins over the theme's background: the slides are drawn with
/// it (<see cref="Over"/>) and, as the song or the verse goes live, the
/// background of Medios that was on the screen is taken off so it shows.
/// </summary>
public sealed partial record BackgroundFill
{
    /// <summary>Where the Bible's own colour or gradient is kept (the settings).</summary>
    public const string BibleSettingKey = "bible.background.fill";

    public BackgroundFill(string color, string? color2 = null, double angle = 90)
    {
        Color = Normal(color) ?? throw new ArgumentException($"«{color}» no es un color.", nameof(color));
        Color2 = color2 is null ? null : Normal(color2) ?? throw new ArgumentException($"«{color2}» no es un color.", nameof(color2));
        Angle = double.IsFinite(angle) ? ((angle % 360) + 360) % 360 : 90;
    }

    /// <summary>The colour, or the first one of the gradient: «#RRGGBB» (or «#AARRGGBB»), upper case.</summary>
    public string Color { get; }

    /// <summary>The second colour of the gradient; null for a plain colour.</summary>
    public string? Color2 { get; }

    /// <summary>Which way the gradient runs, as <see cref="SlideTheme.BackgroundAngle"/>.</summary>
    public double Angle { get; }

    public bool IsGradient => Color2 is not null;

    /// <summary>What the button over the slides says: «color» or «degradé».</summary>
    public string Kind => IsGradient ? Say.T("degradé") : Say.T("color");

    /// <summary>The text it is kept as.</summary>
    public string Format() => Color2 is null
        ? Color
        : string.Join(';', Color, Color2, Angle.ToString("0.##", CultureInfo.InvariantCulture));

    public override string ToString() => Format();

    /// <summary>The fill kept as <paramref name="text"/>; null when there is none or it is not readable.</summary>
    public static BackgroundFill? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var parts = text.Split(';', StringSplitOptions.TrimEntries);
        if (Normal(parts[0]) is not { } first)
            return null;
        if (parts.Length == 1 || string.IsNullOrEmpty(parts[1]))
            return new BackgroundFill(first);
        if (Normal(parts[1]) is not { } second)
            return new BackgroundFill(first);

        var angle = parts.Length > 2 && double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var a)
            ? a
            : 90;
        return new BackgroundFill(first, second, angle);
    }

    /// <summary>
    /// <paramref name="theme"/> with this background instead of its own: the
    /// colour or the gradient, without the theme's picture, darkening or
    /// transparency (a theme «sin fondo» would let the colour go unseen).
    /// The theme itself is not touched.
    /// </summary>
    public SlideTheme Over(SlideTheme theme)
    {
        var look = theme.Clone();
        look.BackgroundColor = Color;
        look.BackgroundColor2 = Color2;
        look.BackgroundAngle = Color2 is null ? theme.BackgroundAngle : Angle;
        look.BackgroundImagePath = null;
        look.TransparentBackground = false;
        look.BackgroundDim = 0;
        return look;
    }

    /// <summary>«#rgb», «#rrggbb» or «#aarrggbb» written as «#RRGGBB» / «#AARRGGBB»; null when it is not one.</summary>
    public static string? Normal(string? hex)
    {
        hex = hex?.Trim();
        if (string.IsNullOrEmpty(hex) || !HexColor().IsMatch(hex))
            return null;
        hex = hex.ToUpperInvariant();
        return hex.Length == 4 ? $"#{hex[1]}{hex[1]}{hex[2]}{hex[2]}{hex[3]}{hex[3]}" : hex;
    }

    [GeneratedRegex("^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$")]
    private static partial Regex HexColor();

    // ── Lo que ofrece el selector ────────────────────────────────

    /// <summary>
    /// Colours that look good on a projector: deep and not too bright, so
    /// the white letters of most themes stand out and the room is not lit up
    /// (a light colour washes out on a projector and tires the eyes). White
    /// and cream are there for themes with dark letters.
    /// </summary>
    public static IReadOnlyList<(string Name, string Hex)> Palette =>
    [
        ("Negro", "#000000"),
        (Say.T("Carbón"), "#1F2328"),
        (Say.T("Azul noche"), "#0B1A33"),
        (Say.T("Azul"), "#1E3A8A"),
        (Say.T("Petróleo"), "#0F5257"),
        (Say.T("Verde bosque"), "#14532D"),
        (Say.T("Bordó"), "#5B1A2B"),
        (Say.T("Rojo oscuro"), "#7F1D1D"),
        (Say.T("Violeta"), "#3B1F5C"),
        (Say.T("Púrpura"), "#581C87"),
        (Say.T("Café"), "#3E2A1E"),
        (Say.T("Dorado viejo"), "#6B4F1D"),
        (Say.T("Crema"), "#F5EFE0"),
        (Say.T("Blanco"), "#FFFFFF"),
    ];

    /// <summary>Gradients ready to use, of the same kind of colours.</summary>
    public static IReadOnlyList<(string Name, BackgroundFill Fill)> SuggestedGradients =>
    [
        (Say.T("Noche"), new BackgroundFill("#0B1A33", "#1E3A8A", 90)),
        (Say.T("Amanecer"), new BackgroundFill("#3B1F5C", "#B45309", 90)),
        (Say.T("Océano"), new BackgroundFill("#0F5257", "#0B1A33", 45)),
        (Say.T("Brasas"), new BackgroundFill("#7F1D1D", "#1F0A0A", 90)),
        (Say.T("Bosque"), new BackgroundFill("#14532D", "#052E16", 90)),
        (Say.T("Realeza"), new BackgroundFill("#581C87", "#1E3A8A", 45)),
        (Say.T("Grafito"), new BackgroundFill("#374151", "#0B0F14", 90)),
        (Say.T("Oro"), new BackgroundFill("#6B4F1D", "#1F1608", 90)),
    ];

    /// <summary>The ways a gradient can run, as the theme editor offers them.</summary>
    public static IReadOnlyList<(string Name, double Angle)> Directions =>
    [
        (Say.T("De arriba hacia abajo"), 90),
        (Say.T("De izquierda a derecha"), 0),
        (Say.T("En diagonal"), 45),
    ];

    /// <summary>The offered direction nearest to <paramref name="angle"/> (its index in <see cref="Directions"/>).</summary>
    public static int DirectionIndex(double angle)
    {
        angle = ((angle % 180) + 180) % 180;
        return angle switch { < 22.5 or >= 157.5 => 1, > 67.5 and < 112.5 => 0, _ => 2 };
    }
}
