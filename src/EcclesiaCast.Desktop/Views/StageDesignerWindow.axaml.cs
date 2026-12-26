using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using EcclesiaCast.Core.Stage;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>A line of the arrangement picker.</summary>
public sealed record StageLayoutChoice(StageLayout Layout, string Text);

/// <summary>A line of the box list.</summary>
public sealed record StageBoxChoice(StageBox Box, string Text);

/// <summary>A line of the kind box.</summary>
public sealed record StageKindChoice(StageBoxKind Kind, string Text);

/// <summary>
/// Where the operator arranges the stage screen, as <c>StageDesignerWindow</c>
/// of WPF: boxes placed and stretched over a 1920×1080 canvas, each one choosing
/// what it shows, with several saved arrangements (singers, preacher...) that
/// can be told apart by name. Works on copies; nothing reaches the stage until
/// «Guardar». What it decides is in <see cref="StageDesignerViewModel"/>.
/// </summary>
public sealed partial class StageDesignerWindow : Window
{
    private readonly StageDesignerViewModel _vm;
    private readonly Dictionary<StageBox, StageBoxView> _views = [];
    private readonly List<StageKindChoice> _kinds =
        [.. StageDesignerViewModel.Kinds.Select(k => new StageKindChoice(k, CoreTexts.StageBoxKindName(k)))];

    /// <summary>The lines of the fill box, made once so the box finds its choice by identity.</summary>
    private readonly IReadOnlyList<StageFillChoice> _fills = StageDesignerViewModel.FillChoices;

    /// <summary>The box chosen: the view model keeps it.</summary>
    private StageBox? Chosen
    {
        get => _vm.Selected;
        set => _vm.Selected = value;
    }

    /// <summary>True while the panels are being filled in, so that does not count as an edit.</summary>
    private bool _loading;

    public StageDesignerWindow(StageDesignerViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;

        KindBox.ItemsSource = _kinds;
        FontBox.ItemsSource = _vm.FontNames;

        LayoutPicker.SelectionChanged += (_, _) => LayoutPickerChanged();
        BoxList.SelectionChanged += (_, _) => BoxListChanged();
        KindBox.SelectionChanged += (_, _) => KindChanged();
        // The text changes on the spot (TextChanged comes later, when the panel is
        // no longer loading, and would count a look as an edit: guide, 2.1).
        FixedTextBox.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
                FixedTextChanged();
        };
        FontBox.SelectionChanged += (_, _) => FontChanged(FontBox.SelectedItem as string);
        FontBox.LostFocus += (_, _) => FontChanged(null);
        FontSizeField.ValueChanged += (_, _) => FontSizeChanged();
        FillBox.ItemsSource = _fills;
        FillBox.SelectionChanged += (_, _) => FillChanged();
        BorderWidthField.ValueChanged += (_, _) => BorderWidthChanged();
        FillOpacityField.ValueChanged += (_, _) => FillOpacityChanged();
        foreach (var field in new[] { XField, YField, WField, HField })
            field.ValueChanged += (_, _) => GeometryChanged();

        Overlay.PointerPressed += Overlay_PointerPressed;
        Overlay.PointerMoved += Overlay_PointerMoved;
        Overlay.PointerReleased += Overlay_PointerReleased;
        Overlay.PointerCaptureLost += (_, _) => _vm.EndDrag();
        Overlay.AddHandler(KeyDownEvent, Overlay_KeyDown, RoutingStrategies.Tunnel);

        // «Guardar» is the default button, as in WPF: Enter saves also from a toggle or a closed list.
        WpfEnter.ReachesTheDefaultButton(this, () => Save_Click(this, new RoutedEventArgs()));
        // The list keeps Enter for itself here; in WPF it reaches «Guardar».
        BoxList.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key != Key.Enter)
                return;

            e.Handled = true;
            Save_Click(this, new RoutedEventArgs());
        }, RoutingStrategies.Tunnel);

        BuildHandles();
        ReloadLayoutPicker();
    }

    /// <summary>The layouts as saved and the one in use; null when the window was cancelled.</summary>
    public StageLayoutState? Result { get; private set; }

    // ── Escenarios ───────────────────────────────────────────────

    private void ReloadLayoutPicker()
    {
        _loading = true;
        var choices = _vm.Layouts
            .Select(l => new StageLayoutChoice(l, _vm.LayoutText(l)))
            .ToList();
        LayoutPicker.ItemsSource = choices;
        LayoutPicker.SelectedItem = choices.First(c => ReferenceEquals(c.Layout, _vm.Current));
        _loading = false;

        InUseText.Text = _vm.InUseText;
        UseButton.IsEnabled = _vm.CanUseCurrent;
        ShowLayout(_vm.Current);
    }

    private void LayoutPickerChanged()
    {
        if (_loading || LayoutPicker.SelectedItem is not StageLayoutChoice choice)
            return;

        _vm.OpenLayout(choice.Layout);
        UseButton.IsEnabled = _vm.CanUseCurrent;
        ShowLayout(_vm.Current);
    }

    private void ShowLayout(StageLayout layout)
    {
        Surface.Children.Clear();
        _views.Clear();
        foreach (var box in layout.Boxes)
        {
            var view = new StageBoxView(box, projection: null) { IsHitTestVisible = false };
            _views[box] = view;
            Surface.Children.Add(view);
        }

        ReloadBoxList();
        Select(layout.Boxes.LastOrDefault());
    }

    private void NewLayout_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm.NewLayout())
            ReloadLayoutPicker();
    }

    private void DuplicateLayout_Click(object? sender, RoutedEventArgs e)
    {
        _vm.DuplicateLayout();
        ReloadLayoutPicker();
    }

    private void RenameLayout_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm.RenameLayout())
            ReloadLayoutPicker();
    }

    private void DeleteLayout_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm.DeleteLayout())
            ReloadLayoutPicker();
    }

    private void UseLayout_Click(object? sender, RoutedEventArgs e)
    {
        _vm.UseCurrent();
        ReloadLayoutPicker();
    }

    /// <summary>The text prompt, over this window (it is the one in front).</summary>
    public static string? Ask(string title, string message, string initial)
    {
        var window = new TextPromptWindow(title, message, initial);
        Modal.Run(window);
        return window.Accepted ? window.Value : null;
    }

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        Result = _vm.Build();
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();

    // ── Recuadros ────────────────────────────────────────────────

    private void ReloadBoxList()
    {
        var keep = Chosen;
        _loading = true;
        var choices = _vm.Current.Boxes.Select(b => new StageBoxChoice(b, StageDesignerViewModel.BoxTitle(b))).ToList();
        BoxList.ItemsSource = choices;
        BoxList.SelectedItem = choices.FirstOrDefault(c => ReferenceEquals(c.Box, keep));
        _loading = false;
    }

    private void BoxListChanged()
    {
        if (_loading)
            return;

        Select((BoxList.SelectedItem as StageBoxChoice)?.Box);
    }

    private void AddBox_Click(object? sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { Placement = PlacementMode.Bottom };
        foreach (var kind in _kinds)
        {
            var item = new MenuItem { Header = kind.Text };
            item.Click += (_, _) => AddBox(StageDesignerViewModel.NewBox(kind.Kind));
            menu.Items.Add(item);
        }

        menu.Open(AddBoxButton);
    }

    private void AddBox(StageBox box)
    {
        _vm.AddBox(box);
        ShowAdded(box);
    }

    /// <summary>Draws a box the view model just added and selects it.</summary>
    private void ShowAdded(StageBox box)
    {
        var view = new StageBoxView(box, projection: null) { IsHitTestVisible = false };
        _views[box] = view;
        Surface.Children.Add(view);
        ReloadBoxList();
        Select(box);
    }

    private void DuplicateBox_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm.DuplicateSelected() is { } copy)
            ShowAdded(copy);
    }

    private void DeleteBox_Click(object? sender, RoutedEventArgs e) => DeleteSelected();

    private void DeleteSelected()
    {
        if (_vm.DeleteSelected() is not { } box)
            return;

        if (_views.Remove(box, out var view))
            Surface.Children.Remove(view);

        ReloadBoxList();
        Select(_vm.Selected);
    }

    // ── Selección y panel de propiedades ─────────────────────────

    private void Select(StageBox? box)
    {
        Chosen = box;

        _loading = true;
        BoxList.SelectedItem = (BoxList.ItemsSource as IEnumerable<StageBoxChoice>)?.FirstOrDefault(c => ReferenceEquals(c.Box, box));
        Props.IsEnabled = box is not null;

        if (box is not null)
        {
            KindBox.SelectedItem = _kinds.First(k => k.Kind == box.Kind);
            FixedTextBox.Text = box.Text;
            FontBox.Text = StageDesignerViewModel.FontOf(box);
            FontSizeField.SetSilently(box.FontSize);
            ShowColor(box.Color);
            AlignLeft.IsChecked = box.Align == StageAlign.Left;
            AlignCenter.IsChecked = box.Align == StageAlign.Center;
            AlignRight.IsChecked = box.Align == StageAlign.Right;
            BoldBox.IsChecked = box.Bold;
            ShowBorder(box);
            ShowFill(box);
            ShowGeometry(box);
            ShowKindSpecifics(box);
        }

        _loading = false;
        PlaceSelection();
    }

    private void ShowGeometry(StageBox box)
    {
        XField.SetSilently(Math.Round(box.X));
        YField.SetSilently(Math.Round(box.Y));
        WField.SetSilently(Math.Round(box.Width));
        HField.SetSilently(Math.Round(box.Height));
    }

    private void ShowColor(string hex)
    {
        ColorText.Text = hex;
        ColorSwatch.Background = Color.TryParse(hex, out var color) ? new SolidColorBrush(color) : Brushes.White;
    }

    /// <summary>Text only means something for a fixed text; the hint says what the kind shows.</summary>
    private void ShowKindSpecifics(StageBox box)
    {
        var fixedText = StageDesignerViewModel.ShowsText(box.Kind);
        TextLabel.IsVisible = fixedText;
        FixedTextBox.IsVisible = fixedText;

        KindHint.Text = StageDesignerViewModel.KindHint(box.Kind);
    }

    /// <summary>The frame and handles follow the selected box.</summary>
    private void PlaceSelection()
    {
        if (Chosen is not { } box)
        {
            Selection.IsVisible = false;
            return;
        }

        Selection.IsVisible = true;
        Canvas.SetLeft(Selection, box.X);
        Canvas.SetTop(Selection, box.Y);
        Selection.Width = box.Width;
        Selection.Height = box.Height;
    }

    /// <summary>Redraws the selected box and its list line after any change.</summary>
    private void Touch(bool listChanged = false)
    {
        if (Chosen is not { } box)
            return;

        if (_views.TryGetValue(box, out var view))
            view.Apply();

        if (listChanged)
            ReloadBoxList();

        PlaceSelection();
    }

    // ── Propiedades ──────────────────────────────────────────────

    private void KindChanged()
    {
        if (_loading || Chosen is not { } box || KindBox.SelectedItem is not StageKindChoice choice)
            return;

        _vm.SetKind(choice.Kind);
        ShowKindSpecifics(box);
        Touch(listChanged: true);
    }

    private void FixedTextChanged()
    {
        if (_loading || Chosen is null)
            return;

        _vm.SetText(FixedTextBox.Text ?? string.Empty);
        Touch(listChanged: true);
    }

    /// <param name="font">The font just chosen in the list (its text may not have caught up yet).</param>
    private void FontChanged(string? font)
    {
        if (_loading || Chosen is null)
            return;

        _vm.SetFont(font ?? FontBox.Text ?? string.Empty);
        Touch();
    }

    private void FontSizeChanged()
    {
        if (_loading || Chosen is null)
            return;

        _vm.SetFontSize(FontSizeField.Value);
        Touch();
    }

    private void Color_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm.PickColor() is not { } hex)
            return;

        ShowColor(hex);
        Touch();
    }

    private void Align_Click(object? sender, RoutedEventArgs e)
    {
        if (Chosen is null || sender is not RadioButton { Tag: string tag })
            return;

        _vm.SetAlign(tag);
        Touch();
    }

    private void Bold_Click(object? sender, RoutedEventArgs e)
    {
        if (Chosen is null)
            return;

        _vm.SetBold(BoldBox.IsChecked == true);
        Touch();
    }

    // ── Borde ────────────────────────────────────────────────────

    private void ShowBorder(StageBox box)
    {
        BorderBox.IsChecked = box.HasBorder;
        BorderOptions.IsEnabled = box.HasBorder;
        BorderWidthField.SetSilently(box.HasBorder ? box.BorderWidth : _vm.LastBorderWidth);
        BorderSwatch.Background = Swatch(box.BorderColor);
    }

    private static IBrush Swatch(string hex) =>
        Color.TryParse(hex, out var color) ? new SolidColorBrush(color) : Brushes.Gray;

    private void Border_Click(object? sender, RoutedEventArgs e)
    {
        if (Chosen is not { } box)
            return;

        _vm.SetBorder(BorderBox.IsChecked == true);
        ShowBorder(box);
        Touch();
    }

    private void BorderWidthChanged()
    {
        if (_loading || Chosen is not { HasBorder: true })
            return;

        _vm.SetBorderWidth(BorderWidthField.Value);
        Touch();
    }

    private void BorderColor_Click(object? sender, RoutedEventArgs e)
    {
        if (Chosen is not { } box || _vm.PickBorderColor() is null)
            return;

        ShowBorder(box);
        // A fill that takes the colour of the frame follows it.
        ShowFill(box);
        Touch();
    }

    private void BorderAll_Click(object? sender, RoutedEventArgs e)
    {
        if (Chosen is null)
            return;

        _vm.BorderOnAll();
        foreach (var view in _views.Values)
            view.Apply();
        Touch();
    }

    // ── Relleno ──────────────────────────────────────────────────

    private void ShowFill(StageBox box)
    {
        var wasLoading = _loading;
        _loading = true;
        FillBox.SelectedItem = _fills.First(c => c.Fill == box.Fill);
        _loading = wasLoading;
        FillOptions.IsVisible = box.Fill is StageFill.Solid or StageFill.Gradient;
        FillColor2Button.IsVisible = box.Fill == StageFill.Gradient;
        FillColorLabel.Text = box.Fill == StageFill.Gradient ? Textos.Escenario_Relleno_Arriba : Textos.Escenario_Relleno_Color;
        FillOpacityField.SetSilently(Math.Round(box.FillOpacity * 100));
        FillSwatch.Background = Swatch(box.FillColor);
        FillSwatch2.Background = Swatch(box.FillColor2);
        UpdateContrast(box);
    }

    /// <summary>
    /// Warns when the letters are hard to read over the fill (or the fill takes
    /// a border colour that is not there) and offers to fix the letter colour.
    /// </summary>
    private void UpdateContrast(StageBox box)
    {
        var note = StageDesignerViewModel.ContrastNote(box);
        ContrastNote.Text = note ?? string.Empty;
        ContrastNote.IsVisible = note is not null;
        FixContrastButton.IsVisible = StageContrast.SuggestedText(box) is not null;
    }

    private void FillChanged()
    {
        if (_loading || Chosen is not { } box || FillBox.SelectedItem is not StageFillChoice choice)
            return;

        _vm.SetFill(choice.Fill);
        ShowFill(box);
        Touch();
    }

    private void FillColor_Click(object? sender, RoutedEventArgs e)
    {
        if (Chosen is not { } box || _vm.PickFillColor(bottom: false) is null)
            return;

        ShowFill(box);
        Touch();
    }

    private void FillColor2_Click(object? sender, RoutedEventArgs e)
    {
        if (Chosen is not { } box || _vm.PickFillColor(bottom: true) is null)
            return;

        ShowFill(box);
        Touch();
    }

    private void FillOpacityChanged()
    {
        if (_loading || Chosen is not { } box)
            return;

        _vm.SetFillOpacity(FillOpacityField.Value);
        UpdateContrast(box);
        Touch();
    }

    private void FixContrast_Click(object? sender, RoutedEventArgs e)
    {
        if (Chosen is not { } box || _vm.FixContrast() is not { } hex)
            return;

        ShowColor(hex);
        UpdateContrast(box);
        Touch();
    }

    private void GeometryChanged()
    {
        if (_loading || Chosen is null)
            return;

        _vm.SetGeometry(XField.Value, YField.Value, WField.Value, HField.Value);
        Touch();
    }

    // ── Mover y estirar con el mouse ─────────────────────────────

    private void Overlay_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // The handles take their own drags.
        if (e.Source is Thumb || !e.GetCurrentPoint(Overlay).Properties.IsLeftButtonPressed)
            return;

        Overlay.Focus();
        var p = e.GetPosition(Overlay);

        // The topmost box under the pointer wins: later boxes are drawn on top.
        var before = Chosen;
        var hit = _vm.PressAt(p.X, p.Y);

        if (!ReferenceEquals(hit, before))
            Select(hit);
        if (hit is null)
            return;

        e.Pointer.Capture(Overlay);
        Overlay.Cursor = new Cursor(StandardCursorType.SizeAll);
    }

    private void Overlay_PointerMoved(object? sender, PointerEventArgs e)
    {
        var p = e.GetPosition(Overlay);
        if (Chosen is not { } box || !_vm.DragTo(p.X, p.Y))
            return;

        ShowGeometryWhileLoading(box);
        Touch();
    }

    private void Overlay_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_vm.EndDrag())
            return;

        e.Pointer.Capture(null);
        Overlay.Cursor = new Cursor(StandardCursorType.Arrow);
    }

    private void ShowGeometryWhileLoading(StageBox box)
    {
        _loading = true;
        ShowGeometry(box);
        _loading = false;
    }

    private void Overlay_KeyDown(object? sender, KeyEventArgs e)
    {
        if (Chosen is not { } box)
            return;

        var step = StageDesignerViewModel.NudgeStep(e.KeyModifiers.HasFlag(KeyModifiers.Shift));
        switch (e.Key)
        {
            case Key.Left: _vm.Nudge(-1, 0, step); break;
            case Key.Right: _vm.Nudge(1, 0, step); break;
            case Key.Up: _vm.Nudge(0, -1, step); break;
            case Key.Down: _vm.Nudge(0, 1, step); break;
            case Key.Delete:
            case Key.Back when RemoveKey.IsCommandBackspace(e):
                DeleteSelected();
                e.Handled = true;
                return;
            default: return;
        }

        ShowGeometryWhileLoading(box);
        Touch();
        e.Handled = true;
    }

    /// <summary>
    /// The eight handles around the chosen box. They are made here, sized for
    /// the 1920-wide canvas (which is shown much smaller), because the usual
    /// 12-pixel handle would be a speck.
    /// </summary>
    private void BuildHandles()
    {
        const double size = 28;
        var spots = new (string Tag, HorizontalAlignment H, VerticalAlignment V, StandardCursorType Cursor)[]
        {
            ("NW", HorizontalAlignment.Left, VerticalAlignment.Top, StandardCursorType.TopLeftCorner),
            ("N", HorizontalAlignment.Center, VerticalAlignment.Top, StandardCursorType.SizeNorthSouth),
            ("NE", HorizontalAlignment.Right, VerticalAlignment.Top, StandardCursorType.TopRightCorner),
            ("W", HorizontalAlignment.Left, VerticalAlignment.Center, StandardCursorType.SizeWestEast),
            ("E", HorizontalAlignment.Right, VerticalAlignment.Center, StandardCursorType.SizeWestEast),
            ("SW", HorizontalAlignment.Left, VerticalAlignment.Bottom, StandardCursorType.BottomLeftCorner),
            ("S", HorizontalAlignment.Center, VerticalAlignment.Bottom, StandardCursorType.SizeNorthSouth),
            ("SE", HorizontalAlignment.Right, VerticalAlignment.Bottom, StandardCursorType.BottomRightCorner),
        };

        foreach (var (tag, h, v, cursor) in spots)
        {
            var thumb = new Thumb
            {
                Theme = (Avalonia.Styling.ControlTheme)this.FindResource("BoxHandle")!,
                Width = size,
                Height = size,
                Tag = tag,
                Cursor = new Cursor(cursor),
                HorizontalAlignment = h,
                VerticalAlignment = v,
                Margin = new Thickness(
                    h == HorizontalAlignment.Left ? -size / 2 : 0,
                    v == VerticalAlignment.Top ? -size / 2 : 0,
                    h == HorizontalAlignment.Right ? -size / 2 : 0,
                    v == VerticalAlignment.Bottom ? -size / 2 : 0),
            };
            thumb.DragDelta += Handle_DragDelta;
            Selection.Children.Add(thumb);
        }
    }

    private void Handle_DragDelta(object? sender, VectorEventArgs e)
    {
        if (Chosen is not { } box || sender is not Thumb { Tag: string handle })
            return;

        _vm.Resize(handle, e.Vector.X, e.Vector.Y);
        ShowGeometryWhileLoading(box);
        Touch();
    }
}
