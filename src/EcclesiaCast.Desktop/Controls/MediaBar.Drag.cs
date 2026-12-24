using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// Picking cards with a rectangle drawn over the empty space, and dragging
/// cards to the playlist or to another tab (WPF's MediaScroll_… and
/// MediaCard_PreviewMouseMove). Which cards the rectangle touches is
/// <see cref="Presentation.Services.MediaBand"/>'s; when a press becomes a
/// drag is <see cref="PlaylistGestures"/>'; what is picked and where media
/// go is MainViewModel's.
/// </summary>
public sealed partial class MediaBar
{
    private readonly Presentation.Services.MediaBand _band = new();

    private (PointerPressedEventArgs Press, Point At, MediaItem Media)? _dragFrom;

    /// <summary>A card was dragged and dropped somewhere, or the drag was given up.</summary>
    public event EventHandler? DragEnded;

    private void SetUpBandAndDrag()
    {
        // The empty space: a press that is not on a card or on the scroll bar.
        MediaScroll.AddHandler(PointerPressedEvent, OnSpacePressed);
        // The scroll viewer may take the moves for its own gestures: read them anyway.
        MediaScroll.AddHandler(PointerMovedEvent, OnSpaceMoved, handledEventsToo: true);
        MediaScroll.AddHandler(PointerReleasedEvent, OnSpaceReleased, handledEventsToo: true);
        MediaScroll.AddHandler(PointerCaptureLostEvent, (_, _) => EndBand());

        // On the way down: the card is a button and takes the press for itself.
        MediaCards.AddHandler(PointerMovedEvent, OnCardMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
        MediaCards.AddHandler(PointerReleasedEvent, (_, _) => _dragFrom = null,
            RoutingStrategies.Tunnel, handledEventsToo: true);

        MediaTabsList.AddHandler(DragDrop.DragOverEvent, OnTabDragOver);
        MediaTabsList.AddHandler(DragDrop.DragLeaveEvent, OnTabDragLeave);
        MediaTabsList.AddHandler(DragDrop.DropEvent, OnTabDrop);

        MediaScroll.AddHandler(DragDrop.DragOverEvent, OnReorderDragOver);
        MediaScroll.AddHandler(DragDrop.DragLeaveEvent, (_, _) => ShowCarried(null, null));
        MediaScroll.AddHandler(DragDrop.DropEvent, OnReorderDrop);
    }

    // ── Cambiar el orden arrastrando ─────────────────────────────

    /// <summary>
    /// The cards being dragged when they all belong to the tab that is open:
    /// only then can they be dropped in another place of the bar. Anything else
    /// (files among them) is left to whoever is around the bar.
    /// </summary>
    private IReadOnlyList<MediaItem>? ReorderDrag(DragEventArgs e) =>
        _vm is { } vm
        && e.DataTransfer.TryGetValue(PlaylistDrag.Media) is { Count: > 0 } media
        && media.All(m => string.Equals(m.Category, vm.SelectedMediaTab, StringComparison.OrdinalIgnoreCase))
            ? media
            : null;

    private void OnReorderDragOver(object? sender, DragEventArgs e)
    {
        if (ReorderDrag(e) is null)
        {
            ShowCarried(null, null);
            return;
        }

        e.Handled = true;
        e.DragEffects = DragDropEffects.Move;
        var pointer = e.GetPosition(MediaScroll);
        ShowCarried(pointer, DropGap(e)?.Bar);

        // Near the top or bottom edge the bar scrolls, so a card can be carried
        // to a place that is not in sight.
        var scroll = SlideGestures.EdgeScroll(pointer.Y, MediaScroll.Bounds.Height, edge: 28, step: 10);
        if (scroll != 0)
            MediaScroll.Offset = MediaScroll.Offset.WithY(Math.Max(0, MediaScroll.Offset.Y + scroll));
    }

    private void OnReorderDrop(object? sender, DragEventArgs e)
    {
        ShowCarried(null, null);
        if (ReorderDrag(e) is not { } media)
            return;

        e.Handled = true;
        if (DropGap(e) is { } gap)
            _vm!.MoveMediaWithinTab(media, gap.Index);
    }

    /// <summary>The gap the dragged cards would fall into and the bar that marks it, in the scroll's place.</summary>
    private (int Index, SlideBox Bar)? DropGap(DragEventArgs e)
    {
        var hovered = (e.Source as Visual)?.GetSelfAndVisualAncestors().OfType<Control>()
            .FirstOrDefault(c => MediaCards.IndexFromContainer(c) >= 0);
        return SlideGestures.DropGap(
            MediaCards.ItemCount,
            hovered is null ? null : MediaCards.IndexFromContainer(hovered),
            e.GetPosition(MediaScroll).X,
            index => MediaCards.ContainerFromIndex(index) is { } container
                && container.TranslatePoint(default, MediaScroll) is { } corner
                    ? new SlideBox(corner.X, corner.Y, container.Bounds.Width, container.Bounds.Height)
                    : null);
    }

    /// <summary>The copy of the card under the pointer and the bar in the gap; each goes away with null.</summary>
    private void ShowCarried(Point? pointer, SlideBox? bar)
    {
        MediaGhost.IsVisible = pointer is not null && MediaGhost.Source is not null;
        if (pointer is { } at)
        {
            Canvas.SetLeft(MediaGhost, at.X + 8);
            Canvas.SetTop(MediaGhost, at.Y + 8);
        }

        MediaDropBar.IsVisible = bar is not null;
        if (bar is { } box)
        {
            Canvas.SetLeft(MediaDropBar, box.Left);
            Canvas.SetTop(MediaDropBar, box.Top);
            MediaDropBar.Width = box.Width;
            MediaDropBar.Height = box.Height;
        }
    }

    // ── El rectángulo de selección ───────────────────────────────

    /// <summary>
    /// A press on the empty space starts a rectangle. Let go without moving it
    /// lets go of what was picked, as in the Finder; ⌘ (Ctrl in Windows) keeps
    /// what was picked and adds to it.
    /// </summary>
    private void OnSpacePressed(object? sender, PointerPressedEventArgs e)
    {
        if (_vm is not { } vm || !e.GetCurrentPoint(MediaScroll).Properties.IsLeftButtonPressed
            || IsOnCardOrScrollBar(e.Source))
            return;

        MediaScroll.Focus();
        var at = e.GetPosition(MediaCards);
        _band.Press(at.X, at.Y, (e.KeyModifiers & CommandModifiers) != 0, vm.SelectedMedia);
        e.Pointer.Capture(MediaScroll);
        e.Handled = true;
    }

    private void OnSpaceMoved(object? sender, PointerEventArgs e)
    {
        if (_vm is not { } vm || !_band.IsPressed)
            return;

        var now = e.GetPosition(MediaCards);
        var (pick, rectangle) = _band.Move(now.X, now.Y, CardBoxes);
        if (pick is not null)
            vm.SelectMediaIn(pick, additive: false);
        if (rectangle is { } box)
            DrawBand(box);
    }

    private void OnSpaceReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_band.IsPressed)
            return;

        var clears = _band.Release();
        e.Pointer.Capture(null);
        EndBand();
        if (clears)
            _vm?.ClearMediaSelection();
    }

    private void EndBand()
    {
        _band.Cancel();
        MediaBand.IsVisible = false;
    }

    /// <summary>Where every card is, within the panel of the cards.</summary>
    private IReadOnlyList<(MediaItem Item, SlideBox Box)> CardBoxes() =>
        Cards()
            .Select(c => (c.Media, Container: c.Card.GetVisualParent() as Control ?? c.Card))
            .Select(c => (c.Media, Corner: c.Container.TranslatePoint(default, MediaCards), c.Container.Bounds.Size))
            .Where(c => c.Corner is not null)
            .Select(c => (c.Media, new SlideBox(c.Corner!.Value.X, c.Corner.Value.Y, c.Size.Width, c.Size.Height)))
            .ToList();

    /// <summary>
    /// Drawn in the scroll's own place, so it follows the content when the bar
    /// is scrolled and is cut at the edges of what is visible.
    /// </summary>
    private void DrawBand(SlideBox box)
    {
        var topLeft = MediaCards.TranslatePoint(new Point(box.Left, box.Top), MediaScroll) ?? default;
        var bottomRight = MediaCards.TranslatePoint(new Point(box.Left + box.Width, box.Top + box.Height), MediaScroll) ?? default;
        var left = Math.Max(0, topLeft.X);
        var top = Math.Max(0, topLeft.Y);
        var right = Math.Min(MediaScroll.Bounds.Width, bottomRight.X);
        var bottom = Math.Min(MediaScroll.Bounds.Height, bottomRight.Y);
        MediaBand.IsVisible = right > left && bottom > top;
        if (!MediaBand.IsVisible)
            return;

        Canvas.SetLeft(MediaBand, left);
        Canvas.SetTop(MediaBand, top);
        MediaBand.Width = right - left;
        MediaBand.Height = bottom - top;
    }

    private static bool IsOnCardOrScrollBar(object? source) =>
        (source as Visual)?.GetSelfAndVisualAncestors().Any(v => v is ScrollBar || v is Button { } b && b.Classes.Contains("media")) == true;

    // ── Arrastrar tarjetas ───────────────────────────────────────

    /// <summary>The press on a card that may become a drag (from OnCardPressed).</summary>
    private void RememberCardPress(PointerPressedEventArgs e, MediaItem media)
    {
        _dragFrom = e.ClickCount == 1 && e.GetCurrentPoint(MediaCards).Properties.IsLeftButtonPressed
            ? (e, e.GetPosition(MediaCards), media)
            : null;
    }

    /// <summary>
    /// A press that travels a few points becomes a drag, like the songs': a
    /// plain click still projects. Dragging one of the picked cards takes all
    /// the picked ones; any other takes just itself. It can be dropped on the
    /// playlist (in the exact place) or on another tab.
    /// </summary>
    private async void OnCardMoved(object? sender, PointerEventArgs e)
    {
        if (_dragFrom is not { } from || _vm is not { } vm
            || !e.GetCurrentPoint(MediaCards).Properties.IsLeftButtonPressed)
            return;

        var moved = e.GetPosition(MediaCards) - from.At;
        if (!PlaylistGestures.IsDrag(moved.X, moved.Y))
            return;

        _dragFrom = null;
        // Letting go must not project the card: it was a drag, not a click.
        e.Pointer.Capture(null);
        // A picture of the card taken before it fades out in its place.
        var card = Cards().FirstOrDefault(c => c.Media.Id == from.Media.Id).Card;
        if (card is not null)
        {
            MediaGhost.Source = SlidesBlock.PictureOf(card);
            MediaGhost.Width = card.Bounds.Width * 0.8;
            MediaGhost.Height = card.Bounds.Height * 0.8;
            card.Opacity = SlideGestures.CarriedCardOpacity;
        }
        try
        {
            var carried = PlaylistDrag.Carrying(PlaylistDrag.Media, vm.MediaTargets(from.Media));
            await DragDrop.DoDragDropAsync(from.Press, carried, DragDropEffects.Copy | DragDropEffects.Move);
        }
        finally
        {
            if (card is not null)
                card.Opacity = 1;
            ShowCarried(null, null);
            MediaGhost.Source = null;
            ClearTabHighlights();
            DragEnded?.Invoke(this, EventArgs.Empty);
        }
    }

    // ── Soltar sobre una pestaña ─────────────────────────────────

    private ListBoxItem? TabRowAt(object? source) =>
        (source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true);

    /// <summary>The tab the media are over lights up; the one they all came from can't take them.</summary>
    private void OnTabDragOver(object? sender, DragEventArgs e)
    {
        e.Handled = true;
        var row = TabRowAt(e.Source);
        var media = e.DataTransfer.TryGetValue(PlaylistDrag.Media);
        ClearTabHighlights(except: row);
        if (row is not { DataContext: string tab } || media is not { Count: > 0 }
            || media.All(m => string.Equals(m.Category, tab, StringComparison.OrdinalIgnoreCase)))
        {
            row?.Classes.Remove("drop");
            e.DragEffects = DragDropEffects.None;
            return;
        }

        e.DragEffects = DragDropEffects.Move;
        row.Classes.Add("drop");
    }

    private void OnTabDragLeave(object? sender, DragEventArgs e)
    {
        if (!new Rect(MediaTabsList.Bounds.Size).Contains(e.GetPosition(MediaTabsList)))
            ClearTabHighlights();
    }

    private void OnTabDrop(object? sender, DragEventArgs e)
    {
        e.Handled = true;
        ClearTabHighlights();
        if (_vm is not null && TabRowAt(e.Source) is { DataContext: string tab }
            && e.DataTransfer.TryGetValue(PlaylistDrag.Media) is { Count: > 0 } media)
        {
            e.DragEffects = DragDropEffects.Move;
            _vm.MoveMediaToTab(media, tab);
        }
    }

    private void ClearTabHighlights(ListBoxItem? except = null)
    {
        foreach (var row in MediaTabsList.GetRealizedContainers().OfType<ListBoxItem>())
        {
            if (!ReferenceEquals(row, except))
                row.Classes.Remove("drop");
        }
    }
}
