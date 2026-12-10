using System.Text.Json;

namespace EcclesiaCast.Core.Media;

/// <summary>
/// The name of a YouTube video added to play over the internet (tanda K,
/// 10/12/2026). It comes in as «YouTube DctG4SabK9k» and takes the video's
/// title as soon as YouTube gives it; the ones added before stay with the id
/// until the program finds internet and fixes them. A name the operator
/// changed is never touched.
/// </summary>
public static class YouTubeTitles
{
    /// <summary>The name a video has until its title arrives.</summary>
    public static string Placeholder(string videoId) => $"YouTube {videoId}";

    /// <summary>
    /// True when <paramref name="item"/> is a YouTube video still named by its
    /// id (so its title can be put in its place).
    /// </summary>
    public static bool NeedsTitle(MediaItem item) =>
        item.Type == MediaType.YouTube
        && !string.IsNullOrWhiteSpace(item.YouTubeId)
        && string.Equals(item.Name?.Trim(), Placeholder(item.YouTubeId), StringComparison.Ordinal);

    /// <summary>
    /// YouTube's oEmbed address for a video: a small answer with its title,
    /// no key and no tools needed.
    /// </summary>
    public static string OEmbedUrl(string videoId) =>
        "https://www.youtube.com/oembed?format=json&url=" + Uri.EscapeDataString(YouTubeUrl.WatchUrl(videoId));

    /// <summary>The title in an oEmbed answer, or null when there is none.</summary>
    public static string? ParseOEmbed(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("title", out var title)
                && title.ValueKind == JsonValueKind.String)
                return Clean(title.GetString());
        }
        catch (JsonException)
        {
            // YouTube answered with something else (a page of error).
        }

        return null;
    }

    /// <summary>
    /// A title fit to be a name: one line, without spaces around, and not
    /// yt-dlp's «NA» for «no title». Null when nothing is left.
    /// </summary>
    public static string? Clean(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return null;

        var line = string.Join(' ', title.Split(['\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries)).Trim();
        return line.Length == 0 || line == "NA" ? null : line;
    }
}
