using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The page of the web panel, as a picture that keeps changing (the Avalonia
/// side of the WPF <c>App/Services/WebLiveFeed</c>). The browser's pictures
/// are written over the same two bitmaps, the whole one and one of half its
/// size, and everything that shows the page (the panel, the output, LIVE,
/// PREVIEW, the Multivista) draws one of them: no view makes a copy.
///
/// It also carries the mouse arrow over the page, for the screen.
/// </summary>
public static class WebLiveFeed
{
    /// <summary>One browser and the bitmaps its pictures go to.</summary>
    private sealed class Feed(IWebBrowser browser)
    {
        public IWebBrowser Browser { get; } = browser;
        public WriteableBitmap? Full { get; private set; }
        public WriteableBitmap? Half { get; private set; }
        public bool Started { get; set; }

        /// <summary>On the browser's thread: the pixels are only good now. A bitmap locks itself while it is drawn.</summary>
        public void OnFrame(WebFrame frame)
        {
            Full = Write(Full, frame.Full);
            Half = Write(Half, frame.Half);
            Dispatcher.UIThread.Post(() => Written(this), DispatcherPriority.Render);
        }

        private static WriteableBitmap Write(WriteableBitmap? bitmap, WebPixels pixels)
        {
            var size = new PixelSize(pixels.Width, pixels.Height);
            if (bitmap?.PixelSize != size)
                bitmap = NewBitmap(size);
            using var target = bitmap.Lock();
            CopyRows(pixels.Data, pixels.Stride, target.Address, target.RowBytes, pixels.Width * 4, pixels.Height);
            return bitmap;
        }
    }

    private static Feed? _feed;

    /// <summary>The last picture of a browser that went away by itself, until another one has a page.</summary>
    private static Feed? _held;

    private static Feed? Shown => _feed is { Started: true } ? _feed : _held;

    /// <summary>The page at its own size, or null while there is no page. On the UI thread, as everything here.</summary>
    public static IImage? Source => Shown?.Full;

    /// <summary>The page at half its size, for the small views: drawing it costs a quarter.</summary>
    public static IImage? SmallSource => Shown?.Half;

    /// <summary>The picture for a view <paramref name="pixels"/> wide on the screen.</summary>
    public static IImage? SourceFor(double pixels) =>
        Shown is { Half: { } half } && pixels <= half.PixelSize.Width ? half : Source;

    /// <summary>There is a page where there was none, or none where there was one.</summary>
    public static event EventHandler? SourceChanged;

    /// <summary>The page was drawn again over the same bitmaps: Avalonia does not notice by itself.</summary>
    public static event EventHandler? FrameWritten;

    public static void Attach(IWebBrowser browser)
    {
        if (_feed is not null)
            Detach();
        var feed = new Feed(browser);
        _feed = feed;
        browser.FrameReady += feed.OnFrame;
        browser.PageChanged += OnPageChanged;
    }

    public static void Detach()
    {
        var shown = Shown is not null;
        Unhook();
        _held = null;
        if (shown)
            SourceChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>
    /// The browser went away by itself. What it was showing stays, still, so
    /// the screen does not go black under the congregation: it is the
    /// operator who takes it off, or the page when it is back.
    /// </summary>
    public static void Hold()
    {
        _held = Shown;
        Unhook();
    }

    private static void Unhook()
    {
        if (_feed is not { } feed)
            return;

        feed.Browser.FrameReady -= feed.OnFrame;
        feed.Browser.PageChanged -= OnPageChanged;
        _feed = null;
        SetPointer(null);
    }

    /// <summary>A new browser starts blank: that is not to be seen in the place of the page that is held.</summary>
    private static bool IsBlankOverHeld(Feed feed) => _held is not null && feed.Browser.Address is null;

    /// <summary>It has a page: the picture of it may have come already.</summary>
    private static void OnPageChanged(object? sender, EventArgs e)
    {
        if (_held is not null && _feed is { Started: false, Full: not null } feed && !IsBlankOverHeld(feed))
            Written(feed);
    }

    private static void Written(Feed feed)
    {
        if (!ReferenceEquals(feed, _feed))
            return;

        if (!feed.Started && !IsBlankOverHeld(feed))
        {
            feed.Started = true;
            _held = null;
            SourceChanged?.Invoke(null, EventArgs.Empty);
        }

        FrameWritten?.Invoke(null, EventArgs.Empty);
        // Only now the browser gives another: when this thread is busy the
        // page skips pictures instead of piling them up.
        feed.Browser.FrameShown();
    }

    /// <summary>
    /// A still copy of the page right now, at half its size, for the
    /// operator's views on a slow computer.
    /// </summary>
    public static IImage? Snapshot()
    {
        if (_feed is not { Started: true, Half: { } half })
            return null;

        var copy = NewBitmap(half.PixelSize);
        using var from = half.Lock();
        using var to = copy.Lock();
        CopyRows(from.Address, from.RowBytes, to.Address, to.RowBytes, half.PixelSize.Width * 4, half.PixelSize.Height);
        return copy;
    }

    private static WriteableBitmap NewBitmap(PixelSize size) =>
        new(size, new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);

    internal static unsafe void CopyRows(nint from, int fromStride, nint to, int toStride, int rowBytes, int rows)
    {
        if (fromStride == rowBytes && toStride == rowBytes)
        {
            Buffer.MemoryCopy((void*)from, (void*)to, (long)rowBytes * rows, (long)rowBytes * rows);
            return;
        }

        for (var y = 0; y < rows; y++)
            Buffer.MemoryCopy((byte*)from + (long)y * fromStride, (byte*)to + (long)y * toStride, rowBytes, rowBytes);
    }

    // ── El puntero del mouse ─────────────────────────────────────

    private static bool _showPointer = true;
    private static Point? _pointer;

    /// <summary>The «Mostrar el puntero» box: draw the arrow on the screen.</summary>
    public static bool ShowPointer
    {
        get => _showPointer;
        set
        {
            if (_showPointer == value)
                return;

            _showPointer = value;
            PointerChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Where the mouse is over the page, as a fraction of its width and height
    /// (0 to 1), or null when it is not over it or the box is off.
    /// </summary>
    public static Point? Pointer => _showPointer ? _pointer : null;

    public static void SetPointer(Point? fraction)
    {
        if (fraction is { } p)
            fraction = new Point(Math.Clamp(p.X, 0, 1), Math.Clamp(p.Y, 0, 1));

        if (_pointer == fraction)
            return;

        _pointer = fraction;
        if (_showPointer)
            PointerChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>The arrow moved, appeared, went, or the box was changed.</summary>
    public static event EventHandler? PointerChanged;
}
