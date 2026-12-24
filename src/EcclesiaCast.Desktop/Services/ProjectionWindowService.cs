using Avalonia;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using Serilog;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The output window, in Avalonia: what the WPF <c>ProjectionWindowService</c>
/// does, and two things more.
/// <list type="bullet">
/// <item>While the output is on, <see cref="IPowerGuard"/> keeps the system
/// awake and the program at its pace.</item>
/// <item>When the screen of the output is unplugged the window is hidden at
/// once (its video paused), the program hears the output went off, and
/// <see cref="OutputScreenLost"/> says so to warn the operator. Plugged in
/// again, projecting works as always.</item>
/// </list>
/// </summary>
public sealed class ProjectionWindowService : IProjectionWindowService
{
    private readonly ProjectionViewModel _projection;
    private readonly IOutputWindowNative _native;
    private readonly IOperatorScreen _operatorScreen;
    private readonly IPowerGuard _power;
    private readonly IScreenList _screens;
    private OutputWindow? _window;
    private bool _windowClosed;
    private bool _projecting;
    private readonly Func<YouTubeSurface>? _youTube;

    /// <param name="web">The browser of this system, for YouTube's player; none on a Mac.</param>
    /// <param name="paths">Where the player's page is written.</param>
    public ProjectionWindowService(ProjectionViewModel projection, IOutputWindowNative native,
        IOperatorScreen operatorScreen, IPowerGuard power, IScreenList screens,
        IWebBrowserFactory? web = null, IPlatformPaths? paths = null)
    {
        if (web is not null && paths is not null)
            _youTube = () => new YouTubeSurface(web, Path.Combine(paths.DataFolder, "player"));
        _projection = projection;
        _native = native;
        _operatorScreen = operatorScreen;
        _power = power;
        _screens = screens;
        _screens.Changed += (_, _) => OnScreensChanged();
    }

    public bool IsOutputVisible => _window is { IsVisible: true } && !_windowClosed;

    public event EventHandler? VisibilityChanged;

    public event EventHandler? VideoEnded;

    public event EventHandler<int>? YouTubeRefused;

    /// <summary>YouTube's player could not start, fell or does not answer.</summary>
    public event EventHandler<YouTubeProblem>? YouTubeTroubled;

    public event EventHandler? TurnOffRequested;

    /// <summary>The screen the output was on went away (its name); the output is already off.</summary>
    public event EventHandler<string>? OutputScreenLost;

    /// <summary>The window, for the tests.</summary>
    internal OutputWindow? Window => _window;

    public void EnsureVisible(DisplayInfo display)
    {
        // Full screen and the floating window are different kinds of window
        // (border, taskbar, activation): going from one to the other makes a new one.
        var floating = FloatingOutput.IsFloating(display);
        if (_window is not null && !_windowClosed && _window.IsFloating != floating)
        {
            var old = _window;
            _window = null;
            old.CloseForGood();
        }

        if (_window is null || _windowClosed)
        {
            _window = new OutputWindow(_projection, _native, _operatorScreen, floating, _screens, _youTube);
            _windowClosed = false;
            var window = _window;
            window.PropertyChanged += (_, e) =>
            {
                if (e.Property == Visual.IsVisibleProperty && ReferenceEquals(window, _window))
                    OnVisibilityChanged();
            };
            window.Closed += (_, _) =>
            {
                if (!ReferenceEquals(window, _window))
                    return;
                _windowClosed = true;
                OnVisibilityChanged();
            };
            window.VideoEnded += (_, _) => VideoEnded?.Invoke(this, EventArgs.Empty);
            window.YouTubeRefused += (_, code) => YouTubeRefused?.Invoke(this, code);
            window.YouTubeTroubled += (_, problem) => YouTubeTroubled?.Invoke(this, problem);
            window.TurnOffRequested += (_, _) => TurnOffRequested?.Invoke(this, EventArgs.Empty);
        }

        // Still fading to black to switch off counts as hidden: its video was
        // already paused, and it has to pick up again.
        var wasHidden = !_window.IsVisible || _window.IsFadingOut;
        _window.ShowOn(display);

        // Coming back from "output off": pick the video up where it stopped.
        if (wasHidden)
            _window.ResumeAfterHiddenOutput();
    }

    /// <summary>Hides the output. The video is paused too, so its sound stops with it.</summary>
    public void HideOutput()
    {
        _window?.PauseForHiddenOutput();
        _window?.FadeOutAndHide();
    }

    /// <summary>
    /// What the output shows, for «/salida/pantalla». YouTube's player and the
    /// web pages are windows of the system over ours: they are not in it.
    /// </summary>
    public IScreenPicture? CaptureScreen(int maxLongSide)
    {
        if (!IsOutputVisible)
            return null;

        using var frame = _window!.CaptureStage(maxLongSide);
        return frame is null ? null : new AvaloniaScreenPicture(frame);
    }

    // ── Transporte del video proyectado ──────────────────────────

    public PlaybackState Playback => _window?.PlaybackState ?? PlaybackState.None;

    public void TogglePlayPause() => _window?.TogglePlayPause();

    public void SeekTo(TimeSpan position) => _window?.SeekTo(position);

    public void Skip(TimeSpan delta) => _window?.Skip(delta);

    // ── Encendido y pantallas ────────────────────────────────────

    private void OnVisibilityChanged()
    {
        var on = IsOutputVisible;
        if (on != _projecting)
        {
            _projecting = on;
            if (on)
                _power.BeginProjecting();
            else
                _power.EndProjecting();
        }

        VisibilityChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnScreensChanged()
    {
        // The floating window is on no screen in particular: none can take it away.
        if (_window is not { IsVisible: true, IsFloating: false } window || _windowClosed
            || window.Display is not { } display)
            return;

        var now = _screens.GetDisplays();
        if (AvaloniaDisplayProvider.Find(display, now) is not { } same)
        {
            Log.Warning("Se desconectó la pantalla de la salida ({Display}): se apaga la salida", display.Name);
            window.PauseForHiddenOutput();
            window.HideNow();
            OutputScreenLost?.Invoke(this, display.Name);
            return;
        }

        // Back in another mode, or moved in the arrangement: it follows.
        if (same != display)
        {
            Log.Information("La pantalla de la salida cambió ({Display}): se vuelve a ubicar", same.DeviceName);
            window.ShowOn(same);
        }
    }
}
