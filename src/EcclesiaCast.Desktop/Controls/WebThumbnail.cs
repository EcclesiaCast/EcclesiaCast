using System.Net.Http;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Serilog;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// A small picture read from an address (the thumbnail of a YouTube result
/// in Música): Avalonia's <see cref="Image"/> does not read one by itself, as
/// WPF's does. It is read when the address arrives, at the width of the
/// control; one that cannot be read leaves the place empty, as in WPF.
/// </summary>
public sealed class WebThumbnail : Image
{
    public static readonly StyledProperty<string?> UrlProperty =
        AvaloniaProperty.Register<WebThumbnail, string?>(nameof(Url));

    private static readonly Lazy<HttpClient> Http = new(() => new HttpClient { Timeout = TimeSpan.FromSeconds(20) });

    /// <summary>How the bytes of an address are read; a test puts its own, to never go to the internet.</summary>
    public static Func<string, CancellationToken, Task<byte[]>> Read { get; set; } =
        (url, cancel) => Http.Value.GetByteArrayAsync(url, cancel);

    private CancellationTokenSource? _loading;

    protected override Type StyleKeyOverride => typeof(Image);

    public string? Url
    {
        get => GetValue(UrlProperty);
        set => SetValue(UrlProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == UrlProperty)
            _ = LoadAsync(Url);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _loading?.Cancel();
    }

    private async Task LoadAsync(string? url)
    {
        _loading?.Cancel();
        Source = null;
        if (string.IsNullOrEmpty(url))
            return;

        var loading = new CancellationTokenSource();
        _loading = loading;
        try
        {
            var bytes = await Read(url, loading.Token);
            if (loading.IsCancellationRequested)
                return;
            using var stream = new MemoryStream(bytes);
            var width = (int)Math.Max(64, Math.Ceiling((double.IsNaN(Width) ? 64 : Width) * 2));
            Source = Bitmap.DecodeToWidth(stream, width);
        }
        catch (OperationCanceledException)
        {
            // Otra dirección o la fila se fue.
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo leer la miniatura {Url}", url);
        }
    }
}
