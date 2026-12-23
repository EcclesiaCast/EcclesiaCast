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
    private readonly int _width;
    private readonly int _height;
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
    {
        _onFrame = onFrame;
        _onLost = onLost;
        _width = width;
        _height = height;

        _card = new Direct3D();
        try
        {
            _last = _card.CreateShrinkable(width, height);
            _lastView = _card.CreateView(_last);
            _full = _card.CreateReadable(width, height);
            _half = _card.CreateReadable(width / 2, height / 2);

            _pool = Direct3D11CaptureFramePool.CreateFreeThreaded(
                _card.Device, PixelFormat, Buffers, new SizeInt32 { Width = width, Height = height });
            _pool.FrameArrived += OnFrameArrived;
            _session = _pool.CreateCaptureSession(GraphicsCaptureItem.CreateFromVisual(visual));
            if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041))
                _session.IsCursorCaptureEnabled = false;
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

        Lose(new InvalidOperationException("La placa de video se reinició"));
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
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                Deliver();
            }
            catch (Exception ex)
            {
                Lose(ex);
            }
        });
    }

    private void Deliver()
    {
        lock (_gate)
        {
            if (_closed || _busy || !_waiting)
                return;

            _busy = true;
            _waiting = false;

            _card.Shrink(_lastView);
            _card.Copy(_full, 0, _last, 0);
            _card.Copy(_half, 0, _last, 1);

            if (!_card.TryMap(_full, out var full, out var fullStride))
                throw new InvalidOperationException("La placa de video dejó de responder");
            try
            {
                if (!_card.TryMap(_half, out var half, out var halfStride))
                    throw new InvalidOperationException("La placa de video dejó de responder");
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

        Log.Warning(ex, "Se cortó la imagen de la página web");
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
        if (_pool is not null)
            _pool.FrameArrived -= OnFrameArrived;
        Close(_session);
        Close(_pool);

        Direct3D.Release(ref _full);
        Direct3D.Release(ref _half);
        Direct3D.Release(ref _lastView);
        Direct3D.Release(ref _last);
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
