using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.ScreenSamples;

/// <summary>
/// The name plates of the main screen (batch 28m), drawn by both benches in the
/// slide view of each program over a lyric, at a fifth of the screen: one cell
/// for each of the eight ready designs, then the photo card with its label and
/// the «Redes con QR» design with its link. No video and no picture of the
/// computer (the files would differ), so the pictures do not change by
/// themselves. The two screen benches compile this same file.
/// </summary>
internal static class PlateSamples
{
    /// <summary>The columns of the sample.</summary>
    public const int Columns = 3;

    /// <summary>The size of each screen: a little over a fifth of 1920×1080 (the sample has to fit in a screen).</summary>
    public const double CellWidth = 400;

    public const double CellHeight = 225;

    /// <summary>The lyric behind every plate.</summary>
    public const string Lyric = "Cantad alegres al Señor,\nmortales todos por doquier";

    /// <summary>The eight designs in the order of <see cref="NamePlateDesign"/>, and then the label and the QR.</summary>
    public static IReadOnlyList<(string Name, NamePlate Plate)> Screens()
    {
        var list = NamePlateStyle.Designs
            .Select(style => (style.Name, Plate(style, "Juan Pérez", "Predicación")))
            .ToList();

        var card = NamePlateStyle.Presets.Single(s => s.Design == NamePlateDesign.PhotoCard);
        list.Add(("Tarjeta con etiqueta", Plate(card, "María González", "Alabanza") with { Tag = "Ministerio de alabanza" }));

        var social = NamePlateStyle.Presets.Single(s => s.Design == NamePlateDesign.Social);
        list.Add(("Redes con QR y enlace", Plate(social, "@somos.ecclesiacast", "Seguinos en Instagram")
            with { Link = "https://ecclesiacast.org" }));
        return list;
    }

    private static NamePlate Plate(NamePlateStyle style, string name, string role) =>
        new(name, role, StyleName: style.Name) { Style = style };
}
