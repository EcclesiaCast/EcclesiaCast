using System.Buffers.Binary;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Avalonia.Media.Imaging;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Windows.Web;
using EcclesiaCast.Presentation.Platform;
using Microsoft.Web.WebView2.Core;

namespace EcclesiaCast.Desktop.Windows.Tests;

/// <summary>The real browser of the web panel on Windows, without any window: pictures, mouse, failures and its end.</summary>
public sealed class WebView2BrowserTests(HiddenProgram program)
{
    private const int Width = 1920, Height = 1080;

    /// <summary>A page of this computer.</summary>
    private string Page(string body, string title = "Prueba")
    {
        var path = Path.Combine(program.Folder, Guid.NewGuid().ToString("N") + ".html");
        File.WriteAllText(path, $"<!doctype html><meta charset=utf-8><title>{title}</title><style>body{{margin:0}}</style>{body}");
        return new Uri(path).AbsoluteUri;
    }

    private static string Colour(string colour) => $"<body style='background:{colour}'></body>";

    private const string Moving = """
        <div id=d style='position:absolute;width:200px;height:200px;background:#00f'></div>
        <script>let n=0;(function f(){d.style.left=(n++%1500)+'px';requestAnimationFrame(f)})()</script>
        """;

    private async Task<WebView2Browser> Open(IWebBrowserFactory factory, string address)
    {
        var browser = (WebView2Browser)await factory.CreateAsync(program.Window, Width, Height);
        WebLiveFeed.Attach(browser);
        browser.Navigate(address);
        await Loaded(browser, address);
        return browser;
    }

    private static async Task Loaded(WebView2Browser browser, string address)
    {
        await HiddenProgram.Until(() => browser.Address == address, "llegar a " + address);
        for (var i = 0; i < 200 && await browser.RunScriptAsync("document.readyState") != "\"complete\""; i++)
            await Task.Delay(25);
    }

    private static void Close(WebView2Browser browser)
    {
        WebLiveFeed.Detach();
        browser.Dispose();
    }

    /// <summary>The colour in a point of the picture the views draw, 0xRRGGBB.</summary>
    private static int Pixel(int x, int y, bool small = false)
    {
        if ((small ? WebLiveFeed.SmallSource : WebLiveFeed.Source) is not WriteableBitmap picture)
            return -1;
        using var pixels = picture.Lock();
        var bytes = new byte[4];
        System.Runtime.InteropServices.Marshal.Copy(pixels.Address + y * pixels.RowBytes + x * 4, bytes, 0, 4);
        return BinaryPrimitives.ReadInt32LittleEndian(bytes) & 0xFFFFFF;
    }

    [Fact]
    public Task The_page_comes_out_as_pictures_whole_and_halved() => program.Run(async factory =>
    {
        var browser = await Open(factory, Page(Colour("#ff0000") + "<div style='position:absolute;left:1900px;top:1060px;width:20px;height:20px;background:#0000ff'></div>"));
        await HiddenProgram.Until(() => Pixel(960, 540) == 0xFF0000 && Pixel(1910, 1070) == 0x0000FF, "que la página salga entera");
        Assert.Equal(0xFF0000, Pixel(480, 270, small: true));
        Assert.Equal(0x0000FF, Pixel(955, 535, small: true));
        Assert.Equal("Prueba", browser.Title);

        // One pixel of the page is one of the picture, whatever the screen's scale.
        Assert.Equal("[1920,1080,1]", await browser.RunScriptAsync("[innerWidth,innerHeight,devicePixelRatio]"));

        // The last change arrives even when nothing else moves after it.
        await browser.RunScriptAsync("document.body.style.background='#00ff00'");
        await HiddenProgram.Until(() => Pixel(960, 540) == 0x00FF00, "que el cambio llegue");
        Close(browser);
    });

    /// <summary>The first picture may come before the panel has the browser in its hands.</summary>
    [Fact]
    public Task A_page_drawn_before_anybody_listens_is_seen() => program.Run(async factory =>
    {
        var browser = (WebView2Browser)await factory.CreateAsync(program.Window, Width, Height);
        var address = Page(Colour("#ff0000"));
        browser.Navigate(address);
        await Loaded(browser, address);
        await Task.Delay(500);

        WebLiveFeed.Attach(browser);
        await HiddenProgram.Until(() => Pixel(960, 540) == 0xFF0000, "que la página quieta se vea");
        await browser.RunScriptAsync("document.body.style.background='#00ff00'");
        await HiddenProgram.Until(() => Pixel(960, 540) == 0x00FF00, "que el cambio llegue");
        Close(browser);
    });

    [Fact]
    public Task Hidden_it_stops_drawing_and_goes_on_when_shown() => program.Run(async factory =>
    {
        var browser = await Open(factory, Page(Moving));
        var frames = 0;
        browser.FrameReady += _ => Interlocked.Increment(ref frames);
        await HiddenProgram.Until(() => frames > 10, "que la página se mueva");

        browser.IsVisible = false;
        await Task.Delay(500);
        frames = 0;
        await Task.Delay(700);
        Assert.InRange(frames, 0, 1);

        browser.IsVisible = true;
        await HiddenProgram.Until(() => frames > 10, "que vuelva a moverse");
        Close(browser);
    });

    [Fact]
    public Task The_mouse_presses_and_scrolls_wherever_the_page_is_in_the_window() => program.Run(async factory =>
    {
        var browser = await Open(factory, Page("""
            <div style='height:5000px'></div>
            <script>window.log=[];
            for (const k of ['mousedown','mouseup','dblclick']) addEventListener(k, e => log.push(k+' '+e.clientX+','+e.clientY+' '+e.button));
            </script>
            """));

        void Press(int x, int y, WebMouseAction action = WebMouseAction.Down)
        {
            browser.SendMouse(new WebMouseInput(WebMouseAction.Move, x, y));
            browser.SendMouse(new WebMouseInput(action, x, y, WebMouseButton.Left, Held: WebHeld.Left));
            browser.SendMouse(new WebMouseInput(WebMouseAction.Up, x, y, WebMouseButton.Left));
        }

        async Task<string> Log(int count)
        {
            for (var i = 0; i < 200 && int.Parse(await browser.RunScriptAsync("log.length")) < count; i++)
                await Task.Delay(25);
            return await browser.RunScriptAsync("log.splice(0).join('|')");
        }

        Press(300, 200);
        Assert.Equal("\"mousedown 300,200 0|mouseup 300,200 0\"", await Log(2));

        // Said to be somewhere else in the window, the page's pixels are still its own.
        browser.PlaceAt(-450, 220);
        Press(1500, 900);
        Assert.Equal("\"mousedown 1500,900 0|mouseup 1500,900 0\"", await Log(2));

        // Turned again every half second, as a person would: with the computer
        // busy the browser drops the first turn over a page that has just opened.
        for (var i = 0; i < 400 && await browser.RunScriptAsync("scrollY > 100") != "true"; i++)
        {
            if (i % 20 == 0)
                browser.SendMouse(new WebMouseInput(WebMouseAction.Wheel, 960, 540, Wheel: -240));
            await Task.Delay(25);
        }
        Assert.Equal("true", await browser.RunScriptAsync("scrollY > 100"));
        Close(browser);
    });

    [Fact]
    public Task A_new_window_opens_in_the_same_panel_and_back_returns() => program.Run(async factory =>
    {
        var other = Page(Colour("#0000ff"), "Otra");
        var first = Page($"<a href='{other}' target=_blank style='position:absolute;left:0;top:0;width:400px;height:400px'>ir</a>");
        var browser = await Open(factory, first);
        Assert.False(browser.CanGoBack);

        browser.SendMouse(new WebMouseInput(WebMouseAction.Move, 200, 200));
        browser.SendMouse(new WebMouseInput(WebMouseAction.Down, 200, 200, WebMouseButton.Left, Held: WebHeld.Left));
        browser.SendMouse(new WebMouseInput(WebMouseAction.Up, 200, 200, WebMouseButton.Left));
        await HiddenProgram.Until(() => browser is { Title: "Otra", CanGoBack: true }, "abrir el vínculo acá mismo");

        browser.GoBack();
        await HiddenProgram.Until(() => browser.Address == first && browser.CanGoForward, "volver atrás");
        Close(browser);
    });

    /// <summary>A PDF or a preview a page of the internet makes and opens in another tab. The «internet» is this computer.</summary>
    [Fact]
    public Task What_a_page_makes_for_itself_opens_in_the_same_panel() => program.Run(async factory =>
    {
        const string page = """
            <title>Primera</title><script>addEventListener('click',()=>open(URL.createObjectURL(new Blob(['<title>Hecha</title>'],{type:'text/html'}))))</script>
            """;
        using var server = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        server.Start();
        _ = Task.Run(async () =>
        {
            while (true)
            {
                using var client = await server.AcceptTcpClientAsync();
                await using var stream = client.GetStream();
                _ = await new StreamReader(stream, leaveOpen: true).ReadLineAsync();
                await stream.WriteAsync(System.Text.Encoding.ASCII.GetBytes(
                    $"HTTP/1.1 200 OK\r\nContent-Type: text/html\r\nContent-Length: {page.Length}\r\nConnection: close\r\n\r\n{page}"));
            }
        });

        var address = $"http://127.0.0.1:{((System.Net.IPEndPoint)server.LocalEndpoint).Port}/";
        var browser = await Open(factory, address);
        browser.SendMouse(new WebMouseInput(WebMouseAction.Move, 200, 5));
        browser.SendMouse(new WebMouseInput(WebMouseAction.Down, 200, 5, WebMouseButton.Left, Held: WebHeld.Left));
        browser.SendMouse(new WebMouseInput(WebMouseAction.Up, 200, 5, WebMouseButton.Left));

        await HiddenProgram.Until(() => browser.Title == "Hecha", "abrir lo que hizo la página");
        Assert.StartsWith("blob:" + address, browser.Address);
        Close(browser);
    });

    [Fact]
    public Task The_right_click_says_what_is_under_it_and_shows_no_menu_of_its_own() => program.Run(async factory =>
    {
        var browser = await Open(factory, Page("<a href='https://ecclesiacast.org/x' style='position:absolute;left:0;top:0;width:400px;height:400px'>ir</a>"));
        WebMenuTarget? asked = null;
        browser.MenuRequested += (_, target) => asked = target;

        browser.SendMouse(new WebMouseInput(WebMouseAction.Move, 200, 200));
        browser.SendMouse(new WebMouseInput(WebMouseAction.Down, 200, 200, WebMouseButton.Right, Held: WebHeld.Right));
        browser.SendMouse(new WebMouseInput(WebMouseAction.Up, 200, 200, WebMouseButton.Right));
        await HiddenProgram.Until(() => asked is not null, "que avise del clic derecho");

        Assert.Equal("https://ecclesiacast.org/x", asked!.Link);
        Assert.Equal(browser.Address, asked.Page);
        Close(browser);
    });

    [Fact]
    public Task A_key_of_the_program_held_down_is_not_the_pages_either() => program.Run(async factory =>
    {
        const int f3 = 0x72, f5 = 0x74;
        using var browser = (WebView2Browser)await factory.CreateAsync(program.Window, Width, Height);
        var offered = new List<int>();
        browser.KeyPressed += (_, key) =>
        {
            offered.Add(key.VirtualKey);
            key.Handled = key.VirtualKey == f3;
        };
        bool Press(int key, bool repeated = false) => browser.IsForProgram(key, repeated, alt: false, control: false, shift: false);

        Assert.True(Press(f3));
        Assert.True(Press(f3, repeated: true));
        Assert.False(Press(f5));
        Assert.False(Press(f5, repeated: true));
        Assert.Equal([f3, f5], offered);
    });

    [Fact]
    public Task Zoom_and_photo() => program.Run(async factory =>
    {
        var browser = await Open(factory, Page(Colour("#ff0000")));
        browser.Zoom = 1.5;
        for (var i = 0; i < 200 && await browser.RunScriptAsync("innerWidth") != "1280"; i++)
            await Task.Delay(25);
        Assert.Equal("1280", await browser.RunScriptAsync("innerWidth"));

        using var png = new MemoryStream();
        await browser.CapturePngAsync(png);
        png.Position = 0;
        using var photo = new Bitmap(png);
        Assert.Equal((Width, Height), (photo.PixelSize.Width, photo.PixelSize.Height));
        Close(browser);
    });

    [Fact]
    public Task A_page_that_crashes_is_told_and_comes_back_with_reload() => program.Run(async factory =>
    {
        var browser = await Open(factory, Page(Colour("#ff0000")));
        await HiddenProgram.Until(() => Pixel(960, 540) == 0xFF0000, "ver la página");
        WebFailure? failure = null;
        browser.Failed += (_, what) => failure = what;

        foreach (var (id, _) in browser.Processes.Where(p => p.Kind == CoreWebView2ProcessKind.Renderer))
            Process.GetProcessById(id).Kill();
        await HiddenProgram.Until(() => failure is not null, "avisar que se cayó");
        Assert.Equal(WebFailure.PageCrashed, failure);

        browser.Reload();
        await Loaded(browser, browser.Address!);
        await browser.RunScriptAsync("document.body.style.background='#00ff00'");
        await HiddenProgram.Until(() => Pixel(960, 540) == 0x00FF00, "volver a verla");
        Close(browser);
    });

    [Fact]
    public Task A_browser_that_goes_away_is_told_and_another_can_be_made() => program.Run(async factory =>
    {
        var browser = await Open(factory, Page(Colour("#ff0000")));
        WebFailure? failure = null;
        browser.Failed += (_, what) => failure = what;

        foreach (var (id, _) in browser.Processes.Where(p => p.Kind == CoreWebView2ProcessKind.Browser))
            Process.GetProcessById(id).Kill();
        await HiddenProgram.Until(() => failure == WebFailure.BrowserGone, "avisar que se fue");

        // Nothing it is asked now may throw: the panel asks before it knows.
        browser.Reload();
        browser.GoBack();
        browser.SendMouse(new WebMouseInput(WebMouseAction.Move, 5, 5));
        browser.IsVisible = false;
        Assert.False(browser.CanGoBack);
        Close(browser);

        browser = await Open(factory, Page(Colour("#0000ff")));
        await HiddenProgram.Until(() => Pixel(960, 540) == 0x0000FF, "ver la página en el navegador nuevo");
        Close(browser);
    });

    /// <summary>The card of a computer that wakes up may take a while: the picture comes back all the same.</summary>
    [Fact]
    public Task A_card_that_takes_a_while_to_come_back_is_waited_for() => program.Run(async factory =>
    {
        using (var card = new Direct3D())
            Assert.False(card.IsGone);

        var browser = await Open(factory, Page(Colour("#ff0000")));
        await HiddenProgram.Until(() => Pixel(960, 540) == 0xFF0000, "ver la página");

        var tries = 0;
        browser.BeforeCapture = () =>
        {
            if (++tries < 3)
                throw new System.Runtime.InteropServices.COMException("la placa no volvió");
        };
        browser.OnCaptureLost();
        await HiddenProgram.Until(() => tries == 3, "probar hasta que vuelva");

        await browser.RunScriptAsync("document.body.style.background='#00ff00'");
        await HiddenProgram.Until(() => Pixel(960, 540) == 0x00FF00, "volver a verla");
        Close(browser);
    });

    [Fact]
    public Task Closed_it_leaves_no_process_alive() => program.Run(async factory =>
    {
        var browser = await Open(factory, Page(Moving));
        var ids = browser.Processes.Select(p => p.Id).ToList();
        Assert.True(ids.Count >= 3);
        Assert.True(Directory.Exists(factory.UserDataFolder));

        Close(browser);

        await HiddenProgram.Until(() => ids.All(HasEnded), "terminar sus procesos");
        browser.Dispose();
        browser.Navigate("about:blank");
    });

    internal static bool HasEnded(int id)
    {
        try
        {
            using var process = Process.GetProcessById(id);
            return process.HasExited || process.ProcessName != "msedgewebview2";
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    /// <summary>The same browser as WPF's: its options are written the same.</summary>
    [Fact]
    public void It_starts_with_the_options_of_WPF()
    {
        var folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "EcclesiaCast.slnx")))
            folder = Path.GetDirectoryName(folder)!;
        var wpf = File.ReadAllText(Path.Combine(folder, "src", "EcclesiaCast.App", "Services", "WebViewProfile.cs"));

        var options = string.Concat(Regex.Matches(wpf[wpf.IndexOf("AdditionalBrowserArguments", StringComparison.Ordinal)..wpf.IndexOf("});", StringComparison.Ordinal)], "\"([^\"]*)\"")
            .Select(m => m.Groups[1].Value));

        Assert.Equal(WebView2Factory.BrowserArguments, options);
        Assert.Contains("\"EcclesiaCast\", \"browser\"", wpf, StringComparison.Ordinal);
        Assert.Equal(Path.Combine("x", "browser"), new WebView2Factory("x").UserDataFolder);
    }
}
