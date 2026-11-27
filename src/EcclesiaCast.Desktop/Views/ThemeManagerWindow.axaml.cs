using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Presentation.Rendering;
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

    private readonly ThemeManagerViewModel _viewModel;
    private bool _dragging;
    private Point _dragOffset;

    public ThemeManagerWindow(ThemeManagerViewModel viewModel, IFontCatalog fonts)
    {
        InitializeComponent();
        _viewModel = viewModel;

        var families = fonts.InstalledFamilies().OrderBy(name => name, StringComparer.CurrentCulture).ToList();
        FontCombo.ItemsSource = families;
        CaptionFontCombo.ItemsSource = families;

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
        Closing += (_, e) =>
        {
            if (!viewModel.ResolveUnsaved())
                e.Cancel = true;
        };

        BoxBorder.PointerPressed += Box_PointerPressed;
        BoxBorder.PointerMoved += Box_PointerMoved;
        BoxBorder.PointerReleased += Box_PointerReleased;
        BoxBorder.PointerCaptureLost += (_, _) => EndDrag();
        BoxBorder.KeyDown += Box_KeyDown;
        AddHandler(KeyDownEvent, Window_PreviewKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>
    /// WPF's boxes, options and closed lists do nothing with Enter; Avalonia's
    /// would tick them or open them.
    /// </summary>
    private static void Window_PreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        if (e.Source is CheckBox or RadioButton or ComboBox { IsDropDownOpen: false })
            e.Handled = true;
    }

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

    private void PlaceBox() => Show(_viewModel.PreviewBox());

    /// <summary>The box where the preview has it now.</summary>
    private ThemePreviewBox CurrentBox() => new(
        Canvas.GetLeft(BoxBorder), Canvas.GetTop(BoxBorder), BoxBorder.Width, BoxBorder.Height);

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

        // The fine step goes with Ctrl; with ⌘ on a Mac.
        var command = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
        Commit(CurrentBox().Nudged(right, down, fine: e.KeyModifiers.HasFlag(command)));
        e.Handled = true;
    }
}
