using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Platform;

/// <summary>
/// A picture of the output window taken by Avalonia. Its pixels are copied out
/// as it is made, on the screen's thread, so the rest (comparing it with the
/// last one, making the JPEG) can happen on any other.
/// </summary>
public sealed class AvaloniaScreenPicture : IScreenPicture
{
    private readonly byte[] _pixels;
    private readonly PixelSize _size;

    public AvaloniaScreenPicture(Bitmap frame)
    {
        _size = frame.PixelSize;
        _pixels = new byte[_size.Width * _size.Height * 4];
        Pinned(pixels => frame.CopyPixels(new PixelRect(_size), pixels, _pixels.Length, Stride));
    }

    public int Width => _size.Width;

    public int Height => _size.Height;

    private int Stride => _size.Width * 4;

    public byte[] Pixels() => _pixels;

    public byte[] ToJpeg(int quality)
    {
        using var memory = new MemoryStream();
        Pinned(pixels =>
        {
            // Opaque: what nobody paints is black on the screen.
            using var bitmap = new Bitmap(
                PixelFormat.Bgra8888, AlphaFormat.Opaque, pixels, _size, new Vector(96, 96), Stride);
            bitmap.Save(memory, new JpegBitmapEncoderOptions { Quality = quality });
        });
        return memory.ToArray();
    }

    private void Pinned(Action<IntPtr> use)
    {
        var pin = GCHandle.Alloc(_pixels, GCHandleType.Pinned);
        try
        {
            use(pin.AddrOfPinnedObject());
        }
        finally
        {
            pin.Free();
        }
    }
}
