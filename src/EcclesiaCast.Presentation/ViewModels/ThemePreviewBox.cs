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

    private double CanvasWidth => Canvas.Width * Scale;

    private double CanvasHeight => Canvas.Height * Scale;

    /// <summary>What an arrow moves the box, on the canvas.</summary>
    public const double ArrowStep = 4;

    /// <summary>The step of an arrow with Ctrl (⌘ on a Mac).</summary>
    public const double FineArrowStep = 1;

    /// <summary>Moved to a place, without leaving the canvas.</summary>
    public ThemePreviewBox MovedTo(double x, double y) => this with
    {
        X = Math.Clamp(x, 0, CanvasWidth - Width),
        Y = Math.Clamp(y, 0, CanvasHeight - Height),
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
        var across = box.Canvas.ScaleX * ThemePreviewBox.Scale;
        var down = box.Canvas.ScaleY * ThemePreviewBox.Scale;
        BoxX = Math.Round(box.X / across);
        BoxY = Math.Round(box.Y / down);
        BoxWidth = Math.Round(box.Width / across);
        BoxHeight = Math.Round(box.Height / down);
    }
}
