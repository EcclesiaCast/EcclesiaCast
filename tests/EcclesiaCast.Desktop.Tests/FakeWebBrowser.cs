using System.Runtime.InteropServices;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Makes <see cref="FakeWebBrowser"/>s and keeps them, or fails when told to.</summary>
internal sealed class FakeWebBrowsers : IWebBrowserFactory
{
    public List<FakeWebBrowser> Made { get; } = [];

    public FakeWebBrowser Last => Made[^1];

    public Exception? Fails { get; set; }

    public bool IsRuntimeAvailable() => Fails is null;

    public Task<IWebBrowser> CreateAsync(nint window, int width, int height)
    {
        if (Fails is not null)
            return Task.FromException<IWebBrowser>(Fails);

        Made.Add(new FakeWebBrowser(width, height));
        return Task.FromResult<IWebBrowser>(Last);
    }

    public List<FakeWebWindow> Windows { get; } = [];

    public FakeWebWindow LastWindow => Windows[^1];

    /// <summary>What a new window comes with (the session, what its scripts answer).</summary>
    public Action<FakeWebWindow>? Prepare { get; set; }

    public Task<IWebWindow> CreateWindowAsync(nint parent, WebWindowKind kind)
    {
        if (Fails is not null)
            return Task.FromException<IWebWindow>(Fails);

        Windows.Add(new FakeWebWindow(kind));
        Prepare?.Invoke(LastWindow);
        return Task.FromResult<IWebWindow>(LastWindow);
    }
}

/// <summary>A browser in a window of its own, with no page: writes down what it is asked.</summary>
internal sealed class FakeWebWindow(WebWindowKind kind) : IWebWindow
{
    public WebWindowKind Kind { get; } = kind;
    public List<string> Asked { get; } = [];
    public List<string> Scripts { get; } = [];
    public (string Host, string Folder)? Served { get; private set; }
    public (int Width, int Height)? Size { get; private set; }
    public bool IsDisposed { get; private set; }
    public Func<string, string> Answer { get; set; } = _ => "null";
    public IReadOnlyList<Core.Media.BrowserCookie> Cookies { get; set; } = [];

    public string? Address { get; set; }
    public bool CanGoBack { get; set; }
    public bool CanGoForward { get; set; }
    public bool IsMuted { get; set; } = kind != WebWindowKind.Player;
    public bool IsVisible { get; set; } = kind != WebWindowKind.Reader;

    public void Navigate(string address)
    {
        Asked.Add(address);
        Address = address == "about:blank" ? null : address;
    }

    public void GoBack() => Asked.Add("back");
    public void GoForward() => Asked.Add("forward");
    public void Focus() => Asked.Add("focus");
    public void WindowMoved() => Moves++;
    public int Moves { get; private set; }
    public void ServeFolder(string host, string folder) => Served = (host, folder);
    public void Resize(int width, int height) => Size = (width, height);
    public Task<IReadOnlyList<Core.Media.BrowserCookie>> CookiesAsync() => Task.FromResult(Cookies);

    public Task<string> RunScriptAsync(string script)
    {
        Scripts.Add(script);
        return Task.FromResult(Answer(script));
    }

    public event EventHandler<WebMessage>? MessageReceived;
    public event EventHandler<WebFailure>? Failed;
    public event EventHandler<WebKeyPressed>? KeyPressed;
    public event EventHandler? FocusLeft;

    /// <summary>The page says something (<paramref name="from"/>: another page, not the one there is).</summary>
    public void Say(string text, string? from = null) =>
        MessageReceived?.Invoke(this, new WebMessage(text, from ?? Address ?? ""));

    public void Fail(WebFailure failure) => Failed?.Invoke(this, failure);

    public WebKeyPressed Press(int virtualKey, bool alt = false)
    {
        var key = new WebKeyPressed(virtualKey, alt, control: false, shift: false);
        KeyPressed?.Invoke(this, key);
        return key;
    }

    public void TabOut() => FocusLeft?.Invoke(this, EventArgs.Empty);

    /// <summary>What the player's page was asked to do since the last time it was looked at.</summary>
    public string Calls()
    {
        var calls = string.Join(" ", Scripts.Select(s => s.Replace("window.ec && window.ec.", "").TrimEnd(';')));
        Scripts.Clear();
        return calls;
    }

    public void Dispose() => IsDisposed = true;
}

/// <summary>A browser with no page: writes down what it is asked, and gives the pictures the test wants.</summary>
internal sealed class FakeWebBrowser(int width, int height) : IWebBrowser
{
    public List<string> Asked { get; } = [];
    public List<WebMouseInput> Mouse { get; } = [];
    public (int X, int Y)? Place { get; private set; }
    public bool IsDisposed { get; private set; }
    public int Shown { get; private set; }
    public string ScriptResult { get; set; } = "null";

    public string? Address { get; set; }
    public string? Title { get; set; }
    public bool CanGoBack { get; set; }
    public bool CanGoForward { get; set; }
    public double Zoom { get; set; } = 1;
    public bool IsVisible { get; set; } = true;
    public WebCursor Cursor { get; set; }
    public bool HasFocus { get; private set; }

    public void Navigate(string address)
    {
        Asked.Add(address);
        Arrive(address, null);
    }

    /// <summary>The page went somewhere by itself.</summary>
    public void Arrive(string address, string? title)
    {
        (Address, Title) = (address, title);
        PageChanged?.Invoke(this, EventArgs.Empty);
    }

    public void GoBack() => Asked.Add("back");
    public void GoForward() => Asked.Add("forward");
    public void Reload() => Asked.Add("reload");

    public Task CapturePngAsync(Stream target) => Task.CompletedTask;

    public List<string> Scripts { get; } = [];

    public Task<string> RunScriptAsync(string script)
    {
        Scripts.Add(script);
        return Task.FromResult(ScriptResult);
    }

    public bool DarkBackdrop { get; set; }

    public event EventHandler? PageChanged;
    public event EventHandler<WebMenuTarget>? MenuRequested;
    public event EventHandler<WebFailure>? Failed;
    public event Action<WebFrame>? FrameReady;
    public event EventHandler? FocusChanged;
    public event EventHandler<WebKeyPressed>? KeyPressed;
    public event EventHandler? ZoomChanged { add { } remove { } }
    public event EventHandler? CursorChanged { add { } remove { } }

    public void RightClick(WebMenuTarget target) => MenuRequested?.Invoke(this, target);

    public void Fail(WebFailure failure) => Failed?.Invoke(this, failure);

    public WebKeyPressed Press(int virtualKey, bool alt = false)
    {
        var key = new WebKeyPressed(virtualKey, alt, control: false, shift: false);
        KeyPressed?.Invoke(this, key);
        return key;
    }

    public void FrameShown() => Shown++;

    public void SendMouse(WebMouseInput input) => Mouse.Add(input);

    public void Focus() => SetFocus(true);

    public void ReleaseFocus() => SetFocus(false);

    /// <summary>The keyboard came or went, as Windows would do it.</summary>
    public void SetFocus(bool focused)
    {
        if (HasFocus == focused)
            return;

        HasFocus = focused;
        FocusChanged?.Invoke(this, EventArgs.Empty);
    }

    public void PlaceAt(int x, int y) => Place = (x, y);

    /// <summary>A picture of one colour (0xAARRGGBB), whole and halved.</summary>
    public void Draw(uint colour)
    {
        var full = Paint(width, height, colour);
        var half = Paint(width / 2, height / 2, colour);
        try
        {
            FrameReady?.Invoke(new WebFrame(
                new WebPixels(full, width * 4, width, height),
                new WebPixels(half, width / 2 * 4, width / 2, height / 2)));
        }
        finally
        {
            // Only good inside the call, as the real one.
            Marshal.FreeHGlobal(full);
            Marshal.FreeHGlobal(half);
        }
    }

    private static unsafe nint Paint(int width, int height, uint colour)
    {
        var data = Marshal.AllocHGlobal(width * height * 4);
        new Span<uint>((void*)data, width * height).Fill(colour);
        return data;
    }

    public void Dispose() => IsDisposed = true;
}
