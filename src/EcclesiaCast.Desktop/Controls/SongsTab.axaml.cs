using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Services;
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
        // Changing tab changes the title and the buttons but not the size of the row, and then
        // it is not arranged again: «➕ QR» pushed 🗑 out of the panel (batch 28y).
        SongsTitle.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBlock.TextProperty)
                SongsHeaderRow.InvalidateArrange();
        };
        // Tunnelling: the row takes the press for itself, and the list takes
        // Enter, before a handler on the way back would see either.
        SongsList.AddHandler(PointerPressedEvent, OnRowPressed, RoutingStrategies.Tunnel);
        SongsList.AddHandler(KeyDownEvent, OnListKey, RoutingStrategies.Tunnel);
        KeyboardContextMenu.ForRows(SongsList);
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
        if (DataContext is not MainViewModel vm)
            return;

        if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None)
        {
            vm.ProjectFirstSlideCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if ((e.Key == Key.Delete && e.KeyModifiers == KeyModifiers.None) || RemoveKey.IsCommandBackspace(e))
            DeleteChosen(vm, e);
    }

    /// <summary>
    /// Supr on the list sends the chosen song or sermon to the bin, with the
    /// question the menu asks (WPF's SongsList_PreviewKeyDown). Only from the
    /// list itself, and a held key asks once.
    /// </summary>
    private void DeleteChosen(MainViewModel vm, KeyEventArgs e)
    {
        if (e.Source is not (ListBoxItem or ListBox) || SongsList.SelectedItem is not Song song
            || (TopLevel.GetTopLevel(this) as MainWindow)?.IsKeyRepeating == true)
            return;

        e.Handled = true;
        var index = SongsList.SelectedIndex;
        vm.DeleteSongForCommand.Execute(song);

        // The one below takes its place, so Supr can go on down the list; if
        // the question was answered «No», the same one stays.
        if (SongsList.SelectedItem is null && SongsList.ItemCount > 0)
        {
            SongsList.SelectedIndex = Math.Min(index, SongsList.ItemCount - 1);
            var next = SongsList.SelectedIndex;
            Dispatcher.UIThread.Post(() => SongsList.ContainerFromIndex(next)?.Focus(), DispatcherPriority.Background);
        }
    }
}
