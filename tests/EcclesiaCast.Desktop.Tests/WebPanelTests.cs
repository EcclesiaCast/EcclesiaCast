using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The web panel of the operator's window over a browser of pretend: what it
/// asks the browser for, who has the keyboard, and what happens when the
/// browser fails. The real one is in EcclesiaCast.Desktop.Windows.Tests.
/// </summary>
[Collection("Programa")]
public sealed class WebPanelTests
{
    private const uint Red = 0xFFFF0000;

    private sealed class Opened : IDisposable
    {
        private readonly MainWindowTests.OpenWindow _open;

        public Opened(string? address = "ecclesiacast.org", bool open = true, Exception? fails = null)
        {
            Browsers.Fails = fails;
            _open = new MainWindowTests.OpenWindow();
            _open.Window.AttachWebBrowser(Browsers);
            if (!open)
                return;

            Vm.IsWebPanelOpen = true;
            Settle();
            if (address is not null)
            {
                Panel.Open(address);
                Settle();
            }
        }

        public FakeWebBrowsers Browsers { get; } = new();
        public FakeWebBrowser Browser => Browsers.Last;
        public Views.MainWindow Window => _open.Window;
        public MainViewModel Vm => _open.Vm;
        public WebPanel Panel => Window.WebPanelView!;
        public WebPageSurface Page => Named<WebPageSurface>("Page");

        public T Named<T>(string name) where T : Control => Panel.FindControl<T>(name)!;

        public string? Cover => Named<Border>("PlaceholderCover").IsVisible ? Named<TextBlock>("Placeholder").Text : null;

        /// <summary>A pixel of the page, as a point of the window.</summary>
        public Point At(double x, double y)
        {
            var area = Page.PageArea;
            var here = new Point(area.X + x * area.Width / 1920, area.Y + y * area.Height / 1080);
            return Page.TranslatePoint(here, Window)!.Value;
        }

        public void ClickPage(double x = 960, double y = 540, MouseButton button = MouseButton.Left)
        {
            TestMouse.Click(Window, At(x, y), button);
            Settle();
        }

        public void Press(string name)
        {
            Named<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
        }

        public void Dispose() => _open.Dispose();
    }

    private static void Settle() => ScreenBenchTests.Settle();

    // ── Que esté sólo donde hay navegador ────────────────────────

    [AvaloniaFact]
    public void Without_a_browser_there_is_no_panel_and_no_button()
    {
        using var open = new MainWindowTests.OpenWindow(platform: new AvaloniaPlatformInfo());
        open.Window.AttachWebBrowser(null);
        Settle();

        Assert.Null(open.Window.WebPanelView);
        Assert.Empty(open.Window.GetVisualDescendants().OfType<WebPanel>());
        Assert.False(open.Vm.HasWebPanel);
    }

    [AvaloniaFact]
    public void A_system_with_a_browser_shows_the_buttons()
    {
        var here = new AvaloniaPlatformInfo(new SystemParts { Web = new FakeWebBrowsers() });

        Assert.True(here.IsAvailable(Feature.WebPanel));
        Assert.False(new AvaloniaPlatformInfo().IsAvailable(Feature.WebPanel));
    }

    // ── Abrir, cerrar y proyectar ────────────────────────────────

    [AvaloniaFact]
    public void The_browser_is_made_the_first_time_the_panel_opens()
    {
        using var web = new Opened(open: false);
        Assert.Empty(web.Browsers.Made);
        Assert.False(web.Panel.IsVisible);

        web.Vm.IsWebPanelOpen = true;
        Settle();

        Assert.Single(web.Browsers.Made);
        Assert.True(web.Panel.IsVisible);
        Assert.Equal(Textos.Web_Panel_Vacio, web.Cover);
    }

    [AvaloniaFact]
    public void An_address_asked_before_the_browser_is_ready_waits_for_it()
    {
        using var web = new Opened(open: false);

        web.Vm.IsWebPanelOpen = true;
        web.Panel.Open("google.com");
        Settle();

        Assert.Equal(["https://google.com/"], web.Browser.Asked);
        Assert.Null(web.Cover);
    }

    [AvaloniaFact]
    public void Closed_it_stops_drawing_unless_the_page_is_live()
    {
        using var web = new Opened();
        web.Vm.ToggleWebLiveCommand.Execute(null);
        Settle();
        Assert.True(web.Vm.IsWebLive);
        Assert.True(web.Named<Button>("StopLiveButton").IsVisible);
        Assert.False(web.Named<Button>("LiveButton").IsVisible);

        web.Vm.CloseWebCommand.Execute(null);
        Settle();
        Assert.False(web.Panel.IsVisible);
        Assert.True(web.Browser.IsVisible);

        web.Vm.ToggleWebLiveCommand.Execute(null);
        Settle();
        Assert.False(web.Browser.IsVisible);

        web.Vm.IsWebPanelOpen = true;
        Settle();
        Assert.True(web.Browser.IsVisible);
        Assert.Single(web.Browsers.Made);
    }

    [AvaloniaFact]
    public void Closing_the_window_ends_the_browser()
    {
        var web = new Opened();
        web.Browser.Draw(Red);
        Settle();
        Assert.NotNull(WebLiveFeed.Source);

        web.Dispose();

        Assert.True(web.Browser.IsDisposed);
        Assert.Null(WebLiveFeed.Source);
        Assert.Null(web.Vm.WebHost);
    }

    [AvaloniaFact]
    public void The_page_is_drawn_in_the_panel_and_asks_for_the_next_picture()
    {
        using var web = new Opened();
        web.Browser.Draw(Red);
        Settle();
        Assert.Equal(1, web.Browser.Shown);

        var at = web.At(960, 540);
        var frame = web.Window.CaptureRenderedFrame()!;
        var width = frame.PixelSize.Width;
        var pixels = Frames.Pixels(frame);
        var i = ((int)at.Y * width + (int)at.X) * 4;
        Assert.Equal((0, 0, 255), (pixels[i], pixels[i + 1], pixels[i + 2]));
    }

    // ── La barra ─────────────────────────────────────────────────

    [AvaloniaFact]
    public void The_bar_moves_and_zooms_the_page()
    {
        using var web = new Opened();
        Assert.False(web.Named<Button>("BackButton").IsEnabled);
        web.Browser.CanGoBack = true;
        web.Browser.Arrive("https://ecclesiacast.org/novedades", "Novedades");

        Assert.True(web.Named<Button>("BackButton").IsEnabled);
        Assert.False(web.Named<Button>("ForwardButton").IsEnabled);
        Assert.Equal("https://ecclesiacast.org/novedades", web.Named<TextBox>("AddressBox").Text);
        Assert.Equal("Novedades", web.Panel.CurrentTitle);

        web.Press("BackButton");
        web.Press("ReloadButton");
        Assert.Equal(["back", "reload"], web.Browser.Asked.Skip(1));

        web.Press("ZoomInButton");
        Assert.Equal(1.1, web.Browser.Zoom, 3);
        Assert.Equal("110 %", web.Named<TextBlock>("ZoomText").Text);
        for (var i = 0; i < 15; i++)
            web.Press("ZoomOutButton");
        Assert.Equal(0.25, web.Browser.Zoom, 3);
    }

    [AvaloniaFact]
    public void The_address_box_goes_to_the_page_with_enter_and_back_with_escape()
    {
        using var web = new Opened();
        var box = web.Named<TextBox>("AddressBox");

        TestMouse.Click(web.Window, box.TranslatePoint(new Point(20, 10), web.Window)!.Value);
        Settle();
        Assert.True(box.IsKeyboardFocusWithin);
        Assert.Equal(box.Text, box.SelectedText);

        web.Window.KeyTextInput("otra cosa");
        web.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Settle();
        Assert.Equal("https://ecclesiacast.org/", box.Text);
        Assert.True(web.Vm.IsWebPanelOpen);

        web.Window.KeyTextInput("google.com");
        web.Window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Settle();
        Assert.Equal("https://google.com/", web.Browser.Asked[^1]);
        Assert.True(web.Browser.HasFocus);
    }

    // ── El teclado ───────────────────────────────────────────────

    [AvaloniaFact]
    public void While_the_page_is_typed_in_only_the_emergency_keys_are_the_windows()
    {
        using var web = new Opened();
        var all = web.Window.KeyBindings.Count;
        Assert.False(web.Panel.HasKeyboardInside);

        web.ClickPage();
        Assert.True(web.Browser.HasFocus);
        Assert.True(web.Panel.HasKeyboardInside);
        Assert.Equal(
            [Key.F1, Key.F2, Key.F3, Key.F4],
            web.Window.KeyBindings.Select(b => b.Gesture.Key).Order());

        // The browser has the keys: it offers them.
        const int f1 = 0x70, f5 = 0x74;
        Assert.True(web.Browser.Press(f1).Handled);
        Assert.True(web.Vm.IsBlackActive);
        Assert.False(web.Browser.Press(f5).Handled);
        web.Browser.Press(f1);
        Assert.False(web.Vm.IsBlackActive);

        // Anything else of the window that is pressed gets the keyboard back.
        TestMouse.Click(web.Window, web.Named<TextBlock>("ZoomText").TranslatePoint(new Point(2, 2), web.Window)!.Value);
        Settle();
        Assert.False(web.Browser.HasFocus);
        Assert.False(web.Panel.HasKeyboardInside);
        Assert.Equal(all, web.Window.KeyBindings.Count);
    }

    [AvaloniaFact]
    public void Closing_the_panel_gives_the_keyboard_back()
    {
        using var web = new Opened();
        var all = web.Window.KeyBindings.Count;
        web.ClickPage();

        web.Vm.CloseWebCommand.Execute(null);
        Settle();

        Assert.False(web.Browser.HasFocus);
        Assert.Equal(all, web.Window.KeyBindings.Count);
    }

    [AvaloniaFact]
    public void The_tour_takes_every_key_and_gives_them_all_back()
    {
        using var web = new Opened();
        var all = web.Window.KeyBindings.Count;
        web.ClickPage();

        web.Window.StartWelcomeTour();
        Settle();
        Assert.Empty(web.Window.KeyBindings);
        Assert.False(web.Browser.HasFocus);

        web.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Settle();
        Assert.False(web.Window.TourLayer.IsRunning);
        Assert.Equal(all, web.Window.KeyBindings.Count);
    }

    [AvaloniaFact]
    public void Alt_F4_with_the_page_typing_closes_the_program()
    {
        using var web = new Opened();
        var closed = false;
        web.Window.Closed += (_, _) => closed = true;

        Assert.True(web.Browser.Press(0x73, alt: true).Handled);
        Settle();

        Assert.True(closed);
        Assert.True(web.Browser.IsDisposed);
    }

    // ── El mouse ─────────────────────────────────────────────────

    [AvaloniaFact]
    public void The_mouse_goes_to_the_same_pixel_of_the_page()
    {
        using var web = new Opened();
        web.Browser.Mouse.Clear();

        web.ClickPage(300, 200);
        web.Window.MouseMove(web.At(1500, 900));
        web.Window.MouseWheel(web.At(1500, 900), new Vector(0, -1));
        Settle();

        var down = Assert.Single(web.Browser.Mouse, m => m.Action == WebMouseAction.Down);
        Assert.Equal(WebMouseButton.Left, down.Button);
        Assert.InRange(down.X, 296, 304);
        Assert.InRange(down.Y, 196, 204);
        Assert.Single(web.Browser.Mouse, m => m is { Action: WebMouseAction.Up, Button: WebMouseButton.Left });
        var wheel = Assert.Single(web.Browser.Mouse, m => m.Action == WebMouseAction.Wheel);
        Assert.Equal(-120, wheel.Wheel);
        Assert.InRange(wheel.X, 1496, 1504);

        // The arrow of the screen follows it, and goes when the mouse leaves.
        Assert.InRange(WebLiveFeed.Pointer!.Value.X, 0.77, 0.79);
        web.Window.MouseMove(new Point(2, 2));
        Settle();
        Assert.Null(WebLiveFeed.Pointer);
        Assert.Equal(WebMouseAction.Leave, web.Browser.Mouse[^1].Action);

        // The page is said to be where the pixel pressed is under the mouse.
        var at = web.At(300, 200);
        Assert.InRange(web.Browser.Place!.Value.X, at.X - 305, at.X - 295);
    }

    // ── El clic derecho ──────────────────────────────────────────

    private static string[] Rows(Opened web) =>
        web.Panel.OpenMenu!.Items.OfType<MenuItem>().Select(i => (string)i.Header!).ToArray();

    [AvaloniaFact]
    public void The_right_click_menu_has_the_rows_of_WPF()
    {
        using var web = new Opened();
        web.ClickPage(button: MouseButton.Right);

        web.Browser.RightClick(new WebMenuTarget("https://ecclesiacast.org/a", null, "unas palabras", web.Browser.Address));
        Settle();

        Assert.Equal(
            ["Abrir vínculo", "Copiar vínculo", "Copiar", "Atrás", "Adelante", "Recargar"], Rows(web));
        // The arrows and Esc are the menu's while it is open.
        Assert.False(web.Browser.HasFocus);
        web.Panel.OpenMenu!.Close();
        Settle();
        Assert.True(web.Browser.HasFocus);
    }

    [AvaloniaFact]
    public void Two_right_clicks_in_a_row_leave_one_menu_with_the_keyboard()
    {
        using var web = new Opened();
        web.ClickPage(button: MouseButton.Right);
        web.Browser.RightClick(new WebMenuTarget(null, null, null, web.Browser.Address));
        Settle();
        var first = web.Panel.OpenMenu!;

        web.Browser.RightClick(new WebMenuTarget(null, null, null, web.Browser.Address));
        Settle();

        Assert.False(first.IsOpen);
        Assert.True(web.Panel.OpenMenu!.IsOpen);
        Assert.False(web.Browser.HasFocus);
        web.Panel.OpenMenu!.Close();
        Settle();
        Assert.Null(web.Panel.OpenMenu);
        Assert.True(web.Browser.HasFocus);
    }

    [Theory]
    [InlineData("https://ecclesiacast.org/a", "https://otro.org/", true)]
    [InlineData("HTTP://otro.org/", "file:///C:/pagina.html", true)]
    [InlineData("file:///C:/otra.html", "file:///C:/pagina.html", true)]
    [InlineData("file:///C:/otra.html", "https://otro.org/", false)]
    [InlineData("file://servidor/otra.html", "file:///C:/pagina.html", false)]
    [InlineData("file:///C:/otra.html", "about:blank", false)]
    [InlineData("file:///C:/otra.html", null, false)]
    [InlineData("javascript:alert(1)", "https://otro.org/", false)]
    [InlineData("edge://settings", "file:///C:/pagina.html", false)]
    [InlineData("blob:https://otro.org/5bc1d2c9-40c0", "https://otro.org/", true)]
    [InlineData("blob:null/5bc1d2c9-40c0", "https://otro.org/", false)]
    [InlineData("blob:file:///C:/otra.html", "https://otro.org/", false)]
    [InlineData("data:text/html,hola", "https://otro.org/", false)]
    [InlineData("about:blank", "https://otro.org/", false)]
    [InlineData("", "https://otro.org/", false)]
    [InlineData(null, "https://otro.org/", false)]
    public void A_page_only_sends_the_panel_to_the_internet(string? link, string? page, bool may) =>
        Assert.Equal(may, WebLinks.MayOpen(link, page));

    [AvaloniaFact]
    public void A_link_to_a_file_of_this_computer_is_not_offered_to_open()
    {
        using var web = new Opened();
        web.Browser.RightClick(new WebMenuTarget("file:///C:/algo.html", null, null, "https://ecclesiacast.org/"));
        Settle();

        Assert.Equal(["Copiar vínculo", "Atrás", "Adelante", "Recargar"], Rows(web));
        web.Panel.OpenMenu!.Close();
        Settle();

        // Nor when the one that asks is a page of the internet inside one of this computer.
        web.Browser.RightClick(new WebMenuTarget("file:///C:/algo.html", null, null, "file:///C:/pagina.html", "https://ecclesiacast.org/"));
        Settle();
        Assert.DoesNotContain("Abrir vínculo", Rows(web));
        web.Panel.OpenMenu!.Close();
    }

    [AvaloniaFact]
    public void A_picture_can_be_added_and_the_one_of_Google_is_the_original()
    {
        using var web = new Opened();
        WebImageChosen? chosen = null;
        web.Panel.ImageChosen += (_, image) => chosen = image;

        void ChooseFirst(WebMenuTarget target)
        {
            chosen = null;
            web.Browser.RightClick(target);
            Settle();
            Assert.Equal("Agregar a medios", Rows(web)[0]);
            web.Panel.OpenMenu!.Items.OfType<MenuItem>().First().RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            web.Panel.OpenMenu?.Close();
            Settle();
        }

        ChooseFirst(new WebMenuTarget(null, "https://sitio.org/cruz.jpg", null, "https://sitio.org/"));
        Assert.Equal(new WebImageChosen("https://sitio.org/cruz.jpg", "https://sitio.org/"), chosen);

        ChooseFirst(new WebMenuTarget(
            "https://www.google.com/imgres?imgurl=https%3A%2F%2Fsitio.org%2Fgrande.jpg&imgrefurl=https%3A%2F%2Fsitio.org%2F",
            "https://encrypted-tbn0.gstatic.com/images?q=1", null, "https://www.google.com/search?udm=2&q=cruz"));
        Assert.Equal("https://sitio.org/grande.jpg", chosen!.Source);

        // Nothing under the mouse, on Google Images: the one that is open.
        web.Browser.ScriptResult = "\"{\\\"src\\\":\\\"https://sitio.org/abierta.png\\\",\\\"page\\\":null}\"";
        ChooseFirst(new WebMenuTarget(null, null, null, "https://www.google.com/search?udm=2&q=cruz"));
        Assert.Equal("https://sitio.org/abierta.png", chosen!.Source);
    }

    // ── Cuando algo falla ────────────────────────────────────────

    [AvaloniaFact]
    public void Without_the_runtime_it_says_so_and_can_be_tried_again()
    {
        using var web = new Opened(address: null, fails: new InvalidOperationException("no está"));
        Assert.Equal(Textos.Web_Panel_NoAbre, web.Cover);

        web.Browsers.Fails = null;
        web.Panel.Open("google.com");
        Settle();

        Assert.Equal(["https://google.com/"], web.Browser.Asked);
        Assert.Null(web.Cover);
    }

    [AvaloniaFact]
    public void A_page_that_crashed_comes_back_with_reload()
    {
        using var web = new Opened();

        web.Browser.Fail(WebFailure.PageCrashed);
        Settle();
        Assert.Equal(Textos.Web_Falla_Pagina, web.Cover);
        Assert.Equal(Textos.Web_Falla_Pagina_Estado, web.Vm.StatusText);

        web.Press("ReloadButton");
        Assert.Null(web.Cover);
        Assert.Equal("reload", web.Browser.Asked[^1]);
    }

    [AvaloniaFact]
    public void A_page_that_hangs_is_only_told()
    {
        using var web = new Opened();

        web.Browser.Fail(WebFailure.PageHung);

        Assert.Equal(Textos.Web_Falla_NoResponde, web.Vm.StatusText);
        Assert.Null(web.Cover);
        Assert.False(web.Browser.IsDisposed);
    }

    [AvaloniaFact]
    public void A_browser_that_went_away_is_made_again_once()
    {
        using var web = new Opened();
        var first = web.Browser;
        web.Panel.StartedAt -= WebPanel.FallsAgain;

        first.Fail(WebFailure.BrowserGone);
        Settle();
        Assert.True(first.IsDisposed);
        Assert.Equal(2, web.Browsers.Made.Count);
        Assert.Equal(["https://ecclesiacast.org/"], web.Browser.Asked);

        // Again a while later: it is not insisted on until the operator asks,
        // or a page that always throws it down would go on for ever.
        web.Panel.StartedAt -= WebPanel.FallsAgain + TimeSpan.FromMinutes(1);
        web.Browser.Fail(WebFailure.BrowserGone);
        Settle();
        Assert.Equal(2, web.Browsers.Made.Count);
        Assert.Equal(Textos.Web_Falla_Navegador, web.Cover);
        Assert.False(web.Panel.IsReady);

        web.Press("ReloadButton");
        Assert.Equal(3, web.Browsers.Made.Count);
        Assert.Equal(["https://ecclesiacast.org/"], web.Browser.Asked);
        Assert.Null(web.Cover);
    }

    [AvaloniaFact]
    public void A_browser_that_falls_live_leaves_its_last_picture_until_the_page_is_back()
    {
        using var web = new Opened();
        web.Vm.ToggleWebLiveCommand.Execute(null);
        web.Browser.Draw(Red);
        Settle();
        var last = WebLiveFeed.Source;
        Assert.NotNull(last);
        web.Panel.StartedAt -= WebPanel.FallsAgain;

        var changes = 0;
        void Count(object? sender, EventArgs e) => changes++;
        WebLiveFeed.SourceChanged += Count;
        web.Browser.Fail(WebFailure.BrowserGone);
        Settle();
        Assert.Equal(2, web.Browsers.Made.Count);
        Assert.True(web.Vm.IsWebLive);
        Assert.Same(last, WebLiveFeed.Source);

        // What it draws before it has a page is not the page.
        web.Browser.Address = null;
        web.Browser.Draw(0xFFFFFFFF);
        Settle();
        Assert.Same(last, WebLiveFeed.Source);
        Assert.Equal(1, web.Browser.Shown);
        Assert.Equal(0, changes);

        web.Browser.Arrive("https://ecclesiacast.org/", null);
        Assert.NotSame(last, WebLiveFeed.Source);
        Assert.Equal(1, changes);
        WebLiveFeed.SourceChanged -= Count;

        // Taken off by the operator with nobody behind, and the window closed, nothing is left.
        web.Browser.Fail(WebFailure.BrowserGone);
        Settle();
        Assert.NotNull(WebLiveFeed.Source);
        web.Dispose();
        Assert.Null(WebLiveFeed.Source);
    }

    [AvaloniaFact]
    public void After_a_fall_reload_brings_the_page_even_with_the_panel_closed_and_opened()
    {
        using var web = new Opened();
        web.Browser.Fail(WebFailure.BrowserGone);
        Settle();
        Assert.Equal(Textos.Web_Falla_Navegador, web.Cover);

        web.Vm.IsWebPanelOpen = false;
        Settle();
        web.Vm.IsWebPanelOpen = true;
        Settle();
        Assert.Equal(2, web.Browsers.Made.Count);

        web.Press("ReloadButton");
        Assert.Equal(["https://ecclesiacast.org/"], web.Browser.Asked);
        Assert.Null(web.Cover);
    }

    [AvaloniaFact]
    public void A_browser_that_falls_where_nobody_sees_it_waits_for_the_panel()
    {
        using var web = new Opened();
        // What a page made for itself is gone with the browser: the page that made it is the one to open.
        web.Browser.Arrive("blob:https://ecclesiacast.org/5bc1d2c9-40c0", null);
        web.Vm.IsWebPanelOpen = false;
        Settle();
        web.Panel.StartedAt -= WebPanel.FallsAgain;

        web.Browser.Fail(WebFailure.BrowserGone);
        Settle();
        Assert.Single(web.Browsers.Made);

        web.Vm.IsWebPanelOpen = true;
        Settle();
        Assert.Equal(2, web.Browsers.Made.Count);
        Assert.Equal(["https://ecclesiacast.org/"], web.Browser.Asked);
        Assert.Null(web.Cover);
    }

    [AvaloniaFact]
    public void A_browser_that_falls_while_typing_gives_the_keyboard_back()
    {
        using var web = new Opened();
        var all = web.Window.KeyBindings.Count;
        web.ClickPage();
        var fallen = web.Browser;
        Assert.True(web.Panel.HasKeyboardInside);

        fallen.Fail(WebFailure.BrowserGone);
        Settle();

        Assert.False(fallen.HasFocus);
        Assert.False(web.Panel.HasKeyboardInside);
        Assert.Equal(all, web.Window.KeyBindings.Count);
    }

    // ── Los textos ───────────────────────────────────────────────

    /// <summary>What the panel says is what WPF's says, word for word.</summary>
    [Fact]
    public void Its_words_are_the_ones_of_WPF()
    {
        var folder = Path.Combine(TextFileTests.Root, "src", "EcclesiaCast.App", "Controls");
        var wpf = File.ReadAllText(Path.Combine(folder, "WebPanel.xaml")).Replace("&#10;", "\n")
                  + File.ReadAllText(Path.Combine(folder, "WebPanel.xaml.cs")).Replace("\\n", "\n");
        string[] mine =
        [
            Textos.Web_Panel_Cerrar, Textos.Web_Panel_Cerrar_Ayuda, Textos.Web_Panel_Atras, Textos.Web_Panel_Atras_Ayuda,
            Textos.Web_Panel_Adelante, Textos.Web_Panel_Adelante_Ayuda, Textos.Web_Panel_Recargar,
            Textos.Web_Panel_Recargar_Ayuda, Textos.Web_Panel_Direccion, Textos.Web_Panel_Direccion_Ayuda,
            Textos.Web_Panel_Achicar, Textos.Web_Panel_Achicar_Ayuda, Textos.Web_Panel_Agrandar,
            Textos.Web_Panel_Agrandar_Ayuda, Textos.Web_Panel_Foto, Textos.Web_Panel_Foto_Ayuda, Textos.Web_Panel_EnVivo,
            Textos.Web_Panel_EnVivo_Ayuda, Textos.Web_Panel_DejarEnVivo, Textos.Web_Panel_DejarEnVivo_Ayuda,
            Textos.Web_Panel_Puntero, Textos.Web_Panel_Puntero_Ayuda, Textos.Web_Panel_Guardar,
            Textos.Web_Panel_Guardar_Ayuda, Textos.Web_Panel_Vacio, Textos.Web_Panel_NoAbre, Textos.Web_Menu_Agregar,
            Textos.Web_Menu_AbrirVinculo, Textos.Web_Menu_CopiarVinculo, Textos.Web_Menu_Copiar, Textos.Web_Imagenes_Caja,
            Textos.Web_Imagenes_Caja_Ayuda, Textos.Web_Imagenes_Libres, Textos.Web_Imagenes_Libres_Ayuda,
            Textos.Web_Imagenes_Buscar, Textos.Web_Imagenes_Buscar_Ayuda, Textos.Web_Imagenes_Gif,
            Textos.Web_Imagenes_Gif_Ayuda, Textos.Web_Imagenes_AgregarAbierta, Textos.Web_Imagenes_AgregarAbierta_Ayuda,
            Textos.Web_Imagenes_Pista,
        ];

        Assert.All(mine, text => Assert.Contains(text.Replace("\r\n", "\n"), wpf, StringComparison.Ordinal));
        // And the script that finds the picture opened in Google.
        static string Bare(string script) => Regex.Replace(script, @"\s+", " ");
        Assert.Contains(Bare(WebPanel.OpenImageScript), Bare(wpf), StringComparison.Ordinal);
    }
}
