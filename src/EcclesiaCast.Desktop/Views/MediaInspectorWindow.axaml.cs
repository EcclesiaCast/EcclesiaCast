using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The properties of a media item. What the fields mean, what is checked
/// when it saves and what the preview draws are in
/// <see cref="MediaInspectorViewModel"/>; this window places the controls and
/// moves the picture with the mouse and the arrow keys.
/// </summary>
public sealed partial class MediaInspectorWindow : Window
{
    private readonly MediaInspectorViewModel _viewModel;

    /// <summary>False while the form is being filled in: the fields must not redraw the preview half-loaded.</summary>
    private bool _ready;

    private string _fillColor = "#000000";
    private Point? _dragFrom;
    private double _dragStartX;
    private double _dragStartY;

    public MediaInspectorWindow(MediaInspectorViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        Listen();
        Fill(viewModel.Initial());

        // From here on the fields drive the preview.
        _ready = true;

        // Opens with the picture's frame picked, so the arrow keys work at once.
        Opened += (_, _) => PreviewFrame.Focus();
        WpfEnter.IgnoredByTogglesAndLists(this);
        RefreshPreview();
    }

    /// <summary>True when the window closed with «Guardar».</summary>
    public bool Accepted { get; private set; }

    private void Listen()
    {
        foreach (var field in new[] { ZoomField, OffsetXField, OffsetYField, FrameWidthField, FrameHeightField, BlurField })
            field.ValueChanged += (_, _) => RefreshPreview();

        ScalingBox.SelectionChanged += (_, _) => RefreshPreview();
        FillMediaBox.SelectionChanged += (_, _) => RefreshPreview();
        BehaviorBox.SelectionChanged += (_, _) => UpdateAfterOptions();
        EndBox.SelectionChanged += (_, _) => UpdateAfterOptions();
        ImageEndBox.SelectionChanged += (_, _) => UpdateAfterOptions();
        PresetBox.SelectionChanged += (_, _) => PresetChosen();
        FixedSizeCheck.IsCheckedChanged += (_, _) => FixedSizeChanged();
        ArchiveDaysField.ValueChanged += (_, _) => UpdateEventNote();
        EventDatePicker.SelectedDateChanged += (_, _) => UpdateEventNote();
        VolSlider.ValueChanged += (_, _) => VolumeLabel.Text = $"Volumen: {VolSlider.Value:0}";

        // A click anywhere on the date opens the calendar: the date is chosen there, never typed.
        EventDatePicker.AddHandler(PointerReleasedEvent, (_, e) =>
        {
            if (e.Source is not Control { } source || source.TemplatedParent is not Button)
                EventDatePicker.IsDropDownOpen = true;
        }, RoutingStrategies.Bubble, handledEventsToo: true);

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

    private void Fill(MediaForm form)
    {
        // Framing.
        ZoomField.SetSilently(form.ZoomPercent);
        OffsetXField.SetSilently(form.OffsetXPercent);
        OffsetYField.SetSilently(form.OffsetYPercent);
        FixedSizeCheck.IsChecked = form.FixedSize;
        FrameWidthField.SetSilently(form.FrameWidth);
        FrameHeightField.SetSilently(form.FrameHeight);
        SizeRow.IsEnabled = form.FixedSize;
        PresetBox.IsEnabled = form.FixedSize;
        PresetBox.SelectedIndex = 0;

        _fillColor = form.FillColor;
        UpdateFillSwatch();

        // Trim.
        TrimStartField.SetSilently(form.TrimStart);
        TrimEndField.SetSilently(form.TrimEnd);
        TrimOptions.IsVisible = _viewModel.IsVideoFile;

        FillOptionsBox.Fill(FillMediaBox, _viewModel.FillOptions);
        FillOptionsBox.Select(FillMediaBox, _viewModel.FillOptionFor(form.FillMediaId));

        NameBox.Text = form.Name;
        TypeText.Text = _viewModel.TypeText;
        VideoOptions.IsVisible = _viewModel.IsVideo;
        AudioOptions.IsVisible = _viewModel.IsVideo;
        ImageOptions.IsVisible = !_viewModel.IsVideo;

        NextMediaBox.ItemsSource = _viewModel.Followers;
        NextMediaBox.SelectedItem = _viewModel.FollowerFor(form.NextMediaId);

        ScalingBox.IsEnabled = _viewModel.CanChangeScaling;

        CategoryBox.ItemsSource = _viewModel.Categories;
        CategoryBox.Text = form.Category;

        BehaviorBox.SelectedIndex = form.BehaviorIndex;
        ScalingBox.SelectedIndex = form.ScalingIndex;
        EndBox.SelectedIndex = form.EndIndex;
        ShowSecondsField.SetSilently(form.ShowSeconds);
        ImageEndBox.SelectedIndex = form.ImageEndIndex;
        UpdateAfterOptions();
        MuteCheck.IsChecked = form.Muted;
        VolSlider.Value = form.Volume;
        VolumeLabel.Text = $"Volumen: {VolSlider.Value:0}";
        BlurField.SetSilently(form.Blur);

        // Expiry: the day of the event and how long it stays after it.
        EventDatePicker.SelectedDate = form.EventDate;
        ArchiveDaysField.SetSilently(form.ArchiveDays);
        UpdateEventNote();
    }

    /// <summary>What the fields say right now.</summary>
    private MediaForm ReadForm() => new(
        EventDatePicker.SelectedDate?.Date,
        ArchiveDaysField.Value,
        NameBox.Text ?? string.Empty,
        CategoryBox.Text ?? string.Empty,
        BehaviorBox.SelectedIndex,
        ScalingBox.SelectedIndex,
        EndBox.SelectedIndex,
        ImageEndBox.SelectedIndex,
        ShowSecondsField.Value,
        (NextMediaBox.SelectedItem as MediaItem)?.Id,
        MuteCheck.IsChecked == true,
        VolSlider.Value,
        BlurField.Value,
        ZoomField.Value,
        OffsetXField.Value,
        OffsetYField.Value,
        FixedSizeCheck.IsChecked == true,
        FrameWidthField.Value,
        FrameHeightField.Value,
        TrimStartField.Value,
        TrimEndField.Value,
        _fillColor,
        FillOptionsBox.Selected(FillMediaBox)?.Id);

    /// <summary>Shows the box that picks the next media only when «seguir con otro medio» is chosen.</summary>
    private void UpdateAfterOptions() =>
        NextPanel.IsVisible = _viewModel.FollowsNextMedia(EndBox.SelectedIndex, ImageEndBox.SelectedIndex);

    /// <summary>Says, under the date, what it will do.</summary>
    private void UpdateEventNote() =>
        EventDateNote.Text = MediaInspectorViewModel.EventNote(
            EventDatePicker.SelectedDate, ArchiveDaysField.Value, DateTime.Today);

    /// <summary>Redraws the preview from what the fields say right now, before saving.</summary>
    private void RefreshPreview()
    {
        if (!_ready)
            return;

        var preview = _viewModel.PreviewOf(ReadForm());
        Preview.FillMedia = preview.FillMedia;
        Preview.Blur = preview.Blur;
        Preview.Media = preview.Media;
    }

    private void ClearEventDate_Click(object? sender, RoutedEventArgs e) => EventDatePicker.SelectedDate = null;

    private void OpenLocation_Click(object? sender, RoutedEventArgs e) => _viewModel.ShowFile();

    // ── Framing ──────────────────────────────────────────────────

    private void ResetFraming_Click(object? sender, RoutedEventArgs e)
    {
        var reframed = ReadForm().Reframed();
        ZoomField.SetSilently(reframed.ZoomPercent);
        OffsetXField.SetSilently(reframed.OffsetXPercent);
        OffsetYField.SetSilently(reframed.OffsetYPercent);
        FixedSizeCheck.IsChecked = reframed.FixedSize;
        RefreshPreview();
    }

    /// <summary>The arrow keys write the «Correr» fields, as the drag does.</summary>
    private void PreviewFrame_KeyDown(object? sender, KeyEventArgs e)
    {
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
        if (!e.GetCurrentPoint(PreviewFrame).Properties.IsLeftButtonPressed)
            return;

        // The arrow keys only work with the frame picked, so a click on it takes the focus.
        PreviewFrame.Focus();
        _dragFrom = e.GetPosition(PreviewFrame);
        _dragStartX = OffsetXField.Value;
        _dragStartY = OffsetYField.Value;
        e.Pointer.Capture(PreviewFrame);
        e.Handled = true;
    }

    /// <summary>
    /// Dragging moves the picture by the same amount the pointer moved. The
    /// screen is a rectangle inside the frame, so its size, not the frame's,
    /// is what a shift is a fraction of.
    /// </summary>
    private void PreviewFrame_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (_dragFrom is not { } from || Preview.ScreenWidth <= 0 || Preview.ScreenHeight <= 0)
            return;

        var now = e.GetPosition(PreviewFrame);
        OffsetXField.Value = FramingGestures.Dragged(_dragStartX, now.X - from.X, Preview.ScreenWidth);
        OffsetYField.Value = FramingGestures.Dragged(_dragStartY, now.Y - from.Y, Preview.ScreenHeight);
    }

    /// <summary>The wheel moves the «Zoom» field by its own step.</summary>
    private void PreviewFrame_Wheel(object? sender, PointerWheelEventArgs e)
    {
        ZoomField.Value += e.Delta.Y > 0 ? FramingGestures.WheelZoomStep : -FramingGestures.WheelZoomStep;
        e.Handled = true;
    }

    private void FixedSizeChanged()
    {
        var fixedSize = FixedSizeCheck.IsChecked == true;
        SizeRow.IsEnabled = fixedSize;
        PresetBox.IsEnabled = fixedSize;
        RefreshPreview();
    }

    private void PresetChosen()
    {
        if (FramePresets.SizeOf(PresetBox.SelectedIndex) is not { } chosen)
            return;

        FrameWidthField.SetSilently(chosen.Width);
        FrameHeightField.SetSilently(chosen.Height);
        FixedSizeCheck.IsChecked = true;
        RefreshPreview();
    }

    private void PickFillColor_Click(object? sender, RoutedEventArgs e)
    {
        if (_viewModel.PickFillColor(_fillColor) is not { } picked)
            return;

        _fillColor = picked;
        UpdateFillSwatch();
        RefreshPreview();
    }

    private void UpdateFillSwatch() =>
        FillSwatch.Background = Color.TryParse(_fillColor, out var colour)
            ? new SolidColorBrush(colour)
            : Brushes.Black;

    // ── Closing ──────────────────────────────────────────────────

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        _viewModel.Apply(ReadForm());
        Accepted = true;
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();
}
