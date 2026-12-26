using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>A slide of the designer's list: its name and its thumbnail.</summary>
public sealed class SongDesignerThumb(string label, SlideContent slide) : ObservableObject
{
    private SlideContent _slide = slide;

    public string Label { get; } = label;

    public SlideContent Slide
    {
        get => _slide;
        set => SetProperty(ref _slide, value);
    }
}

/// <summary>
/// The song designer: the slide list on the left, the box over the canvas in
/// the middle (16:9, or the shape of the screen; the boxes are always kept
/// over 1920×1080) and the format panel on the right. What it decides is
/// in <see cref="SongDesignerViewModel"/>; here only the mouse, the keys and
/// the drawing.
/// </summary>
public sealed partial class SongDesignerWindow : Window
{
    private const double Scale = SongDesignerViewModel.Scale;

    private readonly SongDesignerViewModel _vm;

    /// <summary>The shape being designed in (tanda U), the same one for every preview here.</summary>
    private readonly OutputCanvas _shape = new();
    private readonly Action<bool>? _keepShape;
    private readonly ObservableCollection<SongDesignerThumb> _thumbs = [];

    private bool _loading;
    private bool _dragging;
    private Point _dragOffset;

    /// <summary>The slide whose box is being dragged.</summary>
    private int _dragSlide = -1;

    /// <summary>The slide and the box whose handle is being pulled.</summary>
    private (int Slide, int Box)? _pulling;
    private double _zoom = 1;
    private bool _fitMode = true;
    private bool _editing;
    private int _editingIndex = -1;

    /// <summary>The list is being filled again from the view model: its selection changes mean nothing.</summary>
    private bool _rebuilding;

    /// <summary>True while the box fields are being written from the canvas.</summary>
    private bool _syncingBox;

    /// <param name="canvas">The shape to design in; null is 16:9.</param>
    /// <param name="keepShape">Keeps with the song the shape chosen here.</param>
    public SongDesignerWindow(SongDesignerViewModel viewModel, int selectIndex,
        SlideCanvas? canvas = null, Action<bool>? keepShape = null)
    {
        InitializeComponent();
        ScreenFit.Open(this);
        _vm = viewModel;
        _keepShape = keepShape;
        Preview.CanvasSource = _shape;
        ShapeBar.Chosen += ChooseShape;
        ApplyShape(canvas ?? SlideCanvas.Design);
        if (_vm.IsSermon)
        {
            // A sermon (as WPF): its title, the marks, and the buttons work on its kinds of slide.
            Title = _vm.SermonTitle;
            MarksPanel.IsVisible = true;
            ApplyToAllButton.Content = Textos.DisenoCancion_AplicarTipo;
            ToolTip.SetTip(ApplyToAllButton, Textos.DisenoCancion_AplicarTipoAyuda);
            ToolTip.SetTip(ResetSlideButton, Textos.DisenoCancion_RestablecerSermonAyuda);
        }

        if (_vm.HasLook)
            SetUpLook();

        FontCombo.ItemsSource = _vm.FontNames;
        EmphasisFontCombo.ItemsSource = _vm.FontNames;

        for (var i = 0; i < _vm.SlideCount; i++)
            _thumbs.Add(new SongDesignerThumb(_vm.SlideLabel(i), _vm.BuildSlide(i)));
        SlidesList.ItemsSource = _thumbs;

        SlidesList.SelectionChanged += (_, _) =>
        {
            if (!_rebuilding)
                SlideChanged();
        };
        SetUpSlideList();
        SetUpVerses();
        SetUpElements();
        BoxPicker.SelectionChanged += (_, _) => BoxPickerChanged();

        // The format panel: whatever is touched is written to the chosen box.
        FontCombo.SelectionChanged += (_, _) => StyleChanged(FontCombo.SelectedItem as string);
        FontCombo.LostFocus += (_, _) => StyleChanged();
        // A pick from the list is read from the list: the box's text may not follow yet.
        EmphasisFontCombo.SelectionChanged += (_, _) => StyleChanged(emphasis: EmphasisFontCombo.SelectedItem as string);
        EmphasisFontCombo.LostFocus += (_, _) => StyleChanged();
        SizeField.ValueChanged += (_, _) => StyleChanged();
        foreach (var toggle in new[] { BoldToggle, ItalicToggle, UnderlineToggle, StrikeToggle })
            toggle.Click += (_, _) => StyleChanged();
        CaseCombo.SelectionChanged += (_, _) => StyleChanged();
        foreach (var radio in new[] { HLeft, HCenter, HRight, VTop, VCenter, VBottom })
            radio.IsCheckedChanged += (_, _) =>
            {
                if (radio.IsChecked == true)
                    StyleChanged();
            };
        LineField.ValueChanged += (_, _) => StyleChanged();
        ShadowCheck.IsCheckedChanged += (_, _) => StyleChanged();
        ShadowField.ValueChanged += (_, _) => StyleChanged();
        OutlineField.ValueChanged += (_, _) => StyleChanged();
        FitWidthCheck.IsCheckedChanged += (_, _) => StyleChanged();

        // The text property changes on the spot (TextChanged comes later, when the
        // panel is no longer loading, and would count a look as an edit).
        ColorBox.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
                StyleChanged();
        };
        OutlineColorBox.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
                StyleChanged();
        };

        BoxPercentField.ValueChanged += (_, _) => SizePercentChanged();
        foreach (var field in new[] { BoxXField, BoxYField, BoxWField, BoxHField })
            field.ValueChanged += (_, _) => BoxFieldChanged();

        Overlay.PointerPressed += Overlay_PointerPressed;
        BoxBorder.PointerPressed += Box_PointerPressed;
        BoxBorder.PointerMoved += Box_PointerMoved;
        BoxBorder.PointerReleased += Box_PointerReleased;
        BoxBorder.PointerCaptureLost += (_, _) => EndDrag();
        BoxBorder.AddHandler(KeyDownEvent, Box_KeyDown, RoutingStrategies.Tunnel);
        BoxBorder.AddHandler(Thumb.DragStartedEvent, (_, _) => _pulling = (Selected, _vm.SelectedBox));
        BoxBorder.AddHandler(Thumb.DragCompletedEvent, (_, _) => _pulling = null);

        InlineEditor.LostFocus += (_, _) => LeaveEditor();
        InlineEditor.AddHandler(KeyDownEvent, InlineEditor_KeyDown, RoutingStrategies.Tunnel);

        CanvasScroll.SizeChanged += (_, _) =>
        {
            if (_fitMode)
                FitZoom();
        };

        // No default button here: Enter does nothing on a toggle, an option or a closed list.
        WpfEnter.IgnoredByTogglesAndLists(this);

        SlidesList.SelectedIndex = _vm.StartSlide(selectIndex);
    }

    private int Selected => SlidesList.SelectedIndex;

    /// <summary>What it works on, for the tests.</summary>
    internal SongDesignerViewModel ViewModel => _vm;

    // ── Forma del lienzo ─────────────────────────────────────────

    /// <summary>
    /// Lays the canvas, the slide list and the previews out in
    /// <paramref name="canvas"/>. The boxes are only drawn again: nothing of
    /// the slides changes.
    /// </summary>
    private void ApplyShape(SlideCanvas canvas)
    {
        EndDrag();
        _vm.Canvas = canvas;
        _shape.SetRatio(canvas.Ratio);
        CanvasRoot.Width = ThemePreviewBox.WidthOf(canvas);
        CanvasRoot.Height = ThemePreviewBox.HeightOf(canvas);

        var thumb = DesignShapes.Fit(canvas, 150, 150);
        Resources["ThumbWidth"] = thumb.Width;
        Resources["ThumbHeight"] = thumb.Height;
        ShapeBar.Show(canvas);

        if (Selected >= 0 && _vm.OverrideOf(Selected) is { } over)
            PlaceBox(over);
        if (_fitMode)
            FitZoom();
    }

    private void ChooseShape(bool onScreenShape)
    {
        if (_editing)
            CommitEdit();
        _keepShape?.Invoke(onScreenShape);
        ApplyShape(DesignShapes.CanvasFor(onScreenShape));
    }

    private void Thumbnail_Attached(object? sender, VisualTreeAttachmentEventArgs e) =>
        ((Controls.SlideView)sender!).CanvasSource = _shape;

    // ── Selección de diapositiva ─────────────────────────────────

    private void SlideChanged()
    {
        if (_editing)
            CommitEdit();
        EndDrag(); // half dragged: it stays where it was let go, on its own slide

        if (Selected < 0)
            return;

        FormatTitle.Text = string.Format(Textos.DisenoCancion_Ventana_FormatoDe, _thumbs[Selected].Label);
        var over = _vm.SelectSlide(Selected);
        RebuildBoxPicker();
        LoadControls(over);
        RefreshSelected();
        ShowVersesTabFor(Selected);
    }

    private void LoadControls(SlideOverride over)
    {
        _loading = true;
        if (LoadElementPanel())
        {
            // A picture or a shape: there is no lettering to load.
            EnableSongOnlyControls(false);
            EnableLetterControls(false);
            PlaceBox(over);
            _loading = false;
            return;
        }

        var panel = _vm.Panel(over, Selected);

        FontCombo.Text = panel.FontFamily;
        // An extra box has no second letter (its combo is off): the slide's stays on show.
        if (!panel.IsExtraBox)
        {
            // The list's choice too, or picking the one chosen for another slide would change nothing.
            EmphasisFontCombo.SelectedItem = _vm.FontNames.FirstOrDefault(
                name => string.Equals(name, panel.EmphasisFont, StringComparison.OrdinalIgnoreCase));
            EmphasisFontCombo.Text = panel.EmphasisFont;
        }

        SizeField.SetSilently(panel.FontSize);
        BoldToggle.IsChecked = panel.Bold;
        ItalicToggle.IsChecked = panel.Italic;
        ColorBox.Text = panel.Color;
        ShowAlign(panel);

        // An extra box shows its own few settings; the rest of the panel is the song's.
        if (!panel.IsExtraBox)
        {
            UnderlineToggle.IsChecked = panel.Underline;
            StrikeToggle.IsChecked = panel.Strikethrough;
            ShadowCheck.IsChecked = panel.Shadow;
            ShadowField.SetSilently(panel.ShadowPercent);
            OutlineField.SetSilently(panel.OutlineWidth);
            OutlineColorBox.Text = panel.OutlineColor;
            CaseCombo.SelectedIndex = panel.CaseIndex;
            LineField.SetSilently(panel.LineSpacing);
            FitWidthCheck.IsChecked = panel.FitToWidth;
        }

        EnableSongOnlyControls(!panel.IsExtraBox);
        EnableLetterControls(!panel.IsQr);
        PlaceBox(over);
        UpdateColorSwatch();
        _loading = false;
    }

    private void ShowAlign(SongStylePanel panel)
    {
        HLeft.IsChecked = panel.AlignH == HAlign.Left;
        HCenter.IsChecked = panel.AlignH == HAlign.Center;
        HRight.IsChecked = panel.AlignH == HAlign.Right;
        VTop.IsChecked = panel.AlignV == VAlign.Top;
        VCenter.IsChecked = panel.AlignV == VAlign.Center;
        VBottom.IsChecked = panel.AlignV == VAlign.Bottom;
    }

    /// <summary>Greys out the settings that belong to the song's words alone, while an extra box is chosen.</summary>
    private void EnableSongOnlyControls(bool enabled)
    {
        UnderlineToggle.IsEnabled = enabled;
        StrikeToggle.IsEnabled = enabled;
        CaseCombo.IsEnabled = enabled;
        LineField.IsEnabled = enabled;
        ShadowCheck.IsEnabled = enabled;
        ShadowField.IsEnabled = enabled;
        OutlineField.IsEnabled = enabled;
        OutlineColorBox.IsEnabled = enabled;
        FitWidthCheck.IsEnabled = enabled;
        EmphasisFontCombo.IsEnabled = enabled;
    }

    /// <summary>A QR code, a picture and a shape have no letter, size or marks of their own.</summary>
    private void EnableLetterControls(bool enabled)
    {
        FontCombo.IsEnabled = enabled;
        SizeField.IsEnabled = enabled;
        BoldToggle.IsEnabled = enabled;
        ItalicToggle.IsEnabled = enabled;
        ColorBox.IsEnabled = enabled;
        MarksPanel.IsEnabled = enabled;
    }

    // ── Escritura de cambios de formato ──────────────────────────

    /// <param name="font">The typeface just chosen in the list, when that is what changed.</param>
    /// <param name="emphasis">The same for «Letra para destacar».</param>
    private void StyleChanged(string? font = null, string? emphasis = null)
    {
        if (_loading || Selected < 0)
            return;

        var alignH = HRight.IsChecked == true ? HAlign.Right
            : HLeft.IsChecked == true ? HAlign.Left : HAlign.Center;
        var alignV = VTop.IsChecked == true ? VAlign.Top
            : VBottom.IsChecked == true ? VAlign.Bottom : VAlign.Center;

        _vm.ApplyStyle(Selected, new SongStyleForm(
            font ?? FontCombo.Text ?? string.Empty,
            SizeField.Value,
            BoldToggle.IsChecked == true,
            ItalicToggle.IsChecked == true,
            ColorBox.Text ?? string.Empty,
            alignH,
            alignV,
            UnderlineToggle.IsChecked == true,
            StrikeToggle.IsChecked == true,
            ShadowCheck.IsChecked == true,
            ShadowField.Value,
            OutlineField.Value,
            OutlineColorBox.Text ?? string.Empty,
            CaseCombo.SelectedIndex,
            LineField.Value,
            FitWidthCheck.IsChecked == true,
            emphasis ?? EmphasisFontCombo.Text ?? string.Empty));

        RefreshSelected();
    }

    private void RefreshSelected()
    {
        if (Selected < 0)
            return;

        Preview.Slide = _vm.BuildSlide(Selected);
        _thumbs[Selected].Slide = _vm.BuildSlide(Selected);
        UpdateColorSwatch();
        UpdateBoxInfo();
        DrawGhosts();
    }

    private void UpdateColorSwatch()
    {
        ColorSwatch.Background = BrushFromHex(ColorBox.Text);
        OutlineSwatch.Background = BrushFromHex(OutlineColorBox.Text);
    }

    private static IBrush BrushFromHex(string? hex) =>
        Color.TryParse((hex ?? string.Empty).Trim(), out var color) ? new SolidColorBrush(color) : Brushes.White;

    private void PickColor_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm.PickColor(ColorBox.Text ?? string.Empty) is { } picked)
            ColorBox.Text = picked; // the panel takes it
    }

    private void PickOutlineColor_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm.PickColor(OutlineColorBox.Text ?? string.Empty) is { } picked)
            OutlineColorBox.Text = picked;
    }

    // ── Diapositiva nueva ────────────────────────────────────────

    /// <summary>
    /// «➕ Nueva diapositiva»: an empty slide after the chosen one, ready to
    /// write on. A sermon chooses its arrangement first (WPF's menu, the same
    /// rows in the same order).
    /// </summary>
    private void NewSlide_Click(object? sender, RoutedEventArgs e)
    {
        if (_editing)
            CommitEdit();

        if (_vm.IsSermon)
        {
            MainWindow.OpenRows(NewSlideButton, SermonFormatRows());
            return;
        }

        ShowNewSlide(_vm.InsertSlideAfter(Selected), write: true);
    }

    /// <summary>The rows of the menu of «➕ Nueva diapositiva» in a sermon.</summary>
    internal IReadOnlyList<MenuRow> SermonFormatRows() =>
        [.. SongDesignerViewModel.SermonFormats.Select(f => new MenuRow(MenuRowKind.Item, f.Name, Click: () =>
        {
            // «Versículos de la Biblia…» asks for the passage; with no Bible
            // installed it is a slide to write the verse by hand.
            if (f.Format == SermonFormat.Verse && _vm.HasBible)
            {
                AskForPassage();
                return;
            }

            if (f.Format == SermonFormat.QrAnnouncement)
            {
                if (AskQr() is { } asked)
                    ShowNewSlide(_vm.InsertQrAnnouncement(Selected, asked), write: false);
                return;
            }

            var (at, write) = _vm.InsertSermonSlide(Selected, f.Format);
            ShowNewSlide(at, write);
        }))];

    private void ShowNewSlide(int at, bool write)
    {
        _thumbs.Insert(at, new SongDesignerThumb(_vm.SlideLabel(at), _vm.BuildSlide(at)));
        SlidesList.SelectedIndex = at;
        ListVerses();
        SlidesList.ScrollIntoView(at);

        // An empty slide goes straight into writing, as a double click on the box would.
        if (write)
            Dispatcher.UIThread.Post(EnterEdit, DispatcherPriority.Input);
    }

    // ── El diseño o el tema (WPF's SongDesignerWindow.Look.cs) ───

    private void SetUpLook()
    {
        SermonLookPanel.IsVisible = true;
        RetouchButtonText.Text = _vm.RetouchText;
        Avalonia.Automation.AutomationProperties.SetName(RetouchButton, _vm.RetouchText);
        ToolTip.SetTip(RetouchButton, _vm.RetouchHelp);
        ToolTip.SetTip(LookButton, _vm.LookHelp);
        UpdateLookButton();

        // From the right click on the list: the theme editor opens over the editor, on the slides.
        if (_vm.StartsRetouching)
            Opened += (_, _) => Dispatcher.UIThread.Post(EditTheme, DispatcherPriority.Background);
    }

    /// <summary>«🎨 Diseño: Vino…», with the name of the look on now.</summary>
    private void UpdateLookButton() => LookButtonText.Text = _vm.LookButtonText;

    private void Look_Click(object? sender, RoutedEventArgs e)
    {
        if (_editing)
            CommitEdit();
        var retouch = _vm.ChooseLook(Selected);
        RedrawAll();
        if (retouch)
            EditTheme();
    }

    private void Retouch_Click(object? sender, RoutedEventArgs e) => EditTheme();

    private void EditTheme()
    {
        if (_editing)
            CommitEdit();
        _vm.EditTheme();
        ApplyShape(_vm.SongShape); // the editor that opened has the same bar
        RedrawAll();
    }

    /// <summary>Every slide drawn again, and the one chosen with its box and its panel.</summary>
    private void RedrawAll()
    {
        for (var i = 0; i < _thumbs.Count; i++)
            _thumbs[i].Slide = _vm.BuildSlide(i);
        UpdateLookButton();

        if (Selected < 0)
            return;
        var over = _vm.SelectSlide(Selected);
        RebuildBoxPicker();
        LoadControls(over);
        RefreshSelected();
    }

    // ── Viñetas ──────────────────────────────────────────────────

    /// <summary>While writing, the lines of the selection; otherwise the whole box.</summary>
    private void Bullets_Click(object? sender, RoutedEventArgs e) => ToggleMarks(numbered: false);

    private void Numbers_Click(object? sender, RoutedEventArgs e) => ToggleMarks(numbered: true);

    private void ToggleMarks(bool numbered)
    {
        if (Selected < 0)
            return;

        var wasWriting = _editing;
        if (!wasWriting)
            EnterEdit(); // selects everything
        if (!_editing)
            return; // the words of a verse are not written here

        // The caret counts «\r\n» as two: measured on the text without «\r».
        var raw = InlineEditor.Text ?? string.Empty;
        var start = Math.Clamp(Math.Min(InlineEditor.SelectionStart, InlineEditor.SelectionEnd), 0, raw.Length);
        var end = Math.Clamp(Math.Max(InlineEditor.SelectionStart, InlineEditor.SelectionEnd), 0, raw.Length);
        var from = raw[..start].Replace("\r", "").Length;
        var length = raw[start..end].Replace("\r", "").Length;
        var (text, caret, changed) = SongDesignerViewModel.ToggleMarks(raw, from, length, numbered);
        InlineEditor.Text = text;
        var at = wasWriting ? caret + changed : text.Length;
        InlineEditor.SelectionStart = at;
        InlineEditor.SelectionEnd = at;
    }

    // ── Edición del texto sobre la propia diapositiva ────────────

    private void EnterEdit()
    {
        if (Selected < 0 || !_vm.CanWrite(Selected))
            return;

        // A QR code is not written on the slide: its link is asked in a window.
        if (_vm.QrContent(Selected) is not null)
        {
            // Later, so the double click that asked for it is over first.
            Dispatcher.UIThread.Post(ChangeQr, DispatcherPriority.Input);
            return;
        }

        _editing = true;
        _editingIndex = Selected;

        var edit = _vm.BeginEdit(Selected);
        InlineEditor.Text = edit.Text;
        InlineEditor.FontFamily = AvaloniaFontCatalog.Current.Resolve(edit.FontFamily);
        InlineEditor.FontSize = Math.Max(8, edit.FontSize * Scale);
        InlineEditor.FontWeight = edit.Bold ? FontWeight.SemiBold : FontWeight.Normal;
        InlineEditor.FontStyle = edit.Italic ? FontStyle.Italic : FontStyle.Normal;
        InlineEditor.Foreground = BrushFromHex(edit.Color);
        InlineEditor.TextAlignment = edit.AlignH switch
        {
            HAlign.Left => TextAlignment.Left,
            HAlign.Right => TextAlignment.Right,
            _ => TextAlignment.Center,
        };
        InlineEditor.VerticalContentAlignment = edit.AlignV switch
        {
            VAlign.Top => VerticalAlignment.Top,
            VAlign.Bottom => VerticalAlignment.Bottom,
            _ => VerticalAlignment.Center,
        };

        Preview.Slide = edit.PreviewMeanwhile;
        InlineEditor.IsVisible = true;
        InlineEditor.Focus();
        InlineEditor.SelectAll();
    }

    /// <summary>The window of «Anuncio con QR…» and the one of another link (the tests answer them).</summary>
    internal Func<QrAnnouncementAnswer?> AskQr { get; set; } = QrAnnouncementWindow.Ask;

    internal Func<string, string?> AskQrContent { get; set; } = QrAnnouncementWindow.AskCode;

    private void ChangeQr()
    {
        if (Selected < 0 || _vm.QrContent(Selected) is not { } current || AskQrContent(current) is not { } content)
            return;

        _vm.ChangeQr(Selected, content);
        RefreshSelected();
    }

    /// <summary>
    /// The focus went to the right click menu of the box: that is still
    /// writing, as in WPF. The box has it back when the menu closes.
    /// </summary>
    private void LeaveEditor()
    {
        if (InlineEditor.ContextFlyout is not { IsOpen: true } menu)
        {
            CommitEdit();
            return;
        }

        menu.Closed += BackToEditor;

        void BackToEditor(object? sender, EventArgs e)
        {
            menu.Closed -= BackToEditor;
            if (_editing)
                InlineEditor.Focus();
        }
    }

    private void CommitEdit()
    {
        if (!_editing)
            return;

        _editing = false;
        var index = _editingIndex;
        _editingIndex = -1;
        InlineEditor.IsVisible = false;

        if (_vm.CommitEdit(index, InlineEditor.Text ?? string.Empty))
        {
            _thumbs[index].Slide = _vm.BuildSlide(index);

            // A verse's list shows its words: written again.
            if (_vm.SelectedBox < 0 && _vm.OverrideOf(index)?.Verses is not null)
                Dispatcher.UIThread.Post(() => ListVerses());
        }

        RefreshSelected();
    }

    private void InlineEditor_KeyDown(object? sender, KeyEventArgs e)
    {
        // Enter on a line with a mark starts the next one; on an empty mark it ends the list (as WPF).
        if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None
            && InlineEditor.SelectionStart == InlineEditor.SelectionEnd
            && Bullets.Enter(InlineEditor.Text ?? string.Empty, InlineEditor.CaretIndex) is var (text, caret))
        {
            e.Handled = true;
            InlineEditor.Text = text;
            InlineEditor.CaretIndex = caret;
            return;
        }

        if (e.Key != Key.Escape)
            return;

        // Esc ends the writing, not the window.
        e.Handled = true;
        BoxBorder.Focus(); // the editor loses the focus and its words are kept
    }

    // ── Cuadros de texto extra ───────────────────────────────────

    private void AddTextBox_Click(object? sender, RoutedEventArgs e)
    {
        if (Selected < 0)
            return;

        if (_editing)
            CommitEdit();

        _vm.AddTextBox(Selected);
        ShowBoxes();
    }

    private void RemoveTextBox_Click(object? sender, RoutedEventArgs e)
    {
        if (Selected < 0 || _vm.SelectedBox < 0)
            return;

        if (_editing)
            CommitEdit();

        if (_vm.RemoveTextBox(Selected))
            ShowBoxes();
    }

    private void BringForward_Click(object? sender, RoutedEventArgs e) => MoveBoxOrder(+1);

    private void SendBack_Click(object? sender, RoutedEventArgs e) => MoveBoxOrder(-1);

    private void MoveBoxOrder(int direction)
    {
        if (Selected < 0 || _vm.SelectedBox < 0)
            return;

        if (_editing)
            CommitEdit();

        if (_vm.MoveBoxOrder(Selected, direction))
            ShowBoxes();
    }

    /// <summary>The boxes of the slide changed: the picker, the panel and the canvas show them again.</summary>
    private void ShowBoxes()
    {
        RebuildBoxPicker();
        LoadControls(_vm.OverrideOf(Selected)!);
        RefreshSelected();
    }

    /// <summary>Fills the picker with the song's words plus one entry per extra box and per picture or shape.</summary>
    private void RebuildBoxPicker()
    {
        var previous = _loading;
        _loading = true;

        BoxPicker.Items.Clear();
        foreach (var name in _vm.BoxNames(Selected))
            BoxPicker.Items.Add(name);

        BoxPicker.SelectedIndex = Math.Clamp(_vm.SelectedBox + 1, 0, BoxPicker.Items.Count - 1);
        UpdateBoxButtons();

        _loading = previous;
    }

    private void UpdateBoxButtons()
    {
        var over = _vm.OverrideOf(Selected);
        var (remove, bringForward, sendBack) =
            _vm.BoxButtons(over?.TextBoxes.Count ?? 0, over?.FreeElements.Count ?? 0);
        RemoveBoxButton.IsEnabled = remove;
        BringForwardButton.IsEnabled = bringForward;
        SendBackButton.IsEnabled = sendBack;
    }

    private void BoxPickerChanged()
    {
        if (_loading || Selected < 0 || BoxPicker.SelectedIndex < 0)
            return;

        if (_editing)
            CommitEdit();

        // A typeface typed but not confirmed yet belongs to the box being left.
        CommitPendingFont();

        _vm.SelectedBox = BoxPicker.SelectedIndex - 1;
        var over = _vm.OverrideOf(Selected)!;
        UpdateBoxButtons();
        LoadControls(over);
        RefreshSelected();
    }

    /// <summary>A typeface written in the box but not confirmed goes to the box being left, only when it differs.</summary>
    private void CommitPendingFont()
    {
        if (_loading || Selected < 0)
            return;

        if (_vm.FontDiffers(Selected, FontCombo.Text ?? string.Empty)
            || _vm.EmphasisFontDiffers(Selected, EmphasisFontCombo.Text ?? string.Empty))
            StyleChanged();
    }

    // ── Zoom ─────────────────────────────────────────────────────

    private void FitZoom()
    {
        var availW = CanvasScroll.Viewport.Width > 0 ? CanvasScroll.Viewport.Width : CanvasScroll.Bounds.Width;
        var availH = CanvasScroll.Viewport.Height > 0 ? CanvasScroll.Viewport.Height : CanvasScroll.Bounds.Height;
        if (_vm.FitZoom(availW, availH) is not { } zoom)
            return;

        _zoom = zoom;
        ApplyZoom();
    }

    private void ApplyZoom()
    {
        ZoomBox.LayoutTransform = new ScaleTransform(_zoom, _zoom);
        ZoomLabel.Text = SongDesignerViewModel.ZoomText(_zoom);
    }

    private void ZoomFit_Click(object? sender, RoutedEventArgs e)
    {
        _fitMode = true;
        FitZoom();
    }

    private void ZoomIn_Click(object? sender, RoutedEventArgs e)
    {
        _fitMode = false;
        _zoom = SongDesignerViewModel.ZoomIn(_zoom);
        ApplyZoom();
    }

    private void ZoomOut_Click(object? sender, RoutedEventArgs e)
    {
        _fitMode = false;
        _zoom = SongDesignerViewModel.ZoomOut(_zoom);
        ApplyZoom();
    }

    // ── Caja: colocar, arrastrar, redimensionar ──────────────────

    private void PlaceBox(SlideOverride over)
    {
        Show(_vm.PreviewBox(over));
        UpdateBoxInfo();
        DrawGhosts();
    }

    /// <summary>The box where the canvas has it now.</summary>
    private ThemePreviewBox CurrentBox() => new(
        Canvas.GetLeft(BoxBorder), Canvas.GetTop(BoxBorder), BoxBorder.Width, BoxBorder.Height) { Canvas = _vm.Canvas };

    private void Show(ThemePreviewBox box)
    {
        Canvas.SetLeft(BoxBorder, box.X);
        Canvas.SetTop(BoxBorder, box.Y);
        BoxBorder.Width = Math.Max(0, box.Width);
        BoxBorder.Height = Math.Max(0, box.Height);
    }

    /// <summary>Dotted outlines and a small name for every box that is not the chosen one.</summary>
    private void DrawGhosts()
    {
        GhostLayer.Children.Clear();
        foreach (var ghost in _vm.Ghosts(Selected))
        {
            var place = _vm.OnCanvas(ghost.X, ghost.Y, ghost.Width, ghost.Height);
            var outline = new Rectangle
            {
                Width = place.Width,
                Height = place.Height,
                Stroke = new SolidColorBrush(Color.FromArgb(0x66, 0xFF, 0xFF, 0xFF)),
                StrokeThickness = 1,
                StrokeDashArray = new AvaloniaList<double> { 4, 3 },
            };
            Canvas.SetLeft(outline, place.X);
            Canvas.SetTop(outline, place.Y);
            GhostLayer.Children.Add(outline);

            var tag = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x99, 0x00, 0x00, 0x00)),
                Padding = new Thickness(3, 0, 3, 0),
                Child = new TextBlock
                {
                    Text = ghost.Label,
                    FontSize = 9,
                    Foreground = new SolidColorBrush(Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF)),
                },
            };
            Canvas.SetLeft(tag, place.X);
            Canvas.SetTop(tag, place.Y);
            GhostLayer.Children.Add(tag);
        }
    }

    /// <summary>The box was moved or stretched on the canvas: its place is handed to the view model.</summary>
    private void CommitBox()
    {
        if (Selected < 0)
            return;

        _vm.CommitBox(Selected, CurrentBox());
        RefreshSelected();
    }

    /// <summary>Makes the box under the pointer the one being edited; true when it changed.</summary>
    private bool SelectBoxAt(Point p)
    {
        if (_vm.BoxAt(Selected, p.X, p.Y) is not { } index || index == _vm.SelectedBox)
            return false;

        // Writing on one box and clicking another ends the writing.
        if (_editing)
            CommitEdit();
        CommitPendingFont();

        SelectBox(index);
        return true;
    }

    /// <summary>Makes <paramref name="index"/> (-1 the words, 0 and up the extra boxes, then the pictures and shapes) the one being edited.</summary>
    private void SelectBox(int index)
    {
        _vm.SelectedBox = index;
        ShowBoxes();
    }

    private void Overlay_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // Only the empty canvas lands here; the chosen box handles its own clicks.
        if (!ReferenceEquals(e.Source, Overlay) || !e.GetCurrentPoint(Overlay).Properties.IsLeftButtonPressed)
            return;

        if (_editing)
            CommitEdit();

        if (SelectBoxAt(e.GetPosition(Overlay)) && e.ClickCount == 2)
            EnterEdit();

        e.Handled = true;
    }

    private static bool OnHandle(PointerEventArgs e) =>
        (e.Source as Visual)?.FindAncestorOfType<Thumb>(includeSelf: true) is not null;

    private void Box_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // While writing, the text box handles the mouse.
        if (_editing || !e.GetCurrentPoint(BoxBorder).Properties.IsLeftButtonPressed)
            return;

        // The chosen box may sit over a smaller one: the clicked box is the one to move.
        var onHandle = OnHandle(e);
        if (!onHandle)
            SelectBoxAt(e.GetPosition(Overlay));

        // Double click writes directly on the slide.
        if (e.ClickCount == 2)
        {
            EnterEdit();
            e.Handled = true;
            return;
        }

        if (onHandle)
            return;

        BoxBorder.Focus(); // the arrows move it from here on
        _dragging = true;
        _dragSlide = Selected;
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
        Show(CurrentBox().MovedTo(p.X - _dragOffset.X, p.Y - _dragOffset.Y));
        UpdateBoxInfo();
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
        if (_dragSlide != Selected)
        {
            // The view model still has the box of that slide as the chosen one.
            if (_dragSlide >= 0 && _dragSlide < _thumbs.Count)
            {
                _vm.CommitBox(_dragSlide, CurrentBox());
                _thumbs[_dragSlide].Slide = _vm.BuildSlide(_dragSlide);
            }

            return;
        }

        CommitBox();
    }

    private void Handle_DragDelta(object? sender, VectorEventArgs e)
    {
        if (sender is not Control { Tag: string handle })
            return;

        // Another slide or box was chosen with the handle still held: it is not that one's.
        if (_pulling is { } pulling && pulling != (Selected, _vm.SelectedBox))
            return;

        Show(_vm.ResizeChosen(Selected, CurrentBox(), handle, e.Vector.X, e.Vector.Y));
        UpdateBoxInfo();
        CommitBox();
    }

    private void Box_KeyDown(object? sender, KeyEventArgs e)
    {
        if (_editing)
            return;

        // Tab walks through the boxes of the slide (the words first), Shift+Tab backwards.
        if (e.Key == Key.Tab && Selected >= 0)
        {
            var next = _vm.NextBox(Selected, e.KeyModifiers.HasFlag(KeyModifiers.Shift));

            EndDrag();
            CommitPendingFont();
            SelectBox(next);
            BoxBorder.Focus();
            e.Handled = true;
            return;
        }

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
        Show(CurrentBox().Nudged(right, down, fine: e.KeyModifiers.HasFlag(CommandKey.Modifiers)));
        UpdateBoxInfo();
        CommitBox();
        e.Handled = true;
    }

    /// <summary>Mirrors the box the canvas shows into the numeric fields.</summary>
    private void UpdateBoxInfo()
    {
        var (x, y, w, h, percent) = SongDesignerViewModel.BoxInfo(CurrentBox());

        _syncingBox = true;
        // A thin logo or a line is smaller than any box of text.
        var element = _vm.ChosenElement(Selected) is not null;
        BoxWField.Minimum = element ? SlideElement.SmallestTyped : 100;
        BoxHField.Minimum = element ? SlideElement.SmallestTyped : 60;
        BoxPercentField.Minimum = element ? 1 : 10;
        BoxXField.SetSilently(x);
        BoxYField.SetSilently(y);
        BoxWField.SetSilently(w);
        BoxHField.SetSilently(h);
        BoxPercentField.SetSilently(percent);
        _syncingBox = false;
    }

    // ── Tamaño porcentual y alineación de la caja ────────────────

    private void SizePercentChanged()
    {
        if (_loading || _syncingBox || Selected < 0)
            return;

        Show(_vm.PercentChosen(Selected, CurrentBox(), BoxPercentField.Value));
        CommitBox();
    }

    /// <summary>Typing an exact X / Y / width / height moves the box on the canvas.</summary>
    private void BoxFieldChanged()
    {
        if (_loading || _syncingBox || Selected < 0)
            return;

        Show(_vm.TypedChosen(Selected, CurrentBox(),
            BoxXField.Value, BoxYField.Value, BoxWField.Value, BoxHField.Value));
        CommitBox();
    }

    private void AlignBox_Click(object? sender, RoutedEventArgs e)
    {
        if (Selected < 0 || sender is not Control control)
            return;

        Show(SongDesignerViewModel.AlignBox(control.Tag as string, CurrentBox()));
        CommitBox();
    }

    // ── Acciones ─────────────────────────────────────────────────

    private void ApplyToAll_Click(object? sender, RoutedEventArgs e)
    {
        if (Selected < 0)
            return;

        if (_editing)
            CommitEdit();

        _vm.ApplyToAll(Selected);
        for (var i = 0; i < _thumbs.Count; i++)
            _thumbs[i].Slide = _vm.BuildSlide(i);
        RefreshSelected();
        ListVerses();
    }

    /// <summary>
    /// Puts the slide back under the theme's control, dropping its own design;
    /// a sermon's slide, back to its format and the sermon's design.
    /// </summary>
    private void ResetSlide_Click(object? sender, RoutedEventArgs e)
    {
        if (Selected < 0)
            return;

        if (_editing)
            CommitEdit();

        var over = _vm.ResetSlide(Selected);
        RebuildBoxPicker();
        LoadControls(over);
        RefreshSelected();
    }

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        if (_editing)
            CommitEdit();

        _vm.Save();
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();
}
