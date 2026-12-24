using System.Runtime.InteropServices.WindowsRuntime;
using Avalonia.Threading;
using EcclesiaCast.Core.Capture;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Windows.Web;
using EcclesiaCast.Platform.Windows;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using Serilog;
using Windows.Graphics.Capture;
using Windows.Storage;
using Windows.Storage.FileProperties;

namespace EcclesiaCast.Desktop.Windows;

/// <summary>
/// Windows.Graphics.Capture on one window, as the WPF <c>WindowCapture</c>
/// does, giving the pictures as pixels (<see cref="PageCapture"/>, the same
/// that takes them of a web page). The yellow border Windows draws around a
/// captured window stays, as there: it only shows on the operator's screen.
///
/// Everything here but the pictures happens on the UI thread.
/// </summary>
internal sealed class WindowsWindowCapture : IWindowFrames
{
    private const int FullRate = 30;
    private const int LowRate = 12;

    private static readonly TimeSpan TryAgainEvery = TimeSpan.FromSeconds(1);

    private SteadyPictures<PageCapture>? _pictures;
    private DispatcherTimer? _minimizedTimer;
    private nint _hwnd;
    private int _generation;

    public event Action<WebFrame>? FrameReady;

    public event Action? PictureGone;

    public event EventHandler? Ended;

    public event EventHandler? MinimizedChanged;

    public Func<nint> PickerOwner { private get; set; } = () => 0;

    public bool IsSupported
    {
        get
        {
            try
            {
                return GraphicsCaptureSession.IsSupported();
            }
            catch
            {
                return false;
            }
        }
    }

    public bool IsRunning => _pictures is not null;

    public bool IsMinimized { get; private set; }

    public IReadOnlyList<RawWindow> ListWindows() =>
        WindowCandidates.Filter(OpenWindows.EnumerateAll(), Environment.ProcessId);

    public bool Start(RawWindow window, bool showCursor, out string? error)
    {
        // The one already being captured keeps going until the new window is
        // known to be capturable: a refusal must not leave the screen black
        // while everything still says that window is live.
        GraphicsCaptureItem item;
        try
        {
            if (!OpenWindows.IsWindow((nint)window.Handle))
            {
                error = Textos.Medios_Ventana_Cerrada;
                return false;
            }

            item = CaptureItems.ForWindow((nint)window.Handle);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo capturar la ventana «{Title}»", window.Title);
            error = Textos.Medios_Ventana_Negada;
            return false;
        }

        Stop();
        return Begin(item, showCursor, (nint)window.Handle, out error);
    }

    public async Task<(string? Title, string? Error)> StartFromPickerAsync(bool showCursor)
    {
        var owner = PickerOwner();
        try
        {
            var picker = new GraphicsCapturePicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker, owner);
            var item = await picker.PickSingleItemAsync();
            if (item is null)
                return (null, null);

            Stop();
            return Begin(item, showCursor, 0, out var error) ? (item.DisplayName, null) : (null, error);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo abrir el selector de ventanas de Windows");
            Stop();
            return (null, Textos.Medios_Ventana_SinSelector);
        }
    }

    private bool Begin(GraphicsCaptureItem item, bool showCursor, nint hwnd, out string? error)
    {
        var generation = _generation;
        try
        {
            _hwnd = hwnd;
            item.Closed += (_, _) => Dispatcher.UIThread.Post(() => End(generation));
            // Only the window closing ends it: a video card that is reset does not.
            _pictures = new SteadyPictures<PageCapture>(
                onLost => Take(item, showCursor, onLost),
                again => Dispatcher.UIThread.Post(() => _ = again()),
                () => Task.Delay(TryAgainEvery));
            _pictures.Start();

            if (hwnd != 0)
            {
                _minimizedTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
                _minimizedTimer.Tick += (_, _) => CheckMinimized();
                _minimizedTimer.Start();
            }

            Log.Information("Captura de ventana iniciada: {Name}", item.DisplayName);
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo empezar la captura de ventana");
            Stop();
            error = Textos.Medios_Ventana_Negada;
            return false;
        }
    }

    private PageCapture Take(GraphicsCaptureItem item, bool showCursor, Action onLost)
    {
        var size = item.Size;
        return new PageCapture(
            item, size.Width, size.Height,
            frame =>
            {
                if (FrameReady is not { } ready)
                    return false;
                ready(frame);
                return true;
            },
            onLost,
            showCursor,
            followSize: true,
            every: () => TimeSpan.FromSeconds(1d / (PerformanceMode.IsLow ? LowRate : FullRate)));
    }

    /// <summary>The window was closed under this capture.</summary>
    private void End(int generation)
    {
        if (generation != _generation)
            return;

        Stop();
        Ended?.Invoke(this, EventArgs.Empty);
    }

    public void Stop()
    {
        _generation++;
        _minimizedTimer?.Stop();
        _minimizedTimer = null;
        var had = _pictures;
        _pictures = null;
        had?.Dispose();
        _hwnd = 0;
        IsMinimized = false;
        if (had is not null)
            PictureGone?.Invoke();
    }

    public void FrameShown() => _pictures?.Current?.Shown();

    private void CheckMinimized()
    {
        var minimized = _hwnd != 0 && OpenWindows.IsIconic(_hwnd);
        if (minimized == IsMinimized)
            return;

        IsMinimized = minimized;
        MinimizedChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task<byte[]?> IconOfAsync(int processId)
    {
        if (OpenWindows.ProcessImagePath(processId) is not { } path)
            return null;

        try
        {
            var file = await StorageFile.GetFileFromPathAsync(path);
            using var picture = await file.GetThumbnailAsync(ThumbnailMode.SingleItem, 32);
            if (picture is null)
                return null;

            using var bytes = new MemoryStream();
            await picture.AsStreamForRead().CopyToAsync(bytes);
            return bytes.ToArray();
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "Sin ícono para {Path}", path);
            return null;
        }
    }
}
