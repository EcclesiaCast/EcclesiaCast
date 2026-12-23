using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Media;

namespace EcclesiaCast.App.Services;

/// <summary>Owns the fullscreen output window shown on the projection display.</summary>
public interface IProjectionWindowService
{
    bool IsOutputVisible { get; }

    /// <summary>Where the projected video is; <see cref="PlaybackState.None"/> when nothing plays.</summary>
    PlaybackState Playback { get; }

    void TogglePlayPause();

    void SeekTo(TimeSpan position);

    /// <summary>Jumps forward (positive) or back (negative) within the video.</summary>
    void Skip(TimeSpan delta);

    /// <summary>Raised whenever the output window becomes visible or hidden.</summary>
    event EventHandler? VisibilityChanged;

    /// <summary>Raised when the projected video finishes without looping.</summary>
    event EventHandler? VideoEnded;

    /// <summary>YouTube refused the projected video; the number is the player's error.</summary>
    event EventHandler<int>? YouTubeRefused;

    /// <summary>
    /// Raised when the operator double-clicks the output while it covers the
    /// operator panel (a single screen): they want the panel back.
    /// </summary>
    event EventHandler? TurnOffRequested;

    /// <summary>Shows (or moves) the output window fullscreen on the given display.</summary>
    void EnsureVisible(DisplayInfo display);

    void HideOutput();

    /// <summary>
    /// A frozen picture of what the output window shows, for the stream; null
    /// when it is off. YouTube is a window of its own and does not come out.
    /// </summary>
    System.Windows.Media.Imaging.BitmapSource? CaptureScreen(int maxLongSide);
}
