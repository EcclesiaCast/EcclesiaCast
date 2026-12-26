using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// YouTube played over the internet, on the output only: LIVE and PREVIEW
/// show its poster, as in WPF. The player is made with the first video, and
/// only where the system brings a browser.
/// </summary>
public sealed partial class ProjectedView
{
    /// <summary>Makes the player; null where there is none (a Mac, the previews).</summary>
    public Func<YouTubeSurface>? MakeYouTube { get; init; }

    /// <summary>The player, once a YouTube video was projected.</summary>
    internal YouTubeSurface? YouTube { get; private set; }

    /// <summary>YouTube refused the video (its error number); the screen is black.</summary>
    public event EventHandler<int>? YouTubeRefused;

    /// <summary>The player could not start, fell or does not answer.</summary>
    public event EventHandler<YouTubeProblem>? YouTubeTroubled;

    /// <summary>What was done over the video, which Avalonia does not hear by itself.</summary>
    public event EventHandler? YouTubeDoubleClicked;

    /// <inheritdoc cref="YouTubeDoubleClicked"/>
    public event EventHandler? YouTubeMenuRequested;

    /// <inheritdoc cref="YouTubeDoubleClicked"/>
    public event EventHandler? YouTubeEscapePressed;

    /// <summary>The background is a YouTube video, and this view plays them.</summary>
    internal bool ShowsYouTube => IsLiveOutput && MakeYouTube is not null && BackgroundMedia?.Type == MediaType.YouTube;

    private bool _youTubeOut;

    /// <summary>
    /// The screen is fading to black to switch off: the browser's window
    /// cannot fade with it, so it goes at once.
    /// </summary>
    internal bool HidesYouTube
    {
        get => _youTubeOut;
        set
        {
            _youTubeOut = value;
            UpdateYouTubeCover();
        }
    }

    private void UpdateYouTube()
    {
        if (!ShowsYouTube)
        {
            YouTube?.Clear();
            UpdateYouTubeCover();
            return;
        }

        if (YouTube is null)
        {
            var player = YouTube = MakeYouTube!();
            // Above the background video, as in WPF.
            _root.Children.Insert(_root.Children.IndexOf(_video!) + 1, player);
            player.Ended += (_, _) => VideoEnded?.Invoke(this, EventArgs.Empty);
            player.Refused += (_, code) => YouTubeRefused?.Invoke(this, code);
            player.Troubled += (_, problem) => YouTubeTroubled?.Invoke(this, problem);
            player.DoubleClicked += (_, _) => YouTubeDoubleClicked?.Invoke(this, EventArgs.Empty);
            player.MenuRequested += (_, _) => YouTubeMenuRequested?.Invoke(this, EventArgs.Empty);
            player.EscapePressed += (_, _) => YouTubeEscapePressed?.Invoke(this, EventArgs.Empty);
        }

        YouTube.Play(BackgroundMedia);
        YouTube.SetBlur(ShownBlur(BackgroundBlur));
        ApplyYouTubeColour();
        UpdateYouTubeCover();
    }

    /// <summary>
    /// The same veils inside the page of YouTube, a window on top of these:
    /// the tab's brightness plus the media's own, and its tint.
    /// </summary>
    private void ApplyYouTubeColour()
    {
        YouTube?.SetBrightness(MediaColour.Brightness(BackgroundBrightness, BackgroundMedia));
        YouTube?.SetTint(BackgroundMedia);
    }

    /// <summary>
    /// Nothing of Avalonia can cover the browser's window: while the logo or
    /// the black screen is meant to be seen the player is hidden, and paused.
    /// </summary>
    private void UpdateYouTubeCover()
    {
        if (YouTube is not { } player)
            return;

        var covered = State is OutputState.Logo or OutputState.Black;
        player.IsVisible = ShowsYouTube && !covered && !_youTubeOut;
        if (!ShowsYouTube)
            return;

        if (covered)
            player.PauseForCover();
        else
            player.ResumeAfterCover();
    }
}
