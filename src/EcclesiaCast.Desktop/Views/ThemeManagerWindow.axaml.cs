using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Rendering;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The theme editor: the list of themes, the preview with the text box that
/// is dragged and the fields of the theme by section. What it decides is in
/// <see cref="ThemeManagerViewModel"/>; here only the box on screen.
/// </summary>
public sealed partial class ThemeManagerWindow : Window
{
    /// <summary>A font's name as the font it is drawn with, for the samples of the list.</summary>
    public static readonly IValueConverter FontOf =
        new FuncValueConverter<string?, FontFamily>(name => AvaloniaFontCatalog.Current.Resolve(name));

    /// <summary>The shape being designed in (tanda U); the theme's box is kept over 1920×1080.</summary>
    private SlideCanvas _canvas = SlideCanvas.Design;
    private readonly OutputCanvas _shape = new();

    private readonly ThemeManagerViewModel _viewModel;
    private bool _dragging;
    private Point _dragOffset;

    /// <param name="canvas">The shape to design in; null is 16:9.</param>
    /// <param name="keepShape">Keeps the shape chosen here with the song; null for the themes.</param>
    public ThemeManagerWindow(ThemeManagerViewModel viewModel, IFontCatalog fonts,
        SlideCanvas? canvas = null, Action<bool>? keepShape = null)
    {
        InitializeComponent();
        ScreenFit.Open(this);
        _viewModel = viewModel;
        PreviewView.CanvasSource = _shape;
        ShapeBar.Chosen += onScreenShape =>
        {
            keepShape?.Invoke(onScreenShape);
            ApplyShape(DesignShapes.CanvasFor(onScreenShape));
            PlaceBox();
        };
        ApplyShape(canvas ?? SlideCanvas.Design);

        var families = fonts.InstalledFamilies().OrderBy(name => name, StringComparer.CurrentCulture).ToList();
        FontCombo.ItemsSource = families;
        CaptionFontCombo.ItemsSource = families;
        EmphasisFontCombo.ItemsSource = families;

        DataContext = viewModel;
        if (viewModel.IsThemeMode)
        {
            ThemeList.Bind(ItemsControl.ItemsSourceProperty, new Binding(nameof(viewModel.Rows)) { Source = viewModel });
            ThemeList.Bind(SelectingItemsControl.SelectedItemProperty,
                new Binding(nameof(viewModel.SelectedRow)) { Source = viewModel, Mode = BindingMode.TwoWay });
        }

        // Reposition the box whenever the loaded theme's box changes.
        viewModel.PropertyChanged += OnViewModelChanged;
        viewModel.CloseRequested += (_, _) => Close();
        viewModel.BoxReplaced += (_, _) => PlaceBox();
        Loaded += (_, _) =>
        {
            PlaceBox();
            // The fields have taken their values (and rounded what they had
            // to): from here on, a difference is an edit of the operator's.
            viewModel.SettleBaseline();
        };

        // Closing with changes asks first; «Seguir editando» keeps the window open.
        // When the program or the system is ending, Avalonia asks this window
        // twice (with its owner and by itself): the first answer counts.
        var answered = false;
        Closing += (_, e) =>
        {
            if (answered)
                return;
            if (!viewModel.ResolveUnsaved())
                e.Cancel = true;
            else
                answered = e.CloseReason != WindowCloseReason.WindowClosing;
        };

        BoxBorder.PointerPressed += Box_PointerPressed;
        BoxBorder.PointerMoved += Box_PointerMoved;
        BoxBorder.PointerReleased += Box_PointerReleased;
        BoxBorder.PointerCaptureLost += (_, _) => EndDrag();
        BoxBorder.KeyDown += Box_KeyDown;
        WpfEnter.IgnoredByTogglesAndLists(this);
    }

    private void ApplyShape(SlideCanvas canvas)
    {
        EndDrag();
        _canvas = canvas;
        _shape.SetRatio(canvas.Ratio);
        CanvasRoot.Width = ThemePreviewBox.WidthOf(canvas);
        CanvasRoot.Height = ThemePreviewBox.HeightOf(canvas);

        var row = DesignShapes.Fit(canvas, 76, 52);
        Resources["RowThumbWidth"] = row.Width;
        Resources["RowThumbHeight"] = row.Height;
        var preset = DesignShapes.Fit(canvas, 118, 100);
        Resources["PresetWidth"] = preset.Width;
        Resources["PresetHeight"] = preset.Height;
        ShapeBar.Show(canvas);
    }

    private void Thumbnail_Attached(object? sender, VisualTreeAttachmentEventArgs e) =>
        ((Controls.SlideView)sender!).CanvasSource = _shape;

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();

    private void CenterBoxH_Click(object? sender, RoutedEventArgs e) => Commit(CurrentBox().CenteredAcross());

    private void CenterBoxV_Click(object? sender, RoutedEventArgs e) => Commit(CurrentBox().CenteredDown());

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
        BoxBorder.Width = Math.Max(0, box.Width);
        BoxBorder.Height = Math.Max(0, box.Height);
    }

    /// <summary>Leaves the box there and takes it to the theme.</summary>
    private void Commit(ThemePreviewBox box)
    {
        Show(box);
        _viewModel.CommitBox(box);
    }

    private void Box_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is Thumb || !e.GetCurrentPoint(BoxBorder).Properties.IsLeftButtonPressed)
            return;

        BoxBorder.Focus(); // habilita el ajuste fino con flechas
        _dragging = true;
        var p = e.GetPosition(Overlay);
        _dragOffset = new Point(p.X - Canvas.GetLeft(BoxBorder), p.Y - Canvas.GetTop(BoxBorder));
        e.Pointer.Capture(BoxBorder);
        e.Handled = true;
    }

    private void Box_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_dragging)
            return;

        var p = e.GetPosition(Overlay);
        // Only on screen: the theme takes it when the button is let go.
        Show(CurrentBox().MovedTo(p.X - _dragOffset.X, p.Y - _dragOffset.Y));
    }

    private void Box_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_dragging)
            return;

        EndDrag();
        e.Pointer.Capture(null);
    }

    private void EndDrag()
    {
        if (!_dragging)
            return;

        _dragging = false;
        _viewModel.CommitBox(CurrentBox());
    }

    private void Handle_DragDelta(object? sender, VectorEventArgs e)
    {
        if (sender is Control { Tag: string handle })
            Commit(CurrentBox().Resized(handle, e.Vector.X, e.Vector.Y));
    }

    private void Box_KeyDown(object? sender, KeyEventArgs e)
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

        // The fine step goes with the command key: Ctrl, or ⌘ on a Mac.
        Commit(CurrentBox().Nudged(right, down, fine: e.KeyModifiers.HasFlag(CommandKey.Modifiers)));
        e.Handled = true;
    }
}
