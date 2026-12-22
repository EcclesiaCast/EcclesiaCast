namespace EcclesiaCast.Core.IO;

/// <summary>
/// Paths that may have been written on another system. A library made on
/// Windows carries «C:\Videos\a.mp4»; on a Mac, <see cref="Path"/> does not
/// see «\» as a separator and would take that whole text as a file name.
/// These helpers treat both bars as separators, so the same saved path can be
/// understood anywhere (for example to tell which media went missing).
/// </summary>
public static class PortablePath
{
    /// <summary>The path with both «\» and «/» changed to this system's separator.</summary>
    public static string Normalize(string path) =>
        string.IsNullOrEmpty(path)
            ? path
            : path.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);

    /// <summary>
    /// The file name at the end of a path written with either kind of bar
    /// («C:\Videos\a.mp4» and «/Users/x/a.mp4» both give «a.mp4»). Empty when the
    /// path ends in a bar, like <see cref="Path.GetFileName(string)"/>.
    /// </summary>
    public static string FileName(string path)
    {
        if (string.IsNullOrEmpty(path))
            return string.Empty;

        return path[(path.LastIndexOfAny(['\\', '/']) + 1)..];
    }

    /// <summary>
    /// True when both paths point to the same place, ignoring upper and lower
    /// case, which bar is used, and a bar at the end. It only compares the
    /// text: it does not look at the disk.
    /// </summary>
    public static bool SamePath(string? first, string? second)
    {
        if (string.IsNullOrEmpty(first) || string.IsNullOrEmpty(second))
            return false;

        return string.Equals(Key(first), Key(second), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// True when <paramref name="path"/> is a file inside <paramref name="folder"/>
    /// (or one of its subfolders), on this computer, ignoring upper and lower
    /// case. «C:\Posters» does not hold «C:\Posters2\a.jpg».
    /// </summary>
    public static bool IsInside(string folder, string path)
    {
        var full = Path.GetFullPath(folder);
        var withBar = Path.EndsInDirectorySeparator(full) ? full : full + Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(withBar, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// True when <paramref name="path"/> is a whole path to a file on some
    /// computer, written by any system: this system's own, a Windows one
    /// («C:\…», «\\server\…») or a Mac one («/Users/…»). Empty text and web
    /// addresses are not. A copy made on one system and opened on the other
    /// still knows which of its rows are files, even if they are not here.
    /// </summary>
    public static bool IsFullPath(string? path) =>
        !string.IsNullOrWhiteSpace(path)
        && !path.Contains("://", StringComparison.Ordinal)
        && (Path.IsPathFullyQualified(path) || IsWindowsFullPath(path) || path.StartsWith('/'));

    private static bool IsWindowsFullPath(string path) =>
        (path.Length >= 3 && path[1] == ':' && char.IsAsciiLetter(path[0]) && path[2] is '\\' or '/')
        || path.StartsWith(@"\\", StringComparison.Ordinal);

    /// <summary>
    /// The text with every accented letter written one way (NFC). A Mac often
    /// writes file names with the letter and its accent apart («o» + «´», NFD)
    /// and Windows together («ó»): they look the same and must be the same.
    /// Text that cannot be normalized (broken on purpose) is left as it is.
    /// </summary>
    public static string Composed(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;
        try
        {
            return text.IsNormalized(System.Text.NormalizationForm.FormC)
                ? text
                : text.Normalize(System.Text.NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            return text;
        }
    }

    /// <summary>
    /// Names (of files, songs, media) compared as people read them: without
    /// caring about upper and lower case, nor about how the accents were
    /// written (<see cref="Composed"/>).
    /// </summary>
    public static StringComparer Names { get; } = new NameComparer();

    /// <summary>True when both names are the same as people read them (see <see cref="Names"/>).</summary>
    public static bool SameName(string? first, string? second) =>
        Names.Equals(first ?? string.Empty, second ?? string.Empty);

    private sealed class NameComparer : StringComparer
    {
        public override int Compare(string? x, string? y) =>
            StringComparer.OrdinalIgnoreCase.Compare(x is null ? null : Composed(x), y is null ? null : Composed(y));

        public override bool Equals(string? x, string? y) =>
            StringComparer.OrdinalIgnoreCase.Equals(x is null ? null : Composed(x), y is null ? null : Composed(y));

        public override int GetHashCode(string obj) => StringComparer.OrdinalIgnoreCase.GetHashCode(Composed(obj));
    }

    private static string Key(string path)
    {
        var normalized = Composed(Normalize(path));
        // A path made only of bars (the root «/») keeps one; any other loses its last bar.
        var trimmed = normalized.TrimEnd(Path.DirectorySeparatorChar);
        return trimmed.Length == 0 ? normalized[..1] : trimmed;
    }
}
