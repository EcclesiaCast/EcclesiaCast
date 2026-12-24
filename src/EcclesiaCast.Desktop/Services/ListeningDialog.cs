using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// «Seguir la canción (beta)»: its window stays beside the operator's (it is
/// not modal), so they see what the program hears while working. Only one, as
/// WPF's <c>OpenListening</c>.
/// </summary>
public sealed class ListeningDialog(MainViewModel main)
{
    /// <summary>The one that is open, or null.</summary>
    internal ListeningWindow? Window { get; private set; }

    public void Show()
    {
        if (!main.HasFollowSong)
            return;

        if (Window is { } open)
        {
            if (open.WindowState == WindowState.Minimized)
                open.WindowState = WindowState.Normal;
            open.Activate();
            return;
        }

        var window = new ListeningWindow(main);
        window.Closed += (_, _) => Window = null;
        Window = window;
        // Belonging to the main window and not to a dialog that may close under it.
        if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime
            { MainWindow: { IsVisible: true } owner })
        {
            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            window.Show(owner);
        }
        else
        {
            window.Show();
        }
    }
}
