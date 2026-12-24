using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Media;

namespace EcclesiaCast.App.Services;

public sealed class ProjectionWindowService(ProjectionViewModel projectionViewModel)
    : IProjectionWindowService
{
    private OutputWindow? _window;

    public bool IsOutputVisible => _window?.IsVisible == true;

    public event EventHandler? VisibilityChanged;

    public event EventHandler? VideoEnded;

    public event EventHandler<int>? YouTubeRefused;

    public event EventHandler? TurnOffRequested;

    public void EnsureVisible(DisplayInfo display)
    {
        // Full screen and the floating window are different kinds of window
        // (border, taskbar, activation): going from one to the other makes a new one.
        var floating = FloatingOutput.IsFloating(display);
        if (_window is not null && _window.IsFloating != floating)
        {
            var old = _window;
            _window = null;
            old.CloseForGood();
        }

        if (_window is null || !_window.IsLoaded)
        {
            _window = new OutputWindow(floating) { DataContext = projectionViewModel };
            _window.IsVisibleChanged += (_, _) =>
                VisibilityChanged?.Invoke(this, EventArgs.Empty);
            _window.VideoEnded += (_, _) => VideoEnded?.Invoke(this, EventArgs.Empty);
            _window.YouTubeRefused += (_, code) => YouTubeRefused?.Invoke(this, code);
            _window.TurnOffRequested += (_, _) => TurnOffRequested?.Invoke(this, EventArgs.Empty);

            // The operator's Live panel draws the very picture the projector
            // is drawing, so the video moves there too instead of sitting on
            // a still poster — and nothing is decoded twice.
            _window.VideoFrameChanged += (_, frame) => projectionViewModel.LiveFrame = frame;
            _window.LogoFrameChanged += (_, frame) => projectionViewModel.LiveLogoFrame = frame;
        }

        // Still fading to black to switch off counts as hidden: its video was
        // already paused, and it has to pick up again.
        var wasHidden = !_window.IsVisible || _window.IsFadingOut;
        _window.ShowOn(display);

        // Coming back from "output off": pick the video up where it stopped.
        if (wasHidden)
            _window.ResumeAfterHiddenOutput();
    }

    /// <summary>
    /// Hides the output. The video is paused too: hiding the window on its own
    /// left it playing, so the sound kept going out and coming back mid-clip.
    /// </summary>
    public void HideOutput()
    {
        _window?.PauseForHiddenOutput();
        _window?.FadeOutAndHide();
    }

    public IScreenPicture? CaptureScreen(int maxLongSide) =>
        _window is { IsVisible: true } window && window.CaptureStage(maxLongSide) is { } frame
            ? new Platform.WpfScreenPicture(frame)
            : null;

    // ── Transporte del video proyectado ──────────────────────────

    public PlaybackState Playback => _window?.PlaybackState ?? PlaybackState.None;

    public void TogglePlayPause() => _window?.TogglePlayPause();

    public void SeekTo(TimeSpan position) => _window?.SeekTo(position);

    public void Skip(TimeSpan delta) => _window?.Skip(delta);
}
