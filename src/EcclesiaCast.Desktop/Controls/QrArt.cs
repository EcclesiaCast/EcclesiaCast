using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using EcclesiaCast.Presentation.Rendering;
using Path = Avalonia.Controls.Shapes.Path;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The QR codes the program draws, on the slides of an announcement and on the
/// name plates, as <c>QrArt</c> of WPF. Always dark on white with their margin,
/// whatever is around them: a phone has to read them. The code itself is
/// <see cref="QrCodes"/>.
/// </summary>
public static class QrArt
{
    /// <summary>The code of a link or a text, <paramref name="side"/> wide; null when there is none to make.</summary>
    public static Control? Draw(string? content, double side)
    {
        // The matrix comes with its margin of four modules on each side.
        if (QrCodes.Modules(content) is not { } modules)
            return null;

        var shape = new GeometryGroup { FillRule = FillRule.NonZero };
        for (var y = 0; y < modules.Count; y++)
        for (var x = 0; x < modules.Count; x++)
            if (modules[y][x])
                shape.Children.Add(new RectangleGeometry(new Rect(x, y, 1.02, 1.02)));

        var canvas = new Canvas { Width = modules.Count, Height = modules.Count, Background = Brushes.White };
        canvas.Children.Add(new Path { Fill = new SolidColorBrush(Color.FromRgb(0x14, 0x18, 0x21)), Data = shape });
        return new Viewbox { Width = side, Height = side, Child = canvas };
    }
}
