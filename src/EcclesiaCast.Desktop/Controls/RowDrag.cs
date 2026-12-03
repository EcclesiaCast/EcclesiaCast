using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Playlists;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// What can be dragged to the playlist. The object itself travels, inside the
/// program (as in WPF): nothing of this reaches the system or other programs.
/// </summary>
internal static class PlaylistDrag
{
    public static readonly DataFormat<Song> Song = DataFormat.CreateInProcessFormat<Song>("EcclesiaCast.Song");

    /// <summary>A row of the playlist, dragged to another place in it.</summary>
    public static readonly DataFormat<PlaylistItem> Row =
        DataFormat.CreateInProcessFormat<PlaylistItem>("EcclesiaCast.PlaylistRow");

    /// <summary>Media of the media bar (batch 21), one or several.</summary>
    public static readonly DataFormat<IReadOnlyList<MediaItem>> Media =
        DataFormat.CreateInProcessFormat<IReadOnlyList<MediaItem>>("EcclesiaCast.Media");

    public static DataTransfer Carrying<T>(DataFormat<T> format, T value) where T : class
    {
        var data = new DataTransfer();
        data.Add(DataTransferItem.Create(format, value));
        return data;
    }
}

/// <summary>
/// Turns a press on a row of a list into a drag once it travels far enough
/// (<see cref="PlaylistGestures.IsDrag"/>), so a plain click still chooses the
/// row and a double click still projects it.
/// </summary>
internal sealed class RowDrag
{
    private readonly ListBox _list;
    private readonly Func<object, (IDataTransfer Data, DragDropEffects Effects)?> _carry;
    private (PointerPressedEventArgs Press, Avalonia.Point At, object Row)? _pressed;

    /// <param name="carry">What travels when the row holding that object is dragged; null if it is not dragged.</param>
    public RowDrag(ListBox list, Func<object, (IDataTransfer Data, DragDropEffects Effects)?> carry)
    {
        _list = list;
        _carry = carry;
        // Even if someone else took the event for itself (the double click).
        list.AddHandler(InputElement.PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        list.AddHandler(InputElement.PointerMovedEvent, OnMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
        list.AddHandler(InputElement.PointerReleasedEvent, (_, _) => _pressed = null,
            RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    /// <summary>The drag is over, dropped or not.</summary>
    public event EventHandler? Ended;

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        var row = (e.Source as Avalonia.Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext;
        _pressed = row is not null && e.ClickCount == 1 && e.GetCurrentPoint(_list).Properties.IsLeftButtonPressed
            ? (e, e.GetPosition(_list), row)
            : null;
    }

    private async void OnMoved(object? sender, PointerEventArgs e)
    {
        if (_pressed is not { } pressed || !e.GetCurrentPoint(_list).Properties.IsLeftButtonPressed)
            return;

        var moved = e.GetPosition(_list) - pressed.At;
        if (!PlaylistGestures.IsDrag(moved.X, moved.Y))
            return;

        _pressed = null;
        if (_carry(pressed.Row) is not { } carried)
            return;

        try
        {
            await DragDrop.DoDragDropAsync(pressed.Press, carried.Data, carried.Effects);
        }
        finally
        {
            Ended?.Invoke(this, EventArgs.Empty);
        }
    }
}
