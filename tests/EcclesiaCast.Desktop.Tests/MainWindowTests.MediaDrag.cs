using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using EcclesiaCast.Core.Playlists;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The rectangle over the empty space of the media bar and the cards dragged
/// to the playlist or to another tab (batch 21b), with the mouse in memory.
/// What the Mac itself does with a drag is seen on a Mac.
/// </summary>
public sealed partial class MainWindowTests
{
    /// <summary>
    /// A point on the empty space of the bar: past the right edge of the last
    /// card, at the height of its middle (the sample's three cards fit in one row).
    /// </summary>
    private static Point EmptySpaceOfBar(OpenWindow open)
    {
        var last = open.Vm.MediaItems.Where(m => m.Category == MainWindowSamples.BackgroundsTab)
            .Select(m => MediaCardOf(open, m.Name)).MaxBy(c => Middle(open, c).X)!;
        var scroll = InBar<ScrollViewer>(open, "MediaScroll");
        var at = last.TranslatePoint(new Point(last.Bounds.Width + 24, last.Bounds.Height / 2), open.Window)!.Value;
        var scrollRight = scroll.TranslatePoint(new Point(scroll.Bounds.Width - 20, 0), open.Window)!.Value.X;
        Assert.True(at.X < scrollRight, "La muestra no deja espacio vacío a la derecha de las tarjetas.");
        return at;
    }

    private static List<string> PickedNames(OpenWindow open) => open.Vm.SelectedMedia.Select(m => m.Name).Order().ToList();

    [AvaloniaFact]
    public void A_rectangle_over_the_empty_space_picks_the_cards_it_touches()
    {
        using var open = WithMediaBar();
        open.Vm.ClearMediaSelection();
        var from = EmptySpaceOfBar(open);
        // A little above the middle: a rectangle needs some height to be seen.
        var to = Middle(open, MediaCardOf(open, "Montañas")) - new Vector(0, 12);
        var band = InBar<Border>(open, "MediaBand");

        open.Window.MouseDown(from, MouseButton.Left);
        open.Window.MouseMove(from - new Vector(12, 6), RawInputModifiers.LeftMouseButton);
        open.Window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();

        Assert.True(band.IsVisible, "No se ve el rectángulo.");
        // Montañas and every card to its right, in the same row.
        var left = Middle(open, MediaCardOf(open, "Montañas")).X;
        var touched = open.Vm.MediaItems.Where(m => m.Category == MainWindowSamples.BackgroundsTab)
            .Where(m => Middle(open, MediaCardOf(open, m.Name)).X >= left)
            .Select(m => m.Name).Order().ToList();
        Assert.Equal(touched, PickedNames(open));

        open.Window.MouseUp(to, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.False(band.IsVisible, "El rectángulo quedó puesto al soltar.");
        Assert.Equal(touched, PickedNames(open));
        // Picking is not projecting: what is on the screen stays.
        Assert.Equal("Olas", open.Vm.Projection.Background?.Name);
    }

    [AvaloniaFact]
    public void A_click_on_the_empty_space_lets_go_of_the_picked_cards_but_not_with_Ctrl()
    {
        using var open = WithMediaBar();
        var at = EmptySpaceOfBar(open);
        var before = PickedNames(open);
        Assert.NotEmpty(before);

        open.Window.MouseDown(at, MouseButton.Left, RawInputModifiers.Control);
        open.Window.MouseUp(at, MouseButton.Left, RawInputModifiers.Control);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(before, PickedNames(open));

        open.Window.MouseDown(at, MouseButton.Left);
        open.Window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(open.Vm.SelectedMedia);
    }

    [AvaloniaFact]
    public void Picked_cards_dragged_to_another_tab_move_there_without_being_projected()
    {
        using var open = WithMediaBar();
        var picked = open.Vm.SelectedMedia.ToList();
        Assert.Equal(2, picked.Count);
        var list = InBar<ListBox>(open, "MediaTabsList");
        var from = Middle(open, MediaCardOf(open, picked[0].Name));
        var to = Middle(open, RowOf(list, open.Vm.MediaTabs.IndexOf(MainWindowSamples.OnTopTab)));

        Drag(open, from, to);
        Assert.Contains("drop", RowOf(list, open.Vm.MediaTabs.IndexOf(MainWindowSamples.OnTopTab)).Classes);
        LetGo(open, to);

        Assert.All(picked, m => Assert.Equal(MainWindowSamples.OnTopTab, m.Category));
        Assert.Equal("Olas", open.Vm.Projection.Background?.Name);
        Assert.All(Enumerable.Range(0, open.Vm.MediaTabs.Count), i => Assert.DoesNotContain("drop", RowOf(list, i).Classes));
    }

    [AvaloniaFact]
    public void A_card_dragged_within_its_tab_changes_the_order_without_being_projected()
    {
        using var open = WithMediaBar();
        // Only the dragged card: a picked one would take the others with it.
        open.Vm.ClearMediaSelection();
        var names = open.Vm.MediaItems.Where(m => m.Category == MainWindowSamples.BackgroundsTab)
            .Select(m => m.Name).ToList();
        var card = MediaCardOf(open, names[^1]);
        var from = Middle(open, card);
        // The left half of the first card: before it.
        var first = MediaCardOf(open, names[0]);
        var to = first.TranslatePoint(new Point(4, first.Bounds.Height / 2), open.Window)!.Value;
        var bar = InBar<Border>(open, "MediaDropBar");

        Drag(open, from, to);
        Assert.True(bar.IsVisible, "No se ve la barra que marca dónde cae.");
        Assert.True(InBar<Image>(open, "MediaGhost").IsVisible, "La tarjeta no sigue al mouse.");
        LetGo(open, to);

        Assert.Equal([names[^1], .. names[..^1]], open.Vm.MediaItems
            .Where(m => m.Category == MainWindowSamples.BackgroundsTab).Select(m => m.Name));
        Assert.Equal("Olas", open.Vm.Projection.Background?.Name);
        Assert.False(bar.IsVisible);
    }

    [AvaloniaFact]
    public void A_card_let_go_outside_the_bar_leaves_the_order_and_the_playlist_as_they_were()
    {
        using var open = WithMediaBar();
        open.Vm.ClearMediaSelection();
        var order = open.Vm.MediaItems.Select(m => m.Name).ToList();
        var playlist = Captions(open);
        var over = MediaCardOf(open, order[0]);
        var outside = new Point(open.Window.Bounds.Width / 2, 6);

        // Past another card first: the bar was showing where it would fall.
        Drag(open, Middle(open, MediaCardOf(open, "Olas")),
            over.TranslatePoint(new Point(4, over.Bounds.Height / 2), open.Window)!.Value);
        open.Window.MouseMove(outside, RawInputModifiers.LeftMouseButton);
        LetGo(open, outside);

        Assert.Equal(order, open.Vm.MediaItems.Select(m => m.Name));
        Assert.Equal(playlist, Captions(open));
        Assert.False(InBar<Border>(open, "MediaDropBar").IsVisible);
        Assert.False(InBar<Image>(open, "MediaGhost").IsVisible);
    }

    [AvaloniaFact]
    public void A_card_that_is_not_picked_dragged_to_the_playlist_goes_alone_where_it_falls()
    {
        using var open = WithMediaBar();
        var before = Captions(open);
        var from = Middle(open, MediaCardOf(open, "Olas"));
        var to = OverRow(open, 0, below: -6);

        Drag(open, from, to);
        Assert.True(DropLine(open).IsVisible, "No se ve la línea que marca dónde cae.");
        LetGo(open, to);

        before.Insert(0, "Olas");
        Assert.Equal(before, Captions(open));
        Assert.Equal(PlaylistItemType.Media, open.Vm.PlaylistItems[0].Type);
        Assert.False(DropLine(open).IsVisible);
    }
}
