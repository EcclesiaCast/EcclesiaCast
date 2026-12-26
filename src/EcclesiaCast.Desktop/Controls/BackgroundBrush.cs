using Avalonia;
using Avalonia.Media;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The background of a theme, or of a colour or gradient of its own, as WPF's
/// <c>SlideDecor.Background</c> draws it.
/// </summary>
internal static class BackgroundBrush
{
    /// <summary>The usual width of a slide over its height, 1920×1080.</summary>
    private const double SlideShape = 1920.0 / 1080;

    /// <param name="shape">Width over height of what it is drawn on: an LED slide is not 16:9.</param>
    public static IBrush Of(SlideTheme theme, IBrush fallback, double shape = SlideShape)
    {
        if (!Color.TryParse(theme.BackgroundColor ?? string.Empty, out var first))
            return fallback;
        if (string.IsNullOrWhiteSpace(theme.BackgroundColor2) || !Color.TryParse(theme.BackgroundColor2, out var second))
            return new SolidColorBrush(first);

        var radians = theme.BackgroundAngle * Math.PI / 180;
        var (cos, sin) = (Math.Cos(radians), Math.Sin(radians));
        // WPF stretches the whole gradient with the box, so the bands of a
        // diagonal one run from corner to corner. Avalonia only places the two
        // points in the box and draws the bands square to the line between
        // them: these are the points that give WPF's same bands on a slide.
        var across = 2 * (cos * cos + shape * shape * sin * sin);
        var dx = cos / across;
        var dy = shape * shape * sin / across;
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.5 - dx, 0.5 - dy, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.5 + dx, 0.5 + dy, RelativeUnit.Relative),
            GradientStops = { new GradientStop(first, 0), new GradientStop(second, 1) },
        };
    }

    public static IBrush Of(BackgroundFill fill) => Of(fill.Over(SlideTheme.Fallback), Brushes.Black);
}
