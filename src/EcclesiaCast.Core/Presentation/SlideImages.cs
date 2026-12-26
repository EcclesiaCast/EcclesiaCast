using EcclesiaCast.Core.Localization;
using System.Security.Cryptography;

namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// The pictures put on slides. Each one is copied into a folder of the
/// program's, named after its contents: moving or deleting the original does
/// not empty a slide, the same picture is kept once, and two libraries never
/// have two different files with one name (so a restore only adds the missing
/// ones).
/// </summary>
public static class SlideImages
{
    /// <summary>The name of the folder, beside the library.</summary>
    public const string FolderName = "imagenes";

    public static readonly IReadOnlyList<string> Extensions = [".png", ".jpg", ".jpeg", ".bmp"];

    /// <summary>Where they are kept; set by the program when it starts.</summary>
    public static string Folder { get; set; } = string.Empty;

    /// <summary>The folder of the pictures of the library in <paramref name="dbPath"/>.</summary>
    public static string FolderFor(string dbPath) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dbPath))!, FolderName);

    /// <summary>Copies a picture in and returns the name a slide keeps for it.</summary>
    public static string Import(string source) => Import(source, Folder);

    public static string Import(string source, string folder) => Import(source, folder, out _);

    /// <summary>As <see cref="Import(string)"/>; <paramref name="added"/> says whether the folder did not have it.</summary>
    public static string Import(string source, string folder, out bool added) =>
        Import(source, folder, out added, File.WriteAllBytes);

    internal static string Import(string source, string folder, out bool added, Action<string, byte[]> write)
    {
        var extension = Path.GetExtension(source).ToLowerInvariant();
        if (!Extensions.Contains(extension))
            throw new NotSupportedException(Say.T("Ese tipo de archivo no es una imagen que se pueda usar (PNG, JPG o BMP)."));

        var bytes = File.ReadAllBytes(source);
        var name = Convert.ToHexString(SHA256.HashData(bytes), 0, 16).ToLowerInvariant() + extension;
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, name);
        added = !File.Exists(target);
        if (added)
        {
            try
            {
                write(target, bytes);
            }
            catch
            {
                // A full disk leaves half a picture with the name of the whole
                // one, which would be taken for it from then on.
                File.Delete(target);
                throw;
            }
        }

        return name;
    }

    /// <summary>
    /// Takes out of the folder the pictures just <paramref name="brought"/> in
    /// that nothing <paramref name="used"/> ended up with: they would travel in
    /// every backup. Only ever give it names that were not there before.
    /// </summary>
    public static void DropUnused(IEnumerable<string> brought, IEnumerable<string?> used, string folder)
    {
        foreach (var name in brought.Except(used.OfType<string>()).Where(IsName))
        {
            try
            {
                File.Delete(Path.Combine(folder, name));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Left over, and nothing worse.
            }
        }
    }

    /// <summary>
    /// False for a picture cut short (a download or a copy that stopped half
    /// way): it often opens and shows only a part. A PNG has to reach its end
    /// chunk, a JPG its end mark, a BMP the size of its picture. Some programs
    /// leave the end mark out of a good JPG, so false is a doubt, not a refusal.
    /// </summary>
    public static bool IsWhole(string path)
    {
        var b = File.ReadAllBytes(path);
        if (b.Length > 8 && b[0] == 0x89 && b[1] == 'P')
        {
            for (long at = 8; at + 12 <= b.Length;)
            {
                var length = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan((int)at));
                if (at + 12 + length > b.Length)
                    return false;
                if (b.AsSpan((int)at + 4, 4).SequenceEqual("IEND"u8))
                    return true;
                at += 12 + length;
            }

            return false;
        }

        if (b.Length > 4 && b[0] == 0xFF && b[1] == 0xD8)
        {
            // Segment by segment up to the picture itself: a thumbnail inside
            // the header has an end mark of its own.
            var at = 2;
            while (at + 4 <= b.Length && b[at] == 0xFF)
            {
                if (b[at + 1] == 0xDA)
                    return b.AsSpan(at).IndexOf((ReadOnlySpan<byte>)[0xFF, 0xD9]) >= 0;
                if (b[at + 1] == 0xFF)
                    at++; // a filler byte
                else
                    at += 2 + (b[at + 2] << 8 | b[at + 3]);
            }

            return false;
        }

        if (b.Length > 6 && b[0] == 'B' && b[1] == 'M')
        {
            // The size it says is often wrong; that of the picture is not, when it is not compressed.
            static int Read(byte[] b, int at) => System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(at));
            if (b.Length < 54 || Read(b, 14) < 40 || Read(b, 30) is not (0 or 3))
                return (uint)Read(b, 2) <= b.Length;
            var row = ((long)Read(b, 18) * (b[28] | b[29] << 8) + 31) / 32 * 4;
            return Read(b, 10) + row * Math.Abs((long)Read(b, 22)) <= b.Length;
        }

        return true; // not one of the three: the decoder says
    }

    /// <summary>
    /// True for a name as <see cref="Import(string)"/> gives them: 32 hex
    /// digits and a picture's extension. Names read from a copy or from the
    /// library are only trusted in this shape, so none can point elsewhere
    /// (a «C:x.png» is a file name to a zip, and a place to Windows).
    /// </summary>
    public static bool IsName(string? name)
    {
        if (name is null || name.Length <= 32 || !Extensions.Contains(name[32..]))
            return false;
        return name.AsSpan(0, 32).IndexOfAnyExcept("0123456789abcdef") < 0;
    }

    /// <summary>Where a picture is, or null when it is not there. Only a name of its own shape is accepted.</summary>
    public static string? PathOf(string? name)
    {
        if (!IsName(name) || Folder.Length == 0)
            return null;
        var path = Path.Combine(Folder, name!);
        return File.Exists(path) ? path : null;
    }
}
