using System.Windows.Controls;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Media;
using Microsoft.Web.WebView2.Core;
using Serilog;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// Plays a YouTube video full screen using the official embedded player,
/// signed in with the operator's own browser session (so a Premium account
/// gets its usual ad-free playback).
/// </summary>
public partial class YouTubeSurface : UserControl
{
    private bool _ready;
    private MediaItem? _pending;
    private string? _currentId;

    public YouTubeSurface()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            PlayerSound.MasterChanged -= OnMasterChanged;
            PlayerSound.MasterChanged += OnMasterChanged;
            await EnsureBrowserAsync();
        };
        Unloaded += (_, _) => PlayerSound.MasterChanged -= OnMasterChanged;
    }

    /// <summary>
    /// The program's general volume moved: YouTube plays in the browser, not in
    /// the program's own sound, so it is told apart.
    /// </summary>
    private void OnMasterChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() => Run($"setMaster({PlayerSound.Master})"));

    /// <summary>Raised when the video reaches its end and shouldn't loop.</summary>
    public event EventHandler<VideoEndBehavior>? Ended;

    /// <summary>
    /// A double click, a right click or Esc over the video. The video is a
    /// separate native window that WPF never hears from, so a cover inside the
    /// page catches them: the YouTube player itself never gets the mouse (no
    /// controls appearing, no keyboard trapped in it) and the output window
    /// does with them what it does over anything else.
    /// </summary>
    public event EventHandler? DoubleClicked;

    /// <inheritdoc cref="DoubleClicked"/>
    public event EventHandler? MenuRequested;

    /// <inheritdoc cref="DoubleClicked"/>
    public event EventHandler? EscapePressed;

    private async Task EnsureBrowserAsync()
    {
        if (_ready)
            return;

        try
        {
            var environment = await WebViewProfile.GetEnvironmentAsync();
            await Browser.EnsureCoreWebView2Async(environment);

            Browser.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            Browser.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;
            Browser.CoreWebView2.Settings.IsStatusBarEnabled = false;
            Browser.CoreWebView2.WebMessageReceived += OnWebMessage;

            // Serve the player page from a real https origin. Loading it with
            // NavigateToString leaves the origin null and YouTube then refuses
            // to play with "error 153: video player configuration error".
            YouTubePlayerPage.Write(WebViewProfile.PlayerFolder);
            Browser.CoreWebView2.SetVirtualHostNameToFolderMapping(
                YouTubePlayerPage.Host,
                WebViewProfile.PlayerFolder,
                CoreWebView2HostResourceAccessKind.DenyCors);

            _ready = true;

            if (_pending is { } pending)
            {
                _pending = null;
                Play(pending);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "No se pudo iniciar el navegador embebido (WebView2)");
        }
    }

    /// <summary>Loads and plays the video; call with null to clear the player.</summary>
    public void Play(MediaItem? media)
    {
        if (media is not { Type: MediaType.YouTube } || string.IsNullOrWhiteSpace(media.YouTubeId))
        {
            Clear();
            return;
        }

        if (!_ready)
        {
            _pending = media;
            return;
        }

        if (media.YouTubeId == _currentId)
        {
            // The same video is not restarted, but the sound can change under
            // it (a tab was muted or un-muted while it plays).
            Run(media.Muted ? "mute()" : "unmute()");
            return;
        }

        _currentId = media.YouTubeId;
        _blur = media.Blur;
        _blurApplied = false;
        Browser.CoreWebView2.Navigate(YouTubePlayerPage.AddressOf(media, PlayerSound.Master));
    }

    public void Clear()
    {
        _pending = null;
        _currentId = null;
        _hint = null;
        _state = PlaybackState.None;
        _pausedForHiddenOutput = false;
        _pausedForCover = false;
        // CoreWebView2 is null again once the window that held it has closed.
        if (_ready && Browser.CoreWebView2 is not null)
            Browser.NavigateToString("<html><body style='margin:0;background:#000'></body></html>");
    }

    // ── Transporte (barra de reproducción del operador) ──────────

    private PlaybackState _state = PlaybackState.None;
    private bool _pausedForHiddenOutput;
    private bool _pausedForCover;

    /// <summary>Last position the page reported; it posts one every 300 ms.</summary>
    public PlaybackState State => _currentId is null ? PlaybackState.None : _state;

    public void Pause() => Run("pause()");

    public void Resume() => Run("play()");

    public void TogglePlayPause() => Run(_state.IsPlaying ? "pause()" : "play()");

    public void PauseForHiddenOutput()
    {
        if (_currentId is null || !_state.IsPlaying)
            return;

        _pausedForHiddenOutput = true;
        Pause();
    }

    public void ResumeAfterHiddenOutput()
    {
        if (!_pausedForHiddenOutput)
            return;

        _pausedForHiddenOutput = false;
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
        if (_currentId is null)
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

    public void SeekTo(TimeSpan position) =>
        Run($"seek({Math.Max(0, position.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture)})");

    public void Skip(TimeSpan delta) => SeekTo(_state.Position + delta);

    /// <summary>
    /// Blurs the video, 0–100. WebView2 hosts a native window, so a WPF effect
    /// can't touch it — the blur is applied as a CSS filter inside the page.
    /// </summary>
    public void SetBlur(double amount)
    {
        _blur = Math.Clamp(amount, 0, 100);
        Run($"blur({(_blur * 0.6).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)})");
    }

    /// <summary>
    /// Darkens or lightens the video, −100 to +100: a black or white veil
    /// inside the page, the same the output draws over pictures and VLC videos.
    /// </summary>
    public void SetBrightness(double amount)
    {
        _brightness = Math.Clamp(amount, MediaTabRule.MinBrightness, MediaTabRule.MaxBrightness);
        var opacity = MediaTabRule.VeilOpacity(_brightness).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        Run($"veil('{(_brightness < 0 ? "#000" : "#fff")}', {opacity})");
    }

    /// <summary>The media's own tint, washed over the video inside the page.</summary>
    public void SetTint(MediaItem? media)
    {
        var colour = BrightnessVeil.TintBrush(media?.Tint)?.Color;
        _tintColour = colour is { } c ? $"#{c.R:X2}{c.G:X2}{c.B:X2}" : "#000";
        _tintOpacity = colour is null ? 0 : MediaColour.TintOpacity(media);
        RunTint();
    }

    private void RunTint() =>
        Run($"tint('{_tintColour}', {_tintOpacity.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)})");

    private string _tintColour = "#000";
    private double _tintOpacity;
    private double _brightness;
    private double _blur;
    private bool _blurApplied;
    private string? _hint;

    /// <summary>
    /// Shows a line of text over the video for a few seconds, from inside the
    /// page: a WPF element cannot be drawn over this native window. It waits
    /// for the player to report, so it appears with the video.
    /// </summary>
    public void ShowHint(string text) => _hint = text;

    /// <summary>Calls one of the page's helper functions; ignored if it isn't ready.</summary>
    private void Run(string call)
    {
        if (!_ready || _currentId is null)
            return;

        try
        {
            _ = Browser.CoreWebView2.ExecuteScriptAsync($"window.ec && window.ec.{call};");
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo controlar el reproductor de YouTube ({Call})", call);
        }
    }

    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        var message = e.TryGetWebMessageAsString();

        // The page posts "t <position>;<duration>;<playing>" a few times a
        // second — it is the only way to know where an embedded video is.
        if (message?.StartsWith("t ") == true)
        {
            var parts = message[2..].Split(';');
            if (parts.Length == 3
                && double.TryParse(parts[0], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var position)
                && double.TryParse(parts[1], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var duration))
            {
                _state = new PlaybackState(
                    HasVideo: true,
                    IsPlaying: parts[2] == "1",
                    Position: TimeSpan.FromSeconds(Math.Max(0, position)),
                    Duration: TimeSpan.FromSeconds(Math.Max(0, duration)));

                // A video that was asked to start while the logo or the black
                // screen covered it begins on its own (autoplay): stop it again.
                if (_pausedForCover && _state.IsPlaying)
                    Pause();
            }

            // The first report means the page is alive: now the blur sticks
            // (calls made while it was still loading went nowhere).
            if (!_blurApplied)
            {
                _blurApplied = true;
                SetBlur(_blur);
                SetBrightness(_brightness);
                RunTint();
            }

            if (_hint is { } hint)
            {
                _hint = null;
                Run($"hint({System.Text.Json.JsonSerializer.Serialize(hint)})");
            }
            return;
        }

        // What the mouse and the keyboard do over the video: the page catches
        // them (the YouTube player never gets them) and passes them on.
        switch (message)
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
        }

        // The page posts "ended" when playback finishes without looping.
        if (message == "ended")
        {
            Ended?.Invoke(this, VideoEndBehavior.Stop);
            return;
        }

        // ...and "error N" when YouTube itself refuses to play the video, which
        // otherwise only shows up as a message on the projector.
        if (message?.StartsWith("error ") == true)
        {
            Log.Warning("El reproductor de YouTube rechazó el video {Id}: {Message}", _currentId, message);
            if (int.TryParse(message[6..], out var code))
                Refused?.Invoke(this, code);
        }
    }

    /// <summary>
    /// YouTube refused the video (the IFrame API's error number). The page has
    /// already hidden YouTube's own error card, so the screen is black.
    /// </summary>
    public event EventHandler<int>? Refused;
}
