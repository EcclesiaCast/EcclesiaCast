using Avalonia;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The «Brillo» of a media tab and of each media, drawn as a black (darker) or
/// white (lighter) veil over the media and under the text, and the «Tinte» of a
/// media, a veil of its colour: the WPF <c>BrightnessVeil</c>. Plain rectangles:
/// they cost nothing to draw, and they cover a video the same as a picture.
/// </summary>
public static class BrightnessVeil
{
    /// <summary>Paints <paramref name="veil"/> for <paramref name="brightness"/>, −100 to +100; hides it at 0.</summary>
    public static void Apply(Rectangle veil, double brightness, TimeSpan fade = default) =>
        Show(veil, brightness < 0 ? Brushes.Black : Brushes.White, MediaTabRule.VeilOpacity(brightness), fade);

    /// <summary>Paints <paramref name="layer"/> with the tint of <paramref name="media"/>; hides it without one.</summary>
    public static void ApplyTint(Rectangle layer, MediaItem? media, TimeSpan fade = default)
    {
        var brush = TintBrush(media?.Tint);
        Show(layer, brush, brush is null ? 0 : MediaColour.TintOpacity(media), fade);
    }

    /// <summary>The colour of a tint as a brush; null when there is none or it cannot be read.</summary>
    public static ISolidColorBrush? TintBrush(string? hex) =>
        Color.TryParse(hex, out var colour) ? new SolidColorBrush(colour) : null;

    /// <summary>
    /// Shows the veil, rising or falling over <paramref name="fade"/> from what
    /// it showed, so it moves with the picture it belongs to. Asking again for
    /// what it already shows leaves it alone (a fade in course goes on).
    /// </summary>
    private static void Show(Rectangle veil, ISolidColorBrush? brush, double opacity, TimeSpan fade)
    {
        var shown = veil.IsVisible;
        var sameColour = veil.Fill is ISolidColorBrush now && brush is { } next && now.Color == next.Color;
        var target = opacity <= 0.001 ? 0 : opacity;
        var keepsColour = shown && (sameColour || target == 0);

        // Where a fade in course is going: Fades sets it before moving.
        if (keepsColour && Math.Abs(veil.GetBaseValue(Visual.OpacityProperty).GetValueOrDefault(1d) - target) < 0.001)
            return;

        // Another colour starts from nothing: black turning into white would flash.
        var from = keepsColour ? veil.Opacity : 0;

        if (target == 0 && (fade <= TimeSpan.Zero || !shown))
        {
            Fades.Stop(veil, Visual.OpacityProperty);
            veil.IsVisible = false;
            return;
        }

        if (target > 0)
            veil.Fill = brush;
        veil.IsVisible = true;
        _ = Fades.Fade(veil, from, target, fade);
    }
}
