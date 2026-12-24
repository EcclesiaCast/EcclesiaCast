using System.Runtime.InteropServices.WindowsRuntime;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using LibVLCSharp.Shared;
using Serilog;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;
using MediaType = EcclesiaCast.Core.Media.MediaType;

namespace EcclesiaCast.Platform.Windows;

/// <summary>
/// The poster pictures of the library with what Windows has, for the program
/// that does not draw with WPF. The same as WPF's: a picture is drawn at a size
/// that follows its shape; a video gets the one Explorer has or, failing that,
/// a frame read with VLC.
/// </summary>
public sealed class WindowsThumbnailer(IPlatformPaths paths) : IThumbnailer
{
    private const int Width = 320;
    private const int Height = 180;

    public string Directory => Path.Combine(paths.DataFolder, "thumbnails");

    public string? Create(string sourcePath, MediaType type, LibVLC? videoEngine)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            return null;

        // Off the caller's thread: it is often the one of the windows, which
        // the answers of Windows must not have to come back to.
        var made = Task.Run(async () =>
            (type == MediaType.Image ? await ImagePosterAsync(sourcePath) : null)
            ?? await ShellPosterAsync(sourcePath)).GetAwaiter().GetResult();

        if (made is null && type == MediaType.Video && videoEngine is not null
            && VideoFrameGrabber.TryGet(videoEngine, sourcePath, Width, Height) is { } frame)
        {
            made = new Picture(frame.Pixels, frame.Width, frame.Height);
        }

        var saved = made is null ? null : Task.Run(() => SaveAsync(made)).GetAwaiter().GetResult();
        return saved ?? (type == MediaType.Image ? sourcePath : null);
    }

    public void Delete(string? thumbnailPath) => ThumbnailFiles.Delete(Directory, thumbnailPath);

    public void DeleteOrphans(IEnumerable<string?> referenced) => ThumbnailFiles.DeleteOrphans(Directory, referenced);

    /// <summary>BGRA pixels, premultiplied where they have transparency.</summary>
    private sealed record Picture(byte[] Pixels, int Width, int Height, bool HasAlpha = false);

    private static async Task<Picture?> ImagePosterAsync(string path)
    {
        try
        {
            using var file = File.OpenRead(path);
            using var stream = file.AsRandomAccessStream();
            var decoder = await BitmapDecoder.CreateAsync(stream);
            var (width, height) = PosterSize.For((int)decoder.PixelWidth, (int)decoder.PixelHeight);
            // A photo's rotation is not applied, as the screen does not.
            return await PixelsAsync(decoder, width, height);
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo dibujar la miniatura de {Path}", path);
            return null;
        }
    }

    /// <summary>The picture Explorer shows; null when all it has is an icon.</summary>
    private static async Task<Picture?> ShellPosterAsync(string path)
    {
        try
        {
            var file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(path));
            using var thumbnail = await file.GetThumbnailAsync(ThumbnailMode.SingleItem, Width);
            if (thumbnail is null || thumbnail.Type != ThumbnailType.Image)
                return null;

            var decoder = await BitmapDecoder.CreateAsync(thumbnail);
            var scale = Math.Min(1, Math.Min(Width / (double)decoder.PixelWidth, Height / (double)decoder.PixelHeight));
            return await PixelsAsync(
                decoder,
                Math.Max(1, (int)Math.Round(decoder.PixelWidth * scale)),
                Math.Max(1, (int)Math.Round(decoder.PixelHeight * scale)));
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "Windows no tiene miniatura de {Path}", path);
            return null;
        }
    }

    private static async Task<Picture> PixelsAsync(BitmapDecoder decoder, int width, int height)
    {
        var data = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            new BitmapTransform
            {
                ScaledWidth = (uint)width,
                ScaledHeight = (uint)height,
                InterpolationMode = BitmapInterpolationMode.Fant,
            },
            ExifOrientationMode.IgnoreExifOrientation,
            ColorManagementMode.DoNotColorManage);
        return new Picture(data.DetachPixelData(), width, height, HasAlpha: true);
    }

    private async Task<string?> SaveAsync(Picture picture)
    {
        try
        {
            System.IO.Directory.CreateDirectory(Directory);
            var target = Path.Combine(Directory, $"{Guid.NewGuid():N}.png");

            using var memory = new InMemoryRandomAccessStream();
            var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, memory);
            encoder.SetPixelData(
                BitmapPixelFormat.Bgra8,
                picture.HasAlpha ? BitmapAlphaMode.Premultiplied : BitmapAlphaMode.Ignore,
                (uint)picture.Width, (uint)picture.Height, 96, 96, picture.Pixels);
            await encoder.FlushAsync();

            memory.Seek(0);
            await using var file = File.Create(target);
            await memory.AsStreamForRead().CopyToAsync(file);
            return target;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo guardar la miniatura");
            return null;
        }
    }
}
