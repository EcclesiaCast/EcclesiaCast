using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Serilog;

namespace EcclesiaCast.App.Services;

/// <summary>
/// Pictures from the internet (Pixabay and YouTube thumbnails), downloaded to
/// memory. Handing the address to WPF made it write a temporary file, and on a
/// full disk that error closed the program: nothing could catch it.
/// </summary>
public static class WebPictures
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 8 << 20 };
    private static readonly Dictionary<string, WeakReference<BitmapImage>> Cache = [];

    public static bool IsWeb(string? path) => path?.StartsWith("http", StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>The picture if it has arrived already, else null.</summary>
    public static BitmapImage? Get(string url)
    {
        lock (Cache)
            return Cache.TryGetValue(url, out var weak) && weak.TryGetTarget(out var image) ? image : null;
    }

    /// <summary>Downloads and decodes the picture; null (never an error) when that can not be done.</summary>
    public static async Task<BitmapImage?> LoadAsync(string url)
    {
        if (Get(url) is { } ready)
            return ready;

        try
        {
            var bytes = await Http.GetByteArrayAsync(url).ConfigureAwait(false);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.StreamSource = new MemoryStream(bytes);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();
            lock (Cache)
                Cache[url] = new WeakReference<BitmapImage>(bitmap);
            return bitmap;
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo bajar la miniatura {Url}", url);
            return null;
        }
    }

    // ── Para usar desde XAML: <Image services:WebPictures.Url="{Binding …}"/> ──

    public static readonly DependencyProperty UrlProperty = DependencyProperty.RegisterAttached(
        "Url", typeof(string), typeof(WebPictures), new PropertyMetadata(null, OnUrlChanged));

    public static string? GetUrl(DependencyObject target) => (string?)target.GetValue(UrlProperty);

    public static void SetUrl(DependencyObject target, string? value) => target.SetValue(UrlProperty, value);

    private static async void OnUrlChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        if (target is not Image image)
            return;

        image.Source = null;
        if (e.NewValue is not string url || !IsWeb(url))
            return;

        var picture = await LoadAsync(url);

        // The list may have given this image to another result meanwhile.
        if (GetUrl(image) == url)
            image.Source = picture;
    }
}
