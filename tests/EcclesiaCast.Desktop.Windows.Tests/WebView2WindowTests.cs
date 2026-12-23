using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Controls.Embedding;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Windows.Web;
using EcclesiaCast.Presentation.Platform;
using Microsoft.Web.WebView2.Core;

namespace EcclesiaCast.Desktop.Windows.Tests;

/// <summary>
/// The real browser in a window of its own, inside one that is never shown:
/// YouTube's player with a page of this computer in its place. Nothing here
/// goes to the internet or to the person's profile.
/// </summary>
public sealed class WebView2WindowTests(HiddenProgram program)
{
    /// <summary>What YouTube's page would do, without YouTube: says where it is and writes down what it is asked.</summary>
    private const string Player = """
        <!doctype html><meta charset=utf-8><title>Prueba</title><script>
        let at = 0, playing = 1; const asked = [];
        const say = text => chrome.webview.postMessage(text);
        const note = name => (...values) => asked.push(name + '(' + values.join(',') + ')');
        window.ec = { play: () => playing = 1, pause: () => playing = 0, seek: s => at = s, blur: note('blur'), veil: note('veil'),
          hint: note('hint'), mute: note('mute'), unmute: note('unmute'), setMaster: note('setMaster') };
        setInterval(() => { at += playing * 0.05; say('t ' + at + ';200;' + playing) }, 50);
        </script>
        """;

    /// <summary>The output's control in a window with Windows' own controls, not shown.</summary>
    private static EmbeddableControlRoot Root(Control content)
    {
        var root = new EmbeddableControlRoot { Content = content };
        HiddenProgram.MoveWindow(root.TryGetPlatformHandle()!.Handle, 0, 0, 1920, 1080, false);
        root.Prepare();
        root.StartRendering();
        Assert.False(HiddenProgram.IsWindowVisible(root.TryGetPlatformHandle()!.Handle));
        return root;
    }

    private static MediaItem Video(string id) => new() { Id = 7, Name = "Video", Type = MediaType.YouTube, YouTubeId = id, Volume = 100 };

    /// <summary>The surface with the real browser, which finds the local page where YouTube's was written.</summary>
    private sealed class LocalPlayer(WebView2Factory factory, string folder) : IWebBrowserFactory
    {
        public List<WebView2Window> Made { get; } = [];

        public bool IsRuntimeAvailable() => factory.IsRuntimeAvailable();

        public Task<IWebBrowser> CreateAsync(nint window, int width, int height) => factory.CreateAsync(window, width, height);

        public async Task<IWebWindow> CreateWindowAsync(nint parent, WebWindowKind kind)
        {
            Made.Add((WebView2Window)await factory.CreateWindowAsync(parent, kind));
            await File.WriteAllTextAsync(Path.Combine(folder, "player.html"), Player);
            return Made[^1];
        }
    }

    private (YouTubeSurface Surface, LocalPlayer Browsers) Surface(WebView2Factory factory)
    {
        var folder = Directory.CreateDirectory(Path.Combine(program.Folder, Guid.NewGuid().ToString("N"))).FullName;
        var browsers = new LocalPlayer(factory, folder);
        return (new YouTubeSurface(browsers, folder), browsers);
    }

    [Fact]
    public Task The_player_is_driven_and_heard_through_its_page() => program.Run(async factory =>
    {
        var (surface, browsers) = Surface(factory);
        using var root = Root(surface);
        surface.Play(Video("local"));

        await HiddenProgram.Until(() => surface.State.IsPlaying, "que la página diga dónde va");
        Assert.Equal(TimeSpan.FromSeconds(200), surface.State.Duration);
        Assert.True(surface.GetVisualDescendants().OfType<WebWindowHost>().Single().IsVisible);

        surface.TogglePlayPause();
        await HiddenProgram.Until(() => !surface.State.IsPlaying, "pausar");
        surface.SeekTo(TimeSpan.FromSeconds(90));
        await HiddenProgram.Until(() => surface.State.Position.TotalSeconds is >= 90 and < 91, "saltar");
        surface.PauseForCover();
        surface.ResumeAfterCover();
        await HiddenProgram.Until(() => surface.State.IsPlaying, "seguir");

        // The page fills the whole output, in pixels.
        var size = await browsers.Made[0].RunScriptAsync("innerWidth*devicePixelRatio+'x'+innerHeight*devicePixelRatio");
        Assert.Equal("\"1920x1080\"", size);

        // Quiet when the video is taken off.
        surface.Clear();
        await HiddenProgram.Until(() => browsers.Made[0].Address is null, "vaciar la página");
        root.Content = null;
    });

    [Fact]
    public Task A_player_that_falls_live_comes_back_at_its_place() => program.Run(async factory =>
    {
        var (surface, browsers) = Surface(factory);
        using var root = Root(surface);
        var troubles = new List<YouTubeProblem>();
        surface.Troubled += (_, problem) => troubles.Add(problem);
        surface.Play(Video("local"));
        await HiddenProgram.Until(() => surface.State.IsPlaying, "que arranque");
        surface.SeekTo(TimeSpan.FromSeconds(120));
        await HiddenProgram.Until(() => surface.State.Position.TotalSeconds >= 120, "saltar");
        surface.StartedAt = DateTime.UtcNow - WebPanel.FallsAgain;

        Process.GetProcessById((int)browsers.Made[0].Core.BrowserProcessId).Kill();

        await HiddenProgram.Until(() => browsers.Made.Count == 2, "abrir otro navegador");
        Assert.Equal([YouTubeProblem.BackAgain], troubles);
        await HiddenProgram.Until(() => surface.State.IsPlaying && surface.State.Position.TotalSeconds is >= 120 and < 130, "seguir donde iba");
        root.Content = null;
    });

    [Fact]
    public Task Out_of_the_window_it_leaves_no_process_alive() => program.Run(async factory =>
    {
        var (surface, browsers) = Surface(factory);
        using var root = Root(surface);
        surface.Play(Video("local"));
        await HiddenProgram.Until(() => surface.State.IsPlaying, "que arranque");
        var ids = browsers.Made[0].Core.Environment.GetProcessInfos().Select(p => p.ProcessId).ToList();
        Assert.True(ids.Count >= 3);

        // What closing the output does.
        root.Content = null;

        await HiddenProgram.Until(() => ids.All(WebView2BrowserTests.HasEnded), "terminar sus procesos");
    });

    [Fact]
    public Task Taken_away_while_it_starts_it_leaves_nothing_either() => program.Run(async factory =>
    {
        // At once, and with the browser half made.
        foreach (var after in new[] { 0, 60, 200 })
        {
            var (surface, _) = Surface(factory);
            using var root = Root(surface);
            surface.Troubled += (_, problem) => Assert.Fail("No hay a quién avisarle: " + problem);
            surface.Play(Video("local"));
            await Task.Delay(after);
            root.Content = null;
            await HiddenProgram.Until(() => !surface.IsStarting, "terminar de crearse");
        }

        // The browser holds its profile for as long as it lives.
        await HiddenProgram.Until(() => Gone(factory.UserDataFolder), "terminar sus procesos");
    });

    private static bool Gone(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>The one that only reads goes without a window, without a sound and without pictures, and gives the session.</summary>
    [Fact]
    public Task A_reader_reads_a_page_without_a_window() => program.Run(async factory =>
    {
        var folder = Directory.CreateDirectory(Path.Combine(program.Folder, Guid.NewGuid().ToString("N"))).FullName;
        File.WriteAllText(Path.Combine(folder, "uno.html"),
            "<!doctype html><meta charset=utf-8><title>Uno</title><p id=p>hola</p><img src=foto.png onerror='p.dataset.img=\"no\"'>");
        File.WriteAllBytes(Path.Combine(folder, "foto.png"), [1]);
        using var reader = (WebView2Window)await factory.CreateWindowAsync(0, WebWindowKind.Reader);
        Assert.True(reader.IsMuted);
        Assert.False(reader.IsVisible);

        reader.ServeFolder("prueba.example", folder);
        reader.Navigate("https://prueba.example/uno.html");
        for (var i = 0; i < 400 && await reader.RunScriptAsync("document.getElementById('p')?.dataset.img") != "\"no\""; i++)
            await Task.Delay(25);
        Assert.Equal("\"hola\"", await reader.RunScriptAsync("p.textContent"));

        reader.Core.CookieManager.AddOrUpdateCookie(
            reader.Core.CookieManager.CreateCookie("prueba", "valor", ".prueba.example", "/"));
        var cookie = Assert.Single(await reader.CookiesAsync());
        Assert.Equal((".prueba.example", "prueba", "valor", null), (cookie.Domain, cookie.Name, cookie.Value, cookie.Expires));
    });

    /// <summary>The search of lyrics by a line reads a page drawn late, given here in musica.com's place: nothing goes there.</summary>
    [Fact]
    public Task Lyrics_by_a_line_are_read_from_the_page_once_it_is_drawn() => program.Run(async factory =>
    {
        var asked = 0;
        var browsers = new Answering(factory, () =>
        {
            asked++;
            return """
                <!doctype html><meta charset=utf-8><title>Prueba</title><script>
                setTimeout(() => document.body.innerHTML =
                  '<a class=gs-title href="https://www.musica.com/letras.asp?letra=5">LETRA CORO - Ana | Musica.com</a>'
                  + '<a class=gs-title href="https://www.musica.com/otra">Otra cosa</a>', 700);
                </script><body></body>
                """;
        });
        using (var search = new BrowserPhraseSearch(browsers))
        {
            var hit = Assert.Single(await search.SearchAsync("una frase", CancellationToken.None));
            Assert.Equal("https://www.musica.com/letras.asp?letra=5", hit.Url);
            Assert.Equal(1, asked);
        }

        await HiddenProgram.Until(() => Gone(factory.UserDataFolder), "terminar sus procesos");
    });

    /// <summary>Gives its own page for every address, so that none is asked to the internet.</summary>
    private sealed class Answering(WebView2Factory factory, Func<string> page) : IWebBrowserFactory
    {
        public bool IsRuntimeAvailable() => true;

        public Task<IWebBrowser> CreateAsync(nint window, int width, int height) => factory.CreateAsync(window, width, height);

        public async Task<IWebWindow> CreateWindowAsync(nint parent, WebWindowKind kind)
        {
            var window = (WebView2Window)await factory.CreateWindowAsync(parent, kind);
            window.Core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            window.Core.WebResourceRequested += (_, e) => e.Response = e.ResourceContext == CoreWebView2WebResourceContext.Document
                ? window.Core.Environment.CreateWebResourceResponse(
                    new MemoryStream(System.Text.Encoding.UTF8.GetBytes(page())), 200, "OK", "Content-Type: text/html")
                : window.Core.Environment.CreateWebResourceResponse(null, 204, "No Content", "");
            return window;
        }
    }

    /// <summary>The whole way of the session with a made-up one, in a profile that is thrown away.</summary>
    [Fact]
    public Task The_session_of_the_profile_reaches_the_file_of_yt_dlp() => program.Run(async factory =>
    {
        using (var signed = (WebView2Window)await factory.CreateWindowAsync(program.Window, WebWindowKind.Browser))
        {
            Assert.True(signed.IsMuted);
            var manager = signed.Core.CookieManager;
            manager.AddOrUpdateCookie(manager.CreateCookie("SID", "inventado", ".youtube.com", "/"));
            manager.AddOrUpdateCookie(manager.CreateCookie("ajena", "inventado", ".prueba.example", "/"));
            for (var i = 0; i < 100 && (await signed.CookiesAsync()).Count < 2; i++)
                await Task.Delay(25);

            var path = await new BrowserYouTubeSession(factory).ExportCookiesAsync();

            Assert.NotNull(path);
            var text = await File.ReadAllTextAsync(path);
            File.Delete(path);
            Assert.Contains("\tSID\tinventado", text);
            Assert.DoesNotContain("ajena", text);
        }

        await HiddenProgram.Until(() => Gone(factory.UserDataFolder), "terminar sus procesos");
    });

    [Fact]
    public Task One_to_be_seen_needs_a_window() => program.Run(async factory =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => factory.CreateWindowAsync(0, WebWindowKind.Player)));
}
