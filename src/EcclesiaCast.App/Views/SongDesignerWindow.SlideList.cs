using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.App.Views;

/// <summary>
/// The editor's slide list does what the grid of the main window does
/// (pedido del 10/12/2026): Supr deletes the chosen slide, the right click
/// has «Duplicar» and «Eliminar», and a slide is dragged to another place.
/// Nothing is saved until «Guardar»; «Cancelar» leaves the song as it was.
/// </summary>
public partial class SongDesignerWindow
{
    private Point? _listDragStart;
    private int _listDragFrom = -1;
    private InsertionLine? _insertionLine;

    private void SetUpSlideList()
    {
        SlidesList.AllowDrop = true;
        SlidesList.PreviewKeyDown += SlidesList_PreviewKeyDown;
        SlidesList.PreviewMouseRightButtonUp += SlidesList_RightClick;
        SlidesList.PreviewMouseLeftButtonDown += SlidesList_PreviewMouseLeftButtonDown;
        SlidesList.PreviewMouseMove += SlidesList_PreviewMouseMove;
        SlidesList.DragOver += SlidesList_DragOver;
        SlidesList.DragLeave += (_, _) => _insertionLine?.Show(null);
        SlidesList.Drop += SlidesList_Drop;
    }

    // ── Supr y clic derecho ──────────────────────────────────────

    /// <summary>Supr on a slide of the list. Writing in a box, the key never gets here.</summary>
    private void SlidesList_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Delete || Keyboard.Modifiers != ModifierKeys.None || e.IsRepeat || _editing
            || e.OriginalSource is not ListBoxItem || Selected < 0)
            return;

        e.Handled = true;
        DeleteSlide(Selected);
    }

    private void SlidesList_RightClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(SlidesList, (DependencyObject)e.OriginalSource) is not ListBoxItem item)
            return;

        SlidesList.SelectedItem = item.DataContext;
        if (Selected < 0)
            return;
        e.Handled = true;

        var at = Selected;
        var menu = new ContextMenu { PlacementTarget = item };

        var duplicate = new MenuItem { Header = new TextBlock { Text = "Duplicar" } };
        duplicate.Click += (_, _) => DuplicateSlide(at);
        menu.Items.Add(duplicate);

        var delete = new MenuItem { Header = new TextBlock { Text = "Eliminar" }, InputGestureText = "Supr" };
        delete.Click += (_, _) => DeleteSlide(at);
        menu.Items.Add(delete);

        if (_song.IsSermon)
        {
            menu.Items.Add(new Separator());
            AddFormatItems(menu);
        }

        menu.IsOpen = true;
    }

    /// <summary>A copy of the slide right after it, with its words and its format, chosen.</summary>
    private void DuplicateSlide(int index)
    {
        if (index < 0 || index >= _working.Count)
            return;
        if (_editing)
            CommitEdit();

        var source = _working[index];
        var copy = new SongSection { Label = source.Label, Text = _texts[index] };

        // What was changed here is in the panel; the rest is still on the slide.
        copy.SetOverride(_touched.Contains(index) ? Clean(_overrides[index]) : source.GetOverride());
        InsertSlides(index + 1, [copy]);
        ListVerses();
    }

    /// <summary>Takes the slide out; the one after it (or before, when it was the last) is chosen.</summary>
    private void DeleteSlide(int index)
    {
        if (index < 0 || index >= _working.Count)
            return;
        if (_editing)
            CommitEdit();

        RemoveSlides([index]);
        ListVerses();
        if (Selected >= 0)
            FocusChosenSlide();
    }

    /// <summary>Moves a slide to another place of the list, with its marks of «edited».</summary>
    private void MoveSlide(int from, int to)
    {
        if (from == to || from < 0 || to < 0 || from >= _working.Count || to >= _working.Count)
            return;
        if (_editing)
            CommitEdit();

        Move(_working, from, to);
        Move(_texts, from, to);
        Move(_overrides, from, to);

        var moved = _touched.Select(i =>
            i == from ? to
            : from < to && i > from && i <= to ? i - 1
            : to < from && i >= to && i < from ? i + 1
            : i).ToList();
        _touched.Clear();
        _touched.UnionWith(moved);

        // Moved in its place: the thumbnails are not drawn again.
        _thumbs.Move(from, to);
        SlidesList.SelectedIndex = to;
        SlidesList.ScrollIntoView(SlidesList.SelectedItem);
        ListVerses();
        FocusChosenSlide();

        static void Move<T>(List<T> list, int a, int b)
        {
            var item = list[a];
            list.RemoveAt(a);
            list.Insert(b, item);
        }
    }

    /// <summary>The keyboard on the chosen slide of the list, so Supr works again right away.</summary>
    private void FocusChosenSlide() =>
        Dispatcher.BeginInvoke(() =>
        {
            if (SlidesList.ItemContainerGenerator.ContainerFromIndex(Selected) is ListBoxItem item)
                item.Focus();
        }, System.Windows.Threading.DispatcherPriority.Input);

    // ── Arrastrar ────────────────────────────────────────────────

    private void SlidesList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _listDragStart = null;
        if (_editing
            || ItemsControl.ContainerFromElement(SlidesList, (DependencyObject)e.OriginalSource) is not ListBoxItem item)
            return;

        _listDragStart = e.GetPosition(SlidesList);
        _listDragFrom = SlidesList.ItemContainerGenerator.IndexFromContainer(item);
    }

    private void SlidesList_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _listDragStart is not Point start || _listDragFrom < 0)
            return;

        var moved = e.GetPosition(SlidesList) - start;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance * 2
            && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance * 2)
            return;

        _listDragStart = null;
        var from = _listDragFrom;
        var layer = AdornerLayer.GetAdornerLayer(SlidesList);
        _insertionLine = new InsertionLine(SlidesList, (Brush)FindResource("AccentBrush"));
        layer?.Add(_insertionLine);

        try
        {
            DragDrop.DoDragDrop(SlidesList, new DataObject(typeof(SlideDrag), new SlideDrag(from)), DragDropEffects.Move);
        }
        finally
        {
            layer?.Remove(_insertionLine);
            _insertionLine = null;
            _listDragFrom = -1;
        }
    }

    private void SlidesList_DragOver(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (e.Data.GetData(typeof(SlideDrag)) is not SlideDrag || DropGap(e) is not { } gap)
        {
            e.Effects = DragDropEffects.None;
            _insertionLine?.Show(null);
            return;
        }

        e.Effects = DragDropEffects.Move;
        _insertionLine?.Show(gap.LineY);

        // Near the top or bottom edge the list scrolls, to carry a slide out of sight.
        if (FindScroll(SlidesList) is { } scroll)
        {
            const double edge = 30;
            var y = e.GetPosition(SlidesList).Y;
            if (y < edge)
                scroll.ScrollToVerticalOffset(scroll.VerticalOffset - 10);
            else if (y > SlidesList.ActualHeight - edge)
                scroll.ScrollToVerticalOffset(scroll.VerticalOffset + 10);
        }
    }

    private void SlidesList_Drop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        _insertionLine?.Show(null);
        if (e.Data.GetData(typeof(SlideDrag)) is SlideDrag drag && DropGap(e) is { } gap
            && SlidePlaces.MoveTarget(_working.Count, drag.From, gap.Index) is { } to)
            MoveSlide(drag.From, to);
    }

    /// <summary>
    /// The gap a dragged slide would fall into: before the slide under the
    /// pointer on its upper half, after it on the lower half, after the last
    /// one on empty space. Also the height of the line that marks it.
    /// </summary>
    private (int Index, double LineY)? DropGap(DragEventArgs e)
    {
        var count = SlidesList.Items.Count;
        if (count == 0)
            return null;

        var index = count - 1;
        var after = true;
        if (e.OriginalSource is DependencyObject source
            && ItemsControl.ContainerFromElement(SlidesList, source) is ListBoxItem hovered)
        {
            index = SlidesList.ItemContainerGenerator.IndexFromContainer(hovered);
            after = e.GetPosition(hovered).Y > hovered.ActualHeight / 2;
        }

        if (SlidesList.ItemContainerGenerator.ContainerFromIndex(index) is not ListBoxItem container)
            return null;

        var top = container.TranslatePoint(new Point(0, 0), SlidesList).Y;
        return (after ? index + 1 : index, after ? top + container.ActualHeight : top);
    }

    private static ScrollViewer? FindScroll(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is ScrollViewer scroll)
                return scroll;
            if (FindScroll(child) is { } found)
                return found;
        }
        return null;
    }

    /// <summary>What a drag inside the list carries: the place the slide comes from.</summary>
    private sealed record SlideDrag(int From);

    /// <summary>The line between two slides where the dragged one will land.</summary>
    private sealed class InsertionLine(UIElement list, Brush brush) : Adorner(list)
    {
        private readonly Pen _pen = new(brush, 3);
        private double? _y;

        public void Show(double? y)
        {
            if (_y == y)
                return;
            _y = y;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawing)
        {
            if (_y is not { } y)
                return;
            var width = ((FrameworkElement)AdornedElement).ActualWidth;
            drawing.DrawLine(_pen, new Point(6, y), new Point(width - 6, y));
        }
    }
}
