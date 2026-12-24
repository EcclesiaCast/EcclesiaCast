using EcclesiaCast.Core.Media;
using Serilog;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// A minimal page hosting YouTube's IFrame player API, which gives us the
/// end-of-video event and programmatic control while keeping the official
/// player (and the signed-in session) intact. Both programs of Windows play
/// with it: it is written to disk and served over <see cref="Host"/>; the
/// video and its options arrive as query parameters.
/// </summary>
public static class YouTubePlayerPage
{
    /// <summary>
    /// Host name the page is served under. YouTube's IFrame API refuses to
    /// play (error 153) when the embedding page has no real origin, so the
    /// page is mapped to a virtual host.
    /// </summary>
    public const string Host = "player.ecclesiacast.local";

    private const string FileName = "player.html";

    /// <summary>
    /// Drops the page in the folder the virtual host serves. Rewrites it only
    /// when the contents changed, so recreating the output window (moving to
    /// another monitor) can't collide with a copy still being written.
    /// </summary>
    public static void Write(string folder)
    {
        var page = Path.Combine(folder, FileName);
        try
        {
            Directory.CreateDirectory(folder);
            if (File.Exists(page) && File.ReadAllText(page) == Html)
                return;
            File.WriteAllText(page, Html);
        }
        catch (IOException ex)
        {
            // Another surface just wrote the same bytes; carry on.
            Log.Debug(ex, "No se pudo reescribir la página del reproductor");
        }
    }

    /// <summary>The page with this video, at the general volume of the program.</summary>
    public static string AddressOf(MediaItem media, int master)
    {
        var loop = media.EndBehavior == VideoEndBehavior.Loop ? "1" : "0";
        var muted = media.Muted ? "1" : "0";
        return StartOf(media.YouTubeId!)
            + $"loop={loop}&muted={muted}&volume={media.Volume}&master={master}";
    }

    /// <summary>Whether <paramref name="address"/> is this page, from its own host, with that video.</summary>
    public static bool IsPageOf(string address, string videoId) =>
        address.StartsWith(StartOf(videoId), StringComparison.Ordinal);

    private static string StartOf(string videoId) => $"https://{Host}/{FileName}?v={Uri.EscapeDataString(videoId)}&";

    public const string Html = """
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
                    + 'background:rgba(47,99,201,.8);color:#fff;font:20px "Segoe UI",sans-serif;' // no se traduce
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
