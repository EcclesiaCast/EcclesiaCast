using Avalonia.Controls;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// A click on the program's icon in the Mac's Dock (ActivationKind.Reopen):
/// the window, if it was minimized, comes back as it was before (maximized or
/// not) and to the front. If macOS already does it by itself, this finds the
/// window up and only brings it forward.
/// </summary>
public sealed partial class MainWindow
{
    private WindowState _stateBeforeMinimized = WindowState.Normal;

    private void FollowWindowState()
    {
        PropertyChanged += (_, e) =>
        {
            if (e.Property == WindowStateProperty && e.OldValue is WindowState before && before != WindowState.Minimized
                && WindowState == WindowState.Minimized)
                _stateBeforeMinimized = before;
        };
    }

    /// <summary>The program's icon in the Dock was clicked.</summary>
    public void ComeBackFromDock()
    {
        if (WindowState == WindowState.Minimized)
            WindowState = _stateBeforeMinimized;
        Activate();
    }
}
