using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The text box as the theme editor draws it over its preview: a canvas half
/// the size of the screen being designed for (960 × 540 on a 16:9 one). The
/// theme keeps its box over 1920 × 1080 whatever the shape, so it is stretched
/// on the way in and out. The window keeps where the box is while it is
/// dragged, with decimals; the theme only takes whole numbers
/// (<see cref="ThemeManagerViewModel.CommitBox"/>).
/// </summary>
public readonly record struct ThemePreviewBox(double X, double Y, double Width, double Height)
{
    public const double Scale = 0.5;

    /// <summary>The shape being designed in (tanda U); 16:9 unless the window says another.</summary>
    public SlideCanvas Canvas { get; init; } = SlideCanvas.Design;

    /// <summary>The size of the canvas the box is on.</summary>
    public double CanvasWidth => WidthOf(Canvas);

    public double CanvasHeight => HeightOf(Canvas);

    /// <summary>From the 1920 the places are kept over to the pixels of the canvas, across.</summary>
    public double Across => AcrossOf(Canvas);

    /// <summary>The same, down: over the 1080.</summary>
    public double Down => DownOf(Canvas);

    public static double WidthOf(SlideCanvas canvas) => canvas.Width * Scale;

    public static double HeightOf(SlideCanvas canvas) => canvas.Height * Scale;

    public static double AcrossOf(SlideCanvas canvas) => canvas.ScaleX * Scale;

    public static double DownOf(SlideCanvas canvas) => canvas.ScaleY * Scale;

    /// <summary>
    /// A place kept on the canvas. A box as wide as the screen can come out a
    /// hair wider than a canvas that is not 16:9 (1920 × 1620 / 1920).
    /// </summary>
    internal static double Keep(double place, double most) => Math.Clamp(place, 0, Math.Max(0, most));

    /// <summary>What an arrow moves the box, on the canvas.</summary>
    public const double ArrowStep = 4;

    /// <summary>The step of an arrow with Ctrl (⌘ on a Mac).</summary>
    public const double FineArrowStep = 1;

    /// <summary>Moved to a place, without leaving the canvas.</summary>
    public ThemePreviewBox MovedTo(double x, double y) => this with
    {
        X = Keep(x, CanvasWidth - Width),
        Y = Keep(y, CanvasHeight - Height),
    };

    /// <summary>An arrow: <paramref name="right"/> and <paramref name="down"/> are -1, 0 or 1.</summary>
    public ThemePreviewBox Nudged(int right, int down, bool fine)
    {
        var step = fine ? FineArrowStep : ArrowStep;
        return MovedTo(X + right * step, Y + down * step);
    }

    public ThemePreviewBox CenteredAcross() => this with { X = (CanvasWidth - Width) / 2 };

    public ThemePreviewBox CenteredDown() => this with { Y = (CanvasHeight - Height) / 2 };

    /// <summary>Pulled from one of its eight handles («NW», «N», «E»…).</summary>
    public ThemePreviewBox Resized(string handle, double dx, double dy)
    {
        var (x, y, width, height) = BoxGeometry.Resize(
            handle, X, Y, Width, Height, dx, dy, CanvasWidth, CanvasHeight);
        return this with { X = x, Y = y, Width = width, Height = height };
    }
}

public sealed partial class ThemeManagerViewModel
{
    /// <summary>Where the editor draws the text box of the theme on its fields.</summary>
    /// <param name="canvas">The shape being designed in; null is 16:9.</param>
    public ThemePreviewBox PreviewBox(SlideCanvas? canvas = null)
    {
        var shape = canvas ?? SlideCanvas.Design;
        var (x, y, width, height) = shape.Place(BoxX, BoxY, BoxWidth, BoxHeight);
        return new ThemePreviewBox(
            x * ThemePreviewBox.Scale, y * ThemePreviewBox.Scale,
            width * ThemePreviewBox.Scale, height * ThemePreviewBox.Scale) { Canvas = shape };
    }

    /// <summary>Takes to the theme the box as it was left on the preview.</summary>
    public void CommitBox(ThemePreviewBox box)
    {
        BoxX = Math.Round(box.X / box.Across);
        BoxY = Math.Round(box.Y / box.Down);
        BoxWidth = Math.Round(box.Width / box.Across);
        BoxHeight = Math.Round(box.Height / box.Down);
    }
}
