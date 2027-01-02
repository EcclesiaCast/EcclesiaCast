using System.IO;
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
    private const string PlayerPage = "player.html";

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
            WritePlayerPage();
            Browser.CoreWebView2.SetVirtualHostNameToFolderMapping(
                WebViewProfile.PlayerHost,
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

    /// <summary>
    /// Drops the player page on disk for the virtual host to serve. Rewrites it
    /// only when the contents changed, so recreating the output window (moving
    /// to another monitor) can't collide with a copy still being written.
    /// </summary>
    private static void WritePlayerPage()
    {
        var page = Path.Combine(WebViewProfile.PlayerFolder, PlayerPage);
        try
        {
            Directory.CreateDirectory(WebViewProfile.PlayerFolder);
            if (File.Exists(page) && File.ReadAllText(page) == PlayerHtml)
                return;
            File.WriteAllText(page, PlayerHtml);
        }
        catch (IOException ex)
        {
            // Another surface just wrote the same bytes; carry on.
            Log.Debug(ex, "No se pudo reescribir la página del reproductor");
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
        var loop = media.EndBehavior == VideoEndBehavior.Loop ? "1" : "0";
        var muted = media.Muted ? "1" : "0";
        Browser.CoreWebView2.Navigate(
            $"https://{WebViewProfile.PlayerHost}/{PlayerPage}" +
            $"?v={Uri.EscapeDataString(media.YouTubeId!)}&loop={loop}&muted={muted}&volume={media.Volume}&master={PlayerSound.Master}");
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

    /// <summary>
    /// A minimal page hosting YouTube's IFrame player API, which gives us the
    /// end-of-video event and programmatic control while keeping the official
    /// player (and the signed-in session) intact. Written to disk once and
    /// served over <see cref="WebViewProfile.PlayerHost"/>; the video and its
    /// options arrive as query parameters.
    /// </summary>
    private const string PlayerHtml = """
        <!doctype html>
        <html>
          <head><meta charset="utf-8"><style>
            html,body{margin:0;height:100%;background:#000;overflow:hidden}
            #player{width:100%;height:100%}
            #cover{position:fixed;left:0;top:0;right:0;bottom:0;z-index:5;background:transparent}
          </style></head>
          <body>
            <div id="player"></div>
            <!-- Over the player: the mouse lands here, never in YouTube's player. -->
            <div id="cover"></div>
            <script src="https://www.youtube.com/iframe_api"></script>
            <script>
              var params = new URLSearchParams(location.search);
              var videoId = params.get('v');
              var loop = params.get('loop') === '1';
              var muted = params.get('muted') === '1';
              var volume = parseInt(params.get('volume') || '100', 10);
              // The program's general volume («Volumen» under LIVE), over the video's own.
              var master = parseInt(params.get('master') || '100', 10);
              function level() { return Math.round(volume * master / 100); }
              var player;
              function post(text) {
                try { window.chrome.webview.postMessage(String(text)); } catch (e) {}
              }
              // The mouse and Esc over the video belong to the program, not to
              // YouTube: they are passed on to the output window.
              var cover = document.getElementById('cover');
              cover.addEventListener('dblclick', function (e) { e.preventDefault(); post('dblclick'); });
              cover.addEventListener('contextmenu', function (e) { e.preventDefault(); post('menu'); });
              document.addEventListener('keydown', function (e) {
                if (e.key === 'Escape') { e.preventDefault(); post('esc'); }
              });
              function onYouTubeIframeAPIReady() {
                player = new YT.Player('player', {
                  videoId: videoId,
                  playerVars: {
                    origin: location.origin,
                    autoplay: 1, controls: 0, rel: 0, modestbranding: 1,
                    iv_load_policy: 3, playsinline: 1, fs: 0, disablekb: 1,
                    // Asks for captions off. Note this only expresses a
                    // preference: when the signed-in account has "always show
                    // captions" set, the embedded player shows them anyway and
                    // neither unloadModule('captions') nor setOption(...,'track',{})
                    // overrides it (both verified against the real player). The
                    // fix is to turn captions off in the YouTube account itself.
                    cc_load_policy: 0
                  },
                  events: {
                    onReady: function (e) {
                      if (muted) { e.target.mute(); } else { e.target.unMute(); e.target.setVolume(level()); }
                      e.target.playVideo();
                      startReporting();
                    },
                    onStateChange: function (e) {
                      if (e.data === YT.PlayerState.ENDED) {
                        if (loop) { player.seekTo(0); player.playVideo(); }
                        else { post('ended'); }
                      }
                    },
                    // YouTube's error card is not for the congregation: the
                    // screen goes black and the operator is told what to do.
                    onError: function (e) {
                      document.getElementById('player').style.visibility = 'hidden';
                      post('error ' + e.data);
                    }
                  }
                });
              }

              // The host has no other way to know where the video is, so the
              // page reports its position a few times a second, and exposes
              // the transport controls the operator's play bar drives.
              function startReporting() {
                setInterval(function () {
                  try {
                    var playing = player.getPlayerState() === YT.PlayerState.PLAYING;
                    post('t ' + player.getCurrentTime() + ';' + player.getDuration() + ';' + (playing ? '1' : '0'));
                  } catch (e) {}
                }, 300);
              }

              window.ec = {
                play: function () { try { player.playVideo(); } catch (e) {} },
                pause: function () { try { player.pauseVideo(); } catch (e) {} },
                seek: function (seconds) { try { player.seekTo(seconds, true); } catch (e) {} },
                mute: function () { try { player.mute(); } catch (e) {} },
                unmute: function () { try { player.unMute(); player.setVolume(level()); } catch (e) {} },
                setMaster: function (m) { master = m; try { player.setVolume(level()); } catch (e) {} },
                // Blurring shrinks the picture at the edges, so scale it up a
                // little to keep the screen covered.
                blur: function (px) {
                  var box = document.getElementById('player');
                  box.style.filter = px > 0 ? 'blur(' + px + 'px)' : '';
                  box.style.transform = px > 0 ? 'scale(1.08)' : '';
                },
                // The «Brillo» of the tab: a black or white veil over the video.
                veil: function (color, opacity) {
                  var v = document.getElementById('ecveil');
                  if (!v) {
                    v = document.createElement('div');
                    v.id = 'ecveil';
                    v.style.cssText = 'position:fixed;left:0;top:0;right:0;bottom:0;pointer-events:none;z-index:5';
                    document.body.appendChild(v);
                  }
                  v.style.background = color;
                  v.style.opacity = opacity;
                  v.style.display = opacity > 0 ? 'block' : 'none';
                },
                // The «Tinte» of the media, over the brightness.
                tint: function (color, opacity) {
                  var t = document.getElementById('ectint');
                  if (!t) {
                    t = document.createElement('div');
                    t.id = 'ectint';
                    t.style.cssText = 'position:fixed;left:0;top:0;right:0;bottom:0;pointer-events:none;z-index:5';
                    document.body.appendChild(t);
                  }
                  t.style.background = color;
                  t.style.opacity = opacity;
                  t.style.display = opacity > 0 ? 'block' : 'none';
                },
                // The way back to the program, as the output shows it over
                // anything else: on top, for six seconds, then it fades.
                hint: function (text) {
                  var note = document.createElement('div');
                  note.textContent = text;
                  note.style.cssText = 'position:fixed;top:0;left:50%;transform:translateX(-50%);'
                    + 'background:rgba(47,99,201,.8);color:#fff;font:20px "Segoe UI",sans-serif;'
                    + 'padding:12px 26px;border-radius:0 0 10px 10px;z-index:10;transition:opacity .7s';
                  document.body.appendChild(note);
                  setTimeout(function () { note.style.opacity = '0'; }, 6000);
                  setTimeout(function () { note.remove(); }, 6800);
                }
              };
            </script>
          </body>
        </html>
        """;
}
