using EcclesiaCast.Core.Presentation;
using QRCoder;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The drawn pieces the ready name plate designs share between the two
/// programs: the icons, the corner shapes and the QR code, as the path data
/// and the grid WPF's <c>NamePlateArt</c> draws. They live here so the screen
/// of the Mac draws exactly what WPF does; <c>NamePlateArtParityTests</c> reads
/// WPF's source and fails if one side changes alone.
/// </summary>
public static class NamePlateGlyphs
{
    /// <summary>One filled shape of a 100×100 drawing; a null colour takes the colour the caller asks for.</summary>
    public sealed record Shape(string? Color, string Path);

    /// <summary>The figure for a plate with no picture and no icon.</summary>
    public static IReadOnlyList<Shape> Person { get; } =
    [
        new(null, "F1 M50,21 a19,19 0 1 1 -0.1,0 z M14,100 C16,72 32,63 50,63 C68,63 84,72 86,100 z"),
    ];

    /// <summary>The icon of a design, in one colour (the Christmas one has its own).</summary>
    public static IReadOnlyList<Shape> Icon(NamePlateIcon icon) => icon switch
    {
        NamePlateIcon.Music => [new(null, "F1 M36,22 L82,12 V68 A13,11 0 1 1 75,58 V30 L43,37 V78 A13,11 0 1 1 36,68 Z")],
        NamePlateIcon.Christmas =>
        [
            new("#1F7A46", "F1 M50,8 C30,14 20,30 22,44 C36,42 46,32 50,8 Z M50,8 C70,14 80,30 78,44 C64,42 54,32 50,8 Z"),
            new("#C62E3B", "F1 M43,27 a6,6 0 1 1 -0.1,0 z M57,27 a6,6 0 1 1 -0.1,0 z M50,37 a6,6 0 1 1 -0.1,0 z"),
            new("#A77A14", "M45,50 H55 V60 H45 Z"),
            new("#E0AC2B", "M50,55 a19,19 0 1 1 -0.1,0 z"),
        ],
        NamePlateIcon.Cross => [new(null, "M43,10 H57 V30 H78 V44 H57 V90 H43 V44 H22 V30 H43 Z")],
        NamePlateIcon.Heart =>
            [new(null, "M50,86 C20,66 10,48 12,34 C16,14 40,12 50,30 C60,12 84,14 88,34 C90,48 80,66 50,86 Z")],
        NamePlateIcon.Star => [new(null, "M50,8 L61,37 L92,39 L68,58 L76,89 L50,72 L24,89 L32,58 L8,39 L39,37 Z")],
        NamePlateIcon.Calendar => [new(null, "F0 M14,20 H28 V10 H38 V20 H62 V10 H72 V20 H86 V88 H14 Z M22,42 V80 H78 V42 Z M32,52 H46 V66 H32 Z")],
        _ => [new(null,
            "F0 M50,28 C38,19 22,19 8,24 V82 C22,77 38,77 50,86 C62,77 78,77 92,82 V24 C78,19 62,19 50,28 Z "
            + "M16,30 C27,27 38,29 46,35 V74 C37,70 27,69 16,72 Z M54,35 C62,29 73,27 84,30 V72 C73,69 63,70 54,74 Z")],
    };

    /// <summary>The shape in the top left corner of the photo card.</summary>
    public const string CornerTopLeft = "M0,0 H170 C150,70 70,110 0,112 Z";

    /// <summary>The shape in the bottom right corner of the photo card.</summary>
    public const string CornerBottomRight = "M180,116 H0 C14,40 100,-12 180,0 Z";

    /// <summary>
    /// The modules of the QR code of a link (true: dark), or null when there is
    /// no link or it cannot be made a code.
    /// </summary>
    public static bool[,]? QrModules(string? link)
    {
        if (string.IsNullOrWhiteSpace(link))
            return null;

        try
        {
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(link.Trim(), QRCodeGenerator.ECCLevel.M);
            var rows = data.ModuleMatrix;
            var modules = new bool[rows.Count, rows.Count];
            for (var y = 0; y < rows.Count; y++)
            for (var x = 0; x < rows.Count; x++)
                modules[y, x] = rows[y][x];
            return modules;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
