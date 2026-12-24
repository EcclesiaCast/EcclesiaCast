using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Views;

public partial class ThemeManagerWindow : Window
{
    /// <summary>The shape being designed in (tanda U); the theme's box is kept over 1920×1080.</summary>
    private SlideCanvas _canvas;
    private readonly OutputCanvas _shape = new();

    private readonly ThemeManagerViewModel _viewModel;
    private bool _dragging;
    private Point _dragOffset;

    /// <param name="keepShape">Keeps the shape chosen here with the song; null for the themes.</param>
    public ThemeManagerWindow(ThemeManagerViewModel viewModel, SlideCanvas canvas, Action<bool>? keepShape)
    {
        InitializeComponent();
        _viewModel = viewModel;
        MainPreview.CanvasSource = _shape;
        ShapeBar.Chosen += onScreenShape =>
        {
            keepShape?.Invoke(onScreenShape);
            ApplyShape(DesignShapes.CanvasFor(onScreenShape));
            PlaceBox();
        };
        ApplyShape(canvas);
        DataContext = viewModel;

        var fonts = Fonts.SystemFontFamilies
            .Select(f => f.Source)
            .OrderBy(name => name)
            .ToList();
        FontCombo.ItemsSource = fonts;
        CaptionFontCombo.ItemsSource = fonts;
        EmphasisFontCombo.ItemsSource = fonts;

        // Reposition the box whenever the loaded theme's box changes.
        viewModel.PropertyChanged += OnViewModelChanged;
        viewModel.CloseRequested += (_, _) => { DialogResult = true; };
        viewModel.BoxReplaced += (_, _) => PlaceBox();
        Loaded += (_, _) =>
        {
            PlaceBox();
            // The fields have taken their values (and rounded what they had
            // to): from here on, a difference is an edit of the operator's.
            viewModel.SettleBaseline();
        };

        // Closing with changes asks first; «Cancelar» keeps the window open.
        Closing += (_, e) =>
        {
            if (!viewModel.ResolveUnsaved())
                e.Cancel = true;
        };
    }

    private void ApplyShape(SlideCanvas canvas)
    {
        _canvas = canvas;
        _shape.SetRatio(canvas.Ratio);
        CanvasRoot.Width = canvas.Width * ThemePreviewBox.Scale;
        CanvasRoot.Height = canvas.Height * ThemePreviewBox.Scale;

        var row = DesignShapes.Fit(canvas, 76, 52);
        Resources["RowThumbWidth"] = row.Width;
        Resources["RowThumbHeight"] = row.Height;
        var preset = DesignShapes.Fit(canvas, 118, 100);
        Resources["PresetWidth"] = preset.Width;
        Resources["PresetHeight"] = preset.Height;
        ShapeBar.Show(canvas);
    }

    private void Thumbnail_Loaded(object sender, RoutedEventArgs e) =>
        ((Controls.SlideView)sender).CanvasSource = _shape;

    private void CenterBoxH_Click(object sender, RoutedEventArgs e) => Commit(CurrentBox().CenteredAcross());

    private void CenterBoxV_Click(object sender, RoutedEventArgs e) => Commit(CurrentBox().CenteredDown());

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Only reposition when a different theme loads — never while the
        // operator is editing the box (that caused the box to snap back).
        if (e.PropertyName == nameof(ThemeManagerViewModel.SelectedRow))
            PlaceBox();
    }

    private void PlaceBox() => Show(_viewModel.PreviewBox(_canvas));

    /// <summary>The box where the preview has it now.</summary>
    private ThemePreviewBox CurrentBox() => new(
        Canvas.GetLeft(BoxBorder), Canvas.GetTop(BoxBorder), BoxBorder.Width, BoxBorder.Height) { Canvas = _canvas };

    private void Show(ThemePreviewBox box)
    {
        Canvas.SetLeft(BoxBorder, box.X);
        Canvas.SetTop(BoxBorder, box.Y);
        BoxBorder.Width = box.Width;
        BoxBorder.Height = box.Height;
    }

    /// <summary>Leaves the box there and takes it to the theme.</summary>
    private void Commit(ThemePreviewBox box)
    {
        Show(box);
        _viewModel.CommitBox(box);
    }

    private void Box_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is Thumb)
            return;
        BoxBorder.Focus(); // habilita el ajuste fino con flechas
        _dragging = true;
        var p = e.GetPosition(Overlay);
        _dragOffset = new Point(p.X - Canvas.GetLeft(BoxBorder), p.Y - Canvas.GetTop(BoxBorder));
        BoxBorder.CaptureMouse();
    }

    private void Box_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging)
            return;
        var p = e.GetPosition(Overlay);
        // Only on screen: the theme takes it when the button is let go.
        Show(CurrentBox().MovedTo(p.X - _dragOffset.X, p.Y - _dragOffset.Y));
    }

    private void Box_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging)
            return;
        _dragging = false;
        BoxBorder.ReleaseMouseCapture();
        _viewModel.CommitBox(CurrentBox());
    }

    private void Handle_DragDelta(object sender, DragDeltaEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string handle })
            return;

        Commit(CurrentBox().Resized(handle, e.HorizontalChange, e.VerticalChange));
    }

    private void Box_KeyDown(object sender, KeyEventArgs e)
    {
        int right = 0, down = 0;
        switch (e.Key)
        {
            case Key.Left: right = -1; break;
            case Key.Right: right = 1; break;
            case Key.Up: down = -1; break;
            case Key.Down: down = 1; break;
            default: return;
        }

        Commit(CurrentBox().Nudged(right, down, fine: (Keyboard.Modifiers & ModifierKeys.Control) != 0));
        e.Handled = true;
    }
}
