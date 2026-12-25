using Avalonia.Media;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>The shadows of WPF, which fall down and to the right (its 315°).</summary>
internal static class Shadows
{
    /// <summary>
    /// A black shadow <paramref name="depth"/> pixels away, down and to the
    /// right. Avalonia's DropShadowDirectionEffect is not used: the same 315°
    /// leaves the shadow up and to the left there.
    /// </summary>
    public static DropShadowEffect Cast(double depth, double blur, double opacity)
    {
        var side = depth * Math.Sqrt(0.5);
        return new DropShadowEffect
        {
            Color = Colors.Black,
            OffsetX = side,
            OffsetY = side,
            BlurRadius = blur,
            Opacity = opacity,
        };
    }
}
