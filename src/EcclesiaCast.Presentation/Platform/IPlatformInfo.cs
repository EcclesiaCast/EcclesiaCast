namespace EcclesiaCast.Presentation.Platform;

public enum PlatformSystem { Windows, Mac }

/// <summary>The functions that do not exist on every system.</summary>
public enum Feature
{
    /// <summary>Showing another program's window on the output.</summary>
    WindowCapture,

    /// <summary>The web page panel.</summary>
    WebPanel,

    /// <summary>A YouTube live stream on the output.</summary>
    YouTubeLive,

    /// <summary>Bringing in a PowerPoint deck.</summary>
    PowerPoint,

    /// <summary>What is playing on the computer, and the media keys.</summary>
    NowPlaying,

    /// <summary>Seguir la canción: moving the slides by listening.</summary>
    FollowSong,

    /// <summary>The spelling checker of the editors.</summary>
    SpellCheck,

    /// <summary>«⧉ En una ventana»: the output in an ordinary window.</summary>
    FloatingOutput,

    /// <summary>The program looking for a new version and installing it.</summary>
    Updates,

    /// <summary>
    /// The browser of YouTube inside the program («▶ YouTube» of the media
    /// bar: signing in and picking videos). It needs the web engine.
    /// </summary>
    YouTubeBrowser,

    /// <summary>
    /// yt-dlp and its helper (<see cref="Services.HelperTools"/>): bringing a
    /// YouTube video by its link, downloading it for local use, and the sound
    /// of YouTube in the Music tab. On the Mac since batch 24b.
    /// </summary>
    YouTubeTools,

    /// <summary>
    /// «Ver antes de proyectar» (1.6.1): a click shows on PREVIEW, a double
    /// click projects. The view model has it; the Mac's window has no box for it yet.
    /// </summary>
    PreviewBeforeProject,

    /// <summary>
    /// The «📡» boxes of 1.6.1 (quick text, footer notice, media tabs): what
    /// goes out on OBS or vMix. The view model has them; the Mac's window does not yet.
    /// </summary>
    StreamBoxes,
}

/// <summary>
/// Which system this is and whether a function exists here, so a screen can
/// hide the button or explain why it is not there. A function that is missing
/// never fails in silence.
/// </summary>
public interface IPlatformInfo
{
    PlatformSystem System { get; }

    bool IsAvailable(Feature feature);
}
