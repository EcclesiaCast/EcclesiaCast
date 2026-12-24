using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Views;

/// <summary>
/// The properties of a media item. What the fields mean, what is checked
/// when it saves and what the preview draws are in
/// <see cref="MediaInspectorViewModel"/>; this window places the controls and
/// moves the picture with the mouse and the arrow keys.
/// </summary>
public partial class MediaInspectorWindow : Window
{
    private readonly MediaInspectorViewModel _viewModel;

    /// <summary>False while the form is being filled in: the fields must not redraw the preview half-loaded.</summary>
    private bool _ready;

    private string _fillColor = "#000000";

    /// <summary>The colour of the tint; null while none was ever picked.</summary>
    private string? _tintColor;

    private readonly Func<string, int> _tabBrightness;

    public MediaInspectorWindow(MediaInspectorViewModel viewModel, Func<string, int> tabBrightness)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _tabBrightness = tabBrightness;
        var form = viewModel.Initial();

        // Encuadre.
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

        // Color.
        BrightnessField.SetSilently(form.Brightness ?? 0);
        _tintColor = form.Tint;
        TintField.SetSilently(form.TintStrength);
        UpdateTintSwatch();

        // Recorte.
        TrimStartField.SetSilently(form.TrimStart);
        TrimEndField.SetSilently(form.TrimEnd);
        TrimOptions.Visibility = viewModel.IsVideoFile ? Visibility.Visible : Visibility.Collapsed;

        FillOptionsBox.Fill(FillMediaBox, viewModel.FillOptions);
        FillMediaBox.SelectedItem = viewModel.FillOptionFor(form.FillMediaId);

        NameBox.Text = form.Name;
        TypeText.Text = viewModel.TypeText;
        VideoOptions.Visibility = viewModel.IsVideo ? Visibility.Visible : Visibility.Collapsed;
        AudioOptions.Visibility = viewModel.IsVideo ? Visibility.Visible : Visibility.Collapsed;
        ImageOptions.Visibility = viewModel.IsVideo ? Visibility.Collapsed : Visibility.Visible;

        NextMediaBox.ItemsSource = viewModel.Followers;
        NextMediaBox.SelectedItem = viewModel.FollowerFor(form.NextMediaId);

        ScalingBox.IsEnabled = viewModel.CanChangeScaling;

        CategoryBox.ItemsSource = viewModel.Categories;
        CategoryBox.Text = form.Category;
        // Another tab, another brightness to add to.
        CategoryBox.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent,
            new TextChangedEventHandler((_, _) => ShowTabBrightness()));
        ShowTabBrightness();

        BehaviorBox.SelectedIndex = form.BehaviorIndex;
        ScalingBox.SelectedIndex = form.ScalingIndex;
        EndBox.SelectedIndex = form.EndIndex;
        ShowSecondsField.SetSilently(form.ShowSeconds);
        ImageEndBox.SelectedIndex = form.ImageEndIndex;
        UpdateAfterOptions();
        MuteCheck.IsChecked = form.Muted;
        VolSlider.Value = form.Volume;
        BlurField.SetSilently(form.Blur);

        // Vencimiento: the day of the event and how long it stays after it.
        EventDatePicker.SelectedDate = form.EventDate;
        ArchiveDaysField.SetSilently(form.ArchiveDays);
        UpdateEventNote();

        // From here on the fields drive the preview.
        _ready = true;

        // Opens with the picture's frame picked, so the arrow keys work at once.
        Loaded += (_, _) => PreviewFrame.Focus();

        // The box around the screen follows the shape of the output: a wide
        // LED gets a wide box, so its screen is not drawn as a thin strip.
        PreviewBox.AspectRatio = Math.Max(1.66, OutputCanvas.Main.Current.Width / OutputCanvas.Main.Current.Height * 1.08);

        // Only a video file plays here (YouTube has its own player).
        PlayPreviewButton.Visibility = viewModel.IsVideoFile && App.VideoEngine is not null
            ? Visibility.Visible
            : Visibility.Collapsed;
        Closed += (_, _) => Preview.StopVideo();

        RefreshPreview();
    }

    private void PlayPreview_Click(object sender, RoutedEventArgs e)
    {
        if (Preview.IsPlayingVideo)
            Preview.StopVideo();
        else
            Preview.PlayVideo();

        PlayPreviewButton.Content = Preview.IsPlayingVideo ? "⏹ Detener" : "▶ Reproducir";
        PreviewFrame.Focus();
    }

    /// <summary>A new cut starts the playing preview again from its new beginning.</summary>
    private void Trim_Changed(object sender, RoutedEventArgs e)
    {
        RefreshPreview();
        if (!Preview.IsPlayingVideo)
            return;

        Preview.StopVideo();
        Preview.PlayVideo();
    }

    public bool Saved { get; private set; }

    /// <summary>What the fields say right now.</summary>
    private MediaForm ReadForm() => new(
        EventDatePicker.SelectedDate?.Date,
        ArchiveDaysField.Value,
        NameBox.Text,
        CategoryBox.Text,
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
        (FillMediaBox.SelectedItem as MediaItem)?.Id,
        BrightnessField.Value,
        _tintColor,
        TintField.Value);

    private void After_Changed(object sender, SelectionChangedEventArgs e) => UpdateAfterOptions();

    /// <summary>Shows the box that picks the next media only when «seguir con otro medio» is chosen.</summary>
    private void UpdateAfterOptions()
    {
        if (_viewModel is null || NextPanel is null || ImageEndBox is null || EndBox is null || BehaviorBox is null)
            return;

        var follows = _viewModel.FollowsNextMedia(EndBox.SelectedIndex, ImageEndBox.SelectedIndex);
        NextPanel.Visibility = follows ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Vol_Changed(object sender, RoutedPropertyChangedEventArgs<double> e) =>
        VolValue.Text = $"{VolSlider.Value:0}";

    private void OpenLocation_Click(object sender, RoutedEventArgs e) => _viewModel.ShowFile();

    // ── Encuadre ─────────────────────────────────────────────────

    private void ResetFraming_Click(object sender, RoutedEventArgs e)
    {
        var reframed = ReadForm().Reframed();
        ZoomField.SetSilently(reframed.ZoomPercent);
        OffsetXField.SetSilently(reframed.OffsetXPercent);
        OffsetYField.SetSilently(reframed.OffsetYPercent);
        FixedSizeCheck.IsChecked = reframed.FixedSize;
        RefreshPreview();
    }

    /// <summary>«Al borde»: the picture against one side of the screen, the other axis as it was.</summary>
    private void Edge_Click(object sender, RoutedEventArgs e)
    {
        var side = (string)((FrameworkElement)sender).Tag;
        if (Measure() is not { } size)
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

    // ── Color ────────────────────────────────────────────────────

    private void ShowTabBrightness()
    {
        var tab = string.IsNullOrWhiteSpace(CategoryBox.Text) ? "Fondos" : CategoryBox.Text.Trim();
        var brightness = _tabBrightness(tab);
        TabBrightnessNote.Text = brightness == 0 ? string.Empty : $"la pestaña suma {brightness:+0;−0}";
        Preview.TabBrightness = brightness;
    }

    private void PickTintColor_Click(object sender, RoutedEventArgs e)
    {
        if (ColorPickerHelper.Pick(_tintColor ?? "#1E3A8A") is not { } picked)
            return;

        _tintColor = picked;
        UpdateTintSwatch();
        // A colour with no strength would show nothing.
        if (TintField.Value <= 0)
            TintField.SetSilently(30);
        RefreshPreview();
    }

    private void ResetColour_Click(object sender, RoutedEventArgs e)
    {
        BrightnessField.SetSilently(0);
        TintField.SetSilently(0);
        _tintColor = null;
        UpdateTintSwatch();
        RefreshPreview();
    }

    private void UpdateTintSwatch() =>
        TintSwatch.Background = (System.Windows.Media.Brush?)BrightnessVeil.TintBrush(_tintColor)
            ?? System.Windows.Media.Brushes.Transparent;

    // ── Vista previa en vivo ─────────────────────────────────────

    private void Field_Changed(object sender, RoutedEventArgs e) => RefreshPreview();

    private void EventDatePicker_SelectedDateChanged(object? sender, SelectionChangedEventArgs e) => UpdateEventNote();

    private void EventDate_Changed(object sender, RoutedEventArgs e) => UpdateEventNote();

    /// <summary>A click anywhere on the date opens the calendar: the date is chosen there, never typed.</summary>
    private void EventDatePicker_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!EventDatePicker.IsDropDownOpen)
            EventDatePicker.IsDropDownOpen = true;
    }

    private void ClearEventDate_Click(object sender, RoutedEventArgs e) => EventDatePicker.SelectedDate = null;

    /// <summary>Says, under the date, what it will do.</summary>
    private void UpdateEventNote()
    {
        if (EventDateNote is null)
            return;

        EventDateNote.Text = MediaInspectorViewModel.EventNote(
            EventDatePicker.SelectedDate, ArchiveDaysField.Value, DateTime.Today);
    }

    private void Field_SelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshPreview();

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

    private Point? _dragFrom;
    private double _dragStartX;
    private double _dragStartY;

    /// <summary>The arrow keys write the «Correr» fields, as the drag does.</summary>
    private void PreviewFrame_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var step = FramingGestures.ArrowStep(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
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

    private void PreviewFrame_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // The arrow keys only work with the frame picked, so a click on it takes the focus.
        PreviewFrame.Focus();
        _dragFrom = e.GetPosition(PreviewFrame);
        _dragStartX = OffsetXField.Value;
        _dragStartY = OffsetYField.Value;
        PreviewFrame.CaptureMouse();
        e.Handled = true;
    }

    /// <summary>
    /// Dragging moves the picture by the same amount the pointer moved: the
    /// shift is a fraction of the screen, so a fraction of this frame is the
    /// same distance. It writes the «Correr» fields, which redraw the preview.
    /// </summary>
    private void PreviewFrame_MouseMove(object sender, MouseEventArgs e)
    {
        // The screen is a rectangle inside the frame, so its size, not the
        // frame's, is what a shift is a fraction of.
        if (_dragFrom is not Point from || !PreviewFrame.IsMouseCaptured
            || Preview.ScreenWidth <= 0 || Preview.ScreenHeight <= 0)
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

    /// <summary>How close, in pixels of the preview, the magnet takes hold.</summary>
    private const double SnapPixels = 7;

    private void PreviewFrame_LostMouseCapture(object sender, MouseEventArgs e)
    {
        _dragFrom = null;
        Preview.ShowGuides(null, null);
    }

    private void PreviewFrame_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _dragFrom = null;
        PreviewFrame.ReleaseMouseCapture();
    }

    /// <summary>The wheel moves the «Zoom» field by its own step.</summary>
    private void PreviewFrame_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        ZoomField.Value += e.Delta > 0 ? FramingGestures.WheelZoomStep : -FramingGestures.WheelZoomStep;
        e.Handled = true;
    }

    private void FixedSize_Changed(object sender, RoutedEventArgs e)
    {
        var fixedSize = FixedSizeCheck.IsChecked == true;
        SizeRow.IsEnabled = fixedSize;
        PresetBox.IsEnabled = fixedSize;
        RefreshPreview();
    }

    private void Preset_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (FramePresets.SizeOf(PresetBox.SelectedIndex) is not { } chosen)
            return;

        FrameWidthField.SetSilently(chosen.Width);
        FrameHeightField.SetSilently(chosen.Height);
        FixedSizeCheck.IsChecked = true;
        RefreshPreview();
    }

    private void PickFillColor_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.PickFillColor(_fillColor) is { } picked)
        {
            _fillColor = picked;
            UpdateFillSwatch();
            RefreshPreview();
        }
    }

    private void UpdateFillSwatch()
    {
        try
        {
            FillSwatch.Background = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(_fillColor));
        }
        catch (FormatException)
        {
            FillSwatch.Background = System.Windows.Media.Brushes.Black;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.Apply(ReadForm());

        Saved = true;
        DialogResult = true;
    }
}
