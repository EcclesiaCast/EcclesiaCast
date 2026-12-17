using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// The quick text over a media that takes the whole screen (tanda 9 of the
/// form): a foreground hides the words, so while the quick text is up the
/// screen behind it goes black, and the picture or video comes back once the
/// quick text comes off.
/// </summary>
public static class QuickTextOverMedia
{
    /// <summary>The media on screen would hide the quick text: it has to step aside.</summary>
    public static bool Hides(MediaItem? background) =>
        background is { Behavior: MediaBehavior.Foreground };

    /// <summary>
    /// The media can be put back when the quick text comes off. Only a picture
    /// or a video of the library: a web page, a captured window or a YouTube
    /// video were stopped when they left, and putting the card back would show
    /// a feed that no longer runs.
    /// </summary>
    public static bool ComesBack(MediaItem? background) =>
        Hides(background) && background!.Type is MediaType.Image or MediaType.Video;
}
