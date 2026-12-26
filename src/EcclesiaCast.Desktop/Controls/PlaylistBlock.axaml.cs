using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Playlists;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The playlist under its title (WPF's MainWindow, «PlaylistPanel»): the list
/// of playlists and the rows of the one in use. It decides nothing: what each
/// thing does is <see cref="MainViewModel"/>'s, which row stays selected is
/// <see cref="PlaylistGestures"/>'. Here the pointer and the keys are read.
/// </summary>
public sealed partial class PlaylistBlock : UserControl
{
    public PlaylistBlock()
    {
        InitializeComponent();
        // Tunnelling: the row takes the press for itself, and the list takes
        // the keys, before a handler on the way back would see them.
        PlaylistList.AddHandler(PointerPressedEvent, OnRowPressed, RoutingStrategies.Tunnel);
        PlaylistList.AddHandler(KeyDownEvent, OnListKey, RoutingStrategies.Tunnel);
        KeyboardContextMenu.ForRows(PlaylistList);

        var drag = new RowDrag(PlaylistList, row => row is PlaylistItem item
            ? (PlaylistDrag.Carrying(PlaylistDrag.Row, item), DragDropEffects.Move)
            : null);
        drag.Ended += (_, _) => HideDropLine();

        DragDrop.AddDragOverHandler(PlaylistDrop, OnDragOver);
        DragDrop.AddDragLeaveHandler(PlaylistDrop, OnDragLeave);
        DragDrop.AddDropHandler(PlaylistDrop, OnDrop);
    }

    /// <summary>The window calls it too when a drag that started elsewhere is given up.</summary>
    public void HideDropLine() => PlaylistDropLine.IsVisible = false;

    /// <summary>
    /// A row of the playlist moves; songs and media are copied in. Anything
    /// else (files from the Finder, batch 22) is not taken.
    /// </summary>
    private static DragDropEffects EffectOf(DragEventArgs e) =>
        e.DataTransfer.Contains(PlaylistDrag.Row) ? DragDropEffects.Move
        : e.DataTransfer.Contains(PlaylistDrag.Song) || e.DataTransfer.Contains(PlaylistDrag.Media) ? DragDropEffects.Copy
        : DragDropEffects.None;

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.Handled = true;
        e.DragEffects = EffectOf(e);
        if (e.DragEffects == DragDropEffects.None)
            return;

        var (_, lineY) = DropPoint(e);
        PlaylistDropLine.Margin = new Thickness(10, PlaylistGestures.DropLineTop(lineY), 10, 0);
        PlaylistDropLine.IsVisible = true;
    }

    private void OnDragLeave(object? sender, DragEventArgs e)
    {
        // Leaving for a child (a row) can raise it too: only hide the line when
        // the pointer really left the playlist.
        if (!new Rect(PlaylistDrop.Bounds.Size).Contains(e.GetPosition(PlaylistDrop)))
            HideDropLine();
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        HideDropLine();
        e.Handled = true;
        e.DragEffects = EffectOf(e);
        if (DataContext is not MainViewModel vm)
            return;

        var (index, _) = DropPoint(e);
        if (e.DataTransfer.TryGetValue(PlaylistDrag.Row) is { } moving)
            vm.MovePlaylistItemBefore(moving, index);
        else if (e.DataTransfer.TryGetValue(PlaylistDrag.Song) is { } song)
            vm.InsertSongInPlaylist(song, index);
        else if (e.DataTransfer.TryGetValue(PlaylistDrag.Media) is { Count: > 0 } media)
            vm.InsertMediaInPlaylist(media, index);
    }

    /// <summary>Where a drop lands, with the rows as they are within the playlist.</summary>
    private (int Index, double LineY) DropPoint(DragEventArgs e)
    {
        var rows = Enumerable.Range(0, PlaylistList.ItemCount)
            .Select(i => PlaylistList.ContainerFromIndex(i) is { IsVisible: true } row
                ? (row.TranslatePoint(default, PlaylistDrop)!.Value.Y, row.Bounds.Height)
                : ((double Top, double Height)?)null)
            .ToList();

        return PlaylistGestures.DropPoint(rows, e.GetPosition(PlaylistDrop).Y);
    }

    /// <summary>The playlist row a press or a drag started on, if any.</summary>
    private static PlaylistItem? RowOf(object? source) =>
        (source as Avalonia.Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext as PlaylistItem;

    /// <summary>One click opens the item without projecting it; the second of a double click projects it.</summary>
    private void OnRowPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(PlaylistList).Properties.IsLeftButtonPressed
            || RowOf(e.Source) is not { } item
            || DataContext is not MainViewModel vm)
            return;

        if (e.ClickCount == 1)
        {
            vm.OpenPlaylistItemCommand.Execute(item);
        }
        else if (e.ClickCount == 2)
        {
            vm.ProjectPlaylistItemCommand.Execute(item);
            e.Handled = true;
        }
    }

    private void OnListKey(object? sender, KeyEventArgs e)
    {
        // ⌘ + borrar, on a Mac, takes the row out like Supr does.
        var macRemove = RemoveKey.IsCommandBackspace(e);
        if ((e.KeyModifiers != KeyModifiers.None && !macRemove)
            || DataContext is not MainViewModel vm
            || PlaylistList.SelectedItem is not PlaylistItem item)
            return;

        if (e.Key == Key.Enter)
        {
            vm.ProjectPlaylistItemCommand.Execute(item);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete || macRemove)
        {
            var index = PlaylistList.SelectedIndex;
            vm.RemovePlaylistItemCommand.Execute(item);
            e.Handled = true;

            if (PlaylistList.ItemCount == 0)
                return;

            PlaylistList.SelectedIndex = PlaylistGestures.SelectedAfterRemoving(index, PlaylistList.ItemCount);

            // Saving rebuilds the list, so the keyboard focus has to be put
            // back on the new row once it exists.
            Dispatcher.UIThread.Post(
                () => PlaylistList.ContainerFromIndex(PlaylistList.SelectedIndex)?.Focus(),
                DispatcherPriority.Background);
        }
    }
}
