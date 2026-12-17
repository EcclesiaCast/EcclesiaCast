namespace EcclesiaCast.Core.Media;

/// <summary>
/// The library entry of a YouTube video added to play over the internet.
/// </summary>
public static class YouTubeEntries
{
    /// <summary>
    /// A YouTube video of <paramref name="videoId"/> in <paramref name="tab"/>,
    /// named by its id until its title arrives. Announcement videos play full
    /// screen and end on the logo. It comes in with its sound (tanda Q de la
    /// 1.6.1, pedido del 11/12; from 19/11 it came in silent): a tab silenced on
    /// purpose still silences it when it plays (<see cref="MediaTabRule.Resolve"/>),
    /// and videos added before keep the sound they had.
    /// </summary>
    public static MediaItem Online(string videoId, string tab) => new()
    {
        Name = YouTubeTitles.Placeholder(videoId),
        Path = YouTubeUrl.WatchUrl(videoId),
        YouTubeId = videoId,
        Type = MediaType.YouTube,
        ThumbnailPath = YouTubeUrl.ThumbnailUrl(videoId),
        Category = tab,
        Behavior = MediaBehavior.Foreground,
        EndBehavior = VideoEndBehavior.Logo,
        Muted = false,
    };
}
