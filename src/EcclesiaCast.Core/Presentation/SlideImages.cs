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

    public static string Import(string source, string folder)
    {
        var extension = Path.GetExtension(source).ToLowerInvariant();
        if (!Extensions.Contains(extension))
            throw new NotSupportedException("Ese tipo de archivo no es una imagen que se pueda usar (PNG, JPG o BMP).");

        var bytes = File.ReadAllBytes(source);
        var name = Convert.ToHexString(SHA256.HashData(bytes), 0, 16).ToLowerInvariant() + extension;
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, name);
        if (!File.Exists(target))
            File.WriteAllBytes(target, bytes);
        return name;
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
