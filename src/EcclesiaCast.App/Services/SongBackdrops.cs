using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EcclesiaCast.Core.Media;
using Serilog;

namespace EcclesiaCast.App.Services;

/// <summary>
/// The picture of a song's own background for the cards of the grid and the
/// gallery of looks (tanda I, 10/12/2026). With a video of its own the cards
/// came out black while LIVE showed the video: its poster was missing, or was
/// the first frame (black, as most videos fade in). A video gets a frame of
/// its own here, taken a little into it with VLC, once, and kept beside the
/// posters; until it is ready the poster is used. A YouTube video uses its
/// picture on the web.
/// </summary>
public static class SongBackdrops
{
    private const int FrameWidth = 480;
    private const int FrameHeight = 270;

    private static readonly HashSet<string> Making = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The picture for <paramref name="media"/> now, or null. When a better
    /// one (the frame of a video) is still being made, <paramref name="ready"/>
    /// is called with it later, on the window's thread.
    /// </summary>
    public static ImageSource? Picture(MediaItem media, Action<ImageSource>? ready = null)
    {
        switch (media.Type)
        {
            case MediaType.YouTube:
                return WebPicture(media.ThumbnailPath) ?? MediaThumbnails.LoadSmall(media);

            case MediaType.Video when !string.IsNullOrWhiteSpace(media.Path) && File.Exists(media.Path):
            {
                var frame = FramePath(media.Path);
                if (File.Exists(frame) && Load(frame) is { } known)
                    return known;
                MakeFrame(media.Path, frame, ready);
                return MediaThumbnails.LoadSmall(media);
            }

            default:
                return MediaThumbnails.LoadSmall(media);
        }
    }

    /// <summary>Where the frame of a video is kept: named after the file and when it was last changed.</summary>
    private static string FramePath(string video)
    {
        var stamp = File.GetLastWriteTimeUtc(video).Ticks;
        var key = $"{video.ToLowerInvariant()}|{stamp}";
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes(key)))[..16];
        // Apart from the posters: their folder is swept of the files no media points to.
        return Path.Combine(App.DataDir, "cuadros-de-fondo", $"{hash}.png");
    }

    private static void MakeFrame(string video, string target, Action<ImageSource>? ready)
    {
        if (App.VideoEngine is not { } engine || !Making.Add(target))
            return;

        var dispatcher = Application.Current?.Dispatcher;
        Task.Run(() =>
        {
            try
            {
                if (VideoThumbnail.TryGet(engine, video, FrameWidth, FrameHeight) is not { } frame)
                    return;

                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(frame));
                using (var file = File.Create(target))
                    encoder.Save(file);

                if (ready is not null)
                    dispatcher?.BeginInvoke(() => { if (Load(target) is { } picture) ready(picture); });
            }
            catch (Exception ex)
            {
                Log.Debug(ex, "No se pudo sacar un cuadro del video de fondo {Path}", video);
            }
            finally
            {
                dispatcher?.BeginInvoke(() => Making.Remove(target));
            }
        });
    }

    private static ImageSource? Load(string path)
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(path);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = FrameWidth;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo leer el cuadro {Path}", path);
            return null;
        }
    }

    /// <summary>A YouTube video's picture on the web; it fills in once downloaded.</summary>
    private static ImageSource? WebPicture(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https"))
            return null;
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = uri;
            bitmap.DecodePixelWidth = FrameWidth;
            bitmap.EndInit();
            return bitmap;
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo leer la imagen de YouTube {Url}", url);
            return null;
        }
    }
}
