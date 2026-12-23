using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Web;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;
using Serilog;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// A web page in the place of the slide grid (App/Controls/WebPanel.xaml.cs in
/// WPF). The browser is the system's (<see cref="IWebBrowserFactory"/>) and
/// draws in no window: its pictures come through <see cref="WebLiveFeed"/>,
/// here and on the screen alike. What to do with the page is MainViewModel's.
/// </summary>
public sealed partial class WebPanel : UserControl, IWebPageHost
{
    /// <summary>A browser that falls this soon is not started again by itself.</summary>
    internal static readonly TimeSpan FallsAgain = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Nor one that was already started by itself and did not last this long: a
    /// page that throws it down every minute would come and go on the screen for ever.
    /// </summary>
    internal static readonly TimeSpan HoldsUp = TimeSpan.FromMinutes(10);

    private readonly IWebBrowserFactory _factory;
    private IWebBrowser? _browser;
    private Task? _starting;
    private Uri? _pending;
    private Uri? _lastAsked;
    private bool _open;
    private bool _keepAlive;
    private bool _shut;
    private Window? _window;

    /// <summary>
    /// The page is where the operator is typing. Kept apart from what the
    /// browser says, which goes false when another program or a dialog comes
    /// to the front: on the way back the page gets the keyboard again.
    /// </summary>
    private bool _pageTyping;

    public WebPanel(IWebBrowserFactory factory)
    {
        _factory = factory;
        InitializeComponent();
        IsVisible = false;
        Placeholder.Text = Textos.Web_Panel_Vacio;
        Page.KeyboardWanted += (_, _) => TypeInPage();
        // Tab from the bar gets into the page.
        Page.GotFocus += (_, e) =>
        {
            if (e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional)
                TypeInPage();
        };
        AddressBox.AddHandler(PointerPressedEvent, AddressBox_PointerPressed, RoutingStrategies.Tunnel);
        AddressBox.GotFocus += (_, _) => AddressBox.SelectAll();
        AddressBox.KeyDown += AddressBox_KeyDown;
        AddressBox.PropertyChanged += OnBoxChanged;
        ImageQueryBox.PropertyChanged += OnBoxChanged;
        UpdateButtons();
        ShowZoom();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _window = TopLevel.GetTopLevel(this) as Window;
        if (_window is null)
            return;

        // Anything of the window that is pressed takes the keyboard back from
        // the page: the browser has it, and Windows would leave it there.
        _window.AddHandler(PointerPressedEvent, OnWindowPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        _window.Activated += OnWindowActivated;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_window is null)
            return;

        _window.RemoveHandler(PointerPressedEvent, OnWindowPressed);
        _window.Activated -= OnWindowActivated;
        _window = null;
    }

    // ── Estado: abierto, vivo pero oculto, o apagado ─────────────

    /// <summary>
    /// Shows the panel, hides it, or hides it keeping the page alive because
    /// it is being projected. Hidden and not projected, the browser stops
    /// drawing.
    /// </summary>
    public void SetState(bool open, bool keepAlive)
    {
        _open = open;
        _keepAlive = keepAlive;
        IsVisible = open;
        if (!open)
        {
            LeavePage();
            WebLiveFeed.SetPointer(null);
        }

        if (_browser is { } browser && browser.IsVisible != (open || keepAlive))
            browser.IsVisible = open || keepAlive;
        if (open)
            EnsureStarted();
        KeyboardFocusChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// True while the keyboard is typing into the page or a box of the bar.
    /// The window's own shortcuts must stay out of the way then.
    /// </summary>
    public bool HasKeyboardInside =>
        _open && (AddressBox.IsKeyboardFocusWithin || ImageQueryBox.IsKeyboardFocusWithin || _pageTyping);

    /// <summary>Raised when <see cref="HasKeyboardInside"/> may have changed.</summary>
    public event EventHandler? KeyboardFocusChanged;

    /// <summary>A key pressed inside the page, offered to the window first.</summary>
    public event EventHandler<WebKeyPressed>? PageKeyPressed;

    /// <summary>Ends the browser and its processes: the window closed.</summary>
    public void Shut()
    {
        _shut = true;
        _pageTyping = false;
        DropBrowser();
    }

    // ── IWebPageHost ─────────────────────────────────────────────

    public event EventHandler<WebImageChosen>? ImageChosen;

    public bool IsReady => _browser is not null;

    public string? CurrentAddress => _browser?.Address;

    public string? CurrentTitle
    {
        get
        {
            var title = _browser?.Title;
            // A page with no title reports its own address as one.
            return string.IsNullOrWhiteSpace(title) || title == CurrentAddress ? null : title.Trim();
        }
    }

    public void Open(string address)
    {
        if (AddressInput.Resolve(address) is { } uri)
            GoTo(uri);
    }

    public async Task<bool> CaptureAsync(string pngPath)
    {
        if (_browser is not { } browser)
            return false;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(pngPath)!);
            await using var file = File.Create(pngPath);
            await browser.CapturePngAsync(file);
            return true;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo sacar la foto de la página");
            TryDelete(pngPath);
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // A half written file of a photo that failed: it does not matter.
        }
    }

    // ── El navegador, creado la primera vez ──────────────────────

    /// <summary>Creates the browser the first time the panel is needed, not when the program starts.</summary>
    private void EnsureStarted()
    {
        if (!_shut && _browser is null)
            _starting ??= StartAsync();
    }

    /// <summary>When the browser there is now started (the tests move it back).</summary>
    internal DateTime StartedAt { get; set; }

    /// <summary>The browser there is now was started because the one before fell, not by the operator.</summary>
    private bool _madeByItself;

    private async Task StartAsync()
    {
        // Never finished before the caller has kept the task.
        await Task.Yield();
        try
        {
            var window = TopLevel.GetTopLevel(this)?.TryGetPlatformHandle()?.Handle ?? 0;
            var browser = await _factory.CreateAsync(window, WebPageSurface.PageWidth, WebPageSurface.PageHeight);
            if (_shut)
            {
                browser.Dispose();
                return;
            }

            _browser = browser;
            StartedAt = DateTime.UtcNow;
            browser.PageChanged += (_, _) => OnPageChanged();
            browser.ZoomChanged += (_, _) => ShowZoom();
            browser.MenuRequested += OnMenuRequested;
            browser.Failed += OnFailed;
            browser.FocusChanged += OnBrowserFocusChanged;
            browser.KeyPressed += (_, e) => PageKeyPressed?.Invoke(this, e);
            WebLiveFeed.Attach(browser);
            Page.Browser = browser;
            browser.IsVisible = _open || _keepAlive;

            if (_pending is { } uri)
            {
                _pending = null;
                Navigate(browser, uri);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "No se pudo iniciar el navegador del panel web");
            DropBrowser(hold: _keepAlive);
            Cover(Textos.Web_Panel_NoAbre);
        }
        finally
        {
            _starting = null;
        }
    }

    /// <param name="hold">What it was showing stays on the screen.</param>
    private void DropBrowser(bool hold = false)
    {
        if (!hold)
            WebLiveFeed.Detach();
        if (_browser is not { } browser)
            return;

        _browser = null;
        Page.Browser = null;
        if (hold)
            WebLiveFeed.Hold();
        browser.Dispose();
        UpdateButtons();
        ShowZoom();
    }

    /// <summary>
    /// What stopped working is said here and in the status bar, since the
    /// panel may be closed with the page on the screen. A page that crashed
    /// comes back with ⟳; a browser that went away is made again by itself,
    /// with the same page.
    /// </summary>
    private void OnFailed(object? sender, WebFailure failure)
    {
        if (!ReferenceEquals(sender, _browser))
            return;

        switch (failure)
        {
            case WebFailure.PageHung:
                Say(Textos.Web_Falla_NoResponde);
                break;

            case WebFailure.PageCrashed:
                Cover(Textos.Web_Falla_Pagina);
                Say(Textos.Web_Falla_Pagina_Estado);
                break;

            case WebFailure.BrowserGone:
                GiveKeyboardBack();
                var again = DateTime.UtcNow - StartedAt >= (_madeByItself ? HoldsUp : FallsAgain);
                DropBrowser(hold: _keepAlive);
                if (!_open && !_keepAlive)
                {
                    // Nobody sees it, and opened now it could start to sound
                    // by itself: it comes back when the panel is opened.
                    _pending = _lastAsked;
                }
                else if (again && _lastAsked is { } page)
                {
                    Say(Textos.Web_Falla_Navegador_Vuelve);
                    GoTo(page);
                    _madeByItself = true;
                }
                else
                {
                    // ⟳ or the address box start another one.
                    Cover(Textos.Web_Falla_Navegador);
                    Say(Textos.Web_Falla_Navegador_Estado);
                }

                break;
        }
    }

    /// <summary>
    /// The browser went away with the keyboard: Windows gives it to nobody, and
    /// not even F1 to F4 would reach the window.
    /// </summary>
    private void GiveKeyboardBack()
    {
        if (!_pageTyping)
            return;

        // With another window in front it is not to be taken from it: this one gets it on the way back.
        if (_window is { IsActive: true })
            LeavePage();
        else
            SetPageTyping(false);
    }

    private void Say(string text)
    {
        if (DataContext is MainViewModel vm)
            vm.StatusText = text;
    }

    private void Cover(string text)
    {
        Placeholder.Text = text;
        PlaceholderCover.IsVisible = true;
    }

    // ── La página ────────────────────────────────────────────────

    private void GoTo(Uri uri)
    {
        _madeByItself = false;
        _lastAsked = uri;
        if (_browser is { } browser)
        {
            Navigate(browser, uri);
            return;
        }

        _pending = uri;
        EnsureStarted();
    }

    private void Navigate(IWebBrowser browser, Uri uri)
    {
        PlaceholderCover.IsVisible = false;
        browser.Navigate(uri.AbsoluteUri);
        AddressBox.Text = uri.AbsoluteUri;
    }

    private void OnPageChanged()
    {
        if (CurrentAddress is { } address)
        {
            if (Uri.TryCreate(address, UriKind.Absolute, out var uri) && WebLinks.Lasts(uri))
                _lastAsked = uri;
            if (!AddressBox.IsKeyboardFocusWithin)
                AddressBox.Text = address;
        }

        UpdateButtons();
        ShowZoom();
    }

    private void UpdateButtons()
    {
        BackButton.IsEnabled = _browser?.CanGoBack == true;
        ForwardButton.IsEnabled = _browser?.CanGoForward == true;
    }

    // ── La barra ─────────────────────────────────────────────────

    private void Back_Click(object? sender, RoutedEventArgs e) => _browser?.GoBack();

    private void Forward_Click(object? sender, RoutedEventArgs e) => _browser?.GoForward();

    private void Reload_Click(object? sender, RoutedEventArgs e) => Reload();

    private void Reload()
    {
        if (_lastAsked is null)
            return;

        // After the browser went away, ⟳ brings another one with the same
        // page. Closing and opening the panel may have made one already, blank.
        if (_browser?.Address is null)
        {
            GoTo(_lastAsked);
            return;
        }

        PlaceholderCover.IsVisible = false;
        _browser.Reload();
    }

    private void ZoomIn_Click(object? sender, RoutedEventArgs e) => ChangeZoom(+0.1);

    private void ZoomOut_Click(object? sender, RoutedEventArgs e) => ChangeZoom(-0.1);

    private void ChangeZoom(double delta)
    {
        if (_browser is null)
            return;

        _browser.Zoom = Math.Clamp(Math.Round(_browser.Zoom + delta, 2), 0.25, 5);
        ShowZoom();
    }

    private void ShowZoom() => ZoomText.Text = $"{Math.Round((_browser?.Zoom ?? 1) * 100):0} %";

    // ── La caja de dirección ─────────────────────────────────────

    /// <summary>The first click into the box selects everything, as in a browser; the next ones place the cursor.</summary>
    private void AddressBox_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (AddressBox.IsKeyboardFocusWithin || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        AddressBox.Focus();
        e.Handled = true;
    }

    private void AddressBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            AddressBox.Text = CurrentAddress ?? string.Empty;
            AddressBox.SelectAll();
            e.Handled = true;
            return;
        }

        if (e.Key != Key.Enter)
            return;

        e.Handled = true;
        if (AddressInput.Resolve(AddressBox.Text) is not { } uri)
            return;

        GoTo(uri);
        // The page takes the keyboard: the next thing typed is for it.
        TypeInPage();
    }

    private void OnBoxChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsKeyboardFocusWithinProperty)
            KeyboardFocusChanged?.Invoke(this, EventArgs.Empty);
    }

    // ── El teclado de la página ──────────────────────────────────

    private void TypeInPage()
    {
        if (_browser is null)
            return;

        // Nothing of the window keeps the caret while the page is typed in.
        Page.Focus();
        SetPageTyping(true);
        _browser.Focus();
    }

    /// <summary>The keyboard goes back to the window.</summary>
    internal void LeavePage()
    {
        SetPageTyping(false);
        _browser?.ReleaseFocus();
    }

    private void SetPageTyping(bool typing)
    {
        if (_pageTyping == typing)
            return;

        _pageTyping = typing;
        KeyboardFocusChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnWindowPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_pageTyping && !ReferenceEquals(e.Source, Page))
            LeavePage();
    }

    private void OnWindowActivated(object? sender, EventArgs e)
    {
        if (_pageTyping)
            _browser?.Focus();
    }

    private void OnBrowserFocusChanged(object? sender, EventArgs e)
    {
        if (_browser is not { } browser)
            return;

        if (browser.HasFocus)
            SetPageTyping(true);
        // Tab past the last link of the page. With the window behind another
        // one the keyboard is only away for a while.
        else if (_window is { IsActive: true } && _menu is null)
            SetPageTyping(false);
    }

    // ── El clic derecho ──────────────────────────────────────────

    /// <summary>The font that draws the signs in the ink of the words (Button.sign in the styles).</summary>
    private static readonly Avalonia.Media.FontFamily SignFont = new("Segoe UI Symbol, Apple Symbols"); // no se traduce

    private ContextMenu? _menu;

    /// <summary>For the tests: the menu open over the page.</summary>
    internal ContextMenu? OpenMenu => _menu;

    /// <summary>
    /// Right click on the page: our own menu, opened where the mouse is. On a
    /// Google Images result it offers «Agregar a medios» with the ORIGINAL
    /// picture: Google puts the address of the full-size file in the link of
    /// every result as soon as it is right-clicked.
    /// </summary>
    private void OnMenuRequested(object? sender, WebMenuTarget target)
    {
        if (_browser is not { } browser || !_open)
            return;

        var menu = new ContextMenu { Placement = PlacementMode.Pointer };

        void Add(string header, Action action, bool enabled = true, string? sign = null)
        {
            var item = new MenuItem { Header = header, IsEnabled = enabled };
            if (sign is not null)
                item.Icon = new TextBlock { Text = sign, FontFamily = SignFont };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }

        // The picture: the original from Google's link, or the picture's own address.
        WebImageChosen? chosen = null;
        var original = WebImages.FromImgres(target.Link);
        if (original is { } full)
            chosen = new WebImageChosen(full.Image, full.Page ?? target.Page);
        else if (target.ImageSource is { } source)
            chosen = new WebImageChosen(source, target.Page, IsThumbnail: WebImages.IsGoogleThumbnail(source));

        if (chosen is { IsThumbnail: true } or null && IsGoogleImages(target.Page))
        {
            // Over Google's own overlay the browser reports no picture at all,
            // or its small copy: the one that is open is looked for in the page.
            Add(Textos.Web_Menu_Agregar, async () =>
                ImageChosen?.Invoke(this, await FindOpenImageAsync() ?? chosen ?? new WebImageChosen(string.Empty, target.Page)),
                sign: "➕");
        }
        else if (chosen is not null)
        {
            Add(Textos.Web_Menu_Agregar, () => ImageChosen?.Invoke(this, chosen), sign: "➕");
        }

        if (target.Link is { } link && original is null)
        {
            if (WebLinks.MayOpen(link, target.Frame ?? target.Page))
                Add(Textos.Web_Menu_AbrirVinculo, () => browser.Navigate(link));
            Add(Textos.Web_Menu_CopiarVinculo, () => Copy(link));
        }

        if (!string.IsNullOrEmpty(target.Selection))
            Add(Textos.Web_Menu_Copiar, () => Copy(target.Selection));

        if (menu.Items.Count > 0)
            menu.Items.Add(new Separator());

        Add(Textos.Web_Panel_Atras, browser.GoBack, browser.CanGoBack, "◀");
        Add(Textos.Web_Panel_Adelante, browser.GoForward, browser.CanGoForward, "▶");
        Add(Textos.Web_Panel_Recargar, Reload, sign: "⟳");

        // Esc and the arrows are the menu's while it is open. A page that was
        // slow to answer may ask for two in a row: only the last one is open.
        var before = _menu;
        _menu = menu;
        before?.Close();
        browser.ReleaseFocus();
        menu.Closed += (_, _) =>
        {
            if (!ReferenceEquals(_menu, menu))
                return;

            _menu = null;
            if (_pageTyping)
                _browser?.Focus();
        };
        menu.Open(Page);
    }

    private void Copy(string text)
    {
        if (TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
            return;

        _ = CopyAsync();

        async Task CopyAsync()
        {
            try
            {
                await clipboard.SetTextAsync(text);
            }
            catch (Exception ex)
            {
                // Another program has the clipboard open for a moment.
                Log.Debug(ex, "No se pudo copiar desde la página");
            }
        }
    }

    // ── Las imágenes de Google ───────────────────────────────────

    /// <summary>The page is Google Images (its results, and the picture opened beside them).</summary>
    private static bool IsGoogleImages(string? address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri)
        && uri.Host.Contains("google.", StringComparison.OrdinalIgnoreCase)
        && (uri.Query.Contains("udm=2", StringComparison.Ordinal) || uri.Query.Contains("tbm=isch", StringComparison.Ordinal));

    /// <summary>
    /// The picture Google Images has opened beside its results: the biggest one
    /// in view that is not one of Google's own small copies. Its address is the
    /// original file, and the link around it is the page it came from. The same
    /// script as WPF's.
    /// </summary>
    internal const string OpenImageScript = """
        (() => {
          const small = s => !s || /^data:|encrypted-tbn/.test(s);
          let best = null, area = 0;
          for (const i of document.images) {
            const r = i.getBoundingClientRect(), s = i.currentSrc || i.src;
            if (small(s) || r.width < 200 || r.height < 150) continue;
            if (r.bottom <= 0 || r.top >= innerHeight || r.right <= 0 || r.left >= innerWidth) continue;
            if (r.width * r.height > area) { area = r.width * r.height; best = i; }
          }
          const link = best && best.closest('a');
          return JSON.stringify({ src: best ? (best.currentSrc || best.src) : null, page: link ? link.href : null });
        })()
        """;

    private async Task<WebImageChosen?> FindOpenImageAsync()
    {
        if (_browser is not { } browser)
            return null;

        try
        {
            // The script's result comes as JSON: a string, so quoted.
            var json = JsonSerializer.Deserialize<string>(await browser.RunScriptAsync(OpenImageScript));
            if (string.IsNullOrEmpty(json))
                return null;

            using var found = JsonDocument.Parse(json);
            return Text(found, "src") is { Length: > 0 } src
                ? new WebImageChosen(src, Text(found, "page") ?? browser.Address)
                : null;
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo buscar la imagen abierta en la página");
            return null;
        }

        static string? Text(JsonDocument document, string name) =>
            document.RootElement.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
    }

    /// <summary>«➕ Agregar la abierta»: the picture opened beside Google's results goes to the media bar.</summary>
    private async void AddOpenImage_Click(object? sender, RoutedEventArgs e) =>
        ImageChosen?.Invoke(this, await FindOpenImageAsync() ?? new WebImageChosen(string.Empty, CurrentAddress));
}
