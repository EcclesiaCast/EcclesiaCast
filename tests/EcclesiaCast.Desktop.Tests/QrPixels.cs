using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using EcclesiaCast.Presentation.Rendering;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Reads the QR codes of a drawn window back from its pixels: the middle of
/// every module must be dark or white as the matrix of its link says, which is
/// what a phone reads. (There is no QR reader among the packages.)
/// </summary>
internal static class QrPixels
{
    /// <summary>The white canvases that hold a code (<c>QrArt</c>) under <paramref name="root"/>.</summary>
    public static List<Canvas> CodesIn(Visual root) =>
        root.GetVisualDescendants().OfType<Canvas>()
            .Where(c => ReferenceEquals(c.Background, Brushes.White) && c.Children is [Avalonia.Controls.Shapes.Path])
            .ToList();

    /// <summary>Asserts that the code drawn in <paramref name="canvas"/> says <paramref name="content"/>.</summary>
    public static void Reads(TopLevel window, Canvas canvas, string content)
    {
        var modules = QrCodes.Modules(content)!;
        Assert.Equal(modules.Count, (int)canvas.Width);
        ScreenBenchTests.Settle();
        using var frame = window.CaptureRenderedFrame()!;
        var pixels = Copy(frame, out var width, out var height);

        var wrong = 0;
        for (var y = 0; y < modules.Count; y++)
        for (var x = 0; x < modules.Count; x++)
        {
            var at = canvas.TranslatePoint(new Point(x + 0.5, y + 0.5), window)!.Value;
            var (px, py) = ((int)at.X, (int)at.Y);
            Assert.True(px >= 0 && py >= 0 && px < width && py < height, "El código no entra en la ventana.");
            var i = (py * width + px) * 4;
            var light = (pixels[i] + pixels[i + 1] + pixels[i + 2]) / 3;
            if ((light < 128) != modules[y][x])
                wrong++;
        }

        Assert.Equal(0, wrong);
    }

    private static byte[] Copy(WriteableBitmap frame, out int width, out int height)
    {
        using var buffer = frame.Lock();
        width = buffer.Size.Width;
        height = buffer.Size.Height;
        var bytes = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
            System.Runtime.InteropServices.Marshal.Copy(buffer.Address + y * buffer.RowBytes, bytes, y * width * 4, width * 4);
        return bytes;
    }
}
