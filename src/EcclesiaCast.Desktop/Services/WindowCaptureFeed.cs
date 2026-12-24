using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The captured window, as a picture that keeps changing: the twin of
/// <see cref="WebLiveFeed"/>. The output, LIVE, PREVIEW and the Multivista
/// draw the same two bitmaps, the whole one and one of half its size. New
/// bitmaps only appear when the window changes size.
/// </summary>
public static class WindowCaptureFeed
{
    private static WriteableBitmap? _full;
    private static WriteableBitmap? _half;

    /// <summary>The window's picture, or null while nothing is being captured. On the UI thread.</summary>
    public static IImage? Source => _full;

    /// <summary>The picture for a view <paramref name="pixels"/> wide on the screen.</summary>
    public static IImage? SourceFor(double pixels) =>
        _half is { } half && pixels <= half.PixelSize.Width ? half : _full;

    /// <summary>The picture is another one (started, stopped, resized).</summary>
    public static event EventHandler? SourceChanged;

    /// <summary>The window was drawn again over the same bitmaps.</summary>
    public static event EventHandler? FrameWritten;

    /// <summary>On the UI thread.</summary>
    internal static void Publish(WriteableBitmap? full, WriteableBitmap? half)
    {
        if (ReferenceEquals(_full, full) && ReferenceEquals(_half, half))
        {
            if (full is not null)
                FrameWritten?.Invoke(null, EventArgs.Empty);
            return;
        }

        (_full, _half) = (full, half);
        SourceChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>A still copy at half size, for the operator's views on a slow computer.</summary>
    public static IImage? Snapshot()
    {
        if (_half is not { } half)
            return null;

        var copy = NewBitmap(half.PixelSize);
        using var from = half.Lock();
        using var to = copy.Lock();
        WebLiveFeed.CopyRows(from.Address, from.RowBytes, to.Address, to.RowBytes, half.PixelSize.Width * 4, half.PixelSize.Height);
        return copy;
    }

    /// <summary>A window's corners may be see-through, and what comes is premultiplied.</summary>
    internal static WriteableBitmap NewBitmap(PixelSize size) =>
        new(size, new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
}

/// <summary>
/// Writes the pictures of the system's window capture into
/// <see cref="WindowCaptureFeed"/>. Everything else is the capture's own.
/// </summary>
internal sealed class WindowCaptureWriter
{
    private readonly IWindowFrames _capture;
    private readonly object _gate = new();
    private WriteableBitmap? _full;
    private WriteableBitmap? _half;
    private int _generation;

    public WindowCaptureWriter(IWindowFrames capture)
    {
        _capture = capture;
        capture.FrameReady += OnFrame;
        capture.PictureGone += Clear;
    }

    private void Clear()
    {
        lock (_gate)
        {
            _generation++;
            _full = null;
            _half = null;
        }

        WindowCaptureFeed.Publish(null, null);
    }

    private void OnFrame(WebFrame frame)
    {
        int generation;
        WriteableBitmap full, half;
        lock (_gate)
        {
            generation = _generation;
            full = _full = Write(_full, frame.Full);
            half = _half = Write(_half, frame.Half);
        }

        Dispatcher.UIThread.Post(
            () =>
            {
                if (generation == Volatile.Read(ref _generation))
                    WindowCaptureFeed.Publish(full, half);
                // Only now another one may come: a busy program skips pictures instead of piling them up.
                _capture.FrameShown();
            },
            DispatcherPriority.Render);
    }

    private static WriteableBitmap Write(WriteableBitmap? bitmap, WebPixels pixels)
    {
        var size = new PixelSize(pixels.Width, pixels.Height);
        if (bitmap?.PixelSize != size)
            bitmap = WindowCaptureFeed.NewBitmap(size);
        using var target = bitmap.Lock();
        WebLiveFeed.CopyRows(pixels.Data, pixels.Stride, target.Address, target.RowBytes, pixels.Width * 4, pixels.Height);
        return bitmap;
    }
}
