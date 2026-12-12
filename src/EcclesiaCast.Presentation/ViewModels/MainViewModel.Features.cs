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

    /// <summary>
    /// «Buscar actualizaciones…» and «Buscar actualizaciones al abrir» of
    /// Ayuda: the program looking for a new version (the Mac gets it in batch
    /// 25). Without it the search would say nothing at all.
    /// </summary>
    public bool HasUpdates => _platformInfo.IsAvailable(Feature.Updates);

    /// <summary>
    /// «Seguir la canción por lo que se escucha (beta)…»: turned on by its
    /// hidden file (<see cref="IsListeningAvailable"/>) and only where this
    /// system can listen (not the Mac yet), as Ajustes already shows it.
    /// </summary>
    public bool HasFollowSong => _platformInfo.IsAvailable(Feature.FollowSong) && IsListeningAvailable;

    /// <summary>
    /// A text written as Windows says its keys («Ctrl+Z», «F3»), as this
    /// computer says them: the same on Windows, ⌘ and the like on a Mac. Only
    /// the words of the program go through it, never a name the person wrote.
    /// </summary>
    public string Keys(string windowsText) => KeyNames.Text(_platformInfo.System, windowsText);

    /// <summary>The help of the volume under the LIVE: says what that system's own volume is.</summary>
    public string OutputVolumeHint => SystemTexts.ProgramVolume(_platformInfo.System);

    /// <summary>The help of «Reiniciar el sonido» in the menu.</summary>
    public string RestartSoundHint => SystemTexts.RestartSound(_platformInfo.System);

    /// <summary>«Spotify u otro reproductor» of the Music tab: the media keys of the system.</summary>
    public bool HasNowPlaying => _platformInfo.IsAvailable(Feature.NowPlaying);
}
