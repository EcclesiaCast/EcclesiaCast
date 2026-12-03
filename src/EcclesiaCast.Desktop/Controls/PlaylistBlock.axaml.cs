using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Playlists;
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
        if (e.KeyModifiers != KeyModifiers.None
            || DataContext is not MainViewModel vm
            || PlaylistList.SelectedItem is not PlaylistItem item)
            return;

        if (e.Key == Key.Enter)
        {
            vm.ProjectPlaylistItemCommand.Execute(item);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete)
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
