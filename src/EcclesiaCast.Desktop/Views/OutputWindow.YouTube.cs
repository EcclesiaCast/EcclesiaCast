using Avalonia.Controls.ApplicationLifetimes;
using EcclesiaCast.Desktop.Controls;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The output with a YouTube video on. It is a browser's window: the mouse and
/// the keyboard over it come told by its page, and do what they do over
/// anything else.
/// </summary>
public sealed partial class OutputWindow
{
    /// <summary>YouTube refused the video on the screen (its error number); the screen is black.</summary>
    public event EventHandler<int>? YouTubeRefused;

    public event EventHandler<YouTubeProblem>? YouTubeTroubled;

    /// <summary>The way back, over a video: the first one projected on the operator's screen (once per run, as the other).</summary>
    private static bool s_youTubeWayBackShown;

    /// <summary>For the tests: as when the program has just been opened.</summary>
    internal static void ForgetWayBackOverYouTube() => s_youTubeWayBackShown = false;

    private void ListenToYouTube()
    {
        Projected.YouTubeRefused += (_, code) => YouTubeRefused?.Invoke(this, code);
        Projected.YouTubeTroubled += (_, problem) => YouTubeTroubled?.Invoke(this, problem);
        Projected.YouTubeMenuRequested += (_, _) => ContextMenu?.Open(this);
        Projected.YouTubeDoubleClicked += (_, _) =>
        {
            if (CoversOperator)
                TurnOffFromYouTube();
        };
        // Esc with the keyboard in the video (it was clicked): the same as in
        // the operator's window, on whatever screen this is.
        Projected.YouTubeEscapePressed += (_, _) =>
        {
            if (!IsFloating)
                TurnOffFromYouTube();
        };
    }

    private void TurnOffFromYouTube()
    {
        TurnOffRequested?.Invoke(this, EventArgs.Empty);
        // The video had the keyboard, and it is not seen any more.
        (Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow?.Activate();
    }

    /// <summary>The way back drawn by this window would be behind the video: the page shows it.</summary>
    private void ShowWayBackOverYouTube()
    {
        if (s_youTubeWayBackShown || !CoversOperator || Projected is not { ShowsYouTube: true, YouTube: { } player })
            return;

        s_youTubeWayBackShown = true;
        player.ShowHint(WayBackText);
    }
}
