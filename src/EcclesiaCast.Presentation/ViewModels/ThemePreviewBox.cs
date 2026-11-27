using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The text box as the theme editor draws it over its preview: a canvas of
/// 960 × 540, half the size of the screen the theme measures on. The window
/// keeps where the box is while it is dragged, with decimals; the theme only
/// takes whole numbers (<see cref="ThemeManagerViewModel.CommitBox"/>).
/// </summary>
public readonly record struct ThemePreviewBox(double X, double Y, double Width, double Height)
{
    public const double Scale = 0.5;
    public const double CanvasWidth = 960;
    public const double CanvasHeight = 540;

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
        return new ThemePreviewBox(x, y, width, height);
    }
}

public sealed partial class ThemeManagerViewModel
{
    /// <summary>Where the editor draws the text box of the theme on its fields.</summary>
    public ThemePreviewBox PreviewBox() => new(
        BoxX * ThemePreviewBox.Scale,
        BoxY * ThemePreviewBox.Scale,
        BoxWidth * ThemePreviewBox.Scale,
        BoxHeight * ThemePreviewBox.Scale);

    /// <summary>Takes to the theme the box as it was left on the preview.</summary>
    public void CommitBox(ThemePreviewBox box)
    {
        BoxX = Math.Round(box.X / ThemePreviewBox.Scale);
        BoxY = Math.Round(box.Y / ThemePreviewBox.Scale);
        BoxWidth = Math.Round(box.Width / ThemePreviewBox.Scale);
        BoxHeight = Math.Round(box.Height / ThemePreviewBox.Scale);
    }
}
