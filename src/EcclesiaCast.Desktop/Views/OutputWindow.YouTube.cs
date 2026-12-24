using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives.PopupPositioning;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Platform.Windows;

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
        Projected.YouTubeMenuRequested += (_, _) => OpenMenuOverYouTube();
        Projected.YouTubeDoubleClicked += (_, _) =>
        {
            if (CoversOperator)
                TurnOffAndGoBack();
        };
        // Esc with the keyboard in the video (it was clicked): the same as in
        // the operator's window, on whatever screen this is.
        Projected.YouTubeEscapePressed += (_, _) =>
        {
            if (!IsFloating)
                TurnOffAndGoBack();
        };
    }

    /// <summary>Where the mouse is on the screens (the tests say it themselves).</summary>
    internal Func<PixelPoint?> PointerPlace { get; set; } = () =>
        OperatingSystem.IsWindows() && WindowsOutputWindowNative.PointerPosition() is { } at ? new PixelPoint(at.X, at.Y) : null;

    /// <summary>
    /// Avalonia opens a menu where it last heard the mouse, and over the
    /// browser it hears nothing: the system is asked where it is.
    /// </summary>
    private void OpenMenuOverYouTube()
    {
        if (ContextMenu is not { } menu)
            return;

        if (PointerPlace() is { } at)
        {
            menu.Placement = PlacementMode.AnchorAndGravity;
            menu.PlacementAnchor = PopupAnchor.TopLeft;
            menu.PlacementGravity = PopupGravity.BottomRight;
            menu.PlacementRect = new Rect(this.PointToClient(at), new Size(1, 1));
        }

        menu.Open(this);
        // Only for this time: elsewhere in the window Avalonia does hear it.
        menu.ClearValue(ContextMenu.PlacementProperty);
        menu.ClearValue(ContextMenu.PlacementAnchorProperty);
        menu.ClearValue(ContextMenu.PlacementGravityProperty);
        menu.ClearValue(ContextMenu.PlacementRectProperty);
    }

    /// <summary>Brings the operator's window to the front (the tests say what that is).</summary>
    internal Action BringOperatorBack { get; set; } = () =>
        (Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow?.Activate();

    /// <summary>Esc or a double click on the output: off, and back to the operator's window, as WPF.</summary>
    private void TurnOffAndGoBack()
    {
        TurnOffRequested?.Invoke(this, EventArgs.Empty);
        BringOperatorBack();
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
