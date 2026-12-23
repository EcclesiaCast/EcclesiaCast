using System.Drawing;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Platform;
using Microsoft.Web.WebView2.Core;
using Serilog;

namespace EcclesiaCast.Desktop.Windows.Web;

/// <summary>
/// WebView2 in a window of its own, inside one of the program's: what the WPF
/// control does. The video goes from the browser to the screen without passing
/// through the program (docs/plan-mac.md, «Tanda 28s», has the measures).
/// </summary>
public sealed class WebView2Window : IWebWindow
{
    /// <summary>A window that never shows can hang from here (Windows' HWND_MESSAGE).</summary>
    private const nint MessageOnly = -3;

    private readonly CoreWebView2Controller _controller;
    private readonly CoreWebView2 _core;
    private readonly SynchronizationContext _ui;
    private bool _disposed;

    internal static async Task<WebView2Window> CreateAsync(CoreWebView2Environment environment, nint parent, WebWindowKind kind)
    {
        // One to be seen and heard, in no window, would only be heard.
        if (parent == 0 && kind != WebWindowKind.Reader)
            throw new InvalidOperationException("El navegador no tiene ventana donde mostrarse");

        var controller = await environment.CreateCoreWebView2ControllerAsync(parent == 0 ? MessageOnly : parent);
        try
        {
            return new WebView2Window(controller, kind);
        }
        catch
        {
            controller.Close();
            throw;
        }
    }

    private WebView2Window(CoreWebView2Controller controller, WebWindowKind kind)
    {
        _controller = controller;
        _core = controller.CoreWebView2;
        _ui = SynchronizationContext.Current
              ?? throw new InvalidOperationException("El navegador se crea en el hilo de la ventana");

        // Said and not left as it comes: inside a window that is not on the
        // screen yet it would start without drawing.
        controller.IsVisible = kind != WebWindowKind.Reader;
        controller.DefaultBackgroundColor = Color.Black;
        switch (kind)
        {
            case WebWindowKind.Player:
                _core.Settings.AreDefaultContextMenusEnabled = false;
                _core.Settings.AreBrowserAcceleratorKeysEnabled = false;
                _core.Settings.IsStatusBarEnabled = false;
                break;

            case WebWindowKind.Browser:
                _core.IsMuted = true;
                break;

            case WebWindowKind.Reader:
                _core.IsMuted = true;
                _core.Settings.AreDevToolsEnabled = false;
                _core.Settings.AreDefaultScriptDialogsEnabled = false;
                _core.NewWindowRequested += (_, e) => e.Handled = true;
                _core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Image);
                _core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Media);
                _core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Font);
                _core.WebResourceRequested += (_, e) =>
                    e.Response = _core.Environment.CreateWebResourceResponse(null, 204, "No Content", "");
                break;
        }

        _core.WebMessageReceived += OnMessage;
        _core.ProcessFailed += OnProcessFailed;
        controller.AcceleratorKeyPressed += OnKeyPressed;
        controller.MoveFocusRequested += (_, e) =>
        {
            e.Handled = true;
            FocusLeft?.Invoke(this, EventArgs.Empty);
        };
    }

    /// <summary>For the tests.</summary>
    internal CoreWebView2 Core => _core;

    // ── La página ────────────────────────────────────────────────

    public string? Address
    {
        get
        {
            var source = Read(() => _core.Source);
            return string.IsNullOrWhiteSpace(source) || source == "about:blank" ? null : source;
        }
    }

    public bool CanGoBack => Read(() => _core.CanGoBack);

    public bool CanGoForward => Read(() => _core.CanGoForward);

    public void Navigate(string address) => Do(() => _core.Navigate(address));

    public void GoBack() => Do(_core.GoBack);

    public void GoForward() => Do(_core.GoForward);

    public async Task<string> RunScriptAsync(string script)
    {
        if (_disposed)
            return "null";

        try
        {
            return await _core.ExecuteScriptAsync(script);
        }
        catch (Exception ex) when (WebView2Browser.IsGone(ex))
        {
            // Closed, or fallen, with the script on its way.
            return "null";
        }
    }

    public void ServeFolder(string host, string folder) => Do(() =>
        _core.SetVirtualHostNameToFolderMapping(host, folder, CoreWebView2HostResourceAccessKind.DenyCors));

    public event EventHandler<WebMessage>? MessageReceived;

    public event EventHandler<WebFailure>? Failed;

    private void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        string? message;
        try
        {
            message = e.TryGetWebMessageAsString();
        }
        catch (ArgumentException)
        {
            // Not a text: none of the program's pages sends one.
            return;
        }

        // Outside the event: what it asks for may close this browser.
        var source = e.Source;
        if (message is not null)
            Later(() => MessageReceived?.Invoke(this, new WebMessage(message, source)));
    }

    private void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        Log.Warning("Falló un proceso del navegador: {Kind}, {Reason}", e.ProcessFailedKind, e.Reason);
        if (WebView2Browser.FailureOf(e.ProcessFailedKind) is { } failure)
            Later(() => Failed?.Invoke(this, failure));
    }

    private void Later(Action action) => _ui.Post(_ =>
    {
        if (!_disposed)
            action();
    }, null);

    // ── El teclado, el sonido y el lugar ─────────────────────────

    public event EventHandler<WebKeyPressed>? KeyPressed;

    public event EventHandler? FocusLeft;

    private void OnKeyPressed(object? sender, CoreWebView2AcceleratorKeyPressedEventArgs e)
    {
        if (e.KeyEventKind is not (CoreWebView2KeyEventKind.KeyDown or CoreWebView2KeyEventKind.SystemKeyDown)
            || e.PhysicalKeyStatus.WasKeyDown != 0)
            return;

        var pressed = new WebKeyPressed(
            (int)e.VirtualKey,
            alt: e.KeyEventKind == CoreWebView2KeyEventKind.SystemKeyDown || WebView2Browser.IsHeld(0x12),
            control: WebView2Browser.IsHeld(0x11),
            shift: WebView2Browser.IsHeld(0x10));
        KeyPressed?.Invoke(this, pressed);
        if (pressed.Handled)
            e.Handled = true;
    }

    public void Focus() => Do(() => _controller.MoveFocus(CoreWebView2MoveFocusReason.Programmatic));

    public bool IsMuted
    {
        get => Read(() => _core.IsMuted);
        set => Do(() => _core.IsMuted = value);
    }

    public bool IsVisible
    {
        get => Read(() => _controller.IsVisible);
        set => Do(() => _controller.IsVisible = value);
    }

    public void Resize(int width, int height) => Do(() => _controller.Bounds = new Rectangle(0, 0, width, height));

    public void WindowMoved() => Do(_controller.NotifyParentWindowPositionChanged);

    // ── La sesión ────────────────────────────────────────────────

    public async Task<IReadOnlyList<BrowserCookie>> CookiesAsync() =>
        (await _core.CookieManager.GetCookiesAsync(null))
        .Select(c => new BrowserCookie(
            c.Domain, c.Path, c.Name, c.Value,
            c.IsSession ? null : new DateTimeOffset(c.Expires.ToUniversalTime()),
            c.IsSecure, c.IsHttpOnly))
        .ToList();

    // ── El cierre ────────────────────────────────────────────────

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        try
        {
            _controller.Close();
        }
        catch (Exception ex) when (WebView2Browser.IsGone(ex))
        {
            // The browser had already gone by itself.
        }
    }

    private void Do(Action action)
    {
        if (_disposed)
            return;

        try
        {
            action();
        }
        catch (Exception ex) when (WebView2Browser.IsGone(ex) || ex is ArgumentException)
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
        catch (Exception ex) when (WebView2Browser.IsGone(ex))
        {
            return default;
        }
    }
}
