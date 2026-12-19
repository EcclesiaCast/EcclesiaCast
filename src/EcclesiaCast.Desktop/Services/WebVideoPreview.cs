using System.Runtime.InteropServices;
using System.Text;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using EcclesiaCast.Presentation.Platform;
using LibVLCSharp.Shared;
using Serilog;
using MediaPlayer = LibVLCSharp.Shared.MediaPlayer;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// A few seconds of a video from the internet, played without sound while the
/// pointer rests on a result (Pixabay), as <c>WebVideoPreview</c> of WPF.
/// LibVLC reads it as it arrives and keeps it in memory: nothing is written to
/// the disk and the file is never fetched whole. Starting and stopping never
/// wait on the window: with a slow connection the thumbnail simply stays until
/// the first picture arrives.
/// </summary>
public sealed class WebVideoPreview
{
    /// <summary>A sweep of the pointer over the results must not start a video on each one.</summary>
    private static readonly TimeSpan HoverDelay = TimeSpan.FromMilliseconds(350);

    /// <summary>With no picture by then, the connection is too slow for a preview: it stops trying.</summary>
    private static readonly TimeSpan GiveUpAfter = TimeSpan.FromSeconds(12);

    private Session? _current;
    private int _request;

    /// <summary>
    /// Plays <paramref name="url"/>, handing each picture to <paramref name="show"/>
    /// (on the window's thread), until <see cref="Stop"/>. Null when it stops.
    /// </summary>
    public async void Start(string url, Action<Bitmap?> show)
    {
        Stop();
        var request = ++_request;
        await Task.Delay(HoverDelay);
        if (request != _request || PlatformServices.Video?.Instance is not { } engine)
            return;

        try
        {
            _current = new Session(engine, url, show);
            var session = _current;
            await Task.Delay(GiveUpAfter);
            if (_current == session && !session.HasPicture)
            {
                Log.Debug("La vista previa de {Url} no llegó a tiempo", url);
                Stop();
            }
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo mostrar la vista previa de {Url}", url);
            Stop();
        }
    }

    /// <summary>Back to the thumbnail. Returns at once; the player closes in the background.</summary>
    public void Stop()
    {
        _request++;
        var session = _current;
        _current = null;
        session?.Close();
    }

    /// <summary>One video playing; its delegates and buffer live until VLC has let go of them.</summary>
    private sealed class Session
    {
        private const int Alignment = 64;

        /// <summary>The widest or tallest video it takes (4K): Pixabay's previews are far smaller.</summary>
        private const int MaxSide = 4096;

        private readonly object _sync = new();
        private readonly Action<Bitmap?> _show;
        private readonly MediaPlayer _player;
        private readonly Media _media;

        // Kept as fields: the native side calls them until Stop() returns.
        private readonly MediaPlayer.LibVLCVideoFormatCb _formatCb;
        private readonly MediaPlayer.LibVLCVideoCleanupCb _cleanupCb;
        private readonly MediaPlayer.LibVLCVideoLockCb _lockCb;
        private readonly MediaPlayer.LibVLCVideoDisplayCb _displayCb;

        private IntPtr _rawBuffer, _buffer;
        private int _bufferSize, _width, _height, _stride;
        private byte[]? _frame;
        private int _framePending;
        private bool _closed;

        // Avalonia does not tell an Image that the pixels of its bitmap
        // changed: two take turns, so each frame is a new picture to show.
        private readonly WriteableBitmap?[] _bitmaps = new WriteableBitmap?[2];
        private int _next;

        public bool HasPicture { get; private set; }

        public Session(LibVLC engine, string url, Action<Bitmap?> show)
        {
            _show = show;
            _formatCb = OnFormat;
            _cleanupCb = OnCleanup;
            _lockCb = OnLock;
            _displayCb = OnDisplay;

            _media = new Media(engine, new Uri(url));
            _media.AddOption(":no-audio");
            _media.AddOption(":no-spu");
            _media.AddOption(":network-caching=1500");
            // Round and round while the pointer stays: they are short loops anyway.
            _media.AddOption(":input-repeat=65535");

            _player = new MediaPlayer(engine) { Mute = true };
            _player.SetVideoFormatCallbacks(_formatCb, _cleanupCb);
            _player.SetVideoCallbacks(_lockCb, null, _displayCb);
            _player.Play(_media);
        }

        public void Close()
        {
            lock (_sync)
                _closed = true;
            _show(null);

            // Their pixels are outside .NET's memory, which would not hurry to
            // take them back: a sweep over many videos would pile them up. What
            // is still being drawn keeps its own hold on them.
            foreach (var bitmap in _bitmaps)
                bitmap?.Dispose();

            // Stop() waits for VLC to let go of the connection; on a slow one
            // that takes a while, so never on the window's thread.
            _ = Task.Run(() =>
            {
                try
                {
                    _player.Stop();
                    _player.Dispose();
                    _media.Dispose();
                }
                catch (Exception ex)
                {
                    Log.Debug(ex, "Al cerrar la vista previa");
                }
                finally
                {
                    lock (_sync)
                    {
                        if (_rawBuffer != IntPtr.Zero)
                            Marshal.FreeHGlobal(_rawBuffer);
                        _rawBuffer = _buffer = IntPtr.Zero;
                        _bufferSize = 0;
                    }

                    GC.KeepAlive(_formatCb);
                    GC.KeepAlive(_cleanupCb);
                    GC.KeepAlive(_lockCb);
                    GC.KeepAlive(_displayCb);
                }
            });
        }

        private uint OnFormat(ref IntPtr opaque, IntPtr chroma, ref uint width, ref uint height,
            ref uint pitches, ref uint lines)
        {
            // The sizes come from a file of the internet: an absurd one would
            // overflow the arithmetic of the buffer. Refusing keeps the thumbnail.
            if (width is 0 or > MaxSide || height is 0 or > MaxSide)
                return 0;

            var w = (int)width;
            var h = (int)height;
            var stride = (w * 4 + Alignment - 1) & ~(Alignment - 1);
            var needed = stride * h;
            Marshal.Copy(Encoding.ASCII.GetBytes("RV32"), 0, chroma, 4);
            pitches = (uint)stride;
            lines = (uint)h;

            lock (_sync)
            {
                if (needed > _bufferSize)
                {
                    if (_rawBuffer != IntPtr.Zero)
                        Marshal.FreeHGlobal(_rawBuffer);
                    _rawBuffer = Marshal.AllocHGlobal(needed + Alignment);
                    _buffer = (IntPtr)(((long)_rawBuffer + Alignment - 1) & ~((long)Alignment - 1));
                    _bufferSize = needed;
                }

                (_width, _height, _stride) = (w, h, stride);
                _frame = null;
            }

            return 1;
        }

        private void OnCleanup(ref IntPtr opaque)
        {
        }

        private IntPtr OnLock(IntPtr opaque, IntPtr planes)
        {
            Marshal.WriteIntPtr(planes, _buffer);
            return IntPtr.Zero;
        }

        private void OnDisplay(IntPtr opaque, IntPtr picture)
        {
            lock (_sync)
            {
                if (_closed || _buffer == IntPtr.Zero || _width <= 0 || _height <= 0)
                    return;
                var size = _stride * _height;
                if (_frame?.Length != size)
                    _frame = new byte[size];
                Marshal.Copy(_buffer, _frame, 0, size);
            }

            // One picture waiting for the window at a time: if it is busy, the next one replaces it.
            if (Interlocked.Exchange(ref _framePending, 1) == 0)
                Dispatcher.UIThread.Post(Present, DispatcherPriority.Render);
        }

        private void Present()
        {
            Interlocked.Exchange(ref _framePending, 0);
            WriteableBitmap bitmap;
            lock (_sync)
            {
                if (_closed || _frame is null)
                    return;

                var size = new PixelSize(_width, _height);
                if (_bitmaps[_next]?.PixelSize != size)
                {
                    _bitmaps[_next]?.Dispose();
                    _bitmaps[_next] = new WriteableBitmap(
                        size, new Vector(96, 96), PixelFormats.Bgra8888, AlphaFormat.Opaque);
                }

                bitmap = _bitmaps[_next]!;
                _next = 1 - _next;
                using var target = bitmap.Lock();
                var rowBytes = Math.Min(_stride, target.RowBytes);
                for (var y = 0; y < _height; y++)
                    Marshal.Copy(_frame, y * _stride, target.Address + y * target.RowBytes, rowBytes);
            }

            HasPicture = true;
            _show(bitmap);
        }
    }
}
