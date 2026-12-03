using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The songs tab of the library (WPF's MainWindow, «Pestaña Canciones»). It
/// decides nothing: the list, the search and what each button does are
/// <see cref="MainViewModel"/>'s, the ➕ menu is <see cref="LibraryMenus"/>'.
/// Here the pointer and the keys are read.
/// </summary>
public sealed partial class SongsTab : UserControl
{
    public SongsTab()
    {
        InitializeComponent();
        SongsHeaderRow.SizeChanged += (_, e) => AddWord.IsVisible = e.NewSize.Width >= MainLayout.SongsAddWordWidth;
        // Tunnelling: the row takes the press for itself, and the list takes
        // Enter, before a handler on the way back would see either.
        SongsList.AddHandler(PointerPressedEvent, OnRowPressed, RoutingStrategies.Tunnel);
        SongsList.AddHandler(KeyDownEvent, OnListKey, RoutingStrategies.Tunnel);
        var drag = new RowDrag(SongsList, row => row is Song song
            ? (PlaylistDrag.Carrying(PlaylistDrag.Song, song), DragDropEffects.Copy)
            : null);
        drag.Ended += (_, _) => DragEnded?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>A song that was being dragged was dropped, or the drag was given up.</summary>
    public event EventHandler? DragEnded;

    /// <summary>A click on the title «CANCIONES»: the window folds the panel.</summary>
    public event EventHandler? FoldRequested;

    private void SongsTitle_PointerReleased(object? sender, PointerReleasedEventArgs e) =>
        FoldRequested?.Invoke(this, EventArgs.Empty);

    private void AddSongMenu_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            MainWindow.OpenRows(SongsAddButton, LibraryMenus.AddSong(vm));
    }

    /// <summary>The second press of a double click on a song projects its first slide.</summary>
    private void OnRowPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount != 2 || !e.GetCurrentPoint(SongsList).Properties.IsLeftButtonPressed
            || (e.Source as Avalonia.Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is null
            || DataContext is not MainViewModel vm)
            return;

        vm.ProjectFirstSlideCommand.Execute(null);
        e.Handled = true;
    }

    private void OnListKey(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.KeyModifiers != KeyModifiers.None || DataContext is not MainViewModel vm)
            return;

        vm.ProjectFirstSlideCommand.Execute(null);
        e.Handled = true;
    }
}
