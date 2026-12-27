using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using EcclesiaCast.Core.Localization;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.Desktop.Platform;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The properties of a media item. What the fields mean, what is checked
/// when it saves and what the preview draws are in
/// <see cref="MediaInspectorViewModel"/>; this window places the controls and
/// moves the picture with the mouse and the arrow keys. The WPF
/// <c>MediaInspectorWindow</c>.
/// </summary>
public sealed partial class MediaInspectorWindow : Window
{
    private readonly MediaInspectorViewModel _viewModel;

    /// <summary>False while the form is being filled in: the fields must not redraw the preview half-loaded.</summary>
    private bool _ready;

    private string _fillColor = "#000000";

    /// <summary>The colour of the tint; null while none was ever picked.</summary>
    private string? _tintColor;

    private readonly Func<string, int> _tabBrightness;
    private Point? _dragFrom;
    private double _dragStartX;
    private double _dragStartY;

    /// <summary>How close, in pixels of the preview, the magnet takes hold.</summary>
    private const double SnapPixels = 7;

    /// <param name="viewModel">The fields and what they mean.</param>
    /// <param name="tabBrightness">The brightness a tab adds to its media.</param>
    public MediaInspectorWindow(MediaInspectorViewModel viewModel, Func<string, int> tabBrightness)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _tabBrightness = tabBrightness;
        Listen();
        Fill(viewModel.Initial());

        // From here on the fields drive the preview.
        _ready = true;

        // Opens with the picture's frame picked, so the arrow keys work at once.
        Opened += (_, _) => PreviewFrame.Focus();
        WpfEnter.IgnoredByTogglesAndLists(this);

        // The box around the screen follows the shape of the output: a wide
        // LED gets a wide box, so its screen is not drawn as a thin strip.
        var screen = OutputCanvas.Main.Current;
        PreviewBox.AspectRatio = Math.Max(1.66, screen.Width / screen.Height * 1.08);

        // Only a video file plays here (YouTube has its own player).
        PlayPreviewButton.IsVisible = viewModel.IsVideoFile && PlatformServices.Video?.Instance is not null;

        // A short screen (a notebook at 150 %) scrolls the two columns.
        ScreenFit.Limit(this);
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
        BrightnessField.ValueChanged += (_, _) => RefreshPreview();
        TintField.ValueChanged += (_, _) => RefreshPreview();
        foreach (var field in new[] { TrimStartField, TrimEndField })
            field.ValueChanged += (_, _) => TrimChanged();
        // Another tab, another brightness to add to.
        CategoryBox.PropertyChanged += (_, e) =>
        {
            if (e.Property == ComboBox.TextProperty)
                ShowTabBrightness();
        };
        ArchiveDaysField.ValueChanged += (_, _) => UpdateEventNote();
        if (Say.Formats is { } formats)
            EventDatePicker.CustomDateFormatString = formats.DateTimeFormat.ShortDatePattern;
        EventDatePicker.SelectedDateChanged += (_, _) => UpdateEventNote();
        VolSlider.ValueChanged += (_, _) => VolumeLabel.Text = string.Format(Textos.Medios_Inspector_Volumen, VolSlider.Value);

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
            EndDrag();
            e.Pointer.Capture(null);
        };
        PreviewFrame.PointerCaptureLost += (_, _) => EndDrag();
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

        // Colour.
        BrightnessField.SetSilently(form.Brightness ?? 0);
        _tintColor = form.Tint;
        TintField.SetSilently(form.TintStrength);
        UpdateTintSwatch();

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

        CategoryBox.ItemsSource = _viewModel.Categories.Select(FactoryNames.Tab).ToList();
        CategoryBox.Text = FactoryNames.Tab(form.Category);
        ShowTabBrightness();

        BehaviorBox.SelectedIndex = form.BehaviorIndex;
        ScalingBox.SelectedIndex = form.ScalingIndex;
        EndBox.SelectedIndex = form.EndIndex;
        ShowSecondsField.SetSilently(form.ShowSeconds);
        ImageEndBox.SelectedIndex = form.ImageEndIndex;
        UpdateAfterOptions();
        MuteCheck.IsChecked = form.Muted;
        VolSlider.Value = form.Volume;
        VolumeLabel.Text = string.Format(Textos.Medios_Inspector_Volumen, VolSlider.Value);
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
        FactoryNames.SavedTab(CategoryBox.Text, _viewModel.Categories),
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
        FillOptionsBox.Selected(FillMediaBox)?.Id,
        BrightnessField.Value,
        _tintColor,
        TintField.Value);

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

    // ── Preview video ────────────────────────────────────────────

    private void PlayPreview_Click(object? sender, RoutedEventArgs e)
    {
        if (Preview.IsPlayingVideo)
            Preview.StopVideo();
        else
            Preview.PlayVideo();

        var playing = Preview.IsPlayingVideo;
        PlaySign.Text = playing ? "⏹" : "▶";
        PlayText.Text = playing ? Textos.Medios_Propiedades_Detener : Textos.Medios_Propiedades_Reproducir;
        PreviewFrame.Focus();
    }

    /// <summary>A new cut starts the playing preview again from its new beginning.</summary>
    private void TrimChanged()
    {
        RefreshPreview();
        Preview.RestartVideo();
    }

    // ── Colour ───────────────────────────────────────────────────

    private void ShowTabBrightness()
    {
        var brightness = _tabBrightness(MediaInspectorViewModel.TabFor(FactoryNames.SavedTab(CategoryBox.Text, _viewModel.Categories)));
        TabBrightnessNote.Text = MediaInspectorViewModel.TabBrightnessNote(brightness);
        Preview.TabBrightness = brightness;
    }

    private void PickTintColor_Click(object? sender, RoutedEventArgs e)
    {
        if (_viewModel.PickTintColor(_tintColor) is not { } picked)
            return;

        _tintColor = picked;
        UpdateTintSwatch();
        if (TintField.Value <= 0)
            TintField.SetSilently(MediaInspectorViewModel.FirstTintStrength);
        RefreshPreview();
    }

    private void ResetColour_Click(object? sender, RoutedEventArgs e)
    {
        BrightnessField.SetSilently(0);
        TintField.SetSilently(0);
        _tintColor = null;
        UpdateTintSwatch();
        RefreshPreview();
    }

    private void UpdateTintSwatch() =>
        TintSwatch.Background = (IBrush?)BrightnessVeil.TintBrush(_tintColor) ?? Brushes.Transparent;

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
        var x = FramingGestures.Dragged(_dragStartX, now.X - from.X, Preview.ScreenWidth);
        var y = FramingGestures.Dragged(_dragStartY, now.Y - from.Y, Preview.ScreenHeight);

        double? guideX = null, guideY = null;
        if (Measure() is { } size)
        {
            // The magnet: within a few pixels of the middle or of an edge it holds there.
            var across = FramingSnap.Snap(x / 100, size.PictureWidth, size.AreaWidth, size.ScreenWidth,
                SnapPixels / Preview.ScreenWidth);
            var down = FramingSnap.Snap(y / 100, size.PictureHeight, size.AreaHeight, size.ScreenHeight,
                SnapPixels / Preview.ScreenHeight);
            x = across.Offset * 100;
            y = down.Offset * 100;
            if (across.Hold != FramingSnap.Hold.None)
                guideX = FramingSnap.Guide(across.Hold, size.AreaWidth, size.ScreenWidth);
            if (down.Hold != FramingSnap.Hold.None)
                guideY = FramingSnap.Guide(down.Hold, size.AreaHeight, size.ScreenHeight);
        }

        OffsetXField.Value = x;
        OffsetYField.Value = y;
        Preview.ShowGuides(guideX, guideY);
    }

    private void EndDrag()
    {
        _dragFrom = null;
        Preview.ShowGuides(null, null);
    }

    /// <summary>«Al borde»: the picture against one side of the screen, the other axis as it was.</summary>
    private void Edge_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { Tag: string side } || Measure() is not { } size)
            return;

        var hold = side is "Left" or "Top" ? FramingSnap.Hold.Start : FramingSnap.Hold.End;
        if (side is "Left" or "Right")
            OffsetXField.Value = FramingSnap.Offset(hold, size.PictureWidth, size.AreaWidth, size.ScreenWidth) * 100;
        else
            OffsetYField.Value = FramingSnap.Offset(hold, size.PictureHeight, size.AreaHeight, size.ScreenHeight) * 100;
    }

    /// <summary>The picture as the fields leave it, measured on the output; null while it is not loaded.</summary>
    private (double PictureWidth, double PictureHeight, double AreaWidth, double AreaHeight,
        double ScreenWidth, double ScreenHeight)? Measure()
    {
        if (Preview.PictureShape is not { } shape)
            return null;

        var screen = OutputCanvas.Main.Current;
        var shown = _viewModel.PreviewOf(ReadForm()).Media;
        var size = FramingSnap.Measure(shape.Width, shape.Height, screen.Width, screen.Height,
            shown.FrameWidth, shown.FrameHeight, shown.Scaling, shown.Zoom);
        return (size.PictureWidth, size.PictureHeight, size.AreaWidth, size.AreaHeight, screen.Width, screen.Height);
    }

    /// <summary>The wheel moves the «Zoom» field by its own step.</summary>
    private void PreviewFrame_Wheel(object? sender, PointerWheelEventArgs e)
    {
        // A trackpad also slides sideways, which is no zoom.
        if (e.Delta.Y != 0)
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
