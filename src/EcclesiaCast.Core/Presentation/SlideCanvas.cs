using EcclesiaCast.Core.Localization;
using System.Globalization;

namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// The virtual canvas a slide is laid out on, with the shape of the screen it
/// goes to (tanda 2 de pantallas LED, 13/12/2026). It was always 1920×1080:
/// on an LED of 3:2, or a wide one of 2,5:1, the words kept to a 16:9 strip
/// in the middle. Now the short side stays 1080 (so the sizes of the letters,
/// in points over a 1080-high screen, mean what they always meant) and the
/// other one follows the screen: 1620×1080 for 3:2, 2700×1080 for 2,5:1,
/// 1080×1920 for a vertical one.
/// <para>
/// Designs (a song's own box, the extra boxes of a sermon, the theme's box)
/// are still drawn over 1920×1080; <see cref="Place(double, double, double, double)"/>
/// stretches them to this canvas, so a box in the lower third stays in the
/// lower third and a box across the screen still goes across it.
/// </para>
/// </summary>
public readonly record struct SlideCanvas(double Width, double Height)
{
    /// <summary>The canvas the designs are drawn on, and the one of a 16:9 screen.</summary>
    public const double DesignWidth = 1920;

    public const double DesignHeight = 1080;

    /// <summary>The short side of every canvas.</summary>
    public const double ShortSide = 1080;

    /// <summary>Shapes beyond these are a mistake in the numbers, not a screen.</summary>
    public const double MinRatio = 0.25;

    public const double MaxRatio = 6;

    public static SlideCanvas Design { get; } = new(DesignWidth, DesignHeight);

    /// <summary>
    /// The canvas for a screen of <paramref name="ratio"/> (width over height).
    /// A ratio that is 16:9 give or take a pixel is exactly 1920×1080, so a
    /// usual screen draws as it always did.
    /// </summary>
    public static SlideCanvas ForRatio(double ratio)
    {
        if (!(ratio > 0) || double.IsNaN(ratio) || double.IsInfinity(ratio))
            return Design;

        ratio = Math.Clamp(ratio, MinRatio, MaxRatio);
        var canvas = ratio >= 1
            ? new SlideCanvas(Math.Round(ShortSide * ratio), ShortSide)
            : new SlideCanvas(ShortSide, Math.Round(ShortSide / ratio));

        return Math.Abs(canvas.Width - DesignWidth) <= 1 && canvas.Height == DesignHeight ? Design : canvas;
    }

    /// <summary>Width over height.</summary>
    public double Ratio => Height > 0 ? Width / Height : DesignWidth / DesignHeight;

    public double ScaleX => Width / DesignWidth;

    public double ScaleY => Height / DesignHeight;

    /// <summary>Exactly the 1920×1080 of the designs: nothing to stretch.</summary>
    public bool IsDesign => Width == DesignWidth && Height == DesignHeight;

    /// <summary>A rectangle drawn over 1920×1080, stretched to this canvas.</summary>
    public (double X, double Y, double Width, double Height) Place(double x, double y, double width, double height) =>
        IsDesign ? (x, y, width, height) : (x * ScaleX, y * ScaleY, width * ScaleX, height * ScaleY);

    /// <summary>
    /// The shape as people say it: «16:9», «3:2», «9:16», or «2,5:1» for one
    /// that has no usual name (what the designers show, tanda U).
    /// </summary>
    public string ShapeName
    {
        get
        {
            var ratio = Ratio;
            foreach (var (width, height) in UsualShapes)
            {
                if (Math.Abs(ratio - (double)width / height) < 0.005)
                    return $"{width}:{height}";
            }

            return ratio >= 1 ? $"{Number(ratio)}:1" : $"1:{Number(1 / ratio)}";
        }
    }

    private static readonly (int Width, int Height)[] UsualShapes =
        [(16, 9), (16, 10), (3, 2), (4, 3), (5, 4), (1, 1), (21, 9), (9, 16), (2, 3), (3, 4)];

    private static string Number(double value) =>
        Say.Formats is { } formats
            ? Math.Round(value, 2).ToString("0.##", formats)
            : Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');

    /// <summary>An extra box of a slide, stretched to this canvas (its letters keep their size).</summary>
    public SlideTextBox Place(SlideTextBox box)
    {
        if (IsDesign)
            return box;

        var (x, y, w, h) = Place(box.X, box.Y, box.Width, box.Height);
        return box with { X = x, Y = y, Width = w, Height = h };
    }
}
