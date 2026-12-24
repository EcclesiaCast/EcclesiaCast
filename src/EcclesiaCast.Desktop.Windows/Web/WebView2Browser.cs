using System.Drawing;
using System.Runtime.InteropServices;
using EcclesiaCast.Presentation.Platform;
using Microsoft.Web.WebView2.Core;
using Serilog;
using Windows.System;
using Windows.UI.Composition;
using WinRT;

namespace EcclesiaCast.Desktop.Windows.Web;

/// <summary>
/// WebView2 without a window («visual hosting»): it draws into a composition
/// visual that is in no window, <see cref="PageCapture"/> takes its pictures,
/// and the mouse is sent to it by hand. The keyboard does go through Windows:
/// the browser takes the focus of the operator's window, so accents and input
/// methods work as in any browser.
/// </summary>
public sealed class WebView2Browser : IWebBrowser
{
    private static object? s_dispatcherQueue;

    private readonly CoreWebView2CompositionController _controller;
    private readonly CoreWebView2 _core;
    private readonly SynchronizationContext _ui;
    private readonly Compositor _compositor;
    private readonly ContainerVisual _root;
    private readonly ContainerVisual _page;
    private readonly nint _window;
    private readonly int _width;
    private readonly int _height;
    private PageCapture? _capture;
    private long _capturedAt;
    private bool _disposed;

    internal static async Task<WebView2Browser> CreateAsync(CoreWebView2Environment environment, nint window, int width, int height)
    {
        EnsureDispatcherQueue();
        var controller = await environment.CreateCoreWebView2CompositionControllerAsync(window);
        try
        {
            return new WebView2Browser(controller, window, width, height);
        }
        catch
        {
            controller.Close();
            throw;
        }
    }

    private WebView2Browser(CoreWebView2CompositionController controller, nint window, int width, int height)
    {
        _controller = controller;
        _core = controller.CoreWebView2;
        _window = window;
        _width = width;
        _height = height;
        _ui = SynchronizationContext.Current
              ?? throw new InvalidOperationException("El navegador se crea en el hilo de la ventana");

        // One pixel of the page is one pixel of the picture, whatever the
        // scale of the operator's screen.
        controller.ShouldDetectMonitorScaleChanges = false;
        controller.BoundsMode = CoreWebView2BoundsMode.UseRawPixels;
        controller.RasterizationScale = 1;
        controller.Bounds = new Rectangle(0, 0, width, height);
        controller.DefaultBackgroundColor = Color.White;

        _compositor = new Compositor();
        _root = _compositor.CreateContainerVisual();
        _page = _compositor.CreateContainerVisual();
        _root.Size = _page.Size = new System.Numerics.Vector2(width, height);
        _root.Children.InsertAtTop(_page);
        controller.RootVisualTarget = Marshal.GetObjectForIUnknown(((IWinRTObject)_page).NativeObject.ThisPtr);
        controller.IsVisible = true;
        try
        {
            StartCapture();
        }
        catch
        {
            _page.Dispose();
            _root.Dispose();
            _compositor.Dispose();
            throw;
        }

        // A page that opens another window (a link «target=_blank», a sign-in
        // popup) opens it here: there is only this one panel (as WPF, which
        // does not look at what kind of address it is).
        _core.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            if (WebLinks.MayOpen(e.Uri, WhoAsks(e)))
                Navigate(e.Uri);
        };
        _core.ContextMenuRequested += OnContextMenuRequested;
        _core.SourceChanged += (_, _) => PageChanged?.Invoke(this, EventArgs.Empty);
        _core.DocumentTitleChanged += (_, _) => PageChanged?.Invoke(this, EventArgs.Empty);
        _core.HistoryChanged += (_, _) => PageChanged?.Invoke(this, EventArgs.Empty);
        _core.NavigationCompleted += (_, _) => PageChanged?.Invoke(this, EventArgs.Empty);
        _core.ProcessFailed += OnProcessFailed;
        controller.ZoomFactorChanged += (_, _) => ZoomChanged?.Invoke(this, EventArgs.Empty);
        controller.CursorChanged += (_, _) => CursorChanged?.Invoke(this, EventArgs.Empty);
        controller.GotFocus += (_, _) => SetFocus(true);
        controller.LostFocus += (_, _) => SetFocus(false);
        controller.AcceleratorKeyPressed += OnAcceleratorKeyPressed;
        // Tab after the last link of the page: back to the window.
        controller.MoveFocusRequested += (_, e) =>
        {
            e.Handled = true;
            ReleaseFocus();
        };
    }

    /// <summary>
    /// The page or frame that opens a window. A computer that does not update
    /// its WebView2 may have one that cannot say it: then nobody, and a link
    /// to the internet opens all the same.
    /// </summary>
    private static string? WhoAsks(CoreWebView2NewWindowRequestedEventArgs e)
    {
        try
        {
            return e.OriginalSourceFrameInfo?.Source;
        }
        catch (Exception ex) when (ex is NotImplementedException or InvalidCastException || IsGone(ex))
        {
            return null;
        }
    }

    /// <summary>The composition needs a dispatcher queue on the thread of the windows; Avalonia has none there.</summary>
    private static void EnsureDispatcherQueue()
    {
        if (s_dispatcherQueue is not null || DispatcherQueue.GetForCurrentThread() is not null)
            return;

        Marshal.ThrowExceptionForHR(CreateDispatcherQueueController(
            new DispatcherQueueOptions { Size = Marshal.SizeOf<DispatcherQueueOptions>(), ThreadType = 2, ApartmentType = 0 },
            out var controller));
        // Kept for as long as the program runs.
        s_dispatcherQueue = Marshal.GetObjectForIUnknown(controller);
        Marshal.Release(controller);
    }

    // ── La página ────────────────────────────────────────────────

    public string? Address
    {
        get
        {
            var source = Read(() => _core.Source);
            return string.IsNullOrWhiteSpace(source) || source == "about:blank" ? null : source;
        }
    }

    public string? Title => Read(() => _core.DocumentTitle);

    public bool CanGoBack => Read(() => _core.CanGoBack);

    public bool CanGoForward => Read(() => _core.CanGoForward);

    public double Zoom
    {
        get => _disposed ? 1 : Read(() => _controller.ZoomFactor);
        set => Do(() => _controller.ZoomFactor = value);
    }

    public void Navigate(string address) => Do(() => _core.Navigate(address));

    public void GoBack() => Do(_core.GoBack);

    public void GoForward() => Do(_core.GoForward);

    public void Reload() => Do(_core.Reload);

    public Task CapturePngAsync(Stream target) =>
        _core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, target);

    public Task<string> RunScriptAsync(string script) => _core.ExecuteScriptAsync(script);

    public event EventHandler? PageChanged;

    public event EventHandler? ZoomChanged;

    public event EventHandler<WebMenuTarget>? MenuRequested;

    public event EventHandler<WebFailure>? Failed;

    /// <summary>For the tests.</summary>
    internal CoreWebView2 Core => _core;

    /// <summary>The processes of the browser (the tests check that none is left).</summary>
    internal IReadOnlyList<(int Id, CoreWebView2ProcessKind Kind)> Processes =>
        _core.Environment.GetProcessInfos().Select(p => (p.ProcessId, p.Kind)).ToList();

    private void OnContextMenuRequested(object? sender, CoreWebView2ContextMenuRequestedEventArgs e)
    {
        // Everything is read now: the arguments are only good inside this call.
        var target = e.ContextMenuTarget;
        e.Handled = true;
        MenuRequested?.Invoke(this, new WebMenuTarget(
            target.HasLinkUri ? target.LinkUri : null,
            target.Kind == CoreWebView2ContextMenuTargetKind.Image && target.HasSourceUri ? target.SourceUri : null,
            target.HasSelection ? target.SelectionText : null,
            _core.Source,
            target.IsRequestedForMainFrame ? null : target.FrameUri));
    }

    private void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        Log.Warning("Falló un proceso del navegador: {Kind}, {Reason}", e.ProcessFailedKind, e.Reason);
        // Outside the event: closing the browser inside it is not allowed.
        if (FailureOf(e.ProcessFailedKind) is { } failed)
            _ui.Post(_ => Failed?.Invoke(this, failed), null);
    }

    internal static WebFailure? FailureOf(CoreWebView2ProcessFailedKind kind) => kind switch
    {
        CoreWebView2ProcessFailedKind.BrowserProcessExited => WebFailure.BrowserGone,
        CoreWebView2ProcessFailedKind.RenderProcessExited => WebFailure.PageCrashed,
        CoreWebView2ProcessFailedKind.RenderProcessUnresponsive => WebFailure.PageHung,
        // The others (the video card's, a frame's) the browser starts again by itself.
        _ => null,
    };

    // ── Los cuadros ──────────────────────────────────────────────

    private bool _darkBackdrop;

    public bool DarkBackdrop
    {
        get => _darkBackdrop;
        set
        {
            _darkBackdrop = value;
            Do(() => _controller.DefaultBackgroundColor = value ? Color.FromArgb(0x0B, 0x0D, 0x12) : Color.White);
        }
    }

    public bool IsVisible
    {
        get => Read(() => _controller.IsVisible);
        set => Do(() => _controller.IsVisible = value);
    }

    private Action<WebFrame>? _frameReady;

    /// <summary>The page may have been drawn before anybody listened: whoever comes gets that picture.</summary>
    public event Action<WebFrame>? FrameReady
    {
        add
        {
            _frameReady += value;
            _capture?.Shown();
        }
        remove => _frameReady -= value;
    }

    private bool Give(WebFrame frame)
    {
        if (_frameReady is not { } listeners)
            return false;

        listeners(frame);
        return true;
    }

    public void FrameShown() => _capture?.Shown();

    /// <summary>For the tests: throws as a card that is not back yet.</summary>
    internal Action? BeforeCapture { get; set; }

    private void StartCapture()
    {
        _capturedAt = Environment.TickCount64;
        BeforeCapture?.Invoke();
        _capture = new PageCapture(_root, _width, _height, Give, OnCaptureLost);
    }

    /// <summary>
    /// The video card was reset (its driver was updated, the computer slept):
    /// the pictures start again on a new device, never more than once every two
    /// seconds. The card may take a while to come back: it is tried until it does.
    /// </summary>
    internal void OnCaptureLost() => _ui.Post(async _ =>
    {
        var told = false;
        while (true)
        {
            var wait = 2000 - (Environment.TickCount64 - _capturedAt);
            if (wait > 0)
                await Task.Delay((int)wait);
            if (_disposed)
                return;

            try
            {
                _capture?.Dispose();
                _capture = null;
                StartCapture();
                return;
            }
            catch (Exception ex)
            {
                if (!told)
                    Log.Error(ex, "Todavía no se puede volver a tomar la imagen de la página web; se sigue probando");
                told = true;
            }
        }
    }, null);

    // ── El mouse ─────────────────────────────────────────────────

    public void SendMouse(WebMouseInput input)
    {
        var (kind, data) = Translate(input);
        if (kind is { } event_)
        {
            Do(() => _controller.SendMouseInput(
                event_, (CoreWebView2MouseEventVirtualKeys)(int)input.Held, data,
                input.Action == WebMouseAction.Leave ? Point.Empty : new Point(input.X, input.Y)));
        }
    }

    internal static (CoreWebView2MouseEventKind? Kind, uint Data) Translate(WebMouseInput input)
    {
        switch (input.Action)
        {
            case WebMouseAction.Move: return (CoreWebView2MouseEventKind.Move, 0);
            case WebMouseAction.Leave: return (CoreWebView2MouseEventKind.Leave, 0);
            case WebMouseAction.Wheel: return (CoreWebView2MouseEventKind.Wheel, unchecked((uint)input.Wheel));
            case WebMouseAction.HorizontalWheel: return (CoreWebView2MouseEventKind.HorizontalWheel, unchecked((uint)input.Wheel));
        }

        CoreWebView2MouseEventKind? kind = (input.Button, input.Action) switch
        {
            (WebMouseButton.Left, WebMouseAction.Down) => CoreWebView2MouseEventKind.LeftButtonDown,
            (WebMouseButton.Left, WebMouseAction.Up) => CoreWebView2MouseEventKind.LeftButtonUp,
            (WebMouseButton.Left, WebMouseAction.DoubleClick) => CoreWebView2MouseEventKind.LeftButtonDoubleClick,
            (WebMouseButton.Right, WebMouseAction.Down) => CoreWebView2MouseEventKind.RightButtonDown,
            (WebMouseButton.Right, WebMouseAction.Up) => CoreWebView2MouseEventKind.RightButtonUp,
            (WebMouseButton.Right, WebMouseAction.DoubleClick) => CoreWebView2MouseEventKind.RightButtonDoubleClick,
            (WebMouseButton.Middle, WebMouseAction.Down) => CoreWebView2MouseEventKind.MiddleButtonDown,
            (WebMouseButton.Middle, WebMouseAction.Up) => CoreWebView2MouseEventKind.MiddleButtonUp,
            (WebMouseButton.Middle, WebMouseAction.DoubleClick) => CoreWebView2MouseEventKind.MiddleButtonDoubleClick,
            (WebMouseButton.Back or WebMouseButton.Forward, WebMouseAction.Down) => CoreWebView2MouseEventKind.XButtonDown,
            (WebMouseButton.Back or WebMouseButton.Forward, WebMouseAction.Up) => CoreWebView2MouseEventKind.XButtonUp,
            (WebMouseButton.Back or WebMouseButton.Forward, WebMouseAction.DoubleClick) => CoreWebView2MouseEventKind.XButtonDoubleClick,
            _ => null,
        };
        return (kind, input.Button switch { WebMouseButton.Back => 1u, WebMouseButton.Forward => 2u, _ => 0u });
    }

    // Windows' numbers for its own pointers (IDC_ARROW and the rest).
    public WebCursor Cursor => Read(() => _controller.SystemCursorId) switch
    {
        32513 => WebCursor.Text,
        32514 => WebCursor.Wait,
        32515 => WebCursor.Cross,
        32516 => WebCursor.Up,
        32642 => WebCursor.SizeNorthWestSouthEast,
        32643 => WebCursor.SizeNorthEastSouthWest,
        32644 => WebCursor.SizeWestEast,
        32645 => WebCursor.SizeNorthSouth,
        32646 => WebCursor.Move,
        32648 => WebCursor.No,
        32649 => WebCursor.Hand,
        32650 => WebCursor.Progress,
        32651 => WebCursor.Help,
        _ => WebCursor.Arrow,
    };

    public event EventHandler? CursorChanged;

    // ── El teclado ───────────────────────────────────────────────

    public bool HasFocus { get; private set; }

    public event EventHandler? FocusChanged;

    public event EventHandler<WebKeyPressed>? KeyPressed;

    /// <summary>Asked for and not given back: <see cref="HasFocus"/> comes a moment later.</summary>
    private bool _focusAsked;

    public void Focus()
    {
        _focusAsked = true;
        Do(() => _controller.MoveFocus(CoreWebView2MoveFocusReason.Programmatic));
    }

    public void ReleaseFocus()
    {
        if (HasFocus || _focusAsked)
            SetFocusTo(_window);
        _focusAsked = false;
    }

    private void SetFocus(bool focused)
    {
        if (HasFocus == focused)
            return;

        HasFocus = focused;
        FocusChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnAcceleratorKeyPressed(object? sender, CoreWebView2AcceleratorKeyPressedEventArgs e)
    {
        if (e.KeyEventKind is not (CoreWebView2KeyEventKind.KeyDown or CoreWebView2KeyEventKind.SystemKeyDown))
            return;

        if (IsForProgram(
                (int)e.VirtualKey,
                repeated: e.PhysicalKeyStatus.WasKeyDown != 0,
                alt: e.KeyEventKind == CoreWebView2KeyEventKind.SystemKeyDown || IsHeld(0x12),
                control: IsHeld(0x11),
                shift: IsHeld(0x10)))
            e.Handled = true;
    }

    internal static bool IsHeld(int key) => GetKeyState(key) < 0;

    /// <summary>The key the program kept for itself, for as long as it is held.</summary>
    private int _kept;

    /// <summary>
    /// Offers a key to the program. Held down it repeats: it is offered once,
    /// and the repeats are not the page's either (F3, the logo, would open the
    /// browser's own search over the page that is on the screen).
    /// </summary>
    internal bool IsForProgram(int key, bool repeated, bool alt, bool control, bool shift)
    {
        if (repeated)
            return key == _kept;

        var pressed = new WebKeyPressed(key, alt, control, shift);
        KeyPressed?.Invoke(this, pressed);
        _kept = pressed.Handled ? key : 0;
        return pressed.Handled;
    }

    public void PlaceAt(int x, int y) => Do(() =>
    {
        _controller.Bounds = new Rectangle(x, y, _width, _height);
        // The window may have moved since the last time.
        _controller.NotifyParentWindowPositionChanged();
    });

    // ── El cierre ────────────────────────────────────────────────

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _capture?.Dispose();
        _capture = null;
        try
        {
            _controller.RootVisualTarget = null;
            _controller.Close();
        }
        catch (Exception ex) when (IsGone(ex))
        {
            // The browser had already gone by itself.
        }

        _page.Dispose();
        _root.Dispose();
        _compositor.Dispose();
    }

    /// <summary>A browser that went away answers every call with an error: its <see cref="Failed"/> says so.</summary>
    internal static bool IsGone(Exception ex) =>
        ex is COMException or InvalidOperationException or InvalidComObjectException or ObjectDisposedException;

    private void Do(Action action)
    {
        if (_disposed)
            return;

        try
        {
            action();
        }
        catch (Exception ex) when (IsGone(ex) || ex is ArgumentException)
        {
            Log.Debug(ex, "El navegador no aceptó un pedido");
        }
    }

    private T? Read<T>(Func<T> read)
    {
        if (_disposed)
            return default;

        try
        {
            return read();
        }
        catch (Exception ex) when (IsGone(ex))
        {
            return default;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DispatcherQueueOptions
    {
        public int Size, ThreadType, ApartmentType;
    }

    [DllImport("coremessaging.dll")]
    private static extern int CreateDispatcherQueueController(DispatcherQueueOptions options, out nint controller);

    [DllImport("user32.dll", EntryPoint = "SetFocus")]
    private static extern nint SetFocusTo(nint window);

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int key);
}
