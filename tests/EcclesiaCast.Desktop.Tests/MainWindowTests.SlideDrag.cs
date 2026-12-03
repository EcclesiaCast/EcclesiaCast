using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Dragging a slide to another place of the grid (batch 20b), with the mouse in memory.</summary>
public sealed partial class MainWindowTests
{
    private static List<string> SlideLabels(OpenWindow open) => open.Vm.Slides.Select(s => s.Label).ToList();

    /// <summary>A point over a card, to the left (below zero) or right of its middle.</summary>
    private static Point OverCard(OpenWindow open, int index, double aside) =>
        Middle(open, BoxOf(CardOf(open, index))) + new Vector(aside, 0);

    [AvaloniaFact]
    public void A_slide_dragged_onto_the_right_half_of_another_goes_after_it()
    {
        using var open = new OpenWindow();
        open.Vm.SlidesOrderLocked = false;
        ScreenBenchTests.Settle();
        var from = OverCard(open, 0, 0);
        var to = OverCard(open, 2, 30);
        var carried = CardOf(open, 0);

        Drag(open, from, to);

        var bar = InGrid<Rectangle>(open, "DropBar");
        Assert.True(bar.IsVisible, "No se ve la barra que marca dónde cae.");
        Assert.Equal(SlideGestures.BarWidth, bar.Width);
        Assert.True(InGrid<Image>(open, "DragGhost").IsVisible);
        Assert.Equal(SlideGestures.CarriedCardOpacity, carried.Opacity);

        LetGo(open, to);
        ScreenBenchTests.Settle();

        Assert.Equal(["Coro", "Estrofa 2", "Estrofa 1"], SlideLabels(open));
        Assert.False(bar.IsVisible);
        Assert.False(InGrid<Image>(open, "DragGhost").IsVisible);
        Assert.True(open.Vm.CanUndoSongChange);
    }

    [AvaloniaFact]
    public void With_the_order_locked_a_drag_moves_and_projects_nothing_and_the_lock_blinks()
    {
        using var open = new OpenWindow();
        var before = SlideLabels(open);
        var from = OverCard(open, 1, 0);
        var to = OverCard(open, 1, 40);

        Drag(open, from, to);
        // Let go over the same card: a drag, not a click.
        LetGo(open, to);

        Assert.Equal(before, SlideLabels(open));
        Assert.Equal(0, open.Vm.LiveSlideIndex);
        Assert.Contains("está trabado", open.Vm.StatusText);
        Assert.NotNull(GridOf(open).LockBlink);
        Assert.False(InGrid<Image>(open, "DragGhost").IsVisible);
    }

    [AvaloniaFact]
    public void A_small_movement_is_still_a_click()
    {
        using var open = new OpenWindow();
        open.Vm.SlidesOrderLocked = false;
        ScreenBenchTests.Settle();
        var at = OverCard(open, 1, 0);

        open.Window.MouseDown(at, MouseButton.Left);
        open.Window.MouseMove(at + new Vector(3, 2), RawInputModifiers.LeftMouseButton);
        LetGo(open, at + new Vector(3, 2));

        Assert.Equal(1, open.Vm.LiveSlideIndex);
    }
}
