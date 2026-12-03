using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Playlists;
using EcclesiaCast.Desktop.Controls;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Dragging to the playlist and inside it (batch 20a), with the mouse in
/// memory. What the Mac itself does with a drag is seen on a Mac.
/// </summary>
public sealed partial class MainWindowTests
{
    private static Rectangle DropLine(OpenWindow open) => PlaylistOf(open).FindControl<Rectangle>("PlaylistDropLine")!;

    /// <summary>A point over a row of the playlist, a little above or below its middle.</summary>
    private static Point OverRow(OpenWindow open, int index, double below) =>
        Middle(open, RowOf(PlaylistList(open), index)) + new Vector(0, below);

    /// <summary>Presses on <paramref name="from"/> and moves to <paramref name="to"/>, without letting go.</summary>
    private static void Drag(OpenWindow open, Point from, Point to)
    {
        open.Window.MouseDown(from, MouseButton.Left);
        // First a little, past what makes it a drag; then to the place.
        open.Window.MouseMove(from + new Vector(0, 12), RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        open.Window.MouseMove(to - new Vector(0, 1), RawInputModifiers.LeftMouseButton);
        open.Window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
    }

    private static void LetGo(OpenWindow open, Point at)
    {
        open.Window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static List<string> Captions(OpenWindow open) => open.Vm.PlaylistItems.Select(i => i.Caption).ToList();

    [AvaloniaFact]
    public void A_song_dragged_to_the_middle_of_the_playlist_goes_where_the_line_says()
    {
        using var open = new OpenWindow();
        var before = Captions(open);
        var songs = SongsList(open);
        var from = Middle(open, RowOf(songs, open.Vm.Songs.ToList().FindIndex(s => s.Title == "Sublime gracia")));
        // The lower half of the first row: between the first and the second.
        var to = OverRow(open, 0, below: 6);

        Drag(open, from, to);
        var line = DropLine(open);
        Assert.True(line.IsVisible, "No se ve la línea que marca dónde cae.");
        var second = RowOf(PlaylistList(open), 1)
            .TranslatePoint(default, PlaylistOf(open).FindControl<Grid>("PlaylistDrop")!)!.Value.Y;
        Assert.Equal(second - 1.5, line.Margin.Top, precision: 1);

        LetGo(open, to);

        before.Insert(1, "Sublime gracia — John Newton");
        Assert.Equal(before, Captions(open));
        Assert.False(DropLine(open).IsVisible);
    }

    [AvaloniaFact]
    public void The_top_row_of_the_playlist_dragged_down_changes_its_place()
    {
        using var open = new OpenWindow();
        var before = Captions(open);
        var from = OverRow(open, 0, below: 0);
        var to = OverRow(open, 2, below: 6);

        Drag(open, from, to);
        LetGo(open, to);

        Assert.Equal([before[1], before[2], before[0], before[3]], Captions(open));
    }

    [AvaloniaFact]
    public void Letting_go_outside_the_playlist_changes_nothing()
    {
        using var open = new OpenWindow();
        var before = Captions(open);
        var from = Middle(open, RowOf(SongsList(open), 1));
        var over = OverRow(open, 1, below: 0);
        var outside = Middle(open, open.Named<Grid>("RightPanel"));

        Drag(open, from, over);
        Assert.True(DropLine(open).IsVisible);
        open.Window.MouseMove(outside, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        Assert.False(DropLine(open).IsVisible, "La línea quedó puesta al salir de la playlist.");
        LetGo(open, outside);

        Assert.Equal(before, Captions(open));
    }

    [AvaloniaFact]
    public void A_press_that_barely_moves_is_a_click_and_not_a_drag()
    {
        using var open = new OpenWindow();
        var before = Captions(open);
        var from = OverRow(open, 0, below: -4);

        open.Window.MouseDown(from, MouseButton.Left);
        open.Window.MouseMove(from + new Vector(3, 7), RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        Assert.False(DropLine(open).IsVisible);
        LetGo(open, from + new Vector(3, 7));

        Assert.Equal(before, Captions(open));
    }

    /// <summary>The media bar is batch 21: the playlist already takes what it will drag.</summary>
    [AvaloniaFact]
    public void Media_dropped_on_the_playlist_go_in_where_they_fall()
    {
        using var open = new OpenWindow();
        var before = Captions(open);
        IReadOnlyList<MediaItem> media = [new MediaItem { Id = 7, Name = "Nubes", Type = MediaType.Video }];
        var at = OverRow(open, 0, below: -6);

        var data = PlaylistDrag.Carrying(PlaylistDrag.Media, media);
        foreach (var step in new[] { RawDragEventType.DragEnter, RawDragEventType.DragOver, RawDragEventType.Drop })
            open.Window.DragDrop(at, step, data, DragDropEffects.Copy, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        before.Insert(0, "Nubes");
        Assert.Equal(before, Captions(open));
        Assert.Equal(PlaylistItemType.Media, open.Vm.PlaylistItems[0].Type);
    }

    [AvaloniaFact]
    public void Text_from_another_program_is_not_taken()
    {
        using var open = new OpenWindow();
        var before = Captions(open);
        var data = new DataTransfer();
        data.Add(DataTransferItem.CreateText("hola"));
        var at = OverRow(open, 1, below: 0);

        foreach (var step in new[] { RawDragEventType.DragEnter, RawDragEventType.DragOver, RawDragEventType.Drop })
            open.Window.DragDrop(at, step, data, DragDropEffects.Copy, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.False(DropLine(open).IsVisible);
        Assert.Equal(before, Captions(open));
    }
}
