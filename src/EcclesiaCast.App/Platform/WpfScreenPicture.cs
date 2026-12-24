using System.IO;
using System.Windows.Media.Imaging;

namespace EcclesiaCast.App.Platform;

/// <summary>A picture of the output window taken by WPF, frozen so any thread can read it.</summary>
public sealed class WpfScreenPicture(BitmapSource frame) : IScreenPicture
{
    public int Width => frame.PixelWidth;

    public int Height => frame.PixelHeight;

    public byte[] Pixels()
    {
        var pixels = new byte[frame.PixelWidth * frame.PixelHeight * 4];
        frame.CopyPixels(pixels, frame.PixelWidth * 4, 0);
        return pixels;
    }

    public byte[] ToJpeg(int quality)
    {
        var encoder = new JpegBitmapEncoder { QualityLevel = quality };
        encoder.Frames.Add(BitmapFrame.Create(frame));
        using var memory = new MemoryStream();
        encoder.Save(memory);
        return memory.ToArray();
    }
}
