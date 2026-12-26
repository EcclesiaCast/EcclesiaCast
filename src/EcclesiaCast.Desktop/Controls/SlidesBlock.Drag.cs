using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// Dragging a song's slide to another place of the grid (WPF's MainWindow and
/// its SlideDragAdorner): a copy of the card follows the pointer and a bar
/// marks the gap it would fall into. Where that is, and how much the grid
/// scrolls at its edges, is <see cref="SlideGestures"/>'; moving the slide is
/// <see cref="MainViewModel"/>'s.
/// </summary>
public sealed partial class SlidesBlock
{
    /// <summary>The slide being carried; it travels inside the program only.</summary>
    private static readonly DataFormat<SlideItemViewModel> CarriedSlide =
        DataFormat.CreateInProcessFormat<SlideItemViewModel>("EcclesiaCast.Slide");

    private const double GhostScale = 0.85;
    private const double GhostGrip = 18;

    private (PointerPressedEventArgs Press, Point At, Button Card, SlideItemViewModel Slide)? _pressed;

    /// <summary>The last blink of the lock, null while it has not blinked.</summary>
    internal Task? LockBlink { get; private set; }

    private void SetUpSlideDrag()
    {
        // On the way down: the card is a button and takes the press for itself.
        SlideGrid.AddHandler(PointerPressedEvent, OnCardPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        SlideGrid.AddHandler(PointerMovedEvent, OnCardMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
        SlideGrid.AddHandler(PointerReleasedEvent, (_, _) => _pressed = null,
            RoutingStrategies.Tunnel, handledEventsToo: true);
        SlidesScroll.AddHandler(DragDrop.DragOverEvent, OnSlideDragOver);
        SlidesScroll.AddHandler(DragDrop.DragLeaveEvent, (_, _) => ShowCarried(null, null));
        SlidesScroll.AddHandler(DragDrop.DropEvent, OnSlideDrop);
    }

    private void OnCardPressed(object? sender, PointerPressedEventArgs e)
    {
        // «Ver antes de proyectar»: the second click of a double click projects.
        if (e.ClickCount == 2 && e.GetCurrentPoint(SlideGrid).Properties.IsLeftButtonPressed
            && CardAt(e.Source) is { DataContext: SlideItemViewModel twice }
            && _vm?.ConfirmSlide(twice) == true)
        {
            _pressed = null;
            e.Handled = true;
            return;
        }

        _pressed = e.ClickCount == 1 && e.GetCurrentPoint(SlideGrid).Properties.IsLeftButtonPressed
                   && CardAt(e.Source) is { DataContext: SlideItemViewModel slide } card
                   && _vm?.IsSongSlide(slide) == true
            ? (e, e.GetPosition(SlideGrid), card, slide)
            : null;
    }

    private async void OnCardMoved(object? sender, PointerEventArgs e)
    {
        if (_pressed is not { } pressed || _vm is not { } vm
            || !e.GetCurrentPoint(SlideGrid).Properties.IsLeftButtonPressed)
            return;

        var moved = e.GetPosition(SlideGrid) - pressed.At;
        if (!PlaylistGestures.IsDrag(moved.X, moved.Y))
            return;

        _pressed = null;
        // Letting go must not project the slide: it was a drag, not a click.
        e.Pointer.Capture(null);

        // The order is locked: nothing moves; the bar says how to unlock it and
        // the lock blinks so it is found.
        if (!vm.CanMoveSlide(pressed.Slide))
        {
            vm.TellSlidesOrderIsLocked();
            BlinkSlidesLock();
            return;
        }

        // A picture of the card taken before it fades out in its place.
        DragGhost.Source = PictureOf(pressed.Card);
        DragGhost.Width = pressed.Card.Bounds.Width * GhostScale;
        DragGhost.Height = pressed.Card.Bounds.Height * GhostScale;
        pressed.Card.Opacity = SlideGestures.CarriedCardOpacity;
        try
        {
            var data = new DataTransfer();
            data.Add(DataTransferItem.Create(CarriedSlide, pressed.Slide));
            await DragDrop.DoDragDropAsync(pressed.Press, data, DragDropEffects.Move);
        }
        finally
        {
            pressed.Card.Opacity = 1;
            ShowCarried(null, null);
            DragGhost.Source = null;
        }
    }

    internal static RenderTargetBitmap? PictureOf(Control card)
    {
        var scale = TopLevel.GetTopLevel(card)?.RenderScaling ?? 1;
        var size = new PixelSize(
            Math.Max(1, (int)Math.Ceiling(card.Bounds.Width * scale)),
            Math.Max(1, (int)Math.Ceiling(card.Bounds.Height * scale)));
        var picture = new RenderTargetBitmap(size, new Vector(96 * scale, 96 * scale));
        picture.Render(card);
        return picture;
    }

    private void OnSlideDragOver(object? sender, DragEventArgs e)
    {
        e.Handled = true;
        if (e.DataTransfer.TryGetValue(CarriedSlide) is null)
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }

        e.DragEffects = DragDropEffects.Move;
        var pointer = e.GetPosition(SlidesScroll);
        ShowCarried(pointer, DropGap(e)?.Bar);

        // Near the top or bottom edge the grid scrolls, so a slide can be
        // carried to a place that is not in sight.
        var scroll = SlideGestures.EdgeScroll(pointer.Y, SlidesScroll.Bounds.Height);
        if (scroll != 0)
            SlidesScroll.Offset = SlidesScroll.Offset.WithY(Math.Max(0, SlidesScroll.Offset.Y + scroll));
    }

    private void OnSlideDrop(object? sender, DragEventArgs e)
    {
        e.Handled = true;
        ShowCarried(null, null);
        if (_vm is not null && e.DataTransfer.TryGetValue(CarriedSlide) is { } dragged && DropGap(e) is { } gap)
            _vm.MoveSlideTo(dragged, gap.Index);
    }

    /// <summary>
    /// Puts the copy at the pointer and the bar at the gap; null takes them
    /// away. The bar is dropped when the pointer is outside the grid.
    /// </summary>
    private void ShowCarried(Point? pointer, SlideBox? bar)
    {
        DragGhost.IsVisible = pointer is not null;
        if (pointer is { } at)
        {
            Canvas.SetLeft(DragGhost, at.X - DragGhost.Width / 2);
            Canvas.SetTop(DragGhost, at.Y - GhostGrip);
        }

        var inside = pointer is { } p && new Rect(SlidesScroll.Bounds.Size).Contains(p);
        DropBar.IsVisible = inside && bar is not null;
        if (inside && bar is { } box)
        {
            Canvas.SetLeft(DropBar, box.Left);
            Canvas.SetTop(DropBar, box.Top);
            DropBar.Width = box.Width;
            DropBar.Height = box.Height;
        }
    }

    /// <summary>
    /// The gap a dragged card would fall into and the bar that marks it, in
    /// the coordinates of the scrolling grid. This window only says where the
    /// cards are and which one is under the pointer: the margin around a card
    /// counts as empty space, as in WPF.
    /// </summary>
    private (int Index, SlideBox Bar)? DropGap(DragEventArgs e)
    {
        var over = (e.Source as Visual)?.GetSelfAndVisualAncestors().OfType<Border>()
            .FirstOrDefault(b => b.Classes.Contains("card"));
        int? hovered = over?.DataContext is SlideItemViewModel slide && _vm is not null
            ? _vm.Slides.IndexOf(slide)
            : null;

        return SlideGestures.DropGap(SlideGrid.ItemCount, hovered, e.GetPosition(SlidesScroll).X, index =>
            SlideGrid.ContainerFromIndex(index) is { } container
            && container.TranslatePoint(default, SlidesScroll) is { } corner
                ? new SlideBox(corner.X, corner.Y, container.Bounds.Width, container.Bounds.Height)
                : null);
    }

    /// <summary>Two quick blinks of the lock, to show where it is.</summary>
    private void BlinkSlidesLock()
    {
        var blink = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(180),
            // There and back, twice.
            IterationCount = new IterationCount(4),
            PlaybackDirection = PlaybackDirection.Alternate,
            Children =
            {
                new KeyFrame { Cue = new Cue(0), Setters = { new Setter(OpacityProperty, 1d) } },
                new KeyFrame { Cue = new Cue(1), Setters = { new Setter(OpacityProperty, 0.25) } },
            },
        };
        LockBlink = Fades.Watched(blink.RunAsync(SlidesLockButton), nameof(SlidesLockButton));
    }
}
