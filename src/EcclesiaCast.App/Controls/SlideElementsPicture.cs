using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// The pictures and shapes of a slide as a transparent PNG the size of the
/// screen, drawn as the projector draws them, for the stream page
/// (<see cref="StreamElements"/>). UI thread only.
/// </summary>
public static class SlideElementsPicture
{
    public static byte[] Draw(IReadOnlyList<SlideElement> elements, bool behind, SlideCanvas canvas)
    {
        var layer = new Canvas { Width = canvas.Width, Height = canvas.Height, ClipToBounds = true };
        SlideDecor.AddElements(layer, elements, behind, canvas);
        var size = new Size(canvas.Width, canvas.Height);
        layer.Measure(size);
        layer.Arrange(new Rect(size));
        layer.UpdateLayout();

        var bitmap = new RenderTargetBitmap((int)canvas.Width, (int)canvas.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(layer);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }
}
