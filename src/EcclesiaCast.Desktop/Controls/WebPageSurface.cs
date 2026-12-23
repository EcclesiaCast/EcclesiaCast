using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Rendering;
using Avalonia.VisualTree;
using EcclesiaCast.Desktop.Services;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The page itself inside the web panel: the browser's picture, whole and
/// shrunk to fit, and the mouse and the keyboard over it sent back to the
/// browser. The page is always 1920×1080, so what is seen here is exactly
/// what goes to the screen.
/// </summary>
public sealed class WebPageSurface : Control, ICustomHitTest
{
    /// <summary>The size the page is laid out at: a full-HD screen.</summary>
    public const int PageWidth = 1920;
    public const int PageHeight = 1080;

    /// <summary>One notch of the wheel, in Windows' units.</summary>
    private const int Notch = 120;

    private readonly HashSet<WebMouseButton> _down = [];
    private IWebBrowser? _browser;
    private Point _lastAt;

    public WebPageSurface()
    {
        Focusable = true;
        ClipToBounds = true;
        // The text of the page, shrunk, stays readable.
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);
        AttachedToVisualTree += (_, _) =>
        {
            WebLiveFeed.SourceChanged += OnPicture;
            WebLiveFeed.FrameWritten += OnPicture;
        };
        DetachedFromVisualTree += (_, _) =>
        {
            WebLiveFeed.SourceChanged -= OnPicture;
            WebLiveFeed.FrameWritten -= OnPicture;
        };
    }

    /// <summary>The operator pressed on the page: it takes the keyboard.</summary>
    public event EventHandler? KeyboardWanted;

    public IWebBrowser? Browser
    {
        get => _browser;
        set
        {
            if (_browser is not null)
                _browser.CursorChanged -= OnCursorChanged;
            _browser = value;
            _down.Clear();
            if (_browser is not null)
                _browser.CursorChanged += OnCursorChanged;
            OnCursorChanged(null, EventArgs.Empty);
            InvalidateVisual();
        }
    }

    private void OnPicture(object? sender, EventArgs e)
    {
        if (IsEffectivelyVisible)
            InvalidateVisual();
    }

    // ── El dibujo ────────────────────────────────────────────────

    /// <summary>Where the page is drawn: whole, centred.</summary>
    internal Rect PageArea
    {
        get
        {
            var scale = Math.Min(Bounds.Width / PageWidth, Bounds.Height / PageHeight);
            var size = new Size(PageWidth * scale, PageHeight * scale);
            return new Rect((Bounds.Width - size.Width) / 2, (Bounds.Height - size.Height) / 2, size.Width, size.Height);
        }
    }

    protected override Size MeasureOverride(Size availableSize) =>
        new(double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? 0 : availableSize.Height);

    public override void Render(DrawingContext context)
    {
        var area = PageArea;
        if (area.Width <= 0
            || WebLiveFeed.SourceFor(area.Width * (TopLevel.GetTopLevel(this)?.RenderScaling ?? 1)) is not { } picture)
            return;

        context.DrawImage(picture, new Rect(picture.Size), area);
    }

    public bool HitTest(Point point) => PageArea.Contains(point);

    // ── El mouse ─────────────────────────────────────────────────

    /// <summary>A point of this control as a pixel of the page. Outside of it while dragging out, as in any browser.</summary>
    private Point OnPage(Point at)
    {
        var area = PageArea;
        return area.Width <= 0
            ? default
            : new Point((at.X - area.X) * PageWidth / area.Width, (at.Y - area.Y) * PageHeight / area.Height);
    }

    private void Send(WebMouseAction action, Point page, WebHeld held, WebMouseButton button = WebMouseButton.None, int wheel = 0) =>
        _browser?.SendMouse(new WebMouseInput(action, (int)Math.Floor(page.X), (int)Math.Floor(page.Y), button, wheel, held));

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        _lastAt = OnPage(e.GetPosition(this));
        Send(WebMouseAction.Move, _lastAt, Held(e));
        WebLiveFeed.SetPointer(_browser is null ? null : new Point(_lastAt.X / PageWidth, _lastAt.Y / PageHeight));
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        Send(WebMouseAction.Leave, default, WebHeld.None);
        WebLiveFeed.SetPointer(null);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        e.Handled = true;
        if (_browser is null || Button(e.GetCurrentPoint(this).Properties.PointerUpdateKind) is not { } button)
            return;

        _lastAt = OnPage(e.GetPosition(this));
        PlacePage(e, _lastAt);
        KeyboardWanted?.Invoke(this, EventArgs.Empty);
        _down.Add(button);
        // Windows says «double click» instead of the second press, then starts over.
        Send(e.ClickCount % 2 == 0 ? WebMouseAction.DoubleClick : WebMouseAction.Down, _lastAt, Held(e), button);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        e.Handled = true;
        if (Button(e.GetCurrentPoint(this).Properties.PointerUpdateKind) is not { } button || !_down.Remove(button))
            return;

        _lastAt = OnPage(e.GetPosition(this));
        Send(WebMouseAction.Up, _lastAt, Held(e), button);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        // A dialog came up in the middle of a press: the page must not go on dragging.
        foreach (var button in _down)
            Send(WebMouseAction.Up, _lastAt, WebHeld.None, button);
        _down.Clear();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        e.Handled = true;
        _lastAt = OnPage(e.GetPosition(this));
        if (e.Delta.Y != 0)
            Send(WebMouseAction.Wheel, _lastAt, Held(e), wheel: (int)Math.Round(e.Delta.Y * Notch));
        // To the left is positive in Avalonia and negative in the browser.
        if (e.Delta.X != 0)
            Send(WebMouseAction.HorizontalWheel, _lastAt, Held(e) & ~WebHeld.Shift, wheel: (int)Math.Round(-e.Delta.X * Notch));
    }

    /// <summary>
    /// What the browser opens in a window of its own (the rows of a drop-down
    /// list) it places by where the page is in the window. The page is drawn
    /// smaller than it is, so it is said to be where the point just pressed
    /// falls right under the mouse.
    /// </summary>
    private void PlacePage(PointerEventArgs e, Point page)
    {
        if (TopLevel.GetTopLevel(this) is not { } window)
            return;

        var at = e.GetPosition(window) * window.RenderScaling;
        _browser?.PlaceAt((int)Math.Round(at.X - page.X), (int)Math.Round(at.Y - page.Y));
    }

    private static WebMouseButton? Button(PointerUpdateKind kind) => kind switch
    {
        PointerUpdateKind.LeftButtonPressed or PointerUpdateKind.LeftButtonReleased => WebMouseButton.Left,
        PointerUpdateKind.RightButtonPressed or PointerUpdateKind.RightButtonReleased => WebMouseButton.Right,
        PointerUpdateKind.MiddleButtonPressed or PointerUpdateKind.MiddleButtonReleased => WebMouseButton.Middle,
        PointerUpdateKind.XButton1Pressed or PointerUpdateKind.XButton1Released => WebMouseButton.Back,
        PointerUpdateKind.XButton2Pressed or PointerUpdateKind.XButton2Released => WebMouseButton.Forward,
        _ => null,
    };

    private WebHeld Held(PointerEventArgs e)
    {
        var pressed = e.GetCurrentPoint(this).Properties;
        var held = WebHeld.None;
        if (pressed.IsLeftButtonPressed) held |= WebHeld.Left;
        if (pressed.IsRightButtonPressed) held |= WebHeld.Right;
        if (pressed.IsMiddleButtonPressed) held |= WebHeld.Middle;
        if (pressed.IsXButton1Pressed) held |= WebHeld.Back;
        if (pressed.IsXButton2Pressed) held |= WebHeld.Forward;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift)) held |= WebHeld.Shift;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control)) held |= WebHeld.Control;
        return held;
    }

    private void OnCursorChanged(object? sender, EventArgs e) =>
        Cursor = _browser is null ? null : new Cursor(_browser.Cursor switch
        {
            WebCursor.Hand => StandardCursorType.Hand,
            WebCursor.Text => StandardCursorType.Ibeam,
            WebCursor.Wait => StandardCursorType.Wait,
            WebCursor.Progress => StandardCursorType.AppStarting,
            WebCursor.Cross => StandardCursorType.Cross,
            WebCursor.Help => StandardCursorType.Help,
            WebCursor.No => StandardCursorType.No,
            WebCursor.Move => StandardCursorType.SizeAll,
            WebCursor.SizeWestEast => StandardCursorType.SizeWestEast,
            WebCursor.SizeNorthSouth => StandardCursorType.SizeNorthSouth,
            WebCursor.SizeNorthWestSouthEast => StandardCursorType.TopLeftCorner,
            WebCursor.SizeNorthEastSouthWest => StandardCursorType.TopRightCorner,
            WebCursor.Up => StandardCursorType.UpArrow,
            WebCursor.Hidden => StandardCursorType.None,
            _ => StandardCursorType.Arrow,
        });
}
