using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using EcclesiaCast.Presentation.Rendering;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// The QR codes the program draws: on the slides of an announcement and on the
/// name plates. Always dark on white with their margin, whatever is around
/// them: a phone has to read them. The code itself is <see cref="QrCodes"/>.
/// </summary>
public static class QrArt
{
    private static readonly Brush Dark = Frozen(new SolidColorBrush(Color.FromRgb(0x14, 0x18, 0x21)));

    /// <summary>The code of a link or a text, <paramref name="side"/> wide; null when there is none to make.</summary>
    public static FrameworkElement? Draw(string? content, double side)
    {
        // The matrix comes with its margin of four modules on each side.
        if (QrCodes.Modules(content) is not { } modules)
            return null;

        var shape = new GeometryGroup { FillRule = FillRule.Nonzero };
        for (var y = 0; y < modules.Count; y++)
        for (var x = 0; x < modules.Count; x++)
            if (modules[y][x])
                shape.Children.Add(new RectangleGeometry(new Rect(x, y, 1.02, 1.02)));
        shape.Freeze();

        var canvas = new Canvas { Width = modules.Count, Height = modules.Count, Background = Brushes.White };
        canvas.Children.Add(new Path { Fill = Dark, Data = shape });
        return new Viewbox { Width = side, Height = side, Child = canvas };
    }

    private static Brush Frozen(Brush brush)
    {
        brush.Freeze();
        return brush;
    }
}
