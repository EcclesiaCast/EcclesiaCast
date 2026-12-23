using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The window to search YouTube and the session for yt-dlp, with a browser of
/// pretend: nothing goes to the internet and nobody signs in.
/// </summary>
public sealed class YouTubeBrowserTests
{
    private readonly FakeWebBrowsers _browsers = new();

    private FakeWebWindow Browser => _browsers.LastWindow;

    private static void Settle() => Dispatcher.UIThread.RunJobs();

    private YouTubeBrowserWindow Open()
    {
        var window = new YouTubeBrowserWindow(_browsers);
        window.Show();
        Settle();
        return window;
    }

    private static void Click(YouTubeBrowserWindow window, string name)
    {
        window.FindControl<Button>(name)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
    }

    [AvaloniaFact]
    public void It_opens_YouTube_without_sound_and_closes_its_browser()
    {
        var window = Open();

        Assert.Equal(WebWindowKind.Browser, Browser.Kind);
        Assert.Equal("https://www.youtube.com/", Browser.Asked[0]);
        Assert.True(Browser.IsMuted);
        Assert.True(window.FindControl<WebWindowHost>("Place")!.IsVisible);
        Assert.Equal("Sin sonido", window.FindControl<TextBlock>("SoundText")!.Text);

        Click(window, "SoundButton");
        Assert.False(Browser.IsMuted);
        Assert.Equal("Con sonido", window.FindControl<TextBlock>("SoundText")!.Text);

        window.Close();
        Assert.True(Browser.IsDisposed);
        Assert.Empty(window.AddedVideoIds);
    }

    [AvaloniaFact]
    public void Back_forward_and_home()
    {
        var window = Open();
        Browser.Asked.Clear();

        Click(window, "BackButton");
        Click(window, "ForwardButton");
        Assert.Empty(Browser.Asked);

        Browser.CanGoBack = Browser.CanGoForward = true;
        Click(window, "BackButton");
        Click(window, "ForwardButton");
        Click(window, "HomeButton");
        Assert.Equal(["back", "forward", "https://www.youtube.com/"], Browser.Asked);
        window.Close();
    }

    [AvaloniaFact]
    public void The_video_being_seen_is_added()
    {
        using var notices = new AnsweringNotices(yes: true);
        var window = Open();
        var closed = false;
        window.Closed += (_, _) => closed = true;

        Click(window, "AddButton");
        Assert.Single(notices.Titles);
        Assert.False(closed);

        Browser.Address = "https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=10s";
        Click(window, "AddButton");
        Assert.Equal(["dQw4w9WgXcQ"], window.AddedVideoIds);
        Assert.True(closed);
    }

    [AvaloniaFact]
    public void Alt_F4_in_the_page_closes_the_window()
    {
        var window = Open();
        var closed = false;
        window.Closed += (_, _) => closed = true;

        Assert.False(Browser.Press(0x73).Handled);
        Settle();
        Assert.False(closed);

        Assert.True(Browser.Press(0x73, alt: true).Handled);
        Settle();
        Assert.True(closed);
    }

    [AvaloniaFact]
    public void Without_a_browser_it_says_what_to_install_and_closes()
    {
        using var notices = new AnsweringNotices(yes: true);
        _browsers.Fails = new InvalidOperationException("sin WebView2");
        var window = new YouTubeBrowserWindow(_browsers);
        var closed = false;
        window.Closed += (_, _) => closed = true;
        window.Show();
        Settle();

        Assert.Equal(["No se pudo abrir el navegador embebido"], notices.Titles);
        Assert.True(closed);
    }

    [AvaloniaFact]
    public void A_browser_that_falls_comes_back_at_the_same_page()
    {
        using var notices = new AnsweringNotices(yes: true);
        var window = Open();
        Browser.Address = "https://www.youtube.com/results?search_query=coro";
        window.StartedAt = DateTime.UtcNow - WebPanel.FallsAgain;
        var fallen = Browser;

        fallen.Fail(WebFailure.BrowserGone);
        Settle();
        Assert.True(fallen.IsDisposed);
        Assert.Equal(["https://www.youtube.com/results?search_query=coro", "focus"], Browser.Asked);
        Assert.Empty(notices.Titles);

        // Falling again at once, it is left.
        Browser.Fail(WebFailure.BrowserGone);
        Settle();
        Assert.Equal(2, _browsers.Windows.Count);
        Assert.Single(notices.Titles);
        Assert.False(window.IsVisible);
    }

    // ── La sesión ────────────────────────────────────────────────

    private static BrowserCookie Cookie(string domain, string name) =>
        new(domain, "/", name, "inventado", null, Secure: true, HttpOnly: true);

    [AvaloniaFact]
    public async Task The_session_is_asked_to_a_browser_without_a_window_that_goes()
    {
        _browsers.Prepare = b => b.Cookies = [Cookie(".youtube.com", "SID"), Cookie(".otra.example", "x")];

        var path = await new BrowserYouTubeSession(_browsers).ExportCookiesAsync();

        Assert.NotNull(path);
        var text = await File.ReadAllTextAsync(path);
        File.Delete(path);
        Assert.Contains("SID", text);
        Assert.DoesNotContain("otra.example", text);
        Assert.Equal(WebWindowKind.Reader, Browser.Kind);
        Assert.Empty(Browser.Asked);
        Assert.True(Browser.IsDisposed);
    }

    [AvaloniaFact]
    public async Task No_session_or_no_browser_does_not_stop_the_download()
    {
        Assert.Null(await new BrowserYouTubeSession(_browsers).ExportCookiesAsync());
        Assert.True(Browser.IsDisposed);

        _browsers.Fails = new InvalidOperationException("sin WebView2");
        Assert.Null(await new BrowserYouTubeSession(_browsers).ExportCookiesAsync());
    }

    // ── El programa entero ───────────────────────────────────────

    [AvaloniaFact]
    public void The_program_has_all_of_it_with_a_browser_and_none_without()
    {
        try
        {
            using (var program = new ProgramTests.TestProgram(new SystemParts { Web = _browsers }))
            {
                var vm = program.Services.GetRequiredService<MainViewModel>();
                Assert.True(vm.HasYouTubeBrowser);
                Assert.True(Has(program, Feature.YouTubeLive));
                Assert.True(Pictures.BringsRemote);
                Assert.IsType<AvaloniaYouTubeBrowser>(program.Services.GetRequiredService<IYouTubeBrowser>());
                Assert.IsType<BrowserYouTubeSession>(program.Services.GetRequiredService<IYouTubeSession>());
            }

            using (var mac = new ProgramTests.TestProgram())
            {
                var vm = mac.Services.GetRequiredService<MainViewModel>();
                Assert.False(vm.HasYouTubeBrowser);
                Assert.False(Has(mac, Feature.YouTubeLive));
                Assert.False(Pictures.BringsRemote);
                Assert.Null(mac.Services.GetService<IWebBrowserFactory>());
                Assert.IsType<NoYouTubeSession>(mac.Services.GetRequiredService<IYouTubeSession>());
            }

            // Opening the program starts no browser: only a video does.
            Assert.Empty(_browsers.Windows);
        }
        finally
        {
            Pictures.BringsRemote = false;
        }
    }

    private static bool Has(ProgramTests.TestProgram program, Feature feature) =>
        program.Services.GetRequiredService<IPlatformInfo>().IsAvailable(feature);
}
