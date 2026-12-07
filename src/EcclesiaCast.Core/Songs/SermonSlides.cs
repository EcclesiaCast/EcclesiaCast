using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Songs;

/// <summary>The ready-made arrangements offered when a slide is added to a sermon.</summary>
public enum SermonFormat
{
    Title,
    TitleAndPoints,
    TitlePointsAndText,
    Verse,
    Blank,
}

/// <summary>
/// Builds the slides of each <see cref="SermonFormat"/>: the main text and the
/// extra boxes already in place, with words to write over. The main text is
/// the part that can grow (the points, the verse) because it shrinks to fit
/// its box; titles and references go in extra boxes.
/// </summary>
public static class SermonSlides
{
    public static readonly IReadOnlyList<(SermonFormat Format, string Name)> Formats =
    [
        (SermonFormat.Title, "Título"),
        (SermonFormat.TitleAndPoints, "Título y puntos"),
        (SermonFormat.TitlePointsAndText, "Título, puntos y texto"),
        (SermonFormat.Verse, "Versículo"),
        (SermonFormat.Blank, "En blanco"),
    ];

    private const string SamplePoints =
        Bullets.Mark + "Primer punto\n" + Bullets.Mark + "Segundo punto\n" + Bullets.Mark + "Tercer punto";

    /// <summary>A new slide. <paramref name="color"/> is the theme's text colour, for the extra boxes.</summary>
    public static SongSection Create(SermonFormat format, string color, string? title = null)
    {
        var (label, text, over) = format switch
        {
            SermonFormat.Title => ("Título", title ?? "Título",
                Main(160, 240, 1600, 600, 120, HAlign.Center, VAlign.Center)),

            SermonFormat.TitleAndPoints => ("Puntos", SamplePoints,
                Main(120, 300, 1680, 700, 68, HAlign.Left, VAlign.Top) with
                {
                    Boxes = [Heading(title ?? "Título", color)],
                }),

            SermonFormat.TitlePointsAndText => ("Puntos y texto", SamplePoints,
                Main(120, 290, 1680, 460, 60, HAlign.Left, VAlign.Top) with
                {
                    Boxes =
                    [
                        Heading(title ?? "Título", color),
                        new SlideTextBox("Texto", 120, 780, 1680, 220, FontSize: 44, Color: color,
                            AlignH: HAlign.Left, AlignV: VAlign.Top),
                    ],
                }),

            SermonFormat.Verse => ("Versículo", "Escribí o pegá el versículo",
                Main(180, 140, 1560, 660, 80, HAlign.Center, VAlign.Center) with
                {
                    Boxes =
                    [
                        new SlideTextBox("Libro 1:1", 180, 840, 1560, 110, FontSize: 52, Color: color,
                            Bold: true, AlignH: HAlign.Right),
                    ],
                }),

            _ => ("Diapositiva", string.Empty, (SlideOverride?)null),
        };

        var section = new SongSection { Label = label, Text = text };
        section.SetOverride(over);
        return section;
    }

    /// <summary>
    /// What the card of the slide grid says: the main text and the extra boxes,
    /// from top to bottom. The main text alone would leave out the title.
    /// </summary>
    public static string CardText(string main, SlideOverride? over)
    {
        var parts = (over?.TextBoxes ?? []).Select(b => (b.Y, b.Text)).ToList();
        parts.Add((over?.BoxY ?? 0, main));
        return string.Join('\n', parts
            .Where(p => !string.IsNullOrWhiteSpace(p.Text))
            .OrderBy(p => p.Y)
            .Select(p => p.Text));
    }

    private static SlideOverride Main(
        double x, double y, double width, double height, double size, HAlign alignH, VAlign alignV) =>
        new(x, y, width, height, FontSize: size, AlignH: alignH, AlignV: alignV);

    private static SlideTextBox Heading(string text, string color) =>
        new(text, 120, 70, 1680, 200, FontSize: 80, Color: color, Bold: true, AlignH: HAlign.Left);
}
