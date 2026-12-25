using System.Text;
using Avalonia.Media.Imaging;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>What <see cref="QrReader"/> read in a picture.</summary>
/// <param name="Module">Side of a module, in pixels.</param>
/// <param name="Margin">Clean margin around the code, in modules (a phone wants four), measured to the pixel.</param>
/// <param name="Contrast">Contrast between the lightest dark module and the darkest white one (21: black on white).</param>
internal sealed record QrReading(string Text, double Module, double Margin, double Contrast);

/// <summary>
/// Reads a QR code from the pixels of a picture as a phone does, knowing
/// nothing of how it was made: finds the three corners, samples the modules,
/// takes the mask off, puts the blocks together, checks them with their
/// Reed-Solomon words and reads the bytes. Only what the program draws:
/// upright codes, level M, bytes. (Review of batch 28y; there is no reader
/// among the packages, and <see cref="QrPixels"/> compares with the program's own matrix.)
/// </summary>
internal static class QrReader
{
    // Level M, by version (ISO/IEC 18004, table 9).
    private static readonly int[] EccPerBlock =
        [0, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26, 30, 22, 22, 24, 24, 28, 28, 26, 26, 26];

    private static readonly int[] BlockCount = [0, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5, 5, 8, 9, 9, 10, 10, 11, 13, 14, 16];

    /// <summary>The one code in the picture; fails when there is none, or it does not read.</summary>
    public static QrReading Read(WriteableBitmap frame)
    {
        var light = Light(frame);
        var corners = Corners(light);
        // The letters, or the data itself, may look like a corner: the good ones make a square.
        var square = (from a in corners
            from b in corners
            from c in corners
            let wide = b.X - a.X
            where wide > a.Module * 12 && Math.Abs(b.Y - a.Y) < a.Module && Math.Abs(c.X - a.X) < a.Module
                  && Math.Abs(c.Y - a.Y - wide) < a.Module
                  && Math.Abs(b.Module - a.Module) < a.Module * 0.3 && Math.Abs(c.Module - a.Module) < a.Module * 0.3
            orderby wide descending
            select new[] { a, b, c }).FirstOrDefault();
        Assert.True(square is not null, $"No se ve ningún QR en la imagen (esquinas: {corners.Count}).");

        var (topLeft, topRight, bottomLeft) = (square[0], square[1], square[2]);
        var module = square.Average(c => c.Module);
        var size = (int)Math.Round(((topRight.X - topLeft.X) / module + 7 - 17) / 4) * 4 + 17;
        module = (topRight.X - topLeft.X) / (size - 7);
        Assert.InRange((bottomLeft.Y - topLeft.Y) / (size - 7), module * 0.98, module * 1.02);

        double At(double x, double y)
        {
            var px = (int)Math.Floor(topLeft.X + (x - 3) * module);
            var py = (int)Math.Floor(topLeft.Y + (y - 3) * module);
            return px < 0 || py < 0 || px >= light.GetLength(0) || py >= light.GetLength(1) ? 0 : light[px, py];
        }

        var dark = new bool[size, size];
        double darkest = 0, whitest = 1;
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var value = At(x, y);
            dark[x, y] = value < 0.5;
            if (dark[x, y])
                darkest = Math.Max(darkest, value);
            else
                whitest = Math.Min(whitest, value);
        }

        // Pixel by pixel; the first one is often half code, half margin.
        var margin = 1;
        while (margin < 10 * module && Ring((margin + 1) / module))
            margin++;

        return new QrReading(Text(dark, size), module, margin / module, (whitest + 0.05) / (darkest + 0.05));

        // Every point at that distance of the code is white.
        bool Ring(double away)
        {
            for (var i = -away; i <= size - 1 + away; i += 0.5)
                if (At(i, -0.5 - away) < 0.5 || At(i, size - 0.5 + away) < 0.5
                    || At(-0.5 - away, i) < 0.5 || At(size - 0.5 + away, i) < 0.5)
                    return false;
            return true;
        }
    }

    /// <summary>The relative luminance of every pixel, 0 to 1.</summary>
    private static double[,] Light(WriteableBitmap frame)
    {
        using var pixels = frame.Lock();
        var (width, height) = (pixels.Size.Width, pixels.Size.Height);
        var row = new byte[width * 4];
        var light = new double[width, height];
        var linear = Enumerable.Range(0, 256).Select(v => v / 255d)
            .Select(v => v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4)).ToArray();
        var redFirst = pixels.Format == Avalonia.Platform.PixelFormat.Rgba8888;
        for (var y = 0; y < height; y++)
        {
            System.Runtime.InteropServices.Marshal.Copy(pixels.Address + y * pixels.RowBytes, row, 0, row.Length);
            for (var x = 0; x < width; x++)
                light[x, y] = 0.2126 * linear[row[x * 4 + (redFirst ? 0 : 2)]] + 0.7152 * linear[row[x * 4 + 1]]
                              + 0.0722 * linear[row[x * 4 + (redFirst ? 2 : 0)]];
        }

        return light;
    }

    private readonly record struct Corner(double X, double Y, double Module);

    /// <summary>The «dark, white, dark, white, dark» of 1:1:3:1:1 that the three corners have, across and down.</summary>
    private static List<Corner> Corners(double[,] light)
    {
        var (width, height) = (light.GetLength(0), light.GetLength(1));
        var found = new List<(Corner Corner, int Rows)>();
        for (var y = 0; y < height; y++)
        {
            foreach (var (x, module) in Runs(width, i => light[i, y] < 0.5))
            {
                var column = (int)x;
                foreach (var (down, moduleDown) in Runs(height, i => light[column, i] < 0.5))
                {
                    if (Math.Abs(down - y) > module / 2 + 1 || moduleDown < module * 0.7 || moduleDown > module * 1.4)
                        continue;

                    var at = found.FindIndex(f => Math.Abs(f.Corner.X - x) < module * 2 && Math.Abs(f.Corner.Y - down) < module * 2);
                    if (at < 0)
                        found.Add((new Corner(x, down, (module + moduleDown) / 2), 1));
                    else
                        found[at] = (found[at].Corner, found[at].Rows + 1);
                }
            }
        }

        return [.. found.Where(f => f.Rows >= Math.Max(1, f.Corner.Module / 2)).Select(f => f.Corner)];
    }

    private static List<(double Middle, double Module)> Runs(int length, Func<int, bool> dark)
    {
        var starts = new List<int> { 0 };
        for (var i = 1; i < length; i++)
            if (dark(i) != dark(i - 1))
                starts.Add(i);
        starts.Add(length);

        var found = new List<(double, double)>();
        for (var i = 0; i + 5 < starts.Count; i++)
        {
            if (!dark(starts[i]))
                continue;
            var module = (starts[i + 5] - starts[i]) / 7d;
            double Off(int run, int wanted) => Math.Abs(starts[i + run + 1] - starts[i + run] - wanted * module);
            if (module >= 1.5 && Off(0, 1) < module * 0.6 && Off(1, 1) < module * 0.6 && Off(2, 3) < module * 0.9
                && Off(3, 1) < module * 0.6 && Off(4, 1) < module * 0.6)
                found.Add(((starts[i] + starts[i + 5]) / 2d, module));
        }

        return found;
    }

    private static string Text(bool[,] dark, int size)
    {
        var version = (size - 17) / 4;
        Assert.InRange(version, 1, EccPerBlock.Length - 1);
        var mask = Mask(dark);
        var bits = new List<bool>();
        for (var right = size - 1; right >= 1; right -= 2)
        {
            if (right == 6)
                right = 5;
            for (var step = 0; step < size; step++)
            for (var side = 0; side < 2; side++)
            {
                var x = right - side;
                var y = ((right + 1) & 2) == 0 ? size - 1 - step : step;
                if (!IsFixed(x, y, size, version))
                    bits.Add(dark[x, y] ^ Masked(mask, x, y));
            }
        }

        var words = new byte[bits.Count / 8];
        for (var i = 0; i < words.Length * 8; i++)
            if (bits[i])
                words[i / 8] |= (byte)(0x80 >> (i % 8));

        return Bytes(Data(words, version), version);
    }

    private static int Mask(bool[,] dark)
    {
        var format = 0;
        void Bit(int i, int x, int y) => format |= dark[x, y] ? 1 << i : 0;
        for (var i = 0; i <= 5; i++)
            Bit(i, 8, i);
        Bit(6, 8, 7);
        Bit(7, 8, 8);
        Bit(8, 7, 8);
        for (var i = 9; i < 15; i++)
            Bit(i, 14 - i, 8);

        format = (format ^ 0x5412) >> 10;
        Assert.True(format >> 3 == 0, "El QR no es de nivel M.");
        return format & 7;
    }

    private static bool Masked(int mask, int x, int y) => mask switch
    {
        0 => (x + y) % 2 == 0,
        1 => y % 2 == 0,
        2 => x % 3 == 0,
        3 => (x + y) % 3 == 0,
        4 => (x / 3 + y / 2) % 2 == 0,
        5 => x * y % 2 + x * y % 3 == 0,
        6 => (x * y % 2 + x * y % 3) % 2 == 0,
        _ => ((x + y) % 2 + x * y % 3) % 2 == 0,
    };

    /// <summary>Corners, format, version, timing and alignment: modules that carry no data.</summary>
    private static bool IsFixed(int x, int y, int size, int version)
    {
        if (x == 6 || y == 6 || (x <= 8 && y <= 8) || (x >= size - 8 && y <= 8) || (x <= 8 && y >= size - 8))
            return true;
        if (version >= 7 && ((x >= size - 11 && y <= 5) || (y >= size - 11 && x <= 5)))
            return true;
        if (version == 1)
            return false;

        var count = version / 7 + 2;
        var step = (version * 4 + count * 2 + 1) / (count * 2 - 2) * 2;
        var places = Enumerable.Range(0, count - 1).Select(i => size - 7 - i * step).Append(6).ToList();
        return places.Any(cx => places.Any(cy =>
            Math.Abs(x - cx) <= 2 && Math.Abs(y - cy) <= 2
            && !(cx == 6 && cy == 6) && !(cx == 6 && cy == size - 7) && !(cx == size - 7 && cy == 6)));
    }

    /// <summary>The blocks, which come interleaved, put together and checked one by one.</summary>
    private static byte[] Data(byte[] words, int version)
    {
        var (blocks, ecc) = (BlockCount[version], EccPerBlock[version]);
        var shortOnes = blocks - words.Length % blocks;
        var shortData = words.Length / blocks - ecc;
        var made = Enumerable.Range(0, blocks).Select(_ => new List<byte>()).ToList();
        var next = 0;
        for (var i = 0; i <= shortData; i++)
            for (var b = 0; b < blocks; b++)
                if (i < shortData || b >= shortOnes)
                    made[b].Add(words[next++]);
        for (var i = 0; i < ecc; i++)
            for (var b = 0; b < blocks; b++)
                made[b].Add(words[next++]);

        foreach (var block in made)
        {
            var root = 1;
            for (var i = 0; i < ecc; i++, root = Times(root, 2))
                Assert.True(block.Aggregate(0, (sum, word) => Times(sum, root) ^ word) == 0, "Un bloque del QR no cierra.");
        }

        return [.. made.SelectMany(b => b.Take(b.Count - ecc))];
    }

    private static int Times(int a, int b)
    {
        var product = 0;
        for (; b > 0; b >>= 1, a = (a << 1) ^ ((a >> 7) * 0x11D))
            product ^= (b & 1) * a;
        return product;
    }

    private static string Bytes(byte[] data, int version)
    {
        var at = 0;
        int Take(int count)
        {
            var value = 0;
            for (; count > 0; count--, at++)
                value = value << 1 | data[at / 8] >> (7 - at % 8) & 1;
            return value;
        }

        var kind = Take(4);
        if (kind == 7) // which alphabet the bytes are in
        {
            Take(8);
            kind = Take(4);
        }

        Assert.True(kind == 4, $"El QR no lleva bytes (tipo {kind}).");
        var bytes = new byte[Take(version < 10 ? 8 : 16)];
        for (var i = 0; i < bytes.Length; i++)
            bytes[i] = (byte)Take(8);

        // A phone takes UTF-8 when the bytes are, and Latin-1 when they are not.
        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(bytes);
        }
    }
}
