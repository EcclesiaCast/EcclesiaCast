using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Capture;
using EcclesiaCast.Core.Diagnostics;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Logos;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// Every path that changes what is seen while the test pattern of «Pantalla
/// LED» has the output on: what the operator does keeps it on when the pattern
/// comes off, and what goes on by itself does not. The rule is in
/// <c>PatternScreen</c>; here, that each place says the right thing to it. Both
/// interfaces go through this view model. (More in <see cref="DisplayChoiceTests"/>.)
/// </summary>
[Collection("ViewModels")]
public sealed class PatternPathsTests : IDisposable
{
    private readonly ViewModelWorld _world = new();
    private readonly Output _output = new();
    private readonly Listener _listener = new();
    private readonly Capture _capture = new();
    private readonly Countdowns _countdowns = new();
    private readonly MediaItem _video;
    private readonly MediaItem _slowPicture;
    private readonly MainViewModel _vm;

    public PatternPathsTests()
    {
        Directory.CreateDirectory(_world.DataFolder);
        File.WriteAllText(Path.Combine(_world.DataFolder, HiddenFeatures.FollowTheSong + ".txt"), string.Empty);
        // «Santo, santo, santo» (Reginald Heber, trad. Juan B. Cabrera): dominio público.
        _world.Songs.Save(new Song
        {
            Title = "Santo, santo, santo",
            Sections =
            [
                new SongSection { Order = 0, Label = "Verso 1", Text = "Santo, santo, santo, Señor omnipotente,\nsiempre el labio mío loores te dará." },
                new SongSection { Order = 1, Label = "Verso 2", Text = "de alegría llenos, y sus coronas de oro\nrinden ante el trono y el cristalino mar." },
            ],
        });
        _world.Bibles.Import("Prueba", "PRB", "es", new ParsedBible(
            [new ParsedBook(43, "Juan", [new ParsedVerse(3, 16, string.Join(' ', Enumerable.Repeat("Porque de tal manera amó Dios al mundo.", 12)))])]));
        _world.Logos.Save(new Logo { Name = "General", Kind = LogoKind.Text, Text = "Uno" });
        _world.Logos.Save(new Logo { Name = "Jóvenes", Kind = LogoKind.Text, Text = "Dos" });
        var next = _world.Media.Add(new MediaItem { Name = "Dos", Path = "dos.png", Type = MediaType.Image });
        _video = _world.Media.Add(new MediaItem
        {
            Name = "Video", Path = "video.mp4", Type = MediaType.Video, EndBehavior = VideoEndBehavior.NextMedia, NextMediaId = next.Id,
        });
        _slowPicture = _world.Media.Add(new MediaItem { Name = "Uno", Path = "uno.png", Type = MediaType.Image, ShowSeconds = 600 });
        _countdowns.EndMedia = next;

        _vm = _world.Build(projection: _output, listener: _listener, speechEar: new Ear(), countdownDialog: _countdowns);
        _vm.WindowCaptureService = _capture;
        _vm.WindowPicker = new Picker();
        _vm.WebHost = new WebPage();
        _vm.SelectedSong = _vm.Songs.Single();
        Assert.False(_vm.IsProjecting);
    }

    public void Dispose()
    {
        _vm.IsTestPatternShown = false;
        _world.Dispose();
    }

    private IRemoteHost Phone => _vm;

    /// <summary>Puts something up and turns the output off: the pattern finds it there, on an output that is off.</summary>
    private void Before(Action put)
    {
        put();
        if (_vm.IsProjecting)
            _vm.HideOutputCommand.Execute(null);
    }

    private void PatternUp()
    {
        Assert.False(_vm.IsProjecting);
        _vm.IsTestPatternShown = true;
        Assert.True(_vm.IsProjecting);
        Assert.True(_output.IsOutputVisible);
    }

    private void AssertStays(bool on)
    {
        Assert.True(_vm.IsProjecting);
        _vm.IsTestPatternShown = false;
        Assert.Equal(on, _vm.IsProjecting);
        Assert.Equal(on, _output.IsOutputVisible);
    }

    private void Tick() => _world.Timers.Created.Where(t => t.IsEnabled).ToList().ForEach(t => t.RaiseTick());

    private void StartCountdown(CountdownPlace place)
    {
        _countdowns.Place = place;
        _vm.OpenCountdownCommand.Execute(null);
        Assert.NotNull(_vm.Projection.Countdown);
    }

    // ── Lo que hace el operador ──────────────────────────────────

    [Theory]
    [InlineData("project")]
    [InlineData("next")]
    [InlineData("previous")]
    [InlineData("F1")]
    [InlineData("F2")]
    [InlineData("F3")]
    [InlineData("F4")]
    [InlineData("media")]
    [InlineData("quick text")]
    [InlineData("notice")]
    [InlineData("plate")]
    [InlineData("web page")]
    [InlineData("window")]
    [InlineData("phone slide")]
    [InlineData("phone next")]
    [InlineData("phone black")]
    [InlineData("phone background")]
    [InlineData("phone media")]
    public void What_the_operator_puts_up_keeps_the_output_on(string what)
    {
        PatternUp();
        switch (what)
        {
            case "project": _vm.ProjectSlideCommand.Execute(_vm.Slides[0]); break;
            case "next": _vm.NextSlideCommand.Execute(null); break;
            case "previous":
                _vm.IsTestPatternShown = false;
                Before(() => _vm.ProjectSlideCommand.Execute(_vm.Slides[1]));
                PatternUp();
                _vm.PreviousSlideCommand.Execute(null);
                break;
            case "F1": _vm.ToggleBlackCommand.Execute(null); break;
            case "F2": _vm.ToggleClearCommand.Execute(null); break;
            case "F3": _vm.ToggleLogoCommand.Execute(null); break;
            case "F4": _vm.ClearBackgroundCommand.Execute(null); break;
            case "media": _vm.ApplyBackgroundCommand.Execute(_video); break;
            case "quick text": _vm.QuickText = "Bienvenidos"; _vm.GoLiveCommand.Execute(null); break;
            case "notice": _vm.OverlayText = "Mover un auto"; _vm.ShowOverlayCommand.Execute(null); break;
            case "plate": _vm.NamePlateName = "Ana"; _vm.ShowNamePlateCommand.Execute(null); break;
            case "web page": _vm.ToggleWebLiveCommand.Execute(null); Assert.True(_vm.IsWebLive); break;
            case "window": _vm.OpenWindowPickerCommand.Execute(null); Assert.True(_vm.IsWindowLive); break;
            case "phone slide": Phone.Execute("slide", 1); break;
            case "phone next": Phone.Execute("next", null); break;
            case "phone black": Phone.Execute("black", null); break;
            case "phone background": Phone.Execute("nobackground", null); break;
            case "phone media": Phone.Execute("media", _video.Id); break;
        }

        AssertStays(on: true);
    }

    /// <summary>Another moment of what was already there: the operator is working with it.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Moving_in_a_video_or_a_timed_picture_keeps_the_output_on(bool video)
    {
        Action[] moves =
        [
            () => _vm.TogglePlayPauseCommand.Execute(null),
            () => _vm.SkipForwardCommand.Execute(null),
            () => _vm.SkipBackwardCommand.Execute(null),
            () => _vm.RestartVideoCommand.Execute(null),
            () => _vm.PlaybackPositionSeconds = 33,
        ];
        foreach (var move in moves)
        {
            Before(() => _vm.ApplyBackgroundCommand.Execute(video ? _video : _slowPicture));
            PatternUp();
            move();
            AssertStays(on: true);
            _vm.HideOutputCommand.Execute(null);
        }
    }

    /// <summary>The bar that goes on by itself as the video plays is nobody's doing.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_time_going_by_does_not_keep_the_output_on(bool video)
    {
        Before(() => _vm.ApplyBackgroundCommand.Execute(video ? _video : _slowPicture));
        PatternUp();
        _output.Playback = new PlaybackState(true, true, TimeSpan.FromSeconds(50), TimeSpan.FromSeconds(60));
        Tick();
        _output.Playback = new PlaybackState(true, true, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(20));
        Tick();
        Assert.Equal(video ? 20 : 600, _vm.PlaybackDurationSeconds);

        AssertStays(on: false);
    }

    [Fact]
    public void Another_logo_with_the_logo_up_keeps_the_output_on()
    {
        Before(() => _vm.ToggleLogoCommand.Execute(null));
        PatternUp();

        _vm.SelectLogoCommand.Execute(_vm.Logos.Last(l => l.Id != _vm.SelectedLogo?.Id));

        AssertStays(on: true);
    }

    /// <summary>On the screen or only on the stream, which stops too with the output off.</summary>
    [Theory]
    [InlineData(CountdownPlace.Screen)]
    [InlineData(CountdownPlace.Stream)]
    [InlineData(CountdownPlace.Both)]
    public void What_the_operator_does_with_a_countdown_keeps_the_output_on(CountdownPlace place)
    {
        Action[] touches =
        [
            () => StartCountdown(place),
            () => _vm.AddCountdownTimeCommand.Execute("30"),
            () => _vm.AddCountdownTimeCommand.Execute("-10"),
            () => _vm.ToggleCountdownPauseCommand.Execute(null), // stops
            () => _vm.ToggleCountdownPauseCommand.Execute(null), // goes on
        ];
        foreach (var touch in touches)
        {
            PatternUp();
            touch();
            AssertStays(on: true);
            _vm.HideOutputCommand.Execute(null);
        }
    }

    [Fact]
    public void A_countdown_sent_to_the_stream_too_keeps_the_output_on()
    {
        Before(() => StartCountdown(CountdownPlace.Screen));
        PatternUp();

        _vm.StreamCountdown = true;

        AssertStays(on: true);
    }

    [Fact]
    public void The_box_of_the_stream_with_no_countdown_keeps_nothing_on()
    {
        PatternUp();

        _vm.StreamCountdown = true;

        AssertStays(on: false);
    }

    // ── Lo que cambia solo ───────────────────────────────────────

    [Fact]
    public void A_video_that_ends_goes_on_with_the_next_and_the_output_goes_off()
    {
        Before(() => _vm.ApplyBackgroundCommand.Execute(_video));
        PatternUp();

        _output.EndVideo();

        Assert.Equal("Dos", _vm.Projection.Background?.Name);
        AssertStays(on: false);
    }

    [Fact]
    public void A_video_the_operator_played_leaves_the_output_on_when_it_ends()
    {
        PatternUp();
        _vm.ApplyBackgroundCommand.Execute(_video);

        _output.EndVideo();

        AssertStays(on: true);
    }

    /// <summary>«Hasta una hora» goes on with the output off: the hour comes and the output stays off, with a word about it.</summary>
    [Fact]
    public void A_countdown_to_an_hour_does_not_turn_the_output_on()
    {
        _countdowns.Left = TimeSpan.FromMilliseconds(600);
        _countdowns.ToClock = true;
        Before(() => StartCountdown(CountdownPlace.Screen));

        Thread.Sleep(700);
        Tick();

        Assert.False(_vm.IsProjecting);
        Assert.Null(_vm.Projection.Background);
        Assert.Equal("La cuenta regresiva llegó a cero con la salida apagada: no se puso «Dos».", _vm.StatusText);
    }

    [Theory]
    [InlineData(CountdownPlace.Screen)]
    [InlineData(CountdownPlace.Stream)]
    public void A_countdown_that_ends_puts_its_media_up_and_the_output_goes_off(CountdownPlace place)
    {
        _countdowns.Left = TimeSpan.FromMilliseconds(1500);
        Before(() => StartCountdown(place));
        PatternUp();

        Thread.Sleep(1600);
        Tick();

        Assert.Null(_vm.Projection.Countdown);
        Assert.Equal("Dos", _vm.Projection.Background?.Name);
        AssertStays(on: false);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Following_the_song_moves_the_slide_and_leaves_the_output_with_whoever_had_it(bool operators)
    {
        _vm.SelectedListenDevice = new SoundInputDevice("", "Micrófono", Loopback: false);
        _vm.ListenModeIndex = MainViewModel.ListenAnticipate;
        _vm.ToggleListeningCommand.Execute(null);
        Assert.True(_vm.IsListening);
        if (!operators)
            Before(() => _vm.ProjectSlideCommand.Execute(_vm.Slides[0]));
        PatternUp();
        if (operators)
            _vm.ProjectSlideCommand.Execute(_vm.Slides[0]);

        _listener.Say("santo santo santo señor omnipotente siempre el labio mío loores te dará");

        Assert.Equal(1, _vm.LiveSlideIndex);
        AssertStays(on: operators);
    }

    [Theory]
    [InlineData("cut")]
    [InlineData("title slide")]
    public void The_live_slide_of_a_song_drawn_again_does_not_keep_the_output_on(string change)
    {
        Before(() => _vm.ProjectSlideCommand.Execute(_vm.Slides[0]));
        PatternUp();
        var drawn = _vm.Projection.Slide;

        if (change == "cut")
            _vm.SongMaxLines = 1;
        else
            _vm.SongTitleSlide = true;

        Assert.NotSame(drawn, _vm.Projection.Slide);
        AssertStays(on: false);
    }

    /// <summary>«Dividir», also from the phone.</summary>
    [Fact]
    public void The_live_verse_cut_again_does_not_keep_the_output_on()
    {
        _vm.SelectedBibleBook = _vm.BibleBooksAvailable.Single();
        _vm.SelectChapterCommand.Execute(_vm.BibleChapters.Single());
        Before(() => _vm.ProjectSlideCommand.Execute(_vm.Slides[0]));
        PatternUp();
        var drawn = _vm.Projection.Slide;

        Phone.Execute("versesplit", 100);

        Assert.NotSame(drawn, _vm.Projection.Slide);
        AssertStays(on: false);
    }

    [Fact]
    public void A_captured_window_that_closes_does_not_keep_the_output_on()
    {
        Before(() => _vm.OpenWindowPickerCommand.Execute(null));
        PatternUp();
        Assert.True(_vm.IsWindowLive);

        _capture.CloseWindow();

        Assert.False(_vm.IsWindowLive);
        AssertStays(on: false);
    }

    [Fact]
    public void The_output_moved_into_a_window_or_to_the_stream_is_still_the_patterns()
    {
        PatternUp();
        _vm.SelectedDisplay = _vm.Displays.Single(d => d.Floating);
        AssertStays(on: false);

        _vm.SelectedDisplay = _vm.Displays.Single(d => d.Info.DeviceName == "screen-2");
        PatternUp();
        _vm.SelectedDisplay = _vm.Displays.Single(d => d.BroadcastOnly);
        Assert.True(_vm.IsProjecting);
        _vm.IsTestPatternShown = false;
        Assert.False(_vm.IsProjecting);
    }

    // ── Con la salida apagada ────────────────────────────────────

    /// <summary>With the output off, nothing that goes away by itself turns it on; nor does letting go of a web page.</summary>
    [Theory]
    [InlineData("window closed")]
    [InlineData("capture failed")]
    [InlineData("web page")]
    [InlineData("video ended")]
    public void With_the_output_off_what_goes_away_leaves_it_off(string what)
    {
        Before(() =>
        {
            if (what == "web page")
                _vm.ToggleWebLiveCommand.Execute(null);
            else if (what == "video ended")
                _vm.ApplyBackgroundCommand.Execute(_video);
            else
                _vm.OpenWindowPickerCommand.Execute(null);
        });
        var shown = _output.TimesShown;

        switch (what)
        {
            case "window closed": _capture.CloseWindow(); break;
            case "capture failed": _capture.Fails = true; _vm.OpenWindowPickerCommand.Execute(null); break;
            case "web page": _vm.ToggleWebLiveCommand.Execute(null); break;
            case "video ended": _output.EndVideo(); break;
        }

        Assert.False(_vm.IsProjecting);
        Assert.Equal(shown, _output.TimesShown);
        if (what != "video ended")
            Assert.Null(_vm.Projection.Background);
    }

    /// <summary>F4 itself still turns it on, as F1 to F3.</summary>
    [Fact]
    public void F4_with_the_output_off_still_turns_it_on()
    {
        Before(() => _vm.ProjectSlideCommand.Execute(_vm.Slides[0]));

        _vm.ClearBackgroundCommand.Execute(null);

        Assert.True(_vm.IsProjecting);
        Assert.Equal(OutputState.Content, _vm.Projection.State);
    }

    // ── Los servicios de mentira ─────────────────────────────────

    private sealed class Output : IProjectionWindowService
    {
        public bool IsOutputVisible { get; private set; }

        public int TimesShown { get; private set; }

        public PlaybackState Playback { get; set; } = PlaybackState.None;

        public event EventHandler? VisibilityChanged;

        public event EventHandler? VideoEnded;

        public event EventHandler<int>? YouTubeRefused { add { } remove { } }

        public event EventHandler? TurnOffRequested { add { } remove { } }

        public void EndVideo() => VideoEnded?.Invoke(this, EventArgs.Empty);

        public void EnsureVisible(DisplayInfo display)
        {
            TimesShown++;
            IsOutputVisible = true;
            VisibilityChanged?.Invoke(this, EventArgs.Empty);
        }

        public void HideOutput()
        {
            IsOutputVisible = false;
            VisibilityChanged?.Invoke(this, EventArgs.Empty);
        }

        public void TogglePlayPause() { }

        public void SeekTo(TimeSpan position) { }

        public void Skip(TimeSpan delta) { }

        public IScreenPicture? CaptureScreen(int maxLongSide) => null;
    }

    private sealed class Capture : IWindowCapture
    {
        public bool Fails { get; set; }

        public bool IsSupported => true;

        public bool IsRunning { get; private set; }

        public bool IsMinimized => false;

        public event EventHandler? Ended;

        public event EventHandler? MinimizedChanged { add { } remove { } }

        public IReadOnlyList<RawWindow> ListWindows() => [Window];

        public static RawWindow Window { get; } = new(10, 1, "powerpnt.exe", "Presentación");

        /// <summary>A failure stops the one there was, as when the video card gives up.</summary>
        public bool Start(RawWindow window, bool showCursor, out string? error)
        {
            error = Fails ? "No se pudo." : null;
            return IsRunning = !Fails;
        }

        public Task<(string? Title, string? Error)> StartFromPickerAsync(bool showCursor) =>
            Task.FromResult<(string?, string?)>((null, null));

        public void Stop() => IsRunning = false;

        public void CloseWindow()
        {
            IsRunning = false;
            Ended?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class Picker : IWindowPickerDialog
    {
        public WindowPick Pick(IWindowCapture capture, bool showCursor) => new(Capture.Window, UseWindowsPicker: false, showCursor);
    }

    private sealed class WebPage : IWebPageHost
    {
        public bool IsReady => true;

        public string CurrentAddress => "https://example.org/";

        public string CurrentTitle => "Ejemplo";

        public event EventHandler<WebImageChosen>? ImageChosen { add { } remove { } }

        public void Open(string address) { }

        public Task<bool> CaptureAsync(string pngPath) => Task.FromResult(false);
    }

    private sealed class Ear : ISpeechEar
    {
        public string ModelSizeText => string.Empty;

        public bool HasModel => true;

        public Task DownloadModelAsync(IProgress<double>? progress, CancellationToken cancel) => Task.CompletedTask;
    }

    private sealed class Listener : ISongListener
    {
        public event Action<HeardWindow>? Heard;

        public event Action<string>? Failed { add { } remove { } }

        public event Action<bool>? Ready { add { } remove { } }

        public float TakeLevel() => 0;

        public void Start(SoundInputDevice device) { }

        public void Stop() { }

        public void Dispose() { }

        public void Say(string text) => Heard?.Invoke(new HeardWindow(text, 6, 0.1, 0.5f));
    }

    private sealed class Countdowns : ICountdownDialog
    {
        public CountdownPlace Place { get; set; }

        public TimeSpan Left { get; set; } = TimeSpan.FromMinutes(5);

        public MediaItem? EndMedia { get; set; }

        public bool ToClock { get; set; }

        public CountdownChoice Show(CountdownSettings settings, bool isRunning,
            IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)> backgrounds) =>
            new(new Countdown(DateTimeOffset.Now + Left, "Empezamos en", string.Empty) { OnScreen = Place.OnScreen(), ToClock = ToClock },
                settings with { Place = Place, EndAction = CountdownEndAction.Video, EndMedia = EndMedia }, Stop: false);
    }
}
