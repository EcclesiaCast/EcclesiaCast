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
    public static IBrush Of(SlideTheme theme, IBrush fallback)
    {
        if (!Color.TryParse(theme.BackgroundColor ?? string.Empty, out var first))
            return fallback;
        if (string.IsNullOrWhiteSpace(theme.BackgroundColor2) || !Color.TryParse(theme.BackgroundColor2, out var second))
            return new SolidColorBrush(first);

        var radians = theme.BackgroundAngle * Math.PI / 180;
        var dx = Math.Cos(radians) / 2;
        var dy = Math.Sin(radians) / 2;
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.5 - dx, 0.5 - dy, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.5 + dx, 0.5 + dy, RelativeUnit.Relative),
            GradientStops = { new GradientStop(first, 0), new GradientStop(second, 1) },
        };
    }

    public static IBrush Of(BackgroundFill fill) => Of(fill.Over(SlideTheme.Fallback), Brushes.Black);
}
