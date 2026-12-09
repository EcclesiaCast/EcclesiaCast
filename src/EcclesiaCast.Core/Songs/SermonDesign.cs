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

/// <summary>
/// A ready-made look for a whole sermon: the lettering, the colours and where
/// each kind of slide (title, points, verse…) puts its words. It sets the
/// sermon's own theme and the colours of the titles and references already
/// written; the slides added afterwards come out in the same design.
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
    /// <summary>A copy of the theme wearing this design (its picture is taken off, so the design shows).</summary>
    public SlideTheme ApplyTo(SlideTheme theme)
    {
        var look = theme.Clone();
        look.FontFamily = Font;
        look.Bold = Bold;
        look.TextColor = TextColor;
        look.BackgroundColor = Background;
        look.BackgroundImagePath = null;
        look.TransparentBackground = false;
        look.BackgroundDim = 0;
        look.Shadow = !IsLight(Background);
        look.ShadowOpacity = 0.6;
        look.OutlineWidth = 0;
        look.AlignH = Layout switch
        {
            SermonLayout.Left => HAlign.Left,
            SermonLayout.Right => HAlign.Right,
            _ => HAlign.Center,
        };
        return look;
    }

    /// <summary>The design a theme is wearing, or null when it was touched up or never had one.</summary>
    public static SermonDesign? Of(SlideTheme theme) =>
        SermonDesigns.All.FirstOrDefault(d =>
            string.Equals(d.Font, theme.FontFamily, StringComparison.OrdinalIgnoreCase)
            && string.Equals(d.TextColor, theme.TextColor, StringComparison.OrdinalIgnoreCase)
            && string.Equals(d.Background, theme.BackgroundColor, StringComparison.OrdinalIgnoreCase));

    private static bool IsLight(string hex)
    {
        if (hex.Length != 7 || hex[0] != '#')
            return false;
        var r = Convert.ToInt32(hex[1..3], 16);
        var g = Convert.ToInt32(hex[3..5], 16);
        var b = Convert.ToInt32(hex[5..7], 16);
        return 0.299 * r + 0.587 * g + 0.114 * b > 140;
    }
}

/// <summary>The designs that come with the program, in the order they are offered.</summary>
public static class SermonDesigns
{
    public static IReadOnlyList<SermonDesign> All { get; } =
    [
        new("Clásico oscuro", "Letra blanca sobre azul noche, títulos dorados, a la izquierda",
            "Segoe UI", "#FFFFFF", "#10141E", "#F2C14E", SermonLayout.Left),

        new("Claro", "Letra oscura sobre crema, títulos color ladrillo: para salas con luz",
            "Georgia", "#1B1F2A", "#F4F1EA", "#9C4A1A", SermonLayout.Left, Bold: false),

        new("Noche dorada", "Serifa clara sobre casi negro, títulos dorados, centrado",
            "Georgia", "#F5EFE0", "#0D0F14", "#D4AF37", SermonLayout.Centered, Bold: false),

        new("Azul profundo", "Blanco sobre azul marino, títulos celestes, centrado",
            "Segoe UI", "#FFFFFF", "#0B2A4A", "#7FD1FF", SermonLayout.Centered),

        new("Bosque", "Verde oscuro con títulos verde hoja, a la izquierda",
            "Georgia", "#F1F7EC", "#123524", "#A7D676", SermonLayout.Left, Bold: false),

        new("Vino", "Borravino con títulos naranja suave, centrado",
            "Georgia", "#FFF4EA", "#4A1424", "#F2A65A", SermonLayout.Centered, Bold: false),

        new("Alto contraste", "Blanco sobre negro, títulos amarillos: se lee desde el fondo de la sala",
            "Arial", "#FFFFFF", "#000000", "#FFE45C", SermonLayout.Left),

        new("Atardecer", "Violeta oscuro con títulos durazno, todo a la derecha",
            "Segoe UI", "#FFFFFF", "#3B1F4B", "#FF9F6B", SermonLayout.Right),

        new("Pizarra", "Gris azulado con títulos verde agua, a la izquierda",
            "Segoe UI Semibold", "#E8ECF1", "#2B3440", "#5CC8B0", SermonLayout.Left, Bold: false),

        new("Papel", "Color papel viejo con letra marrón, centrado",
            "Palatino Linotype", "#2A2118", "#EFE6D2", "#8A3B12", SermonLayout.Centered, Bold: false),
    ];
}
