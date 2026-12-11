using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;
using EcclesiaCast.Core.Media;

namespace EcclesiaCast.App.Services;

/// <summary>
/// The «Brillo» of a media tab, drawn as a black (darker) or white (lighter)
/// veil over the media and under the text. A plain rectangle: it costs
/// nothing to draw, and it covers a video the same as a picture, where an
/// effect on the video itself would not always take.
/// </summary>
public static class BrightnessVeil
{
    /// <summary>Paints <paramref name="veil"/> for <paramref name="brightness"/>, −100 to +100; hides it at 0.</summary>
    public static void Apply(Rectangle veil, double brightness)
    {
        var opacity = MediaTabRule.VeilOpacity(brightness);
        if (opacity <= 0.001)
        {
            veil.Visibility = Visibility.Collapsed;
            return;
        }

        veil.Fill = brightness < 0 ? Brushes.Black : Brushes.White;
        veil.Opacity = opacity;
        veil.Visibility = Visibility.Visible;
    }
}
