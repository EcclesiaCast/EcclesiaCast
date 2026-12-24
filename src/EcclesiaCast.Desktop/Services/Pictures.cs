using Avalonia.Media.Imaging;
using EcclesiaCast.Core.Media;
using Serilog;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The pictures the projector and the previews draw, read once and kept by
/// weak reference: a background that comes back, a poster drawn in several
/// views, the fill of every slide. A file rewritten under the same name (a
/// page drawn again) is read again: its date is part of the key. What the
/// WPF side splits in <c>ImageLoadCache</c> and <c>PreviewBitmaps</c>.
///
/// The pictures of the internet (YouTube's posters) are brought by
/// <see cref="FetchAsync"/>; until then they are as a file that is missing.
/// WPF's <c>WebPictures</c>.
/// </summary>
public static class Pictures
{
    private static readonly Dictionary<(string Path, long Stamp, int Width), WeakReference<Bitmap>> Cache = [];
    private static readonly object Sync = new();

    /// <summary>The one date and size a picture of the internet is kept under.</summary>
    private const int Remote = 1;

    /// <summary>The date of the file, or 0 when there is no such file (or the picture of the internet was not brought yet).</summary>
    public static long StampOf(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return 0;
        if (IsRemote(path))
            return Fetched(path) is null ? 0 : Remote;

        try
        {
            var info = new FileInfo(path);
            return info.Exists ? info.LastWriteTimeUtc.Ticks : 0;
        }
        catch
        {
            return 0;
        }
    }

    public static bool IsRemote(string path) => path.StartsWith("http", StringComparison.OrdinalIgnoreCase);

    internal static bool IsYouTubePoster(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var address)
        && address.Scheme == Uri.UriSchemeHttps && address.IsDefaultPort
        && address.Host is "img.youtube.com" or "i.ytimg.com";

    private static Bitmap? Fetched(string url)
    {
        lock (Sync)
            return Cache.TryGetValue((url, Remote, Remote), out var weak) && weak.TryGetTarget(out var bitmap) ? bitmap : null;
    }

    /// <summary>YouTube is played over the internet here, so its posters are brought (not on a Mac).</summary>
    public static bool BringsRemote { get; set; }

    /// <summary>
    /// Brings a poster of YouTube, after which <see cref="Load"/> gives
    /// it for as long as somebody holds it. Null, never an error, when it can
    /// not be brought. Only from YouTube: the address comes with the library,
    /// and a copy restored from somebody else could bring any.
    /// </summary>
    public static async Task<Bitmap?> FetchAsync(string url)
    {
        if (!BringsRemote || !IsYouTubePoster(url))
            return null;
        if (Fetched(url) is { } ready)
            return ready;

        try
        {
            var bytes = await Controls.WebThumbnail.Read(url, CancellationToken.None).ConfigureAwait(false);
            var bitmap = new Bitmap(new MemoryStream(bytes));
            lock (Sync)
                Cache[(url, Remote, Remote)] = new WeakReference<Bitmap>(bitmap);
            return bitmap;
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo bajar la miniatura {Url}", url);
            return null;
        }
    }

    /// <summary>
    /// The width to read a background at: the 1920 it always was, or the
    /// whole file when it is zoomed in (it would go soft otherwise).
    /// </summary>
    public static int DecodeWidthFor(MediaItem media) =>
        ImageDecodeSize.NeedsFileSize(media.Zoom) ? 0 : ImageDecodeSize.Baseline;

    /// <summary>Already read, or null; never reads.</summary>
    public static Bitmap? Cached(string? path, int width)
    {
        var stamp = StampOf(path);
        if (stamp == 0)
            return null;

        lock (Sync)
            return Cache.TryGetValue((path!, stamp, width), out var weak) && weak.TryGetTarget(out var bitmap) ? bitmap : null;
    }

    /// <summary>
    /// The picture at <paramref name="path"/>, read at <paramref name="width"/>
    /// (0: as big as the file, but never past <see cref="ImageDecodeSize.Max"/>).
    /// Null when it is missing or unreadable. Safe from any thread.
    /// </summary>
    public static Bitmap? Load(string? path, int width = ImageDecodeSize.Baseline)
    {
        if (path is not null && IsRemote(path))
            return Fetched(path);

        var stamp = StampOf(path);
        if (stamp == 0)
            return null;

        var key = (path!, stamp, width);
        lock (Sync)
        {
            if (Cache.TryGetValue(key, out var weak) && weak.TryGetTarget(out var cached))
                return cached;
        }

        try
        {
            Bitmap bitmap;
            using (var stream = File.OpenRead(path!))
                bitmap = width > 0 ? Bitmap.DecodeToWidth(stream, width) : new Bitmap(stream);

            if (width == 0 && bitmap.PixelSize.Width > ImageDecodeSize.Max)
            {
                using var stream = File.OpenRead(path!);
                bitmap = Bitmap.DecodeToWidth(stream, ImageDecodeSize.Max);
            }

            lock (Sync)
            {
                if (Cache.Count > 600)
                    Prune();
                Cache[key] = new WeakReference<Bitmap>(bitmap);
            }
            return bitmap;
        }
        catch
        {
            // Unreadable: whoever asked draws its fallback.
            return null;
        }
    }

    /// <summary>How many pictures read ahead are held: the cache alone keeps them only while somebody draws them.</summary>
    private const int HeldAhead = 8;

    private static readonly LinkedList<Bitmap> Ahead = new();

    /// <summary>
    /// Reads a picture ahead of time, in the background, because the operator is
    /// about to project it (WPF's <c>ImageLoadCache.PrefetchAsync</c>). Does
    /// nothing for what is not a local image.
    /// </summary>
    public static Task PrefetchAsync(MediaItem media)
    {
        if (media.Type != MediaType.Image || string.IsNullOrWhiteSpace(media.Path) || IsRemote(media.Path))
            return Task.CompletedTask;

        var path = media.Path;
        return Task.Run(() =>
        {
            if (Load(path, DecodeWidthFor(media)) is not { } bitmap)
                return;

            lock (Sync)
            {
                Ahead.Remove(bitmap);
                Ahead.AddFirst(bitmap);
                while (Ahead.Count > HeldAhead)
                    Ahead.RemoveLast();
            }
        });
    }

    private static void Prune()
    {
        foreach (var dead in Cache.Where(pair => !pair.Value.TryGetTarget(out _)).Select(pair => pair.Key).ToList())
            Cache.Remove(dead);
    }
}
