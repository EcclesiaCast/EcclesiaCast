using Serilog;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// Whether a presentation asks for a password to be opened. PowerPoint, driven
/// from here, would stop at that question with nobody to answer it.
/// </summary>
public static class DeckPassword
{
    /// <summary>How the old Office files begin; also a .pptx, once it is encrypted.</summary>
    private static ReadOnlySpan<byte> OldOffice => [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    /// <summary>False also when the file cannot be read: whoever opens it says why.</summary>
    public static bool IsAsked(string path)
    {
        try
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            Span<byte> start = stackalloc byte[8];
            if (file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false) < start.Length || !start.SequenceEqual(OldOffice))
                return false;

            // A block at a time, keeping the end of the one before: a mark may fall between two.
            const int keep = 64;
            var block = new byte[1 << 16];
            var kept = 0;
            while (file.Read(block, kept, block.Length - kept) is > 0 and var read)
            {
                var have = block.AsSpan(0, kept + read);
                if (HasMark(have))
                    return true;

                var tail = Math.Min(keep, have.Length);
                have[^tail..].CopyTo(block);
                kept = tail;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Debug(ex, "No se pudo mirar si {Path} tiene contraseña", path);
        }

        return false;
    }

    private static bool HasMark(ReadOnlySpan<byte> bytes)
    {
        // A .pptx with a password: the name of the part that holds it encrypted.
        if (bytes.IndexOf("E\0n\0c\0r\0y\0p\0t\0e\0d\0P\0a\0c\0k\0a\0g\0e\0"u8) >= 0)
            return true;

        // A .ppt: the CurrentUserAtom record ([MS-PPT] 2.3.2), whose token says it is encrypted.
        for (var from = 0; bytes[from..].IndexOf((ReadOnlySpan<byte>)[0x14, 0, 0, 0, 0xDF, 0xC4, 0xD1, 0xF3]) is >= 0 and var at; from += at + 1)
        {
            if (from + at >= 8 && bytes.Slice(from + at - 8, 4).SequenceEqual((ReadOnlySpan<byte>)[0, 0, 0xF6, 0x0F]))
                return true;
        }

        return false;
    }
}
