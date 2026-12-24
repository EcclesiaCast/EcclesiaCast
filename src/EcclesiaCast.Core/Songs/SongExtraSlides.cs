namespace EcclesiaCast.Core.Songs;

/// <summary>
/// The slides a song may get without them being written in its lyrics
/// (asked for on 20/12/2026): one with the title and the artist before the
/// first slide, and an empty one after the last, where only the background
/// shows. Each is turned on in Settings and both start off. They are added
/// when the grid is built and never saved, so turning them off takes them
/// out of every song at once. Sermons never get them.
/// </summary>
public static class SongExtraSlides
{
    public const string TitleKey = "songs.titleSlide";

    public const string EndKey = "songs.endSlide";

    public const string TitleLabel = "Título";

    public const string EndLabel = "Final";

    /// <summary>A setting as it is stored: only «1» turns it on; nothing written means off.</summary>
    public static bool IsOn(string? value) => value == "1";

    public static string Store(bool on) => on ? "1" : "0";

    /// <summary>
    /// What the title slide says: the title, and the artist under it when the
    /// song has one. Null when there is no slide to add: a sermon, or a song
    /// with neither.
    /// </summary>
    public static string? TitleText(Song? song)
    {
        if (song is null || song.IsSermon)
            return null;

        var title = song.Title?.Trim() ?? string.Empty;
        var artist = song.Artist?.Trim() ?? string.Empty;
        if (title.Length == 0)
            return artist.Length == 0 ? null : artist;
        return artist.Length == 0 ? title : $"{title}\n{artist}";
    }

    /// <summary>Whether the empty slide goes after the song: only for songs.</summary>
    public static bool HasEnd(Song? song) => song is { IsSermon: false };
}
