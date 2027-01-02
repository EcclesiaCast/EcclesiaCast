using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using QRCoder;
using Serilog;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// The QR codes the program draws: on the slides of an announcement, on the
/// name plates and on the stream. Always dark on white with their margin,
/// whatever is around them: a phone has to read them.
/// </summary>
public static class QrArt
{
    private static readonly Brush Dark = Frozen(new SolidColorBrush(Color.FromRgb(0x14, 0x18, 0x21)));

    private static (string Content, string Uri)? _last;

    /// <summary>The code of a link or a text, <paramref name="side"/> wide; null when there is none to make.</summary>
    public static FrameworkElement? Draw(string? content, double side)
    {
        using var data = Data(content);
        if (data is null)
            return null;

        // The matrix comes with its margin of four modules on each side.
        var modules = data.ModuleMatrix;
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

    /// <summary>The same code as a PNG inside an address, for the stream's page; empty when there is none.</summary>
    public static string PngDataUri(string? content)
    {
        content = content?.Trim() ?? string.Empty;
        if (_last is { } made && made.Content == content)
            return made.Uri;

        using var data = Data(content);
        if (data is null)
            return string.Empty;

        var uri = "data:image/png;base64," + Convert.ToBase64String(new PngByteQRCode(data).GetGraphic(10));
        _last = (content, uri);
        return uri;
    }

    private static QRCodeData? Data(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return null;

        try
        {
            using var generator = new QRCodeGenerator();
            return generator.CreateQrCode(content.Trim(), QRCodeGenerator.ECCLevel.M);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo armar el código QR");
            return null;
        }
    }

    private static Brush Frozen(Brush brush)
    {
        brush.Freeze();
        return brush;
    }
}
