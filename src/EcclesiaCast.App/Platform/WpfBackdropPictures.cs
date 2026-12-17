using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.Platform;

/// <summary>The pictures of the own backgrounds in WPF: the posters, a frame of a video, a colour or a gradient.</summary>
public sealed class WpfBackdropPictures : IBackdropPictures
{
    public object? Small(MediaItem media) => MediaThumbnails.LoadSmall(media);

    public object? Backdrop(MediaItem media, Action<object>? ready = null) =>
        SongBackdrops.Picture(media, ready is null ? null : frame => ready(frame));

    public object? Fill(BackgroundFill fill) => FillPicture.Of(fill);
}
