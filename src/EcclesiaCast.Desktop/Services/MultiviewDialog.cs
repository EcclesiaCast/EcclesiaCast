using Avalonia.Controls;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// Opens the Multivista: not modal and only one, as in WPF. The operator's
/// window of Avalonia calls this when the view model asks for it
/// (<see cref="MainViewModel.MultiviewRequested"/>, from Ver → Multivista or
/// the ⧉ next to the tabs of the box).
/// </summary>
public sealed class MultiviewDialog(MainViewModel main, ISettingsStore settings)
{
    /// <summary>The one that is open, or null.</summary>
    internal MultiviewWindow? Window { get; private set; }

    /// <summary>
    /// The operator's window, as in WPF (<c>Owner = this</c>): the Multivista
    /// closes with it. Not the window in front: the menu of a Mac is there
    /// with Ajustes or Pixabay in front too, and closing that one would take
    /// the Multivista with it.
    /// </summary>
    private static Window? OperatorWindow =>
        Avalonia.Application.Current?.ApplicationLifetime
            is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime { MainWindow: { IsVisible: true } operatorWindow }
            ? operatorWindow
            : Modal.Owner;

    public void Show() => Show(OperatorWindow);

    internal void Show(Window? owner)
    {
        if (Window is { } open)
        {
            if (open.WindowState == WindowState.Minimized)
                open.WindowState = WindowState.Normal;
            open.Activate();
            return;
        }

        // The stream view of WPF's Multivista needs the OBS output on
        // (MainViewModel.IsMultiviewOpen); this one has none, so the program
        // is left as it is: no server is started just to look.
        var window = new MultiviewWindow(settings) { DataContext = main };
        if (!window.WasPlaced)
        {
            window.WindowStartupLocation =
                owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        }

        window.Closed += (_, _) => Window = null;
        Window = window;
        if (owner is null)
            window.Show();
        else
            window.Show(owner);
    }
}
