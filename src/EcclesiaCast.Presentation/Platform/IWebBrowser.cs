namespace EcclesiaCast.Presentation.Platform;

/// <summary>
/// Makes the browsers of the Avalonia program, for the web panel and for
/// YouTube: WebView2 on Windows (Desktop.Windows); later, WebKit on a Mac. The
/// WPF program does not use it: it has WPF controls of its own.
/// </summary>
public interface IWebBrowserFactory
{
    /// <summary>True when the browser can run on this computer (on Windows, the WebView2 runtime is installed).</summary>
    bool IsRuntimeAvailable();

    /// <summary>
    /// A browser that draws no window: its page is laid out at
    /// <paramref name="width"/>×<paramref name="height"/> and comes out as
    /// pictures. <paramref name="window"/> is the native handle of the window
    /// the operator works in, where the keyboard comes from. On the UI thread.
    /// </summary>
    Task<IWebBrowser> CreateAsync(nint window, int width, int height);

    /// <summary>
    /// A browser in a window of its own, with the same profile, inside
    /// <paramref name="parent"/> (0 for one that is never seen).
    /// On the UI thread.
    /// </summary>
    Task<IWebWindow> CreateWindowAsync(nint parent, WebWindowKind kind);
}

/// <summary>
/// A browser without a window. Everything is called from the UI thread and
/// every event comes on it, except <see cref="FrameReady"/>. Disposing it ends
/// the browser and its processes.
/// </summary>
public interface IWebBrowser : IDisposable
{
    // ── La página ────────────────────────────────────────────────

    /// <summary>The address of the page, or null while it is blank.</summary>
    string? Address { get; }

    string? Title { get; }

    bool CanGoBack { get; }

    bool CanGoForward { get; }

    double Zoom { get; set; }

    /// <summary>
    /// What a page with no background of its own is drawn over: the program's
    /// dark instead of white (the page of the stream is see-through).
    /// </summary>
    bool DarkBackdrop
    {
        get => false;
        set
        {
        }
    }

    void Navigate(string address);

    void GoBack();

    void GoForward();

    void Reload();

    /// <summary>A photo of the page, written as a PNG.</summary>
    Task CapturePngAsync(Stream target);

    /// <summary>Runs a script in the page and returns its result as JSON.</summary>
    Task<string> RunScriptAsync(string script);

    /// <summary>The page, its title, or what «atrás» and «adelante» can do changed.</summary>
    event EventHandler? PageChanged;

    event EventHandler? ZoomChanged;

    /// <summary>Right click on the page: the browser shows no menu of its own.</summary>
    event EventHandler<WebMenuTarget>? MenuRequested;

    /// <summary>The page or the whole browser stopped working.</summary>
    event EventHandler<WebFailure>? Failed;

    // ── Los cuadros ──────────────────────────────────────────────

    /// <summary>A browser that is not visible stops drawing (and using the processor).</summary>
    bool IsVisible { get; set; }

    /// <summary>
    /// The page was drawn again. It comes on a thread of the browser's own, and
    /// the pixels are only good inside the call: copy them. No other picture
    /// comes until <see cref="FrameShown"/>, and then always the last one, so
    /// a page that stops moving never stays one step behind.
    /// </summary>
    event Action<WebFrame>? FrameReady;

    /// <summary>The picture of the last <see cref="FrameReady"/> is on its way to the screen: ready for another. Any thread.</summary>
    void FrameShown();

    // ── El mouse y el teclado ────────────────────────────────────

    void SendMouse(WebMouseInput input);

    /// <summary>The pointer the page asks for.</summary>
    WebCursor Cursor { get; }

    event EventHandler? CursorChanged;

    /// <summary>The page takes the keyboard.</summary>
    void Focus();

    /// <summary>The window takes the keyboard back.</summary>
    void ReleaseFocus();

    /// <summary>True while what is typed goes to the page.</summary>
    bool HasFocus { get; }

    event EventHandler? FocusChanged;

    /// <summary>
    /// A key without letters (F1, Alt+F4…) pressed while the page has the
    /// keyboard, offered to the program first: <c>Handled</c> keeps it from the page.
    /// </summary>
    event EventHandler<WebKeyPressed>? KeyPressed;

    /// <summary>
    /// Where the page's corner is in the window, in pixels of the screen: what
    /// the browser opens in a window of its own (the rows of a drop-down
    /// list) is placed by it. It does not change the page or the mouse.
    /// </summary>
    void PlaceAt(int x, int y);
}

/// <summary>
/// One picture of the page, 32 bits a pixel (blue, green, red, unused), and a
/// second one of half its width and height for the small views.
/// </summary>
public readonly record struct WebFrame(WebPixels Full, WebPixels Half);

/// <summary>Pixels in memory: <paramref name="Stride"/> bytes from one row to the next.</summary>
public readonly record struct WebPixels(nint Data, int Stride, int Width, int Height);

public enum WebFailure
{
    /// <summary>The page crashed; loading it again brings it back.</summary>
    PageCrashed,

    /// <summary>The page does not answer.</summary>
    PageHung,

    /// <summary>The whole browser went away: a new one has to be made.</summary>
    BrowserGone,
}

/// <summary>
/// Which addresses a page may send the panel to (a new window, a link of the
/// right click). An address the program opens skips the browser's own guard,
/// so a page of the internet must not get a file of this computer opened, or
/// a page of the browser itself. What the operator writes is not asked here.
/// </summary>
public static class WebLinks
{
    /// <param name="link">Where to.</param>
    /// <param name="from">The page that asks; when it is a frame inside another page, the frame.</param>
    public static bool MayOpen(string? link, string? from)
    {
        if (!Uri.TryCreate(link, UriKind.Absolute, out var target))
            return false;

        return IsOfTheInternet(target)
            // Something a page of the internet made itself: the PDF or the
            // preview it opens in another tab.
            || target.Scheme == Blob && Uri.TryCreate(target.AbsolutePath, UriKind.Absolute, out var maker) && IsOfTheInternet(maker)
            // A page of this computer the operator opened, to another one (never to one of the network).
            || target.Scheme == Uri.UriSchemeFile
                && Uri.TryCreate(from, UriKind.Absolute, out var page) && page.Scheme == Uri.UriSchemeFile
                && (target.Host.Length == 0 || target.Host == page.Host);
    }

    private const string Blob = "blob";

    /// <summary>Whether another browser could open it: what a page made for itself goes away with the browser.</summary>
    public static bool Lasts(Uri address) => address.Scheme != Blob;

    private static bool IsOfTheInternet(Uri address) =>
        address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps;
}

/// <summary>What is under a right click on the page. <paramref name="Frame"/>: the page inside the page that was clicked, if it was one.</summary>
public sealed record WebMenuTarget(string? Link, string? ImageSource, string? Selection, string? Page, string? Frame = null);

public sealed class WebKeyPressed(int virtualKey, bool alt, bool control, bool shift) : EventArgs
{
    /// <summary>The key as Windows numbers it (F1 is 0x70).</summary>
    public int VirtualKey { get; } = virtualKey;

    public bool Alt { get; } = alt;

    public bool Control { get; } = control;

    public bool Shift { get; } = shift;

    public bool Handled { get; set; }
}

public enum WebMouseAction { Move, Leave, Down, Up, DoubleClick, Wheel, HorizontalWheel }

public enum WebMouseButton { None, Left, Right, Middle, Back, Forward }

[Flags]
public enum WebHeld
{
    None = 0,
    Left = 1,
    Right = 2,
    Shift = 4,
    Control = 8,
    Middle = 16,
    Back = 32,
    Forward = 64,
}

/// <summary>What the mouse did, in pixels of the page. The wheel in Windows' units: 120 a notch.</summary>
public readonly record struct WebMouseInput(
    WebMouseAction Action, int X, int Y, WebMouseButton Button = WebMouseButton.None, int Wheel = 0, WebHeld Held = WebHeld.None);

public enum WebCursor
{
    Arrow, Hand, Text, Wait, Progress, Cross, Help, No, Move,
    SizeWestEast, SizeNorthSouth, SizeNorthWestSouthEast, SizeNorthEastSouthWest, Up, Hidden,
}
