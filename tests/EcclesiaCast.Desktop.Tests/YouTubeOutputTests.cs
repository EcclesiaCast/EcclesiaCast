using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Timing;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using MediaType = EcclesiaCast.Core.Media.MediaType;

namespace EcclesiaCast.Desktop.Tests;

file static class Backgrounds
{
    public static void ShowBackground(this PresentationService presentation, MediaItem video)
    {
        presentation.SetBackground(video);
        presentation.ShowBackgroundOnly();
    }

    public static void ClearBackground(this PresentationService presentation) => presentation.SetBackground(null);
}

/// <summary>
/// YouTube over the internet on the output, with a browser of pretend: what the
/// page is asked for and what is done with what it says. Nothing goes to the
/// internet. The real browser is in EcclesiaCast.Desktop.Windows.Tests.
/// </summary>
public sealed class YouTubeOutputTests : IDisposable
{
    private static readonly DisplayInfo Operator = new("Pantalla integrada", 0, 0, 1920, 1080, IsPrimary: true);
    private static readonly DisplayInfo Projector = new("Proyector", 1920, 0, 1920, 1080, IsPrimary: false);

    private readonly string _folder = Directory.CreateTempSubdirectory("ecclesiacast-youtube-").FullName;
    private readonly FakeWebBrowsers _browsers = new();
    private readonly PresentationService _presentation = new();
    private readonly ProjectionWindowService _output;
    private readonly List<YouTubeProblem> _troubles = [];
    private readonly OutputTransitions _transitions = TransitionSettings.Current;

    public YouTubeOutputTests()
    {
        var screens = new OutputWindowTests.FakeScreens();
        screens.Set(Operator, Projector);
        _output = new ProjectionWindowService(
            new ProjectionViewModel(_presentation, new MeetingClocks()),
            new MediaBrightnessTests.NoNative(), new PrimaryIsTheOperator(), new OutputWindowTests.CountingPower(), screens,
            _browsers, new Paths(_folder));
        _output.YouTubeTroubled += (_, problem) => _troubles.Add(problem);
        PlayerSound.Master = 100;
        OutputWindow.ForgetWayBackOverYouTube();
    }

    public void Dispose()
    {
        _output.Window?.CloseForGood();
        PlayerSound.Master = 100;
        TransitionSettings.Set(_transitions, new ScreenSamples.DesignSamples.Settings());
        Directory.Delete(_folder, recursive: true);
    }

    private sealed class PrimaryIsTheOperator : IOperatorScreen
    {
        public bool Holds(DisplayInfo display) => display.IsPrimary;
    }

    private sealed class Paths(string folder) : IPlatformPaths
    {
        public string DataFolder => folder;
        public string DownloadsFolder => folder;
        public string MusicFolder => folder;
        public string AudioCacheFolder => folder;
        public string ToolsFolder => folder;
        public string ModelsFolder => folder;
        public string LightCopiesFolder => folder;
        public string BundledFolder => folder;
        public string SoftouchFolder => folder;
        public IReadOnlyList<string> DocumentFolders => [folder];
    }

    private static MediaItem Video(string id = "abc123def45", bool muted = false, VideoEndBehavior end = VideoEndBehavior.Stop) => new()
    {
        Id = id == "abc123def45" ? 7 : 8,
        Name = "Video",
        Type = MediaType.YouTube,
        YouTubeId = id,
        Muted = muted,
        Volume = 80,
        EndBehavior = end,
    };

    private FakeWebWindow Browser => _browsers.LastWindow;

    private YouTubeSurface Player => _output.Window!.Projected.YouTube!;

    private bool Seen => Player.IsEffectivelyVisible && Player.GetVisualDescendants().OfType<WebWindowHost>().Single().IsVisible;

    private static void Settle() => Dispatcher.UIThread.RunJobs();

    /// <summary>Projects the video, and the page says it is playing.</summary>
    private void Project(MediaItem video, DisplayInfo? display = null)
    {
        _output.EnsureVisible(display ?? Projector);
        _presentation.ShowBackground(video);
        Settle();
        Report(1, playing: true);
        Browser.Calls();
    }

    private void Report(double position, bool playing)
    {
        Browser.Say(FormattableString.Invariant($"t {position};200;{(playing ? 1 : 0)}"));
        Settle();
    }

    [AvaloniaFact]
    public void The_video_is_played_by_WPFs_page_in_the_window_of_the_output()
    {
        _output.EnsureVisible(Projector);
        Settle();
        // Nothing of YouTube until there is a video of it.
        Assert.Empty(_browsers.Windows);

        PlayerSound.Master = 60;
        _presentation.ShowBackground(Video(end: VideoEndBehavior.Loop));
        Settle();

        Assert.Equal(WebWindowKind.Player, Browser.Kind);
        Assert.Equal((YouTubePlayerPage.Host, Path.Combine(_folder, "player")), Browser.Served);
        Assert.Equal(YouTubePlayerPage.Html, File.ReadAllText(Path.Combine(_folder, "player", "player.html")));
        Assert.Equal(
            ["https://player.ecclesiacast.local/player.html?v=abc123def45&loop=1&muted=0&volume=80&master=60"], Browser.Asked);
        Assert.Equal((1920, 1080), Browser.Size);
        Assert.True(Seen);
        // The keyboard does not go into the video by itself.
        Assert.False(Player.GetVisualDescendants().OfType<WebWindowHost>().Single().Focusable);

        Report(12.5, playing: true);
        Assert.Equal(new PlaybackState(true, true, TimeSpan.FromSeconds(12.5), TimeSpan.FromSeconds(200)), _output.Playback);
    }

    [AvaloniaFact]
    public void The_operators_bar_drives_it()
    {
        Project(Video());

        _output.TogglePlayPause();
        Assert.Equal("pause()", Browser.Calls());
        Report(10, playing: false);
        _output.TogglePlayPause();
        Assert.Equal("play()", Browser.Calls());
        _output.SeekTo(TimeSpan.FromSeconds(61.5));
        Assert.Equal("seek(61.5)", Browser.Calls());
        _output.Skip(TimeSpan.FromSeconds(-30));
        Assert.Equal("seek(0)", Browser.Calls());

        PlayerSound.Master = 35;
        Settle();
        Assert.Equal("setMaster(35)", Browser.Calls());
    }

    [AvaloniaFact]
    public void The_same_video_only_changes_its_sound_and_another_one_takes_its_place()
    {
        Project(Video());

        _presentation.RefreshBackground(Video(muted: true));
        Settle();
        Assert.StartsWith("mute()", Browser.Calls());
        Assert.Single(Browser.Asked);

        _presentation.ShowBackground(Video("zzz999zzz99"));
        Settle();
        Assert.Single(_browsers.Windows);
        Assert.Contains("v=zzz999zzz99", Browser.Asked[^1]);

        // What the page before still had to say is not the new one's.
        var ends = 0;
        _output.VideoEnded += (_, _) => ends++;
        Browser.Say("ended", Browser.Asked[0]);
        Assert.Equal(0, ends);
        Browser.Say("ended");
        Assert.Equal(1, ends);
    }

    [AvaloniaFact]
    public void Only_the_programs_own_page_gives_orders()
    {
        Project(Video(), Operator);
        var orders = 0;
        _output.VideoEnded += (_, _) => orders++;
        _output.TurnOffRequested += (_, _) => orders++;

        foreach (var strange in new[]
                 {
                     "https://otra.example/player.html?v=abc123def45&loop=0",
                     "https://player.ecclesiacast.local.otra.example/player.html?v=abc123def45&loop=0",
                     "http://player.ecclesiacast.local/player.html?v=abc123def45&loop=0",
                     "https://otra.example/?a=https://player.ecclesiacast.local/player.html?v=abc123def45&loop=0",
                 })
        {
            Browser.Say("ended", strange);
            Browser.Say("esc", strange);
            Browser.Say("t 90;200;0", strange);
        }

        Assert.Equal(0, orders);
        Assert.Equal(TimeSpan.FromSeconds(1), _output.Playback.Position);
    }

    [AvaloniaFact]
    public void The_sound_changed_while_it_loads_reaches_it()
    {
        _output.EnsureVisible(Projector);
        _presentation.ShowBackground(Video(muted: true));
        Settle();
        _presentation.RefreshBackground(Video(muted: false));
        PlayerSound.Master = 35;
        Settle();
        // Said to a page that was not there yet.
        Browser.Calls();

        Report(0, playing: false);
        Assert.EndsWith("setMaster(35) unmute()", Browser.Calls());
    }

    [AvaloniaFact]
    public void The_logo_and_the_black_screen_hide_it_and_stop_it()
    {
        Project(Video());

        foreach (var state in new[] { OutputState.Logo, OutputState.Black })
        {
            _presentation.ShowState(state);
            Settle();
            Assert.False(Seen);
            Assert.False(Browser.IsVisible);
            Assert.Contains("pause()", Browser.Calls());

            // It starts by itself (autoplay) all the same: stopped again.
            Report(3, playing: true);
            Assert.Equal("pause()", Browser.Calls());

            _presentation.ShowState(OutputState.Content);
            Settle();
            Assert.True(Seen);
            Assert.Contains("play()", Browser.Calls());
        }
    }

    [AvaloniaFact]
    public void A_video_put_on_under_the_logo_waits_for_it_to_go()
    {
        _output.EnsureVisible(Projector);
        _presentation.ShowState(OutputState.Logo);
        _presentation.ShowBackground(Video());
        Settle();
        if (_presentation.State != OutputState.Logo)
        {
            _presentation.ShowState(OutputState.Logo);
            Settle();
        }

        Browser.Calls();
        Report(0.3, playing: true);
        Assert.Contains("pause()", Browser.Calls());
        Assert.False(Seen);
    }

    [AvaloniaFact]
    public void Switched_off_it_stops_and_picks_up_where_it_was()
    {
        TransitionSettings.Set(TransitionSettings.Current with { OutputSeconds = 1 }, new ScreenSamples.DesignSamples.Settings());
        Project(Video());

        _output.HideOutput();
        Settle();
        // It cannot fade with the screen: it goes at once.
        Assert.True(_output.Window!.IsFadingOut);
        Assert.False(Seen);
        Assert.Equal("pause()", Browser.Calls());
        Report(5, playing: false);

        _output.EnsureVisible(Projector);
        Settle();
        Assert.True(Seen);
        Assert.Equal("play()", Browser.Calls());
        Assert.Single(Browser.Asked);
    }

    [AvaloniaFact]
    public void Switched_off_while_it_loads_it_does_not_begin_to_sound()
    {
        _output.EnsureVisible(Projector);
        _presentation.ShowBackground(Video());
        Settle();
        // The page is there, but the video has not begun.
        Report(0, playing: false);

        _output.HideOutput();
        Settle();
        Browser.Calls();
        Report(0.3, playing: true);
        Assert.Equal("pause()", Browser.Calls());
        Report(0.3, playing: false);

        // Back on, it plays; under the logo it waits for it to go.
        _presentation.ShowState(OutputState.Logo);
        _output.EnsureVisible(Projector);
        Settle();
        Assert.DoesNotContain("play()", Browser.Calls());
        _presentation.ShowState(OutputState.Content);
        Settle();
        Assert.Contains("play()", Browser.Calls());
        Report(1, playing: true);
        Assert.Equal("", Browser.Calls());
    }

    [AvaloniaFact]
    public void Paused_by_the_operator_it_stays_so_when_the_output_comes_back()
    {
        Project(Video());
        Report(20, playing: false);

        _output.HideOutput();
        _output.EnsureVisible(Projector);
        Settle();

        Assert.DoesNotContain("play()", Browser.Calls());
    }

    [AvaloniaFact]
    public void Taken_off_or_changed_for_a_picture_it_goes_silent_and_out_of_sight()
    {
        Project(Video());

        _presentation.ClearBackground();
        Settle();

        Assert.Equal("about:blank", Browser.Asked[^1]);
        Assert.False(Player.IsVisible);
        Assert.Equal(PlaybackState.None, _output.Playback);

        // The browser stays for the next one.
        _presentation.ShowBackground(Video());
        Settle();
        Assert.Single(_browsers.Windows);
        Assert.Contains("v=abc123def45", Browser.Asked[^1]);
        Assert.True(Seen);
    }

    [AvaloniaFact]
    public void The_blur_and_the_brightness_go_inside_the_page()
    {
        var video = Video();
        video.Blur = 50;
        _output.EnsureVisible(Projector);
        _presentation.ShowBackground(video);
        Settle();
        Browser.Calls();

        // Calls made while the page was loading went nowhere: they are repeated.
        Report(0, playing: false);
        Assert.Equal("blur(30) veil('#fff', 0) tint('#000', 0)", Browser.Calls());

        _output.Window!.Projected.BackgroundBrightness = -40;
        Assert.Equal(
            FormattableString.Invariant($"veil('#000', {MediaTabRule.VeilOpacity(-40):0.###}) tint('#000', 0)"),
            Browser.Calls());
    }

    /// <summary>1.7.0: the video's own brightness adds up with its tab's, and its tint goes inside the page too.</summary>
    [AvaloniaFact]
    public void The_colour_of_the_video_itself_goes_inside_the_page()
    {
        var video = Video();
        video.Brightness = -30;
        video.Tint = "#2040FF";
        video.TintStrength = 50;
        Project(video);
        Browser.Calls();

        _output.Window!.Projected.BackgroundBrightness = -10;

        Assert.Equal(
            FormattableString.Invariant(
                $"veil('#000', {MediaTabRule.VeilOpacity(-40):0.###}) tint('#2040FF', {MediaColour.TintOpacity(video):0.###})"),
            Browser.Calls());
    }

    [AvaloniaFact]
    public void What_YouTube_refuses_is_told()
    {
        Project(Video());
        var codes = new List<int>();
        _output.YouTubeRefused += (_, code) => codes.Add(code);

        Browser.Say("error 150");

        Assert.Equal([150], codes);
    }

    [AvaloniaFact]
    public void On_the_operators_screen_the_way_back_works_over_the_video()
    {
        Project(Video(), Operator);
        var off = 0;
        _output.TurnOffRequested += (_, _) => off++;

        var back = 0;
        _output.Window!.BringOperatorBack = () => back++;

        Browser.Say("dblclick");
        Assert.Equal(1, off);
        Browser.Say("esc");
        Assert.Equal(2, off);
        // Each time the operator's window comes back to the front.
        Assert.Equal(2, back);
        // No menu of a full screen.
        Browser.Say("menu");
    }

    [AvaloniaFact]
    public void The_way_back_is_told_by_the_page_once()
    {
        _output.EnsureVisible(Operator);
        _presentation.ShowBackground(Video());
        Settle();
        Browser.Calls();
        Report(0, playing: true);
        Assert.Contains("hint(", Browser.Calls());

        _presentation.ShowBackground(Video("zzz999zzz99"));
        Settle();
        Report(0, playing: true);
        Assert.DoesNotContain("hint(", Browser.Calls());
    }

    [AvaloniaFact]
    public void On_the_projector_a_double_click_does_not_take_it_off()
    {
        Project(Video());
        var off = 0;
        _output.TurnOffRequested += (_, _) => off++;

        Browser.Say("dblclick");

        Assert.Equal(0, off);
        Assert.DoesNotContain("hint(", Browser.Calls());
    }

    [AvaloniaFact]
    public void The_floating_window_opens_its_menu_over_the_video_and_keeps_on_with_Esc()
    {
        _output.EnsureVisible(FloatingOutput.For(OutputShape.Wide));
        _presentation.ShowBackground(Video());
        Settle();
        var off = 0;
        _output.TurnOffRequested += (_, _) => off++;

        Browser.Say("esc");
        Browser.Say("dblclick");
        Assert.Equal(0, off);

        // Where the mouse is, which Avalonia does not hear over the browser.
        var window = _output.Window!;
        window.PointerPlace = () => window.PointToScreen(new Point(120, 90));
        Browser.Say("menu");
        Settle();
        Assert.True(window.ContextMenu!.IsOpen);
        var at = window.PointToClient(window.ContextMenu.PointToScreen(default));
        Assert.InRange(at.X, 110, 135);
        Assert.InRange(at.Y, 80, 105);
        window.ContextMenu.Close();
        // A right click Avalonia does hear goes by its own again.
        Assert.Equal(PlacementMode.Pointer, window.ContextMenu.Placement);
    }

    [AvaloniaFact]
    public void A_player_that_falls_comes_back_where_it_was()
    {
        Project(Video());
        Report(95, playing: true);
        Player.StartedAt = DateTime.UtcNow - WebPanel.FallsAgain;
        var fallen = Browser;

        fallen.Fail(WebFailure.BrowserGone);
        Settle();

        Assert.True(fallen.IsDisposed);
        Assert.Equal(2, _browsers.Windows.Count);
        Assert.Equal([YouTubeProblem.BackAgain], _troubles);
        Assert.True(Seen);
        // Its length is not known yet: it waits to know it.
        Browser.Say("t 0;0;0");
        Assert.DoesNotContain("seek", Browser.Calls());
        Report(0.2, playing: true);
        Assert.Equal("seek(95)", Browser.Calls());
        Report(95.2, playing: true);
        Assert.Equal("", Browser.Calls());
    }

    [AvaloniaFact]
    public void One_that_falls_while_it_loads_starts_from_its_own_beginning()
    {
        Project(Video());
        Report(95, playing: false);
        _presentation.ShowBackground(Video("zzz999zzz99"));
        Settle();
        Player.StartedAt = DateTime.UtcNow - WebPanel.FallsAgain;

        Browser.Fail(WebFailure.PageCrashed);
        Settle();

        Assert.Contains("v=zzz999zzz99", Browser.Asked[^1]);
        Report(0.2, playing: true);
        // Neither the place nor the pause of the video before.
        Assert.DoesNotContain("seek", Browser.Calls());
        Report(0.5, playing: true);
        Assert.Equal("", Browser.Calls());
    }

    [AvaloniaFact]
    public void One_that_fell_paused_stays_paused_until_play()
    {
        Project(Video());
        Report(40, playing: false);
        Player.StartedAt = DateTime.UtcNow - WebPanel.FallsAgain;
        Browser.Fail(WebFailure.PageCrashed);
        Settle();

        Report(0.2, playing: true);
        Assert.Contains("pause()", Browser.Calls());
        Report(40, playing: false);
        _output.TogglePlayPause();
        Assert.Contains("play()", Browser.Calls());
        Report(41, playing: true);
        Assert.Equal("", Browser.Calls());
    }

    [AvaloniaFact]
    public void One_that_keeps_falling_is_left_and_told()
    {
        Project(Video());
        Browser.Fail(WebFailure.BrowserGone);
        Settle();

        Assert.Equal([YouTubeProblem.Fallen], _troubles);
        Assert.Single(_browsers.Windows);
        Assert.False(Seen);
        Assert.Equal(PlaybackState.None, _output.Playback);

        // Taken off and put on again, it starts anew.
        _presentation.ClearBackground();
        _presentation.ShowBackground(Video());
        Settle();
        Assert.Equal(2, _browsers.Windows.Count);
        Assert.True(Seen);
    }

    [AvaloniaFact]
    public void Without_a_browser_the_operator_is_told_and_can_try_again()
    {
        _browsers.Fails = new InvalidOperationException("sin WebView2");
        _output.EnsureVisible(Projector);
        _presentation.ShowBackground(Video());
        Settle();
        Assert.Equal([YouTubeProblem.NoBrowser], _troubles);

        _browsers.Fails = null;
        _presentation.ClearBackground();
        _presentation.ShowBackground(Video());
        Settle();
        Assert.True(Seen);
    }

    [AvaloniaFact]
    public async Task A_video_that_never_starts_is_told_once()
    {
        var within = YouTubeSurface.AnswersWithin;
        YouTubeSurface.AnswersWithin = TimeSpan.FromMilliseconds(50);
        try
        {
            _output.EnsureVisible(Projector);
            _presentation.ShowBackground(Video());
            Settle();
            for (var i = 0; i < 100 && _troubles.Count == 0; i++)
                await Task.Delay(20);
            Assert.Equal([YouTubeProblem.NoAnswer], _troubles);

            // One that does start is not.
            _presentation.ShowBackground(Video("zzz999zzz99"));
            Settle();
            Report(0, playing: false);
            await Task.Delay(150);
            Assert.Single(_troubles);
        }
        finally
        {
            YouTubeSurface.AnswersWithin = within;
        }
    }

    [AvaloniaFact]
    public void Its_browser_goes_with_the_window()
    {
        Project(Video());
        _output.Window!.CloseForGood();
        Settle();
        Assert.True(Browser.IsDisposed);
        Assert.Null(_output.Window.Projected.YouTube);
    }

    [AvaloniaFact]
    public async Task LIVE_and_PREVIEW_show_its_poster()
    {
        var read = WebThumbnail.Read;
        var asked = new List<string>();
        WebThumbnail.Read = (url, _) =>
        {
            asked.Add(url);
            return Task.FromResult(RedPicture());
        };
        Pictures.BringsRemote = true;
        try
        {
            var video = Video();
            video.ThumbnailPath = YouTubeUrl.ThumbnailUrl(video.YouTubeId!);
            var view = new ProjectedView { BackgroundMedia = video };
            var card = new FramedMediaPreview { Media = video, Width = 320, Height = 180 };
            using var drawing = new SlideDrawing(view);
            using var second = new SlideDrawing(card);
            for (var i = 0; i < 100 && view.ShownImagePath is null; i++)
            {
                await Task.Delay(10);
                drawing.Settle();
            }

            Assert.Equal(video.ThumbnailPath, view.ShownImagePath);
            var pixels = Frames.Pixels(drawing.Capture());
            var middle = (540 * SlideDrawing.Width + 960) * 4;
            Assert.Equal((0, 0, 255), (pixels[middle], pixels[middle + 1], pixels[middle + 2]));
            Assert.All(asked, url => Assert.Equal(video.ThumbnailPath, url));

            // The library can come from somebody else's copy: only YouTube's posters are asked for.
            asked.Clear();
            foreach (var strange in new[]
                     {
                         "http://192.168.0.1/apagar", "https://img.example/uno.jpg", "http://img.youtube.com/vi/a/hqdefault.jpg",
                         "https://img.youtube.com:8443/a.jpg", "https://img.youtube.com@img.example/a.jpg",
                     })
                Assert.Null(await Pictures.FetchAsync(strange));
            Assert.Empty(asked);

            // Where YouTube is not played (a Mac), nothing is asked for.
            Pictures.BringsRemote = false;
            var other = Video("zzz999zzz99");
            other.ThumbnailPath = YouTubeUrl.ThumbnailUrl(other.YouTubeId!);
            view.BackgroundMedia = other;
            card.Media = other;
            drawing.Settle();
            Assert.Empty(asked);
        }
        finally
        {
            Pictures.BringsRemote = false;
            WebThumbnail.Read = read;
        }
    }

    private static byte[] RedPicture()
    {
        var bitmap = new WriteableBitmap(new PixelSize(16, 9), new Vector(96, 96), Avalonia.Platform.PixelFormat.Bgra8888);
        using (var pixels = bitmap.Lock())
        {
            unsafe
            {
                new Span<uint>((void*)pixels.Address, pixels.RowBytes / 4 * 9).Fill(0xFFFF0000);
            }
        }

        using var png = new MemoryStream();
        bitmap.Save(png, PngBitmapEncoderOptions.Default);
        return png.ToArray();
    }
}
