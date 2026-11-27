using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using EcclesiaCast.Core.Logos;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// A line of the list of logos. A logo does not say when it changes, so the
/// line is told to read it again after each save.
/// </summary>
public sealed class LogoListRow(Logo logo) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public Logo Logo { get; } = logo;

    public string Name => Logo.Name;

    public string Icon => Logo.Kind switch
    {
        LogoKind.Video => "🎞",
        LogoKind.Text => "🔤",
        _ => "🖼",
    };

    public void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
}

/// <summary>
/// The church's logos. What is decided and written is in
/// <see cref="LogoManagerViewModel"/>; this window places the controls and
/// moves the logo in the preview.
/// </summary>
public sealed partial class LogoManagerWindow : Window
{
    private readonly LogoManagerViewModel _viewModel;
    private bool _loading;
    private Point? _dragFrom;
    private double _dragStartX;
    private double _dragStartY;

    public LogoManagerWindow(LogoManagerViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        FontCombo.ItemsSource = viewModel.FontNames;
        Listen();

        // Dragging the logo in the preview changes the fields many times a
        // second: the preview follows at once, the library is written when it stops.
        viewModel.PreviewChanged += logo => Preview.Logo = logo;
        viewModel.Saved += logo =>
        {
            // The list shows the name and an icon per kind, so it has to redraw.
            foreach (var row in Rows)
                row.Refresh();
            Preview.Logo = logo.Clone();
        };
        Closing += (_, _) => viewModel.FlushSave();
        WpfEnter.IgnoredByTogglesAndLists(this);

        Reload(null);
    }

    private IEnumerable<LogoListRow> Rows => LogosList.ItemsSource as IEnumerable<LogoListRow> ?? [];

    private Logo? Current => (LogosList.SelectedItem as LogoListRow)?.Logo;

    private void Listen()
    {
        LogosList.SelectionChanged += (_, _) => LogoChosen();

        // The text is watched as a property: TextChanged arrives after the form
        // has finished loading, and would count as an edit.
        foreach (var box in new[] { NameBox, TextBoxField, TextColorBox, BackColorBox })
            box.PropertyChanged += (_, e) =>
            {
                if (e.Property == TextBox.TextProperty)
                    FieldChanged();
            };

        foreach (var field in new[]
                 {
                     ZoomField, OffsetXField, OffsetYField, FrameWidthField, FrameHeightField, SizeField, BlurField,
                 })
            field.ValueChanged += (_, _) => FieldChanged();

        KindBox.SelectionChanged += (_, _) => FieldChanged();
        ScalingBox.SelectionChanged += (_, _) => FieldChanged();
        FillMediaBox.SelectionChanged += (_, _) => FieldChanged();
        FontCombo.PropertyChanged += (_, e) =>
        {
            if (e.Property == ComboBox.TextProperty && !FontCombo.IsKeyboardFocusWithin)
                FieldChanged();
        };
        FontCombo.SelectionChanged += (_, _) => FieldChanged();
        FontCombo.LostFocus += (_, _) => FieldChanged();
        MuteCheck.IsCheckedChanged += (_, _) => FieldChanged();
        BoldCheck.IsCheckedChanged += (_, _) => FieldChanged();
        FixedSizeCheck.IsCheckedChanged += (_, _) => FixedSizeChanged();
        PresetBox.SelectionChanged += (_, _) => PresetChosen();

        PreviewFrame.PointerPressed += PreviewFrame_PointerPressed;
        PreviewFrame.PointerMoved += PreviewFrame_PointerMoved;
        PreviewFrame.PointerReleased += (_, e) =>
        {
            _dragFrom = null;
            e.Pointer.Capture(null);
        };
        PreviewFrame.PointerCaptureLost += (_, _) => _dragFrom = null;
        PreviewFrame.PointerWheelChanged += PreviewFrame_Wheel;
        PreviewFrame.KeyDown += PreviewFrame_KeyDown;
    }

    private void Reload(int? keepId)
    {
        var rows = _viewModel.Items.Select(logo => new LogoListRow(logo)).ToList();
        var picked = _viewModel.Pick(keepId);
        LogosList.ItemsSource = rows;
        LogosList.SelectedItem = rows.FirstOrDefault(row => ReferenceEquals(row.Logo, picked));

        // Nothing left to edit: the form is turned off.
        if (Current is null)
            Fields.IsEnabled = false;
    }

    private void LogoChosen()
    {
        _viewModel.FlushSave();
        if (Current is not { } logo)
        {
            Fields.IsEnabled = false;
            return;
        }

        Fields.IsEnabled = true;
        _loading = true;

        var form = LogoForm.Of(logo);
        NameBox.Text = form.Name;
        KindBox.SelectedIndex = form.KindIndex;
        PathBox.Text = form.Path;
        ScalingBox.SelectedIndex = form.ScalingIndex;
        MuteCheck.IsChecked = form.Muted;
        TextBoxField.Text = form.Text;
        FontCombo.SelectedItem = _viewModel.FontNames.FirstOrDefault(name => name == form.FontFamily);
        FontCombo.Text = form.FontFamily;
        SizeField.SetSilently(form.FontSize);
        BoldCheck.IsChecked = form.Bold;
        TextColorBox.Text = form.TextColor;
        BackColorBox.Text = form.BackgroundColor;
        BlurField.SetSilently(form.BackgroundBlur);

        // Framing.
        ZoomField.SetSilently(form.ZoomPercent);
        OffsetXField.SetSilently(form.OffsetXPercent);
        OffsetYField.SetSilently(form.OffsetYPercent);
        FixedSizeCheck.IsChecked = form.FixedSize;
        FrameWidthField.SetSilently(form.FrameWidth);
        FrameHeightField.SetSilently(form.FrameHeight);
        SizeRow.IsEnabled = PresetBox.IsEnabled = form.FixedSize;
        PresetBox.SelectedIndex = 0;
        LoadFillOptions(logo.Kind, logo.FillMediaId);

        _loading = false;
        UpdatePanels();
        Preview.Logo = logo.Clone();
    }

    /// <summary>Only the fields that matter for the chosen kind are shown.</summary>
    private void UpdatePanels()
    {
        var form = ReadForm();
        FilePanel.IsVisible = form.ShowsFile;
        TextPanel.IsVisible = form.ShowsText;
        MuteCheck.IsVisible = form.ShowsMute;
    }

    /// <summary>What the fields say right now.</summary>
    private LogoForm ReadForm() => new(
        NameBox.Text ?? string.Empty,
        KindBox.SelectedIndex,
        PathBox.Text ?? string.Empty,
        ScalingBox.SelectedIndex,
        MuteCheck.IsChecked == true,
        TextBoxField.Text ?? string.Empty,
        FontCombo.Text ?? string.Empty,
        SizeField.Value,
        BoldCheck.IsChecked == true,
        TextColorBox.Text ?? string.Empty,
        BackColorBox.Text ?? string.Empty,
        BlurField.Value,
        ZoomField.Value,
        OffsetXField.Value,
        OffsetYField.Value,
        FixedSizeCheck.IsChecked == true,
        FrameWidthField.Value,
        FrameHeightField.Value,
        FillOptionsBox.Selected(FillMediaBox)?.Id is int fillId and not 0 ? fillId : null);

    private void FieldChanged()
    {
        if (_loading || Current is not { } logo)
            return;

        var form = ReadForm();
        _viewModel.ApplyFields(logo, form);

        // A video has no blurred copy of itself: switching the kind drops that
        // choice. The list is only filled again then: here it cannot be done
        // while it is telling that its choice changed.
        if (LogoForm.KindAt(form.KindIndex) != _fillKind)
            LoadFillOptions(logo.Kind, form.FillMediaId);

        UpdatePanels();
    }

    private LogoKind? _fillKind;

    /// <summary>Puts the choices for the borders in the box and selects the one in use.</summary>
    private void LoadFillOptions(LogoKind kind, int? selectedId)
    {
        var options = _viewModel.FillOptions(kind);

        var wasLoading = _loading;
        _loading = true;
        _fillKind = kind;
        FillOptionsBox.Fill(FillMediaBox, options);
        FillOptionsBox.Select(FillMediaBox, LogoManagerViewModel.FillOptionFor(options, selectedId));
        _loading = wasLoading;
    }

    // ── Framing ──────────────────────────────────────────────────

    private void ResetFraming_Click(object? sender, RoutedEventArgs e)
    {
        var reframed = ReadForm().Reframed();
        _loading = true;
        ZoomField.SetSilently(reframed.ZoomPercent);
        OffsetXField.SetSilently(reframed.OffsetXPercent);
        OffsetYField.SetSilently(reframed.OffsetYPercent);
        FixedSizeCheck.IsChecked = reframed.FixedSize;
        SizeRow.IsEnabled = PresetBox.IsEnabled = reframed.FixedSize;
        _loading = false;
        FieldChanged();
    }

    private void FixedSizeChanged()
    {
        var fixedSize = FixedSizeCheck.IsChecked == true;
        SizeRow.IsEnabled = PresetBox.IsEnabled = fixedSize;
        FieldChanged();
    }

    private void PresetChosen()
    {
        if (LogoManagerViewModel.PresetSize(PresetBox.SelectedIndex) is not { } chosen || _loading)
            return;

        _loading = true;
        FrameWidthField.SetSilently(chosen.Width);
        FrameHeightField.SetSilently(chosen.Height);
        FixedSizeCheck.IsChecked = true;
        SizeRow.IsEnabled = PresetBox.IsEnabled = true;
        _loading = false;
        FieldChanged();
    }

    private bool CanFrame => LogoManagerViewModel.CanFrame(Current);

    /// <summary>The arrow keys nudge the logo.</summary>
    private void PreviewFrame_KeyDown(object? sender, KeyEventArgs e)
    {
        if (!CanFrame)
            return;

        var step = FramingGestures.ArrowStep(e.KeyModifiers.HasFlag(KeyModifiers.Shift));
        switch (e.Key)
        {
            case Key.Left: OffsetXField.Value -= step; break;
            case Key.Right: OffsetXField.Value += step; break;
            case Key.Up: OffsetYField.Value -= step; break;
            case Key.Down: OffsetYField.Value += step; break;
            default: return;
        }

        e.Handled = true;
    }

    private void PreviewFrame_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!CanFrame || !e.GetCurrentPoint(PreviewFrame).Properties.IsLeftButtonPressed)
            return;

        PreviewFrame.Focus();
        _dragFrom = e.GetPosition(PreviewFrame);
        _dragStartX = OffsetXField.Value;
        _dragStartY = OffsetYField.Value;
        e.Pointer.Capture(PreviewFrame);
        e.Handled = true;
    }

    /// <summary>Dragging moves the logo as far as the pointer moved, over the screen drawn in the box.</summary>
    private void PreviewFrame_PointerMoved(object? sender, PointerEventArgs e)
    {
        // The slide is drawn 16:9 and centred in the box.
        var width = FramingGestures.ScreenWidthIn(Preview.Bounds.Width, Preview.Bounds.Height);
        if (_dragFrom is not { } from || width <= 0)
            return;

        var now = e.GetPosition(PreviewFrame);
        OffsetXField.Value = FramingGestures.Dragged(_dragStartX, now.X - from.X, width);
        OffsetYField.Value = FramingGestures.Dragged(_dragStartY, now.Y - from.Y, width * 9 / 16);
    }

    /// <summary>The wheel moves the zoom.</summary>
    private void PreviewFrame_Wheel(object? sender, PointerWheelEventArgs e)
    {
        if (!CanFrame)
            return;

        ZoomField.Value += e.Delta.Y > 0 ? FramingGestures.WheelZoomStep : -FramingGestures.WheelZoomStep;
        e.Handled = true;
    }

    // ── File and colours ─────────────────────────────────────────

    private void Browse_Click(object? sender, RoutedEventArgs e)
    {
        _viewModel.FlushSave();
        if (Current is not { } logo)
            return;

        var nameBefore = logo.Name;
        if (!_viewModel.Browse(logo))
            return;

        PathBox.Text = logo.Path;
        if (logo.Name != nameBefore)
            NameBox.Text = logo.Name;
    }

    private void PickTextColor_Click(object? sender, RoutedEventArgs e) => PickColor(TextColorBox);

    private void PickBackColor_Click(object? sender, RoutedEventArgs e) => PickColor(BackColorBox);

    private void PickColor(TextBox box)
    {
        if (_viewModel.PickColor((box.Text ?? string.Empty).Trim()) is { } picked)
            box.Text = picked;
    }

    // ── Add, copy, remove and order ──────────────────────────────

    private void New_Click(object? sender, RoutedEventArgs e)
    {
        var created = _viewModel.CreateNew();
        Reload(created.Id);
        NameBox.Focus();
        NameBox.SelectAll();
    }

    private void Duplicate_Click(object? sender, RoutedEventArgs e)
    {
        _viewModel.FlushSave();
        if (Current is { } logo)
            Reload(_viewModel.Duplicate(logo).Id);
    }

    private void Delete_Click(object? sender, RoutedEventArgs e)
    {
        _viewModel.FlushSave();
        if (Current is { } logo && _viewModel.Delete(logo))
            Reload(null);
    }

    private void MoveUp_Click(object? sender, RoutedEventArgs e) => Move(-1);

    private void MoveDown_Click(object? sender, RoutedEventArgs e) => Move(+1);

    private void Move(int direction)
    {
        _viewModel.FlushSave();
        if (Current is { } logo && _viewModel.Move(logo, direction))
            Reload(logo.Id);
    }

    private void Done_Click(object? sender, RoutedEventArgs e) => Close();
}
