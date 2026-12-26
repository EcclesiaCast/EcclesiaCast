using System.ComponentModel;
using Avalonia.Controls;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// Opens the Multivista: not modal and only one, as in WPF. The operator's
/// window of Avalonia calls this when the view model asks for it
/// (<see cref="MainViewModel.MultiviewRequested"/>, from Ver → Multivista or
/// the ⧉ next to the tabs of the box).
/// </summary>
public sealed class MultiviewDialog(MainViewModel main, ISettingsStore settings, IWebBrowserFactory? web = null)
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

    /// <summary>The screens a full-screen output or stage is on right now.</summary>
    private List<DisplayInfo> Covered()
    {
        var covered = new List<DisplayInfo>();
        if (main.IsProjecting && main.SelectedDisplay is { BroadcastOnly: false, Floating: false } output)
            covered.Add(output.Info);
        if (main.IsStageVisible && main.SelectedStageDisplay is { } stage)
            covered.Add(stage.Info);
        return covered;
    }

    /// <summary>
    /// The output or the stage was turned on over the Multivista: they stay on
    /// top of everything, so it comes back over the operator's window.
    /// </summary>
    private void OnMainChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsProjecting) or nameof(MainViewModel.IsStageVisible)
            or nameof(MainViewModel.SelectedDisplay) or nameof(MainViewModel.SelectedStageDisplay))
            Window?.ComeOutFrom(Covered(), OperatorWindow);
    }

    internal void Show(Window? owner)
    {
        if (Window is { } open)
        {
            if (open.WindowState == WindowState.Minimized)
                open.WindowState = WindowState.Normal;
            open.Activate();
            return;
        }

        var window = new MultiviewWindow(settings, Covered()) { DataContext = main, Web = web };
        if (!window.WasPlaced)
        {
            window.WindowStartupLocation =
                owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        }

        main.PropertyChanged += OnMainChanged;
        window.Closed += (_, _) =>
        {
            main.PropertyChanged -= OnMainChanged;
            Window = null;
            main.IsMultiviewOpen = false;
        };
        Window = window;
        if (owner is null)
            window.Show();
        else
            window.Show(owner);
        // As WPF: its stream cell needs the OBS output on. Where there is no
        // view of the stream the view model leaves the output as it is.
        main.IsMultiviewOpen = true;
    }
}
