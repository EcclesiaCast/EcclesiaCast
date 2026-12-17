using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using EcclesiaCast.Core.Media;

namespace EcclesiaCast.App.Services;

/// <summary>
/// The «Brillo» of a media tab and of each media, drawn as a black (darker) or
/// white (lighter) veil over the media and under the text, and the «Tinte» of a
/// media, a veil of its colour. Plain rectangles: they cost nothing to draw,
/// and they cover a video the same as a picture, where an effect on the video
/// itself would not always take.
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
    public static SolidColorBrush? TintBrush(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return null;

        try
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>
    /// Shows the veil, rising or falling over <paramref name="fade"/> from what
    /// it showed, so it moves with the picture it belongs to. Asking again for
    /// what it already shows leaves it alone (a fade in course goes on).
    /// </summary>
    private static void Show(Rectangle veil, Brush? brush, double opacity, TimeSpan fade)
    {
        var shown = veil.Visibility == Visibility.Visible;
        var sameColour = veil.Fill is SolidColorBrush now && brush is SolidColorBrush next && now.Color == next.Color;
        var target = opacity <= 0.001 ? 0 : opacity;
        var keepsColour = shown && (sameColour || target == 0);

        if (keepsColour && Math.Abs((double)veil.GetAnimationBaseValue(UIElement.OpacityProperty) - target) < 0.001)
            return;

        // Another colour starts from nothing: black turning into white would flash.
        var from = keepsColour ? veil.Opacity : 0;
        veil.BeginAnimation(UIElement.OpacityProperty, null);

        if (target == 0 && (fade <= TimeSpan.Zero || !shown))
        {
            veil.Visibility = Visibility.Collapsed;
            return;
        }

        if (target > 0)
            veil.Fill = brush;
        veil.Opacity = target;
        veil.Visibility = Visibility.Visible;

        if (fade > TimeSpan.Zero)
            veil.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(from, target, fade) { FillBehavior = FillBehavior.Stop });
    }
}
