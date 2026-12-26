using EcclesiaCast.Core.Localization;
using System.Diagnostics;
using System.Runtime.InteropServices;
using EcclesiaCast.Presentation.Platform;
using Serilog;
using Windows.Graphics;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.UI.Composition;

namespace EcclesiaCast.Desktop.Windows.Web;

/// <summary>
/// Takes the pictures of a visual that is in no window, as the WPF control
/// (<c>WebView2CompositionControl</c>) does inside: Windows.Graphics.Capture on
/// the visual the browser draws into. Here they are copied to memory, because
/// Avalonia draws bitmaps.
///
/// The last picture is always kept on the video card: while the one before is
/// still on its way to the screen nothing is read, and when it gets there the
/// last one goes. So pictures are skipped on a slow computer but the one a
/// page stops at never is.
/// </summary>
internal sealed class PageCapture : IDisposable
{
    private const DirectXPixelFormat PixelFormat = DirectXPixelFormat.B8G8R8A8UIntNormalized;
    private const int Buffers = 3;
    private static readonly TimeSpan WatchEvery = TimeSpan.FromSeconds(2);

    private readonly Func<WebFrame, bool> _onFrame;
    private readonly Action _onLost;
    private readonly bool _followSize;
    private readonly Func<TimeSpan>? _every;
    private int _width;
    private int _height;
    private long _deliveredAt;
    private Timer? _later;
    private readonly object _gate = new();

    private readonly Direct3D _card;
    private readonly Direct3D11CaptureFramePool? _pool;
    private readonly GraphicsCaptureSession? _session;
    private readonly Timer? _watch;
    private nint _last;
    private nint _lastView;
    private nint _full;
    private nint _half;

    private bool _waiting;
    private bool _busy;
    private bool _closed;
    private bool _lost;

    /// <param name="visual">What the browser draws into.</param>
    /// <param name="width">In pixels.</param>
    /// <param name="height">In pixels.</param>
    /// <param name="onFrame">Takes a picture. False when nobody wanted it: it is kept until <see cref="Shown"/>.</param>
    /// <param name="onLost">The pictures ended by themselves.</param>
    public PageCapture(Visual visual, int width, int height, Func<WebFrame, bool> onFrame, Action onLost)
        : this(GraphicsCaptureItem.CreateFromVisual(visual), width, height, onFrame, onLost, cursor: false)
    {
    }

    /// <summary>The same of anything Windows can capture: another program's window.</summary>
    /// <param name="cursor">Draw the mouse pointer (Windows 10 2004; before that it is always drawn).</param>
    /// <param name="followSize">What is captured may change size: the pictures follow it.</param>
    /// <param name="every">The least time between two pictures; the last one is never lost.</param>
    public PageCapture(
        GraphicsCaptureItem item, int width, int height, Func<WebFrame, bool> onFrame, Action onLost,
        bool cursor, bool followSize = false, Func<TimeSpan>? every = null)
    {
        _onFrame = onFrame;
        _onLost = onLost;
        _followSize = followSize;
        _every = every;

        _card = new Direct3D();
        try
        {
            CreateTextures(width, height);

            _pool = Direct3D11CaptureFramePool.CreateFreeThreaded(
                _card.Device, PixelFormat, Buffers, new SizeInt32 { Width = _width, Height = _height });
            _pool.FrameArrived += OnFrameArrived;
            _session = _pool.CreateCaptureSession(item);
            if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041))
                _session.IsCursorCaptureEnabled = cursor;
            _session.StartCapture();
            _watch = new Timer(_ => LookAtCard(), null, WatchEvery, WatchEvery);
        }
        catch
        {
            // It is tried again every two seconds: nothing may be left behind.
            Dispose();
            throw;
        }
    }

    /// <summary>
    /// A card that went away may simply stop giving pictures, and that looks
    /// just like a page that does not move: it has to be asked.
    /// </summary>
    private void LookAtCard()
    {
        lock (_gate)
        {
            if (_closed || !_card.IsGone)
                return;
        }

        Lose(new InvalidOperationException(Say.T("La placa de video se reinició")));
    }

    private void OnFrameArrived(Direct3D11CaptureFramePool pool, object args)
    {
        try
        {
            lock (_gate)
            {
                if (_closed)
                    return;

                using var frame = pool.TryGetNextFrame();
                if (frame is null)
                    return;

                // It changed size: everything is made again for the new one.
                // This picture was drawn for the old one, so it goes.
                if (_followSize && (Side(frame.ContentSize.Width) != _width || Side(frame.ContentSize.Height) != _height))
                {
                    ReleaseTextures();
                    _waiting = false;
                    CreateTextures(frame.ContentSize.Width, frame.ContentSize.Height);
                    pool.Recreate(_card.Device, PixelFormat, Buffers, new SizeInt32 { Width = _width, Height = _height });
                    return;
                }

                var texture = Direct3D.TextureOf(frame.Surface);
                _card.Copy(_last, 0, texture, 0);
                Marshal.Release(texture);
                _waiting = true;
            }

            Deliver();
        }
        catch (Exception ex)
        {
            Lose(ex);
        }
    }

    /// <summary>The picture before is on its way to the screen: the last one goes, if there is a newer one.</summary>
    public void Shown()
    {
        lock (_gate)
        {
            _busy = false;
            if (!_waiting || _closed)
                return;
        }

        // Never on the caller's thread: it is the one that draws the windows.
        ThreadPool.QueueUserWorkItem(_ => DeliverOrLose());
    }

    private void DeliverOrLose()
    {
        try
        {
            Deliver();
        }
        catch (Exception ex)
        {
            Lose(ex);
        }
    }

    /// <summary>Sides of two pixels at least: there is a half of it.</summary>
    private static int Side(int pixels) => Math.Max(2, pixels);

    private void CreateTextures(int width, int height)
    {
        (_width, _height) = _followSize ? (Side(width), Side(height)) : (width, height);
        _last = _card.CreateShrinkable(_width, _height);
        _lastView = _card.CreateView(_last);
        _full = _card.CreateReadable(_width, _height);
        _half = _card.CreateReadable(_width / 2, _height / 2);
    }

    private void ReleaseTextures()
    {
        Direct3D.Release(ref _full);
        Direct3D.Release(ref _half);
        Direct3D.Release(ref _lastView);
        Direct3D.Release(ref _last);
    }

    private void Deliver()
    {
        lock (_gate)
        {
            if (_closed || _busy || !_waiting)
                return;

            // Too soon after the one before: it goes when its time comes.
            if (_every is not null && _every() - Stopwatch.GetElapsedTime(_deliveredAt) is var wait && wait > TimeSpan.Zero)
            {
                _later ??= new Timer(_ => DeliverOrLose(), null, Timeout.Infinite, Timeout.Infinite);
                _later.Change(wait, Timeout.InfiniteTimeSpan);
                return;
            }

            _deliveredAt = Stopwatch.GetTimestamp();
            _busy = true;
            _waiting = false;

            _card.Shrink(_lastView);
            _card.Copy(_full, 0, _last, 0);
            _card.Copy(_half, 0, _last, 1);

            if (!_card.TryMap(_full, out var full, out var fullStride))
                throw new InvalidOperationException(Say.T("La placa de video dejó de responder"));
            try
            {
                if (!_card.TryMap(_half, out var half, out var halfStride))
                    throw new InvalidOperationException(Say.T("La placa de video dejó de responder"));
                try
                {
                    // With nobody there to say it was shown it goes on
                    // waiting, or no other picture would ever be given.
                    if (!_onFrame(new WebFrame(
                            new WebPixels(full, fullStride, _width, _height),
                            new WebPixels(half, halfStride, _width / 2, _height / 2))))
                        (_busy, _waiting) = (false, true);
                }
                finally
                {
                    _card.Unmap(_half);
                }
            }
            finally
            {
                _card.Unmap(_full);
            }
        }
    }

    /// <summary>Said once: whoever made this makes another one.</summary>
    private void Lose(Exception ex)
    {
        lock (_gate)
        {
            if (_closed || _lost)
                return;
            _lost = true;
        }

        Log.Warning(ex, "Se cortó la imagen de la página web o de la ventana");
        _onLost();
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_closed)
                return;
            _closed = true;
        }

        _watch?.Dispose();
        _later?.Dispose();
        if (_pool is not null)
            _pool.FrameArrived -= OnFrameArrived;
        Close(_session);
        Close(_pool);

        ReleaseTextures();
        _card.Dispose();
    }

    private static void Close(IDisposable? part)
    {
        try
        {
            part?.Dispose();
        }
        catch (Exception ex)
        {
            // Closing what Windows already closed can complain: nothing is left to free.
            Log.Debug(ex, "Al cerrar la imagen de la página web");
        }
    }
}
