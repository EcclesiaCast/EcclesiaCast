using System.Text.RegularExpressions;

namespace EcclesiaCast.Core.Media;

/// <summary>
/// The files yt-dlp leaves in the downloads folder, named
/// «Título [idDelVideo].mp4». When a video had been downloaded before (it was
/// taken out of the library but its file stayed), yt-dlp skips it and says
/// nothing: the file already there is the download.
/// </summary>
public static partial class YouTubeDownloadFiles
{
    private static readonly string[] VideoExtensions = [".mp4", ".mkv", ".webm", ".mov", ".m4v"];

    /// <summary>
    /// The finished video of <paramref name="videoId"/> among <paramref name="paths"/>,
    /// or null. Half downloads (<c>.part</c>) and the separate pieces yt-dlp
    /// joins (<c>.f137.mp4</c>) are not it.
    /// </summary>
    public static string? AlreadyDownloaded(IEnumerable<string> paths, string videoId)
    {
        if (string.IsNullOrWhiteSpace(videoId))
            return null;

        var tag = $"[{videoId}]";
        return paths
            .Where(path =>
            {
                var name = Path.GetFileName(path);
                var extension = Path.GetExtension(name);
                var stem = Path.GetFileNameWithoutExtension(name);
                return VideoExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)
                       && stem.EndsWith(tag, StringComparison.Ordinal)
                       && !Piece().IsMatch(name);
            })
            .FirstOrDefault();
    }

    /// <summary>
    /// The library entry for the file downloaded from <paramref name="online"/>:
    /// a video like any other, in <paramref name="tab"/>, that behaves like the
    /// YouTube entry did except for the sound. YouTube entries came in silent
    /// from 19/11 until tanda Q of 1.6.1, and the copy used to inherit that, so a
    /// downloaded video never sounded (pedido del 9/12): the copy always sounds,
    /// even from an old silent entry. A tab silenced on purpose still silences it.
    /// </summary>
    public static MediaItem LocalCopyOf(MediaItem online, string path, string tab) => new()
    {
        Name = Path.GetFileNameWithoutExtension(path),
        Path = path,
        Type = MediaType.Video,
        Category = tab,
        Behavior = online.Behavior,
        EndBehavior = online.EndBehavior,
        Muted = false,
        Volume = online.Volume > 0 ? online.Volume : 100,
    };

    /// <summary>«… [id].f137.mp4»: one of the two halves before they are joined.</summary>
    [GeneratedRegex(@"\.f\d+\.[A-Za-z0-9]+$")]
    private static partial Regex Piece();
}
