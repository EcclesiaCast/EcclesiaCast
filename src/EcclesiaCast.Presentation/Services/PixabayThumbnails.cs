using System.Net.Http;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.ViewModels;
using Serilog;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// Brings the small picture of each result of Pixabay to its card: a few at a
/// time, read at card size (<see cref="Width"/>, as WPF's converter does), and
/// stopped when the window closes. A picture that cannot be read leaves the
/// card dark, as in WPF. WPF still reads them with its converter; this is for
/// the screens that cannot read a picture from an address by themselves.
/// </summary>
public sealed class PixabayThumbnails
{
    /// <summary>The width the pictures are read at: the card is 232 wide.</summary>
    public const int Width = 320;

    /// <summary>How many are read at the same time.</summary>
    public const int AtOnce = 4;

    private static readonly Lazy<HttpClient> Http = new(() => new HttpClient { Timeout = TimeSpan.FromSeconds(20) });

    private readonly IImageFactory _images;
    private readonly Func<string, CancellationToken, Task<byte[]>> _read;
    private readonly SemaphoreSlim _gate = new(AtOnce);

    /// <param name="read">How the bytes of an address are read; by default, from the internet.</param>
    public PixabayThumbnails(IImageFactory images, Func<string, CancellationToken, Task<byte[]>>? read = null)
    {
        _images = images;
        _read = read ?? ((url, cancel) => Http.Value.GetByteArrayAsync(url, cancel));
    }

    /// <summary>Reads the picture of <paramref name="card"/> and puts it in <see cref="PixabayCardViewModel.Thumbnail"/>.</summary>
    public async Task LoadAsync(PixabayCardViewModel card, CancellationToken cancel)
    {
        if (string.IsNullOrEmpty(card.ThumbnailUrl))
            return;

        try
        {
            await _gate.WaitAsync(cancel);
            try
            {
                // A turn freed by the window closing is not used to start one more.
                cancel.ThrowIfCancellationRequested();
                var bytes = await _read(card.ThumbnailUrl, cancel);
                card.Thumbnail = _images.FromBytes(bytes, Width);
            }
            finally
            {
                _gate.Release();
            }
        }
        catch (OperationCanceledException)
        {
            // The window was closed.
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo leer la miniatura {Url}", card.ThumbnailUrl);
        }
    }
}
