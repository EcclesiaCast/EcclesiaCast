using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The editor's slide list does what the grid of the main window does (WPF's
/// SongDesignerWindow.SlideList.cs): Supr deletes the chosen slide, the right
/// click (Control + click on a Mac) has «Duplicar» and «Eliminar» and, on a
/// sermon, «Copiar formato» and «Pegar formato», and a slide is dragged to
/// another place. Nothing is saved until «Guardar»; «Cancelar» leaves the song
/// as it was.
/// </summary>
public sealed partial class SongDesignerWindow
{
    /// <summary>What a drag inside the list carries: the place the slide comes from.</summary>
    private static readonly DataFormat<SlideDrag> CarriedSlide =
        DataFormat.CreateInProcessFormat<SlideDrag>("EcclesiaCast.DesignerSlide");

    private sealed record SlideDrag(int From);

    private (PointerPressedEventArgs Press, Point At, int From)? _pressed;

    /// <summary>Supr is down: holding it does not delete the slides one after the other.</summary>
    private bool _removeDown;

    /// <summary>The menu last opened over a slide of the list.</summary>
    internal ContextMenu? ListMenu { get; private set; }

    private void SetUpSlideList()
    {
        // On the way down, as the keys of WPF's PreviewKeyDown.
        SlidesList.AddHandler(KeyDownEvent, SlidesList_KeyDown, RoutingStrategies.Tunnel);
        // Let go anywhere in the window (the keyboard may have left the list,
        // as when the last slide went) or with the window left behind: the
        // next Supr deletes again.
        AddHandler(KeyUpEvent, (_, _) => _removeDown = false, RoutingStrategies.Tunnel, handledEventsToo: true);
        Deactivated += (_, _) => _removeDown = false;
        SlidesList.AddHandler(ContextRequestedEvent, SlidesList_ContextRequested);
        SlidesList.AddHandler(PointerPressedEvent, SlidesList_PointerPressed, RoutingStrategies.Tunnel,
            handledEventsToo: true);
        SlidesList.AddHandler(PointerMovedEvent, SlidesList_PointerMoved, RoutingStrategies.Tunnel,
            handledEventsToo: true);
        SlidesList.AddHandler(PointerReleasedEvent, (_, _) => _pressed = null, RoutingStrategies.Tunnel,
            handledEventsToo: true);
        SlidesList.AddHandler(DragDrop.DragOverEvent, SlidesList_DragOver);
        SlidesList.AddHandler(DragDrop.DragLeaveEvent, (_, _) => ShowInsertionLine(null));
        SlidesList.AddHandler(DragDrop.DropEvent, SlidesList_Drop);
    }

    // ── Supr y clic derecho ──────────────────────────────────────

    /// <summary>
    /// Supr on a slide of the list (⌘ + borrar on a Mac). Writing in a box, the
    /// key never gets here.
    /// </summary>
    private void SlidesList_KeyDown(object? sender, KeyEventArgs e)
    {
        var remove = e.Key == Key.Delete && e.KeyModifiers == KeyModifiers.None || RemoveKey.IsCommandBackspace(e);
        if (!remove || _removeDown || _editing || e.Source is not ListBoxItem || Selected < 0)
            return;

        _removeDown = true;
        e.Handled = true;
        DeleteSlide(Selected);
    }

    /// <summary>
    /// The right click, as in the other lists of the Mac (Medios, Música, the
    /// slides): Control + click comes here too when Avalonia takes it for the
    /// right click; that is tried on a real Mac (pruebas-mac-beta, punto 25)
    /// and, if it does not, it goes to every list at once.
    /// </summary>
    private void SlidesList_ContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (ItemAt(e.Source) is not { } item)
            return;

        e.Handled = true;
        OpenListMenu(item, atPointer: e.TryGetPosition(item, out _));
    }

    private ListBoxItem? ItemAt(object? source) =>
        (source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true);

    /// <summary>The menu over a slide: the slide is chosen first, as in WPF.</summary>
    internal void OpenListMenu(ListBoxItem item, bool atPointer = true)
    {
        var at = SlidesList.IndexFromContainer(item);
        if (at < 0)
            return;

        SlidesList.SelectedIndex = at;
        if (Selected < 0)
            return;

        ListMenu?.Close();
        var rows = _vm.SlideListMenu(at, () => DuplicateSlide(at), () => DeleteSlide(at), CopyFormat, PasteFormat);
        ListMenu = MainWindow.MenuOf(rows);
        ListMenu.Placement = atPointer ? PlacementMode.Pointer : PlacementMode.Bottom;
        ListMenu.PlacementTarget = item;
        ListMenu.Open(item);
    }

    /// <summary>A copy of the slide right after it, with its words and its format, chosen.</summary>
    internal void DuplicateSlide(int index)
    {
        if (index < 0 || index >= _vm.SlideCount)
            return;
        if (_editing)
            CommitEdit();

        if (_vm.DuplicateSlide(index) is { } chosen)
            Show(new ListChange(chosen));
    }

    /// <summary>Takes the slide out; the one after it (or before, when it was the last) is chosen.</summary>
    internal void DeleteSlide(int index)
    {
        if (index < 0 || index >= _vm.SlideCount)
            return;
        if (_editing)
            CommitEdit();

        if (_vm.DeleteSlide(index) is not { } chosen)
            return;

        Show(new ListChange(chosen));
        if (Selected >= 0)
            FocusChosenSlide();
    }

    /// <summary>Moves a slide to another place of the list, with its marks of «edited».</summary>
    internal void MoveSlide(int from, int to)
    {
        if (from == to || from < 0 || to < 0 || from >= _thumbs.Count || to >= _thumbs.Count)
            return;
        if (_editing)
            CommitEdit();

        if (!_vm.MoveSlide(from, to))
            return;

        // Moved in its place: the thumbnails are not drawn again.
        _rebuilding = true;
        _thumbs.Move(from, to);
        SlidesList.SelectedIndex = to;
        _rebuilding = false;

        SlidesList.ScrollIntoView(to);
        SlideChanged();
        ListVerses();
        FocusChosenSlide();
    }

    /// <summary>The keyboard on the chosen slide of the list, so Supr works again right away.</summary>
    private void FocusChosenSlide() =>
        Dispatcher.UIThread.Post(() =>
        {
            if (Selected >= 0 && SlidesList.ContainerFromIndex(Selected) is { } item)
                item.Focus();
        }, DispatcherPriority.Input);

    // ── Copiar y pegar formato ───────────────────────────────────

    private void CopyFormat()
    {
        if (Selected < 0)
            return;
        if (_editing)
            CommitEdit();
        _vm.CopyFormat(Selected);
    }

    /// <summary>The copied format on these slides (the ones of another kind are skipped), keeping their words.</summary>
    private void PasteFormat(IReadOnlyList<int> slides)
    {
        if (SlideFormatClipboard.Current is null)
            return;
        if (_editing)
            CommitEdit();

        _vm.PasteFormat(slides);
        RedrawAll();
        ListVerses();
    }

    // ── Arrastrar ────────────────────────────────────────────────

    private void SlidesList_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _pressed = null;
        if (_editing || !e.GetCurrentPoint(SlidesList).Properties.IsLeftButtonPressed
            || ItemAt(e.Source) is not { } item)
            return;

        _pressed = (e, e.GetPosition(SlidesList), SlidesList.IndexFromContainer(item));
    }

    private async void SlidesList_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (_pressed is not { } pressed || !e.GetCurrentPoint(SlidesList).Properties.IsLeftButtonPressed)
            return;

        var moved = e.GetPosition(SlidesList) - pressed.At;
        if (pressed.From < 0 || !PlaylistGestures.IsDrag(moved.X, moved.Y))
            return;

        _pressed = null;
        // Letting go must not choose the slide again: it was a drag, not a click.
        e.Pointer.Capture(null);
        try
        {
            var data = new DataTransfer();
            data.Add(DataTransferItem.Create(CarriedSlide, new SlideDrag(pressed.From)));
            await DragDrop.DoDragDropAsync(pressed.Press, data, DragDropEffects.Move);
        }
        finally
        {
            ShowInsertionLine(null);
        }
    }

    private void SlidesList_DragOver(object? sender, DragEventArgs e)
    {
        e.Handled = true;
        if (e.DataTransfer.TryGetValue(CarriedSlide) is null || DropGap(e) is not { } gap)
        {
            e.DragEffects = DragDropEffects.None;
            ShowInsertionLine(null);
            return;
        }

        e.DragEffects = DragDropEffects.Move;
        ShowInsertionLine(gap.LineY);

        // Near the top or bottom edge the list scrolls, to carry a slide out of sight.
        if (SlidesList.FindDescendantOfType<ScrollViewer>() is { } scroll)
        {
            // WPF's designer list (30 and 10), not the slide grid's (36 and 12).
            var step = SlideGestures.EdgeScroll(e.GetPosition(SlidesList).Y, SlidesList.Bounds.Height,
                SlideGestures.DesignerListScrollEdge, SlideGestures.DesignerListScrollStep);
            if (step != 0)
                scroll.Offset = scroll.Offset.WithY(Math.Max(0, scroll.Offset.Y + step));
        }
    }

    private void SlidesList_Drop(object? sender, DragEventArgs e)
    {
        e.Handled = true;
        ShowInsertionLine(null);
        if (e.DataTransfer.TryGetValue(CarriedSlide) is { } drag && DropGap(e) is { } gap
            && SlidePlaces.MoveTarget(_thumbs.Count, drag.From, gap.Index) is { } to)
            MoveSlide(drag.From, to);
    }

    /// <summary>
    /// The gap a dragged slide would fall into: before the slide whose upper
    /// half is under the pointer, after it on its lower half, after the last one
    /// on empty space. Also the height of the line that marks it.
    /// </summary>
    internal (int Index, double LineY)? DropGap(DragEventArgs e)
    {
        if (_thumbs.Count == 0)
            return null;

        return PlaylistGestures.DropPoint(RowPlaces(), e.GetPosition(SlidesList).Y);
    }

    /// <summary>The top and height of each slide of the list, in the list's own coordinates (null: not on show).</summary>
    private IReadOnlyList<(double Top, double Height)?> RowPlaces() =>
        [.. Enumerable.Range(0, _thumbs.Count).Select(i =>
            SlidesList.ContainerFromIndex(i) is { } container && container.TranslatePoint(default, SlidesList) is { } corner
                ? ((double, double)?)(corner.Y, container.Bounds.Height)
                : null)];

    private void ShowInsertionLine(double? y)
    {
        InsertionLine.IsVisible = y is not null;
        if (y is { } at)
            InsertionLine.Margin = new Thickness(6, PlaylistGestures.DropLineTop(at), 6, 0);
    }
}
