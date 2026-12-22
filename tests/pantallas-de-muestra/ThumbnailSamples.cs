using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.ScreenSamples;

/// <summary>
/// The cards of the slide grid (batch 28k), one of each kind, with the data
/// both benches draw: the same slides, the same picture behind them and the
/// same brightness. The picture is made in memory (a gradient with a stripe),
/// so no file is read. The two screen benches compile this same file.
/// </summary>
internal static class ThumbnailSamples
{
    public const int PictureWidth = 320;
    public const int PictureHeight = 180;

    /// <summary>One card: what it shows, and whether it has a background of its own and the brightness of its tab.</summary>
    public sealed record Card(string Name, SlideContent Slide, bool OwnPicture, double Brightness);

    private static SlideTheme Theme() => new()
    {
        Name = "Azul de domingo",
        BackgroundColor = "#13294B",
        TextColor = "#F8E7B0",
        FontFamily = "Segoe UI",
        ShowCaption = false,
    };

    private static SlideContent Verse(SlideTheme? theme = null, SlideOverride? over = null) => new(
        "Cuán grande es Él,\ncuán grande es Él",
        Theme: theme ?? Theme(),
        Override: over);

    public static IReadOnlyList<Card> Cards()
    {
        var captioned = Theme();
        captioned.ShowCaption = true;
        captioned.LineBand = LineBand.Text;
        captioned.LineBandColor = "#000000";
        captioned.LineBandOpacity = 0.5;
        var dimmed = Theme();
        dimmed.BackgroundDim = 0.35;
        var checker = Theme();
        checker.TransparentBackground = true;

        return
        [
            new("plana", Verse(), false, 0),
            new("fondo", Verse(), true, 0),
            new("fondo-oscuro", Verse(), true, -40),
            new("fondo-claro", Verse(), true, 40),
            new("tema-atenuado", Verse(dimmed), false, 0),
            new("sin-fondo", Verse(checker), false, 0),
            new("sermon", new SlideContent("Porque de tal manera amó Dios al mundo", Theme: Theme(),
                Override: new SlideOverride(Fill: "#CC1B3A6B", Bar: "#FFE8B931", BarPlace: BarPlace.Left,
                    AlignH: HAlign.Left, Boxes:
                    [
                        new SlideTextBox("Pastor Juan", 120, 880, 640, 110, FontSize: 56, Color: "#FFFFFF",
                            Fill: "#CC000000", Bar: "#FFE8B931", BarPlace: BarPlace.Under),
                    ])), false, 0),
            new("versiculo", new SlideContent("Porque de tal manera amó Dios al mundo, que ha dado a su Hijo unigénito",
                Caption: "Juan 3:16 · RV1909", SecondaryText: "For God so loved the world", Theme: captioned), false, 0),
        ];
    }

    /// <summary>The picture behind the cards: B, G, R, A rows, a gradient with a light stripe across.</summary>
    public static byte[] Picture()
    {
        var pixels = new byte[PictureWidth * PictureHeight * 4];
        for (var y = 0; y < PictureHeight; y++)
        {
            for (var x = 0; x < PictureWidth; x++)
            {
                var at = (y * PictureWidth + x) * 4;
                var stripe = Math.Abs(x - y * PictureWidth / PictureHeight) < 14;
                pixels[at] = (byte)(stripe ? 230 : 60 + 120 * y / PictureHeight);
                pixels[at + 1] = (byte)(stripe ? 230 : 90 + 100 * x / PictureWidth);
                pixels[at + 2] = (byte)(stripe ? 230 : 200 - 120 * x / PictureWidth);
                pixels[at + 3] = 255;
            }
        }

        return pixels;
    }
}
