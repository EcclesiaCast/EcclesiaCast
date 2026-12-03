using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Presentation.ViewModels;

public sealed partial class MainViewModel
{
    // ── Lo que hay en este sistema (tanda 21b) ───────────────────
    //
    // What does not exist on every system is not shown there: the button is
    // missing on the Mac, as «⧉ En una ventana» already is. In Windows all of
    // it is true and nothing changes.

    /// <summary>«▶ YouTube» of the media bar: the browser of YouTube inside the program.</summary>
    public bool HasYouTubeBrowser => _platformInfo.IsAvailable(Feature.YouTubeBrowser);

    /// <summary>«🌐 Web» and «🖼 Imágenes» of the media bar: the web panel.</summary>
    public bool HasWebPanel => _platformInfo.IsAvailable(Feature.WebPanel);

    /// <summary>«🖥 Ventana» of the media bar: another program's window on the output.</summary>
    public bool HasWindowCapture => _platformInfo.IsAvailable(Feature.WindowCapture);

    /// <summary>
    /// yt-dlp is there: «🔗» (a video by its link), «Descargar para uso
    /// local», 💾 and the sound of YouTube in the Music tab. Without it a video
    /// added by its link could neither play nor be downloaded.
    /// </summary>
    public bool HasYouTubeTools => _platformInfo.IsAvailable(Feature.YouTubeTools);

    /// <summary>«Spotify u otro reproductor» of the Music tab: the media keys of the system.</summary>
    public bool HasNowPlaying => _platformInfo.IsAvailable(Feature.NowPlaying);
}
