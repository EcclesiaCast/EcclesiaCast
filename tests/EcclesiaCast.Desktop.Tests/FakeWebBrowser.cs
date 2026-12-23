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

    public Task<string> RunScriptAsync(string script) => Task.FromResult(ScriptResult);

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
