using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Presentation.Platform;

/// <summary>
/// The pictures of the own backgrounds of a song or of the Bible (1.6.1): the
/// small one on the button over the slides, the one the cards of the grid and
/// the gallery of looks draw behind the words, and a colour or a gradient as a
/// picture. Each is the picture the screen knows how to draw, kept as an object
/// (see <see cref="IImageFactory"/>); null when there is none.
/// </summary>
public interface IBackdropPictures
{
    /// <summary>The small picture of a media (its poster, or the picture itself).</summary>
    object? Small(MediaItem media);

    /// <summary>
    /// The background behind the words: the picture, or a frame of the video.
    /// A frame that takes a moment comes later, through <paramref name="ready"/>.
    /// </summary>
    object? Backdrop(MediaItem media, Action<object>? ready = null);

    /// <summary>A colour or a gradient as a picture.</summary>
    object? Fill(BackgroundFill fill);
}

/// <summary>
/// What any system can do with <see cref="IImageFactory"/>: the poster or the
/// picture read small. No frame of a video and no picture of a colour.
/// </summary>
public sealed class PosterBackdropPictures(IImageFactory images) : IBackdropPictures
{
    public object? Small(MediaItem media) => Read(media, 160);

    public object? Backdrop(MediaItem media, Action<object>? ready = null) => Read(media, 640);

    public object? Fill(BackgroundFill fill) => null;

    private object? Read(MediaItem media, int width)
    {
        var path = !string.IsNullOrWhiteSpace(media.ThumbnailPath) && File.Exists(media.ThumbnailPath)
            ? media.ThumbnailPath
            : media.Type == MediaType.Image && File.Exists(media.Path) ? media.Path : null;
        return path is null ? null : images.FromFile(path, width);
    }
}
