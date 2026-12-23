using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Presentation.Platform;

/// <summary>What a <see cref="IWebWindow"/> is for: each kind is set up as WPF's browser for the same thing.</summary>
public enum WebWindowKind
{
    /// <summary>YouTube's player on the output: no menus, keys or messages of the browser's own.</summary>
    Player,

    /// <summary>The operator browses in it. It starts silent.</summary>
    Browser,

    /// <summary>
    /// Nobody sees it: the program reads a page, or the session. Silent, with
    /// no dialogs, no other windows, and without downloading pictures, videos
    /// or fonts.
    /// </summary>
    Reader,
}

/// <summary>What a page said. <paramref name="Source"/>: its address, since the browser may have gone on to another page.</summary>
public sealed record WebMessage(string Text, string Source);

/// <summary>
/// A browser in a window of its own inside one of the program's. It draws by
/// itself, straight to the screen, so a video costs what it costs in any
/// browser; in exchange nothing of the program can be drawn over it. The web
/// panel's <see cref="IWebBrowser"/> is the opposite: pictures the program
/// draws where it wants, at two to four times the processor.
/// Everything is called from the UI thread and every event comes on it.
/// Disposing it ends the browser.
/// </summary>
public interface IWebWindow : IDisposable
{
    /// <summary>The address of the page, or null while it is blank.</summary>
    string? Address { get; }

    bool CanGoBack { get; }

    bool CanGoForward { get; }

    void Navigate(string address);

    void GoBack();

    void GoForward();

    /// <summary>Runs a script in the page and returns its result as JSON.</summary>
    Task<string> RunScriptAsync(string script);

    /// <summary>
    /// The files of <paramref name="folder"/> are served at
    /// https://<paramref name="host"/>/, for this browser only.
    /// </summary>
    void ServeFolder(string host, string folder);

    /// <summary>What the page says to the program (window.chrome.webview.postMessage).</summary>
    event EventHandler<WebMessage>? MessageReceived;

    /// <summary>The page or the whole browser stopped working.</summary>
    event EventHandler<WebFailure>? Failed;

    /// <summary>A key without letters pressed in the page, offered to the program first.</summary>
    event EventHandler<WebKeyPressed>? KeyPressed;

    /// <summary>Tab after the last link of the page: the keyboard goes on in the program's window.</summary>
    event EventHandler? FocusLeft;

    /// <summary>The page takes the keyboard.</summary>
    void Focus();

    bool IsMuted { get; set; }

    /// <summary>A browser that is not visible stops drawing.</summary>
    bool IsVisible { get; set; }

    /// <summary>The size of the window it is in, in pixels of the screen.</summary>
    void Resize(int width, int height);

    /// <summary>The window it is in moved: what the browser opens beside the page goes with it.</summary>
    void WindowMoved();

    /// <summary>
    /// The cookies of the profile: whoever has them is signed in as the
    /// church. They are never written to the log.
    /// </summary>
    Task<IReadOnlyList<BrowserCookie>> CookiesAsync();
}
