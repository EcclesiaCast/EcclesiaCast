using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using EcclesiaCast.App.Services;
using EcclesiaCast.App.ViewModels;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.Views;

public partial class ThemeManagerWindow : Window
{
    private const double Scale = 0.5;

    /// <summary>The shape being designed in (tanda U); the theme's box is kept over 1920×1080.</summary>
    private SlideCanvas _canvas;
    private readonly OutputCanvas _shape = new();

    private double CanvasW => _canvas.Width * Scale;
    private double CanvasH => _canvas.Height * Scale;
    private double Sx => _canvas.ScaleX * Scale;
    private double Sy => _canvas.ScaleY * Scale;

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
        CanvasRoot.Width = CanvasW;
        CanvasRoot.Height = CanvasH;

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

    private void CenterBoxH_Click(object sender, RoutedEventArgs e)
    {
        Canvas.SetLeft(BoxBorder, (CanvasW - BoxBorder.Width) / 2);
        CommitBox();
    }

    private void CenterBoxV_Click(object sender, RoutedEventArgs e)
    {
        Canvas.SetTop(BoxBorder, (CanvasH - BoxBorder.Height) / 2);
        CommitBox();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Only reposition when a different theme loads — never while the
        // operator is editing the box (that caused the box to snap back).
        if (e.PropertyName == nameof(ThemeManagerViewModel.SelectedRow))
            PlaceBox();
    }

    private void PlaceBox()
    {
        Canvas.SetLeft(BoxBorder, _viewModel.BoxX * Sx);
        Canvas.SetTop(BoxBorder, _viewModel.BoxY * Sy);
        BoxBorder.Width = _viewModel.BoxWidth * Sx;
        BoxBorder.Height = _viewModel.BoxHeight * Sy;
    }

    private void CommitBox()
    {
        _viewModel.BoxX = Math.Round(Canvas.GetLeft(BoxBorder) / Sx);
        _viewModel.BoxY = Math.Round(Canvas.GetTop(BoxBorder) / Sy);
        _viewModel.BoxWidth = Math.Round(BoxBorder.Width / Sx);
        _viewModel.BoxHeight = Math.Round(BoxBorder.Height / Sy);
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
        Canvas.SetLeft(BoxBorder, Math.Clamp(p.X - _dragOffset.X, 0, CanvasW - BoxBorder.Width));
        Canvas.SetTop(BoxBorder, Math.Clamp(p.Y - _dragOffset.Y, 0, CanvasH - BoxBorder.Height));
    }

    private void Box_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging)
            return;
        _dragging = false;
        BoxBorder.ReleaseMouseCapture();
        CommitBox();
    }

    private void Handle_DragDelta(object sender, DragDeltaEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string handle })
            return;

        var (x, y, w, h) = BoxGeometry.Resize(handle,
            Canvas.GetLeft(BoxBorder), Canvas.GetTop(BoxBorder), BoxBorder.Width, BoxBorder.Height,
            e.HorizontalChange, e.VerticalChange, CanvasW, CanvasH);

        Canvas.SetLeft(BoxBorder, x);
        Canvas.SetTop(BoxBorder, y);
        BoxBorder.Width = w;
        BoxBorder.Height = h;
        CommitBox();
    }

    private void Box_KeyDown(object sender, KeyEventArgs e)
    {
        var step = (Keyboard.Modifiers & ModifierKeys.Control) != 0 ? 1 : 4;
        double dx = 0, dy = 0;
        switch (e.Key)
        {
            case Key.Left: dx = -step; break;
            case Key.Right: dx = step; break;
            case Key.Up: dy = -step; break;
            case Key.Down: dy = step; break;
            default: return;
        }

        Canvas.SetLeft(BoxBorder, Math.Clamp(Canvas.GetLeft(BoxBorder) + dx, 0, CanvasW - BoxBorder.Width));
        Canvas.SetTop(BoxBorder, Math.Clamp(Canvas.GetTop(BoxBorder) + dy, 0, CanvasH - BoxBorder.Height));
        CommitBox();
        e.Handled = true;
    }
}
