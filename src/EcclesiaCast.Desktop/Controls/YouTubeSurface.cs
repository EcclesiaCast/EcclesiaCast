using System.Globalization;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Services;
using Serilog;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>What happened to YouTube's player, for the operator to be told.</summary>
public enum YouTubeProblem
{
    /// <summary>The browser could not be opened (WebView2 is not installed).</summary>
    NoBrowser,

    /// <summary>The video was asked for and the player says nothing: most likely, no internet.</summary>
    NoAnswer,

    /// <summary>The player fell and was started again by itself, at the same place.</summary>
    BackAgain,

    /// <summary>It fell and is not started again by itself: the screen is black.</summary>
    Fallen,
}

/// <summary>
/// YouTube's official player on the output, signed in with the church's own
/// session: App/Controls/YouTubeSurface.xaml.cs in WPF, with the same page
/// (<see cref="YouTubePlayerPage"/>). The browser is in a window of its own, so
/// its picture never passes through the program.
/// Two things WPF does not do: a player that falls is started again where it
/// was, and the operator hears about one that never starts.
/// </summary>
public sealed class YouTubeSurface : Panel
{
    /// <summary>How long the player has to say something before the operator is told (the tests make it short).</summary>
    internal static TimeSpan AnswersWithin { get; set; } = TimeSpan.FromSeconds(15);

    private readonly IWebBrowserFactory _factory;
    private readonly string _playerFolder;
    /// <summary>Tab in the output does not take the keyboard into the video, as in WPF.</summary>
    private readonly WebWindowHost _host = new() { Focusable = false };
    private IWebWindow? _browser;
    private Task? _starting;
    private MediaItem? _current;

    /// <param name="factory">Makes the browser.</param>
    /// <param name="playerFolder">Where the player's page is written, to be served from there.</param>
    public YouTubeSurface(IWebBrowserFactory factory, string playerFolder)
    {
        _factory = factory;
        _playerFolder = playerFolder;
        Background = Brushes.Black;
        Children.Add(_host);
    }

    // ── Lo que avisa ─────────────────────────────────────────────

    /// <summary>The video reached its end and shouldn't loop.</summary>
    public event EventHandler? Ended;

    /// <summary>YouTube refused the video (the IFrame API's error number). The screen is black.</summary>
    public event EventHandler<int>? Refused;

    public event EventHandler<YouTubeProblem>? Troubled;

    /// <summary>
    /// A double click, a right click or Esc over the video. Avalonia never
    /// hears from the browser's window, so a cover inside the page catches them.
    /// </summary>
    public event EventHandler? DoubleClicked;

    /// <inheritdoc cref="DoubleClicked"/>
    public event EventHandler? MenuRequested;

    /// <inheritdoc cref="DoubleClicked"/>
    public event EventHandler? EscapePressed;

    // ── El navegador, creado con el primer video ─────────────────

    /// <summary>When the browser there is now started (the tests move it back).</summary>
    internal DateTime StartedAt { get; set; }

    /// <summary>The player there is now was started because the one before fell.</summary>
    private bool _madeByItself;

    /// <summary>For the tests: the browser is on its way.</summary>
    internal bool IsStarting => _starting is not null;

    private bool IsInWindow => TopLevel.GetTopLevel(this) is not null;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        PlayerSound.MasterChanged += OnMasterChanged;
        if (_current is not null)
            Dispatcher.UIThread.Post(EnsureStarted);
    }

    /// <summary>The window closed: the browser and its processes go with it.</summary>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        PlayerSound.MasterChanged -= OnMasterChanged;
        DropBrowser();
        base.OnDetachedFromVisualTree(e);
    }

    private void EnsureStarted()
    {
        if (_browser is null && _current is not null && IsInWindow)
            _starting ??= StartAsync();
    }

    private async Task StartAsync()
    {
        // Never finished before the caller has kept the task.
        await Task.Yield();
        try
        {
            YouTubePlayerPage.Write(_playerFolder);
            var browser = await _host.MakeAsync(_factory, WebWindowKind.Player);
            if (!IsInWindow)
            {
                browser.Dispose();
                return;
            }

            _browser = browser;
            StartedAt = DateTime.UtcNow;
            browser.ServeFolder(YouTubePlayerPage.Host, _playerFolder);
            browser.MessageReceived += OnMessage;
            browser.Failed += OnFailed;
            _host.Browser = browser;
            if (_current is not null)
                Load(browser);
            ShowBrowser();
        }
        catch (Exception ex) when (!IsInWindow)
        {
            // The output was closed under it: there is nothing to tell.
            Log.Debug(ex, "La salida se cerró mientras se abría el reproductor de YouTube");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "No se pudo iniciar el reproductor de YouTube");
            DropBrowser();
            var wanted = _current is not null;
            Forget();
            if (wanted)
                Troubled?.Invoke(this, YouTubeProblem.NoBrowser);
        }
        finally
        {
            _starting = null;
        }
    }

    private void DropBrowser()
    {
        _host.IsVisible = false;
        _host.Browser = null;
        _answer++;
        var browser = _browser;
        _browser = null;
        browser?.Dispose();
    }

    private void ShowBrowser() => _host.IsVisible = _browser is not null && _current is not null && IsVisible;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty)
            ShowBrowser();
    }

    // ── El video ─────────────────────────────────────────────────

    /// <summary>Loads and plays the video; call with null to clear the player.</summary>
    public void Play(MediaItem? media)
    {
        if (media is not { Type: MediaType.YouTube } || string.IsNullOrWhiteSpace(media.YouTubeId))
        {
            Clear();
            return;
        }

        var same = media.YouTubeId == _current?.YouTubeId;
        _current = media;
        if (same)
        {
            // The same video is not restarted, but the sound can change under
            // it (a tab was muted or un-muted while it plays).
            Run(media.Muted ? "mute()" : "unmute()");
            return;
        }

        _blur = media.Blur;
        _resumeAt = TimeSpan.Zero;
        _keepPaused = false;
        if (_browser is { } browser)
        {
            Load(browser);
            ShowBrowser();
        }
        else
        {
            EnsureStarted();
        }
    }

    private void Load(IWebWindow browser)
    {
        _reported = false;
        _played = false;
        _loadedSound = (_current!.Muted, PlayerSound.Master);
        browser.Navigate(YouTubePlayerPage.AddressOf(_current, PlayerSound.Master));

        var asked = ++_answer;
        DispatcherTimer.RunOnce(() =>
        {
            if (asked == _answer)
                Troubled?.Invoke(this, YouTubeProblem.NoAnswer);
        }, AnswersWithin);
    }

    /// <summary>Goes up when the player answered, or there is nothing to wait for any more.</summary>
    private int _answer;

    public void Clear()
    {
        if (_current is not null)
            _browser?.Navigate("about:blank");
        Forget();
    }

    private void Forget()
    {
        _current = null;
        _hint = null;
        _state = PlaybackState.None;
        _pausedForHiddenOutput = false;
        _pausedForCover = false;
        _keepPaused = false;
        _resumeAt = TimeSpan.Zero;
        _answer++;
        ShowBrowser();
    }

    // ── Transporte (barra de reproducción del operador) ──────────

    private PlaybackState _state = PlaybackState.None;
    private bool _pausedForHiddenOutput;
    private bool _pausedForCover;

    /// <summary>The player that fell was paused: the new one, which starts by itself, stays so.</summary>
    private bool _keepPaused;

    /// <summary>Where the player that fell was.</summary>
    private TimeSpan _resumeAt;

    /// <summary>Last position the page reported; it posts one every 300 ms.</summary>
    public PlaybackState State => _current is null ? PlaybackState.None : _state;

    private void Pause() => Run("pause()");

    private void Resume()
    {
        _keepPaused = false;
        Run("play()");
    }

    public void TogglePlayPause()
    {
        if (_state.IsPlaying)
        {
            Pause();
            return;
        }

        // Asked for by hand, even with the output off.
        _pausedForHiddenOutput = false;
        Resume();
    }

    /// <summary>
    /// The output was switched off: a video that plays stops, and so does one
    /// that is still loading, which would begin to sound with no screen. One
    /// the operator had paused stays as it is.
    /// </summary>
    public void PauseForHiddenOutput()
    {
        if (_current is null || _keepPaused || (_played && !_state.IsPlaying))
            return;

        _pausedForHiddenOutput = true;
        Pause();
    }

    public void ResumeAfterHiddenOutput()
    {
        if (!_pausedForHiddenOutput)
            return;

        _pausedForHiddenOutput = false;
        // Under the logo it waits for it to go.
        if (!_pausedForCover)
            Resume();
    }

    /// <summary>
    /// The logo or the black screen covers the video: it keeps its place and
    /// stops making sound, to carry on when the cover goes away. Unlike the
    /// hidden-output case this can start before the page has reported
    /// anything, so the flag also silences a video that begins playing late.
    /// </summary>
    public void PauseForCover()
    {
        if (_current is null)
            return;

        _pausedForCover = true;
        Pause();
    }

    public void ResumeAfterCover()
    {
        if (!_pausedForCover)
            return;

        _pausedForCover = false;
        if (!_pausedForHiddenOutput)
            Resume();
    }

    public void SeekTo(TimeSpan position) => Run($"seek({Number(Math.Max(0, position.TotalSeconds), "R")})");

    public void Skip(TimeSpan delta) => SeekTo(_state.Position + delta);

    /// <summary>
    /// The program's general volume moved: YouTube plays in the browser, not in
    /// the program's own sound, so it is told apart.
    /// </summary>
    private void OnMasterChanged(object? sender, EventArgs e) =>
        Dispatcher.UIThread.Post(() => Run($"setMaster({PlayerSound.Master})"));

    // ── Desenfoque, brillo y aviso, dentro de la página ──────────

    private double _brightness;
    private double _blur;
    private string? _hint;

    /// <summary>Blurs the video, 0–100, with a filter of the page: nothing of Avalonia touches the browser's window.</summary>
    public void SetBlur(double amount)
    {
        _blur = Math.Clamp(amount, 0, 100);
        Run($"blur({Number(_blur * 0.6, "0.##")})");
    }

    /// <summary>Darkens or lightens the video, −100 to +100: the same veil the output draws over pictures and videos.</summary>
    public void SetBrightness(double amount)
    {
        _brightness = Math.Clamp(amount, MediaTabRule.MinBrightness, MediaTabRule.MaxBrightness);
        Run($"veil('{(_brightness < 0 ? "#000" : "#fff")}', {Number(MediaTabRule.VeilOpacity(_brightness), "0.###")})");
    }

    private string _tintColour = "#000";
    private double _tintOpacity;

    /// <summary>The media's own tint, washed over the video inside the page.</summary>
    public void SetTint(MediaItem? media)
    {
        var colour = BrightnessVeil.TintBrush(media?.Tint)?.Color;
        _tintColour = colour is { } c ? $"#{c.R:X2}{c.G:X2}{c.B:X2}" : "#000";
        _tintOpacity = colour is null ? 0 : MediaColour.TintOpacity(media);
        RunTint();
    }

    private void RunTint() => Run($"tint('{_tintColour}', {Number(_tintOpacity, "0.###")})");

    /// <summary>A line of text over the video for a few seconds. It appears with the video.</summary>
    public void ShowHint(string text) => _hint = text;

    private static string Number(double value, string format) => value.ToString(format, CultureInfo.InvariantCulture);

    /// <summary>Calls one of the page's helper functions; ignored if it isn't ready.</summary>
    private void Run(string call)
    {
        if (_browser is { } browser && _current is not null)
            _ = browser.RunScriptAsync($"window.ec && window.ec.{call};");
    }

    // ── Lo que dice la página ────────────────────────────────────

    /// <summary>The page of this video is alive.</summary>
    private bool _reported;

    /// <summary>The sound the page was loaded with.</summary>
    private (bool Muted, int Master) _loadedSound;

    /// <summary>It got to play: until then, one that is not playing is one that is loading.</summary>
    private bool _played;

    private void OnMessage(object? sender, WebMessage message)
    {
        // Only the program's own page gives orders. And the last words of the
        // video before are not this one's: its end would take the new one off.
        if (!ReferenceEquals(sender, _browser) || _current is not { } current
            || !YouTubePlayerPage.IsPageOf(message.Source, current.YouTubeId!))
            return;

        var text = message.Text;
        if (text.StartsWith("t ", StringComparison.Ordinal))
        {
            OnReport(text[2..].Split(';'));
            return;
        }

        switch (text)
        {
            case "dblclick":
                DoubleClicked?.Invoke(this, EventArgs.Empty);
                return;
            case "menu":
                MenuRequested?.Invoke(this, EventArgs.Empty);
                return;
            case "esc":
                EscapePressed?.Invoke(this, EventArgs.Empty);
                return;
            case "ended":
                Ended?.Invoke(this, EventArgs.Empty);
                return;
        }

        if (!text.StartsWith("error ", StringComparison.Ordinal))
            return;

        _answer++;
        Log.Warning("El reproductor de YouTube rechazó el video {Id}: {Message}", current.YouTubeId, text);
        if (int.TryParse(text[6..], CultureInfo.InvariantCulture, out var code))
            Refused?.Invoke(this, code);
    }

    /// <summary>«position;duration;playing», a few times a second: the only way to know where an embedded video is.</summary>
    private void OnReport(string[] parts)
    {
        if (parts.Length == 3
            && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var position)
            && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var duration))
        {
            _state = new PlaybackState(
                HasVideo: true,
                IsPlaying: parts[2] == "1",
                Position: TimeSpan.FromSeconds(Math.Max(0, position)),
                Duration: TimeSpan.FromSeconds(Math.Max(0, duration)));

            // A video begins on its own (autoplay): under the logo or the black
            // screen, with the output off, or where a paused one fell, it is
            // stopped again.
            _played |= _state.IsPlaying;
            if (_state.IsPlaying && (_pausedForCover || _pausedForHiddenOutput || _keepPaused))
                Pause();

            if (_resumeAt > TimeSpan.Zero && duration > 0)
            {
                SeekTo(_resumeAt);
                _resumeAt = TimeSpan.Zero;
            }
        }

        // The first report means the page is alive: now the blur sticks (calls
        // made while it was still loading went nowhere).
        if (!_reported)
        {
            _reported = true;
            _answer++;
            SetBlur(_blur);
            SetBrightness(_brightness);
            RunTint();
            // Muted or un-muted, or the general volume moved, while it was loading.
            if (_loadedSound.Master != PlayerSound.Master)
                Run($"setMaster({PlayerSound.Master})");
            if (_loadedSound.Muted != _current!.Muted)
                Run(_current.Muted ? "mute()" : "unmute()");
        }

        if (_hint is { } hint)
        {
            _hint = null;
            Run($"hint({JsonSerializer.Serialize(hint)})");
        }
    }

    // ── Cuando se cae ────────────────────────────────────────────

    /// <summary>
    /// The page or the whole browser went away in the middle of a video: another
    /// one is started at the same place, unless this one had just started (what
    /// throws it down would do it again). The rule is the web panel's.
    /// </summary>
    private void OnFailed(object? sender, WebFailure failure)
    {
        // One that does not answer may answer again: the browser waits for it.
        if (!ReferenceEquals(sender, _browser) || failure == WebFailure.PageHung)
            return;

        var again = DateTime.UtcNow - StartedAt >= (_madeByItself ? WebPanel.HoldsUp : WebPanel.FallsAgain);
        DropBrowser();
        // Nothing on: the next video starts another one.
        if (_current is null)
            return;

        if (!again)
        {
            _madeByItself = false;
            Forget();
            Troubled?.Invoke(this, YouTubeProblem.Fallen);
            return;
        }

        // Before it plays, what is known is still of the video before.
        if (_played)
        {
            _resumeAt = _state.Position;
            // Paused for the output being off is paused too: turning it on says play.
            _keepPaused = !_state.IsPlaying && !_pausedForCover;
        }

        _madeByItself = true;
        EnsureStarted();
        Troubled?.Invoke(this, YouTubeProblem.BackAgain);
    }
}
