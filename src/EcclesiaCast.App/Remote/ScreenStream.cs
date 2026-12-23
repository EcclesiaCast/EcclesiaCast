using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.App.Remote;

/// <summary>
/// The pictures of «/salida/pantalla». Nothing is taken unless somebody asks,
/// and however many are asking they share the same one.
/// </summary>
internal sealed class ScreenStream(IRemoteHost host)
{
    private const int JpegQuality = 80;

    private readonly SemaphoreSlim _gate = new(1, 1);

    private ScreenImage _image = new(0, []);
    private byte[] _pixels = [];
    private int _width;
    private long _takenAt;
    private long _changedAt;
    private TimeSpan _interval;

    /// <summary>The current picture (empty with the output off) and how long to wait before asking again.</summary>
    public async Task<(ScreenImage Image, TimeSpan Wait)> GetAsync(CancellationToken cancellation)
    {
        await _gate.WaitAsync(cancellation);
        try
        {
            if (_takenAt == 0 || Stopwatch.GetElapsedTime(_takenAt) >= _interval)
                await TakeAsync(cancellation);

            return (_image, _interval);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task TakeAsync(CancellationToken cancellation)
    {
        var low = PerformanceMode.IsLow;
        var cost = TimeSpan.Zero;

        BitmapSource? Capture()
        {
            var watch = Stopwatch.StartNew();
            var picture = host.CaptureScreen(ScreenPacing.LongSide(low));
            cost = watch.Elapsed;
            return picture;
        }

        // Background priority: what the program is drawing goes first.
        var frame = Application.Current?.Dispatcher is { } dispatcher
            ? await dispatcher.InvokeAsync(Capture, DispatcherPriority.Background, cancellation)
            : Capture();

        // The picture is frozen: comparing and compressing it happens off the UI thread.
        await Task.Run(() => Keep(frame), cancellation);

        _takenAt = Stopwatch.GetTimestamp();
        _interval = ScreenPacing.Interval(cost, Stopwatch.GetElapsedTime(_changedAt), low);
    }

    private void Keep(BitmapSource? frame)
    {
        byte[] pixels = [];
        if (frame is not null)
        {
            pixels = new byte[frame.PixelWidth * frame.PixelHeight * 4];
            frame.CopyPixels(pixels, frame.PixelWidth * 4, 0);
        }

        var width = frame?.PixelWidth ?? 0;
        if (_image.Version > 0 && width == _width && pixels.AsSpan().SequenceEqual(_pixels))
            return;

        var jpeg = Array.Empty<byte>();
        if (frame is not null)
        {
            var encoder = new JpegBitmapEncoder { QualityLevel = JpegQuality };
            encoder.Frames.Add(BitmapFrame.Create(frame));
            using var memory = new MemoryStream();
            encoder.Save(memory);
            jpeg = memory.ToArray();
        }

        _pixels = pixels;
        _width = width;
        _changedAt = Stopwatch.GetTimestamp();

        // Starts at the clock, so a page left open across a restart of the program sees it as new.
        var version = _image.Version == 0 ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : _image.Version + 1;
        _image = new ScreenImage(version, jpeg);
    }
}

/// <summary>One picture of the screen; no bytes when the output is off.</summary>
internal sealed record ScreenImage(long Version, byte[] Jpeg);
