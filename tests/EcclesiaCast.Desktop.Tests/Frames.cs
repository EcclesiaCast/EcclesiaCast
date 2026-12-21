using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The pixels of a drawn frame, for the tests of what the output shows (batch 28j).</summary>
internal static class Frames
{
    /// <summary>The frame as rows of B, G, R, A (it is disposed).</summary>
    public static byte[] Pixels(WriteableBitmap frame)
    {
        using (frame)
        using (var pixels = frame.Lock())
        {
            var width = frame.PixelSize.Width;
            var height = frame.PixelSize.Height;
            var result = new byte[width * height * 4];
            for (var y = 0; y < height; y++)
                System.Runtime.InteropServices.Marshal.Copy(pixels.Address + y * pixels.RowBytes, result, y * width * 4, width * 4);

            // The capture may come red first: turned to blue first.
            if (pixels.Format == PixelFormat.Rgba8888)
                for (var i = 0; i < result.Length; i += 4)
                    (result[i], result[i + 2]) = (result[i + 2], result[i]);
            return result;
        }
    }

    /// <summary>The share of the colour that differs, 0–1.</summary>
    public static double Difference(byte[] a, byte[] b)
    {
        long sum = 0;
        for (var i = 0; i < a.Length; i++)
            if (i % 4 != 3)
                sum += Math.Abs(a[i] - b[i]);
        return sum / (a.Length * 0.75 * 255.0);
    }
}
