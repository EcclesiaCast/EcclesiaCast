using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.Views;

/// <summary>
/// ProPresenter-style editor for a whole song: the slide list on the left, a
/// draggable/resizable text box over the canvas in the center (16:9, or the
/// shape of the screen; the boxes are always kept over 1920×1080), and
/// a format panel on the right. Each slide keeps its own overrides; anything
/// left untouched follows the song's theme.
/// </summary>
public partial class SongDesignerWindow : Window
{
    private const double Scale = 0.5;

    /// <summary>The shape being designed in (tanda U), and the same one for every preview here.</summary>
    private SlideCanvas _canvas;
    private readonly OutputCanvas _shape = new();
    private readonly Action<bool> _keepShape;

    private double CanvasW => _canvas.Width * Scale;
    private double CanvasH => _canvas.Height * Scale;

    /// <summary>From the 1920×1080 the boxes are kept in to the pixels of the canvas here.</summary>
    private double Sx => _canvas.ScaleX * Scale;
    private double Sy => _canvas.ScaleY * Scale;

    /// <summary>A thumbnail row bound to the slide list.</summary>
    public sealed partial class Thumb(string label, SlideContent slide) : ObservableObject
    {
        public string Label { get; } = label;

        [ObservableProperty]
        private SlideContent _slide = slide;
    }

    private readonly Song _song;
    private SlideTheme _theme;
    private readonly SermonLook? _look;

    /// <summary>The design chosen here: on «Guardar» the extra boxes of the slides not touched take its colours too.</summary>
    private SermonDesign? _design;
    private readonly List<SlideOverride?> _overrides;
    private readonly List<string> _texts;
    private readonly System.Collections.ObjectModel.ObservableCollection<Thumb> _thumbs = [];

    /// <summary>
    /// The slides as they will be saved, in order: the song's own ones plus
    /// any new one added here. The song is only touched on «Guardar», so
    /// «Cancelar» leaves it exactly as it was.
    /// </summary>
    private readonly List<SongSection> _working;

    /// <summary>
    /// Slides the operator actually changed in this session. Only these get
    /// their format written out in full; the rest keep whatever they had.
    ///
    /// Selecting a slide is not editing it — opening the designer gives every
    /// slide a box so it can be dragged, and treating that as an edit would
    /// freeze the whole song against its theme.
    /// </summary>
    private readonly HashSet<int> _touched = [];

    /// <summary>
    /// What the box on the canvas is editing: -1 is the song's own words,
    /// 0 and up are the extra boxes of the selected slide. One box with a
    /// changing target, rather than a canvas full of boxes, keeps dragging,
    /// the handles and the arrow keys working exactly as they did.
    /// </summary>
    private int _selectedBox = -1;

    /// <summary>The picture or shape being edited, or -1; with one, <see cref="_selectedBox"/> is -1.</summary>
    private int _selectedElement = -1;

    private bool OnElement => _selectedElement >= 0;

    private bool _loading;
    private bool _dragging;
    private Point _dragOffset;
    private double _zoom = 1;
    private bool _fitMode = true;
    private bool _editing;
    private int _editingIndex = -1;

    public SongDesignerWindow(Song song, SlideTheme theme, int selectIndex, SlideCanvas canvas,
        Action<bool> keepShape, SermonLook? look = null)
    {
        InitializeComponent();
        _keepShape = keepShape;
        Preview.CanvasSource = _shape;
        ShapeBar.Chosen += ChooseShape;
        ApplyShape(canvas);
        _song = song;
        _theme = theme;
        _look = look;
        if (look is not null)
        {
            look.HasQrSlide = () => _working!.Any(s => SermonSlides.FormatOf(s.Label) == SermonFormat.QrAnnouncement);
        }
        _overrides = song.Sections.Select(s => s.GetOverride()).ToList();
        _texts = song.Sections.Select(s => s.Text).ToList();
        _working = song.Sections.ToList();
        Title = song.IsSermon ? $"Diseño del sermón «{song.Title}»" : $"Diseño de la canción «{song.Title}»";
        if (song.IsSermon)
        {
            MarksPanel.Visibility = Visibility.Visible;
            ApplyToAllButton.Content = "Aplicar formato a las de este tipo";
            ApplyToAllButton.ToolTip = "Copia el formato (cuadros, letra, colores y lugares) de esta diapositiva a las demás del mismo tipo: "
                                       + "un título a los títulos, un versículo a los versículos. Lo escrito no se toca";
            ResetSlideButton.ToolTip = "Esta diapositiva vuelve a su formato (título, puntos, versículo…) "
                                       + "y al diseño del sermón; lo que escribiste queda";
        }

        if (_look is not null)
            SetUpLook();

        FontCombo.ItemsSource = Fonts.SystemFontFamilies.Select(f => f.Source).OrderBy(n => n).ToList();
        EmphasisFontCombo.ItemsSource = FontCombo.ItemsSource;

        for (var i = 0; i < song.Sections.Count; i++)
            _thumbs.Add(new Thumb(song.Sections[i].Label, BuildSlide(i)));
        SlidesList.ItemsSource = _thumbs;
        SetUpSlideList();
        SetUpVerses();

        SlidesList.SelectedIndex = Math.Clamp(selectIndex, 0, Math.Max(0, _thumbs.Count - 1));
    }

    public bool Saved { get; private set; }

    private int Selected => SlidesList.SelectedIndex;

    // ── Forma del lienzo ─────────────────────────────────────────

    /// <summary>Lays the canvas, the slide list and the previews out in <paramref name="canvas"/>.</summary>
    private void ApplyShape(SlideCanvas canvas)
    {
        _canvas = canvas;
        _shape.SetRatio(canvas.Ratio);
        CanvasRoot.Width = CanvasW;
        CanvasRoot.Height = CanvasH;

        var thumb = DesignShapes.Fit(canvas, 150, 150);
        Resources["ThumbWidth"] = thumb.Width;
        Resources["ThumbHeight"] = thumb.Height;
        ShapeBar.Show(canvas);

        if (Selected >= 0 && _overrides[Selected] is { } over)
            PlaceBox(over);
        if (_fitMode)
            FitZoom();
    }

    private void ChooseShape(bool onScreenShape)
    {
        if (_editing)
            CommitEdit();
        _keepShape(onScreenShape);
        ApplyShape(DesignShapes.CanvasFor(onScreenShape));
    }

    private void Thumbnail_Loaded(object sender, RoutedEventArgs e) =>
        ((Controls.SlideView)sender).CanvasSource = _shape;

    // ── Construcción de contenido ────────────────────────────────

    private SlideContent BuildSlide(int index)
    {
        // Caption omitted in the editor so the box uses the full canvas; a
        // verse in the Bible's look keeps its reference, which is its caption.
        var (main, second) = SermonVerses.Shown(_texts[index], _overrides[index]);
        return SlideContent.FromMarked(main, CaptionAt(index), second, ThemeAt(index), _overrides[index]);
    }

    /// <summary>
    /// The theme a slide is drawn with: the sermon's, or the Bible's for a
    /// verse in the Bible's look (as the Bible tab projects it).
    /// </summary>
    private SlideTheme ThemeAt(int index) =>
        index >= 0 && index < _overrides.Count
        && _overrides[index]?.Verses is { Look: VerseLook.Bible } && _look?.BibleTheme is { } bible
            ? bible
            : _theme;

    /// <summary>The theme of the slide being edited.</summary>
    private SlideTheme ThemeHere => ThemeAt(Selected);

    private string? CaptionAt(int index) =>
        index >= 0 && index < _overrides.Count
            ? SermonVerses.CaptionOf(_overrides[index], ThemeAt(index).ShowVersionName)
            : null;

    /// <summary>The slide's box made explicit for editing: its own, or the theme's margin area.</summary>
    private SlideOverride EnsureBox(int index, SlideOverride? over)
    {
        if (over?.HasBox == true)
            return over;

        var theme = ThemeAt(index);
        // The Bible theme may set its own text box instead of margins: a verse in its look takes it.
        var (x, y, w, h) = !ReferenceEquals(theme, _theme)
                           && theme is { BoxX: { } bx, BoxY: { } by, BoxWidth: { } bw, BoxHeight: { } bh }
            ? (bx, by, bw, bh)
            : (theme.MarginHorizontal, theme.MarginVertical,
               1920 - 2 * theme.MarginHorizontal, 1080 - 2 * theme.MarginVertical);
        return (over ?? new SlideOverride()) with { BoxX = x, BoxY = y, BoxWidth = w, BoxHeight = h };
    }

    // ── Selección de diapositiva ─────────────────────────────────

    private void SlidesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_editing)
            CommitEdit();

        if (Selected < 0)
            return;

        // Changing slide always goes back to the words: the extra boxes of
        // the slide you just left mean nothing on this one.
        _selectedBox = -1;
        _selectedElement = -1;
        _overrides[Selected] = EnsureBox(Selected, _overrides[Selected]);
        RebuildBoxPicker();
        LoadControls(_overrides[Selected]!);
        RefreshSelected();
        ShowVersesTabFor(Selected);
    }

    private void LoadControls(SlideOverride over)
    {
        _loading = true;

        if (LoadElementPanel(over))
        {
            PlaceBox(over);
            _loading = false;
            return;
        }

        // Editing one of the extra boxes: the panel shows that box's own few
        // settings instead of the song's.
        if (_selectedBox >= 0 && _selectedBox < over.TextBoxes.Count)
        {
            var extra = over.TextBoxes[_selectedBox];
            FontCombo.Text = extra.FontFamily ?? ThemeHere.FontFamily;
            SizeField.SetSilently(extra.FontSize);
            BoldToggle.IsChecked = extra.Bold;
            ItalicToggle.IsChecked = extra.Italic;
            ColorBox.Text = extra.Color;
            HLeft.IsChecked = extra.AlignH == HAlign.Left;
            HCenter.IsChecked = extra.AlignH == HAlign.Center;
            HRight.IsChecked = extra.AlignH == HAlign.Right;
            VTop.IsChecked = extra.AlignV == VAlign.Top;
            VCenter.IsChecked = extra.AlignV == VAlign.Center;
            VBottom.IsChecked = extra.AlignV == VAlign.Bottom;

            PlaceBox(over);
            UpdateColorSwatch();
            EnableSongOnlyControls(false);
            EnableLetterControls(!extra.Qr);
            _loading = false;
            return;
        }

        EnableSongOnlyControls(true);
        EnableLetterControls(true);

        FontCombo.Text = over.FontFamily ?? ThemeHere.FontFamily;
        EmphasisFontCombo.Text = over.EmphasisFontFamily ?? ThemeHere.EmphasisFontFamily ?? string.Empty;
        SizeField.SetSilently(over.FontSize ?? ThemeHere.MaxFontSize);
        BoldToggle.IsChecked = over.Bold ?? ThemeHere.Bold;
        ItalicToggle.IsChecked = over.Italic ?? ThemeHere.Italic;
        UnderlineToggle.IsChecked = over.Underline ?? false;
        StrikeToggle.IsChecked = over.Strikethrough ?? false;
        ShadowCheck.IsChecked = over.Shadow ?? ThemeHere.Shadow;
        ShadowField.SetSilently((over.ShadowOpacity ?? ThemeHere.ShadowOpacity) * 100);
        OutlineField.SetSilently(over.OutlineWidth ?? ThemeHere.OutlineWidth);
        OutlineColorBox.Text = over.OutlineColor ?? ThemeHere.OutlineColor;
        ColorBox.Text = over.TextColor ?? ThemeHere.TextColor;
        CaseCombo.SelectedIndex = (int)(over.Case ?? ThemeHere.TextCase);
        LineField.SetSilently(over.LineSpacing is > 0 ? over.LineSpacing.Value : 1);
        FitWidthCheck.IsChecked = over.FitToWidth ?? ThemeHere.FitToWidth;

        var alignH = over.AlignH ?? ThemeHere.AlignH;
        HLeft.IsChecked = alignH == HAlign.Left;
        HCenter.IsChecked = alignH == HAlign.Center;
        HRight.IsChecked = alignH == HAlign.Right;

        var alignV = over.AlignV ?? ThemeHere.AlignV;
        VTop.IsChecked = alignV == VAlign.Top;
        VCenter.IsChecked = alignV == VAlign.Center;
        VBottom.IsChecked = alignV == VAlign.Bottom;

        PlaceBox(over);
        _loading = false;
    }

    /// <summary>
    /// Greys out the settings that belong to the song's words alone. An extra
    /// box carries its own typeface, size, colour and alignment and nothing
    /// else, and a control that looks available but changes nothing is worse
    /// than one that is plainly off.
    /// </summary>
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

    /// <summary>A QR code has no letter, size or colour of its own: only its place.</summary>
    private void EnableLetterControls(bool enabled)
    {
        FontCombo.IsEnabled = enabled;
        SizeField.IsEnabled = enabled;
        BoldToggle.IsEnabled = enabled;
        ItalicToggle.IsEnabled = enabled;
        ColorBox.IsEnabled = enabled;
    }

    // ── Escritura de cambios de formato ──────────────────────────

    private void Style_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || Selected < 0 || OnElement)
            return;

        _touched.Add(Selected);

        var alignH = HRight.IsChecked == true ? HAlign.Right
            : HLeft.IsChecked == true ? HAlign.Left : HAlign.Center;
        var alignV = VTop.IsChecked == true ? VAlign.Top
            : VBottom.IsChecked == true ? VAlign.Bottom : VAlign.Center;

        // An extra box carries only the handful of settings that make sense on
        // its own; the rest of the panel belongs to the song's words.
        if (_selectedBox >= 0)
        {
            _overrides[Selected] = ReplaceBox(_overrides[Selected]!, _selectedBox, b => b with
            {
                FontFamily = string.IsNullOrWhiteSpace(FontCombo.Text) ? null : FontCombo.Text.Trim(),
                FontSize = Math.Round(SizeField.Value),
                Bold = BoldToggle.IsChecked == true,
                Italic = ItalicToggle.IsChecked == true,
                Color = ColorBox.Text.Trim(),
                AlignH = alignH,
                AlignV = alignV,
            });
            RefreshSelected();
            return;
        }

        // The second letter is kept only when it is not the theme's: empty
        // goes back to the theme. A pick from the list is read from the list,
        // which the box's text does not follow yet when the choice arrives.
        var emphasis = (ReferenceEquals(sender, EmphasisFontCombo) && EmphasisFontCombo.SelectedItem is string picked
            ? picked
            : EmphasisFontCombo.Text ?? string.Empty).Trim();
        var box = _overrides[Selected]!;
        _overrides[Selected] = box with
        {
            EmphasisFontFamily = emphasis.Length == 0
                                 || string.Equals(emphasis, ThemeHere.EmphasisFontFamily, StringComparison.OrdinalIgnoreCase)
                ? null
                : emphasis,
            FontFamily = string.IsNullOrWhiteSpace(FontCombo.Text) ? ThemeHere.FontFamily : FontCombo.Text.Trim(),
            FontSize = Math.Round(SizeField.Value),
            Bold = BoldToggle.IsChecked == true,
            Italic = ItalicToggle.IsChecked == true,
            Underline = UnderlineToggle.IsChecked == true,
            Strikethrough = StrikeToggle.IsChecked == true,
            Shadow = ShadowCheck.IsChecked == true,
            ShadowOpacity = ShadowField.Value / 100,
            OutlineWidth = OutlineField.Value,
            OutlineColor = OutlineColorBox.Text.Trim(),
            TextColor = ColorBox.Text.Trim(),
            AlignH = alignH,
            AlignV = alignV,
            Case = (TextCase)Math.Clamp(CaseCombo.SelectedIndex, 0, 4),
            LineSpacing = LineField.Value,
            FitToWidth = FitWidthCheck.IsChecked == true,
        };

        RefreshSelected();
    }

    private void RefreshSelected()
    {
        if (Selected < 0)
            return;
        Preview.Slide = BuildSlide(Selected);
        _thumbs[Selected].Slide = BuildSlide(Selected);
        UpdateColorSwatch();
        UpdateBoxInfo();
        DrawGhosts();
    }

    private void UpdateColorSwatch()
    {
        ColorSwatch.Background = BrushFromHex(ColorBox.Text.Trim());
        OutlineSwatch.Background = BrushFromHex(OutlineColorBox.Text.Trim());
    }

    // ── Diapositiva nueva ────────────────────────────────────────

    /// <summary>
    /// «➕ Nueva diapositiva» (GitHub #32): an empty slide after the selected
    /// one, ready to write on. It looks like the theme until it is formatted;
    /// left empty, it is not saved.
    /// </summary>
    private void NewSlide_Click(object sender, RoutedEventArgs e)
    {
        if (_editing)
            CommitEdit();

        // A sermon chooses its arrangement first.
        if (_song.IsSermon)
        {
            var menu = new ContextMenu { PlacementTarget = (UIElement)sender, Placement = PlacementMode.Top };
            foreach (var (format, name) in SermonSlides.Formats)
            {
                var item = new MenuItem { Header = name };

                // «Versículos de la Biblia…» asks for the passage; with no
                // Bible installed it is a slide to write the verse by hand.
                if (format == SermonFormat.Verse && _look?.HasBible == true)
                {
                    item.Click += (_, _) => AskForPassage();
                    menu.Items.Add(item);
                    continue;
                }

                if (format == SermonFormat.QrAnnouncement)
                {
                    item.Click += (_, _) =>
                    {
                        if (QrAnnouncementWindow.Ask() is { } asked)
                        {
                            InsertSlide(SermonSlides.QrAnnouncement(asked.Title, asked.Text, asked.Content,
                                _theme.TextColor, SermonDesign.Of(_theme)), write: false);
                        }
                    };
                    menu.Items.Add(item);
                    continue;
                }

                item.Click += (_, _) => InsertSlide(
                    SermonSlides.Create(format, _theme.TextColor, design: SermonDesign.Of(_theme)),
                    write: format == SermonFormat.Blank);
                menu.Items.Add(item);
            }

            menu.IsOpen = true;
            return;
        }

        InsertSlide(new SongSection { Label = "Nueva" }, write: true);
    }

    private void InsertSlide(SongSection section, bool write)
    {
        var at = Selected < 0 ? _working.Count : Selected + 1;
        _working.Insert(at, section);
        _texts.Insert(at, section.Text);
        _overrides.Insert(at, section.GetOverride());

        // Slides after it move one place: so do their «edited» marks.
        var shifted = _touched.Select(i => i >= at ? i + 1 : i).ToList();
        _touched.Clear();
        _touched.UnionWith(shifted);

        _thumbs.Insert(at, new Thumb(section.Label, BuildSlide(at)));
        SlidesList.SelectedIndex = at;
        ListVerses();
        SlidesList.ScrollIntoView(SlidesList.SelectedItem);

        // An empty slide goes straight into writing, as a double click on the box would.
        if (write)
            Dispatcher.BeginInvoke(EnterEdit, System.Windows.Threading.DispatcherPriority.Input);
    }

    // ── Viñetas ──────────────────────────────────────────────────

    /// <summary>While writing, the lines of the selection; otherwise the whole box.</summary>
    private void Bullets_Click(object sender, RoutedEventArgs e) => ToggleMarks(numbered: false);

    private void Numbers_Click(object sender, RoutedEventArgs e) => ToggleMarks(numbered: true);

    private void ToggleMarks(bool numbered)
    {
        if (Selected < 0)
            return;

        var wasWriting = _editing;
        if (!wasWriting)
            EnterEdit(); // selects everything
        if (!_editing)
            return; // the words of a verse are not written here

        // SelectionStart counts «\r\n» as two: measured on the text without «\r».
        var raw = InlineEditor.Text;
        var from = raw[..InlineEditor.SelectionStart].Replace("\r", "").Length;
        var length = InlineEditor.SelectedText.Replace("\r", "").Length;
        var (text, start, changed) = Bullets.Toggle(raw.Replace("\r", ""), from, length, numbered);
        InlineEditor.Text = text;
        InlineEditor.Select(wasWriting ? start + changed : text.Length, 0);
    }

    // ── Edición del texto sobre la propia diapositiva ────────────

    private void EnterEdit()
    {
        if (Selected < 0 || OnElement)
            return;

        var over = _overrides[Selected]!;

        // The words of a verse are the Bible's: only its reference and its format change.
        if (_selectedBox < 0 && over.Verses is not null)
            return;

        // A QR code is not written on the slide: its link is asked in a window.
        if (_selectedBox >= 0 && _selectedBox < over.TextBoxes.Count && over.TextBoxes[_selectedBox].Qr)
        {
            // Later, so the double click that asked for it is over first.
            Dispatcher.BeginInvoke(ChangeQr, System.Windows.Threading.DispatcherPriority.Input);
            return;
        }

        _editing = true;
        _editingIndex = Selected;

        // An extra box edits its own words, on the spot, with its own look.
        if (_selectedBox >= 0 && _selectedBox < over.TextBoxes.Count)
        {
            var extra = over.TextBoxes[_selectedBox];
            InlineEditor.Text = extra.Text;
            InlineEditor.FontFamily = new FontFamily(extra.FontFamily ?? ThemeHere.FontFamily);
            InlineEditor.FontSize = Math.Max(8, extra.FontSize * Scale);
            InlineEditor.FontWeight = extra.Bold ? FontWeights.SemiBold : FontWeights.Normal;
            InlineEditor.FontStyle = extra.Italic ? FontStyles.Italic : FontStyles.Normal;
            InlineEditor.Foreground = BrushFromHex(extra.Color);
            InlineEditor.TextAlignment = extra.AlignH switch
            {
                HAlign.Left => TextAlignment.Left,
                HAlign.Right => TextAlignment.Right,
                _ => TextAlignment.Center,
            };
            InlineEditor.VerticalContentAlignment = extra.AlignV switch
            {
                VAlign.Top => VerticalAlignment.Top,
                VAlign.Bottom => VerticalAlignment.Bottom,
                _ => VerticalAlignment.Center,
            };

            // The box being edited is blanked on the preview behind, so the
            // editable copy is the only one showing.
            var (main, second) = SermonVerses.Shown(_texts[Selected], over);
            Preview.Slide = SlideContent.FromMarked(main, CaptionAt(Selected), second, ThemeHere,
                ReplaceBox(over, _selectedBox, b => b with { Text = string.Empty }));
            InlineEditor.Visibility = Visibility.Visible;
            InlineEditor.Focus();
            InlineEditor.SelectAll();
            return;
        }

        InlineEditor.Text = _texts[Selected];
        InlineEditor.FontFamily = new FontFamily(over.FontFamily ?? ThemeHere.FontFamily);
        InlineEditor.FontSize = Math.Max(8, (over.FontSize ?? ThemeHere.MaxFontSize) * Scale);
        InlineEditor.FontWeight = (over.Bold ?? ThemeHere.Bold) ? FontWeights.SemiBold : FontWeights.Normal;
        InlineEditor.FontStyle = (over.Italic ?? ThemeHere.Italic) ? FontStyles.Italic : FontStyles.Normal;
        InlineEditor.Foreground = BrushFromHex(over.TextColor ?? ThemeHere.TextColor);
        InlineEditor.TextAlignment = (over.AlignH ?? ThemeHere.AlignH) switch
        {
            HAlign.Left => TextAlignment.Left,
            HAlign.Right => TextAlignment.Right,
            _ => TextAlignment.Center,
        };
        InlineEditor.VerticalContentAlignment = (over.AlignV ?? ThemeHere.AlignV) switch
        {
            VAlign.Top => VerticalAlignment.Top,
            VAlign.Bottom => VerticalAlignment.Bottom,
            _ => VerticalAlignment.Center,
        };

        // Hide the rendered text behind so only the editable copy shows.
        Preview.Slide = new SlideContent(string.Empty, CaptionAt(Selected), null, ThemeHere, over);
        InlineEditor.Visibility = Visibility.Visible;
        InlineEditor.Focus();
        InlineEditor.SelectAll();
    }

    private void ChangeQr()
    {
        if (Selected < 0 || _overrides[Selected] is not { } over
            || _selectedBox < 0 || _selectedBox >= over.TextBoxes.Count || !over.TextBoxes[_selectedBox].Qr
            || QrAnnouncementWindow.AskCode(over.TextBoxes[_selectedBox].Text) is not { } content)
        {
            return;
        }

        _touched.Add(Selected);
        _overrides[Selected] = ReplaceBox(over, _selectedBox, b => b with { Text = content });
        RefreshSelected();
    }

    private void CommitEdit()
    {
        if (!_editing)
            return;

        _editing = false;
        var index = _editingIndex;
        _editingIndex = -1;
        InlineEditor.Visibility = Visibility.Collapsed;

        if (index >= 0 && index < _texts.Count)
        {
            if (_selectedBox >= 0)
            {
                _touched.Add(index);
                _overrides[index] = ReplaceBox(_overrides[index]!, _selectedBox,
                    b => b with { Text = InlineEditor.Text });
            }
            else
            {
                _texts[index] = InlineEditor.Text;
                if (_overrides[index]?.Verses is not null)
                    Dispatcher.BeginInvoke(() => ListVerses());
            }

            _thumbs[index].Slide = BuildSlide(index);
        }

        RefreshSelected();
    }

    // ── Cuadros de texto extra ───────────────────────────────────

    /// <summary>
    /// Adds a box to this slide and selects it, so the next drag, the panel
    /// and a double click all land on the new one.
    /// </summary>
    private void AddTextBox_Click(object sender, RoutedEventArgs e)
    {
        if (Selected < 0)
            return;

        if (_editing)
            CommitEdit();

        var over = _overrides[Selected]!;
        var boxes = over.TextBoxes.ToList();
        // Not on top of the ones already there: two boxes on the same spot
        // cannot be told apart with the mouse.
        boxes.Add(SlideTextBox.FreshAvoiding(boxes));

        _touched.Add(Selected);
        _overrides[Selected] = over with { Boxes = boxes };
        _selectedBox = boxes.Count - 1;
        _selectedElement = -1;

        RebuildBoxPicker();
        LoadControls(_overrides[Selected]!);
        RefreshSelected();
    }

    private void RemoveTextBox_Click(object sender, RoutedEventArgs e)
    {
        if (Selected >= 0 && OnElement)
        {
            RemoveElement();
            return;
        }

        if (Selected < 0 || _selectedBox < 0)
            return;

        if (_editing)
            CommitEdit();

        var over = _overrides[Selected]!;
        var boxes = over.TextBoxes.ToList();
        if (_selectedBox >= boxes.Count)
            return;

        boxes.RemoveAt(_selectedBox);
        _touched.Add(Selected);
        _overrides[Selected] = over with { Boxes = boxes };
        _selectedBox = -1;

        RebuildBoxPicker();
        LoadControls(_overrides[Selected]!);
        RefreshSelected();
    }

    /// <summary>Fills the picker with the song's words plus one entry per extra box.</summary>
    private void RebuildBoxPicker()
    {
        var previous = _loading;
        _loading = true;

        BoxPicker.Items.Clear();
        var here = Selected >= 0 ? _overrides[Selected] : null;
        BoxPicker.Items.Add(SermonVerses.VersionNameOf(here, -1) ?? (_song.IsSermon ? "Texto principal" : "Letra de la canción"));

        var count = Selected >= 0 ? _overrides[Selected]?.TextBoxes.Count ?? 0 : 0;
        for (var i = 0; i < count; i++)
            BoxPicker.Items.Add(BoxName(here, i));

        var elements = here?.FreeElements ?? [];
        for (var i = 0; i < elements.Count; i++)
            BoxPicker.Items.Add(ElementName(elements, i));

        BoxPicker.SelectedIndex = Math.Clamp(Target + 1, 0, BoxPicker.Items.Count - 1);
        UpdateBoxButtons(count);

        _loading = previous;
    }

    private static string BoxName(SlideOverride? over, int index) =>
        over is not null && index < over.TextBoxes.Count && over.TextBoxes[index].Qr
            ? "Código QR"
            : SermonVerses.VersionNameOf(over, index) ?? $"Cuadro {index + 1}";

    /// <summary>Remove and order buttons only mean something on an extra box, and the order ones need a neighbour.</summary>
    private void UpdateBoxButtons(int extraCount)
    {
        var elements = Selected >= 0 ? _overrides[Selected]?.FreeElements.Count ?? 0 : 0;
        RemoveBoxButton.IsEnabled = _selectedBox >= 0 || OnElement;
        BringForwardButton.IsEnabled = OnElement
            ? _selectedElement < elements - 1
            : _selectedBox >= 0 && _selectedBox < extraCount - 1;
        SendBackButton.IsEnabled = OnElement ? _selectedElement > 0 : _selectedBox > 0;
    }

    private void BoxPicker_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || Selected < 0)
            return;

        if (_editing)
            CommitEdit();

        // A typeface typed but not confirmed yet belongs to the box being left.
        CommitPendingFont();

        SetTarget(BoxPicker.SelectedIndex - 1);
        UpdateBoxButtons(_overrides[Selected]!.TextBoxes.Count);
        LoadControls(_overrides[Selected]!);
        RefreshSelected();
    }

    /// <summary>
    /// A typeface written in the box but not confirmed (no Enter, focus still
    /// in the combo) would be lost, or worse, land on the next box. It is
    /// applied to the box being left, and only when it really differs so that
    /// just looking at a slide never marks it as edited.
    /// </summary>
    private void CommitPendingFont()
    {
        if (_loading || Selected < 0 || OnElement || string.IsNullOrWhiteSpace(FontCombo.Text))
            return;

        var over = _overrides[Selected]!;
        var current = _selectedBox >= 0 && _selectedBox < over.TextBoxes.Count
            ? over.TextBoxes[_selectedBox].FontFamily ?? ThemeHere.FontFamily
            : over.FontFamily ?? ThemeHere.FontFamily;

        if (!string.Equals(FontCombo.Text.Trim(), current, StringComparison.OrdinalIgnoreCase))
            Style_Changed(FontCombo, new RoutedEventArgs());
    }

    /// <summary>Moves the chosen extra box one place in the drawing order: later boxes are drawn over earlier ones.</summary>
    private void MoveBoxOrder(int direction)
    {
        if (Selected >= 0 && OnElement)
        {
            MoveElementOrder(direction);
            return;
        }

        if (Selected < 0 || _selectedBox < 0)
            return;

        if (_editing)
            CommitEdit();

        var over = _overrides[Selected]!;
        var boxes = over.TextBoxes.ToList();
        var target = _selectedBox + direction;
        if (_selectedBox >= boxes.Count || target < 0 || target >= boxes.Count)
            return;

        (boxes[_selectedBox], boxes[target]) = (boxes[target], boxes[_selectedBox]);
        _touched.Add(Selected);
        _overrides[Selected] = over with { Boxes = boxes };
        _selectedBox = target;

        RebuildBoxPicker();
        LoadControls(_overrides[Selected]!);
        RefreshSelected();
    }

    private void BringForward_Click(object sender, RoutedEventArgs e) => MoveBoxOrder(+1);

    private void SendBack_Click(object sender, RoutedEventArgs e) => MoveBoxOrder(-1);

    private void InlineEditor_LostFocus(object sender, RoutedEventArgs e) => CommitEdit();

    private void InlineEditor_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            BoxBorder.Focus(); // dispara LostFocus → CommitEdit
        }
        else if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None && InlineEditor.SelectionLength == 0
                 && Bullets.Enter(InlineEditor.Text, InlineEditor.CaretIndex) is var (text, caret))
        {
            e.Handled = true;
            InlineEditor.Text = text;
            InlineEditor.CaretIndex = caret;
        }
    }

    private static Brush BrushFromHex(string? hex)
    {
        try
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
        catch
        {
            return Brushes.White;
        }
    }

    private void PickColor_Click(object sender, RoutedEventArgs e)
    {
        var picked = ColorPickerHelper.Pick(ColorBox.Text.Trim());
        if (picked is not null)
            ColorBox.Text = picked; // dispara Style_Changed
    }

    private void PickOutlineColor_Click(object sender, RoutedEventArgs e)
    {
        var picked = ColorPickerHelper.Pick(OutlineColorBox.Text.Trim());
        if (picked is not null)
            OutlineColorBox.Text = picked;
    }

    // ── Zoom ─────────────────────────────────────────────────────

    private void CanvasScroll_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_fitMode)
            FitZoom();
    }

    private void FitZoom()
    {
        var availW = CanvasScroll.ViewportWidth > 0 ? CanvasScroll.ViewportWidth : CanvasScroll.ActualWidth;
        var availH = CanvasScroll.ViewportHeight > 0 ? CanvasScroll.ViewportHeight : CanvasScroll.ActualHeight;
        if (availW <= 0 || availH <= 0)
            return;

        _zoom = Math.Max(0.1, Math.Min(availW / CanvasW, availH / CanvasH) * 0.97);
        ApplyZoom();
    }

    private void ApplyZoom()
    {
        ZoomTransform.ScaleX = _zoom;
        ZoomTransform.ScaleY = _zoom;
        ZoomLabel.Text = $"{_zoom * 100:0}%";
    }

    private void ZoomFit_Click(object sender, RoutedEventArgs e)
    {
        _fitMode = true;
        FitZoom();
    }

    private void ZoomIn_Click(object sender, RoutedEventArgs e)
    {
        _fitMode = false;
        _zoom = Math.Min(3, _zoom + 0.1);
        ApplyZoom();
    }

    private void ZoomOut_Click(object sender, RoutedEventArgs e)
    {
        _fitMode = false;
        _zoom = Math.Max(0.2, _zoom - 0.1);
        ApplyZoom();
    }

    // ── Caja: colocar, arrastrar, redimensionar ──────────────────

    private void PlaceBox(SlideOverride over)
    {
        var (x, y, w, h) = RectOf(over, Target);

        Canvas.SetLeft(BoxBorder, x * Sx);
        Canvas.SetTop(BoxBorder, y * Sy);
        BoxBorder.Width = w * Sx;
        BoxBorder.Height = h * Sy;
        UpdateBoxInfo();
        DrawGhosts();
    }

    /// <summary>
    /// Dotted outlines and a small name for every box that is not the chosen
    /// one. With several boxes on a slide the one on top used to hide where the
    /// others were; the outlines say what can be clicked and what each is called.
    /// </summary>
    private void DrawGhosts()
    {
        GhostLayer.Children.Clear();
        if (Selected < 0 || _overrides[Selected] is not { } over)
            return;

        void Ghost(int index, string label, double x, double y, double w, double h)
        {
            if (index == Target)
                return;

            var outline = new System.Windows.Shapes.Rectangle
            {
                Width = w * Sx,
                Height = h * Sy,
                Stroke = new SolidColorBrush(Color.FromArgb(0x66, 0xFF, 0xFF, 0xFF)),
                StrokeThickness = 1,
                StrokeDashArray = [4, 3],
            };
            Canvas.SetLeft(outline, x * Sx);
            Canvas.SetTop(outline, y * Sy);
            GhostLayer.Children.Add(outline);

            var tag = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x99, 0x00, 0x00, 0x00)),
                Padding = new Thickness(3, 0, 3, 0),
                Child = new TextBlock
                {
                    Text = label,
                    FontSize = 9,
                    Foreground = new SolidColorBrush(Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF)),
                },
            };
            Canvas.SetLeft(tag, x * Sx);
            Canvas.SetTop(tag, y * Sy);
            GhostLayer.Children.Add(tag);
        }

        if (over.HasBox)
            Ghost(-1, SermonVerses.VersionNameOf(over, -1) ?? (_song.IsSermon ? "Texto" : "Letra"), over.BoxX ?? 0, over.BoxY ?? 0, over.BoxWidth ?? 1920, over.BoxHeight ?? 1080);

        for (var i = 0; i < over.TextBoxes.Count; i++)
        {
            var b = over.TextBoxes[i];
            Ghost(i, BoxName(over, i), b.X, b.Y, b.Width, b.Height);
        }

        for (var i = 0; i < over.FreeElements.Count; i++)
        {
            var e = over.FreeElements[i];
            Ghost(over.TextBoxes.Count + i, ElementName(over.FreeElements, i), e.X, e.Y, e.Width, e.Height);
        }
    }

    private void CommitBox()
    {
        if (Selected < 0)
            return;

        _touched.Add(Selected);

        var x = Math.Round(Canvas.GetLeft(BoxBorder) / Sx);
        var y = Math.Round(Canvas.GetTop(BoxBorder) / Sy);
        var w = Math.Round(BoxBorder.Width / Sx);
        var h = Math.Round(BoxBorder.Height / Sy);

        var over = _overrides[Selected]!;
        if (OnElement)
        {
            // Not rounded to whole pixels in size: a picture resized little by
            // little would drift out of its proportion.
            _overrides[Selected] = ReplaceElement(over, _selectedElement, e => e with
            {
                X = x,
                Y = y,
                Width = Math.Round(BoxBorder.Width / Sx, 2),
                Height = Math.Round(BoxBorder.Height / Sy, 2),
            });
            RefreshSelected();
            return;
        }

        _overrides[Selected] = _selectedBox < 0
            ? over with { BoxX = x, BoxY = y, BoxWidth = w, BoxHeight = h }
            : ReplaceBox(over, _selectedBox, b => b with { X = x, Y = y, Width = w, Height = h });

        RefreshSelected();
    }

    /// <summary>Rewrites one extra box of an override, leaving the rest alone.</summary>
    private static SlideOverride ReplaceBox(SlideOverride over, int index, Func<SlideTextBox, SlideTextBox> change)
    {
        var boxes = over.TextBoxes.ToList();
        if (index < 0 || index >= boxes.Count)
            return over;

        boxes[index] = change(boxes[index]);
        return over with { Boxes = boxes };
    }

    /// <summary>
    /// Which box lies under a point of the canvas: -1 is the song's words, 0
    /// and up the extra boxes, null is none. The smallest wins, so a small box
    /// sitting inside the big one of the words can still be reached.
    /// </summary>
    private int? BoxAt(Point p)
    {
        if (Selected < 0 || _overrides[Selected] is not { } over)
            return null;

        int? best = null;
        var bestArea = double.MaxValue;

        void Consider(int index, double x, double y, double w, double h)
        {
            var area = w * h;
            if (p.X >= x * Sx && p.X <= (x + w) * Sx && p.Y >= y * Sy && p.Y <= (y + h) * Sy
                && area <= bestArea)
            {
                best = index;
                bestArea = area;
            }
        }

        if (over.HasBox)
            Consider(-1, over.BoxX ?? 0, over.BoxY ?? 0, over.BoxWidth ?? 1920, over.BoxHeight ?? 1080);

        // Later boxes are drawn over earlier ones, so on a tie they win.
        for (var i = 0; i < over.TextBoxes.Count; i++)
        {
            var b = over.TextBoxes[i];
            Consider(i, b.X, b.Y, b.Width, b.Height);
        }

        for (var i = 0; i < over.FreeElements.Count; i++)
        {
            var e = over.FreeElements[i];
            Consider(over.TextBoxes.Count + i, e.X, e.Y, e.Width, e.Height);
        }

        return best;
    }

    /// <summary>Makes the box under the pointer the one being edited; true when it changed.</summary>
    private bool SelectBoxAt(Point p)
    {
        if (BoxAt(p) is not { } index || index == Target)
            return false;

        // Writing on one box and clicking another used to leave the operator
        // stuck in the first: the click is what ends the edit.
        if (_editing)
            CommitEdit();
        CommitPendingFont();

        SelectBox(index);
        return true;
    }

    /// <summary>
    /// What is being edited as one number: -1 the words, 0 and up the extra
    /// boxes and, after them, the pictures and shapes.
    /// </summary>
    private int Target => OnElement && Selected >= 0
        ? (_overrides[Selected]?.TextBoxes.Count ?? 0) + _selectedElement
        : _selectedBox;

    private void SetTarget(int target)
    {
        var boxes = Selected >= 0 ? _overrides[Selected]?.TextBoxes.Count ?? 0 : 0;
        (_selectedBox, _selectedElement) = target >= boxes ? (-1, target - boxes) : (target, -1);
    }

    private void SelectBox(int index)
    {
        SetTarget(index);
        RebuildBoxPicker();
        LoadControls(_overrides[Selected]!);
        RefreshSelected();
    }

    private void Overlay_MouseDown(object sender, MouseButtonEventArgs e)
    {
        // Only the empty canvas lands here; the selected box handles its own clicks.
        if (e.OriginalSource != Overlay)
            return;

        // The canvas does not take the keyboard focus, so clicking it while
        // writing would leave the text editor open and the click unanswered.
        if (_editing)
            CommitEdit();

        if (SelectBoxAt(e.GetPosition(Overlay)) && e.ClickCount == 2)
            EnterEdit();

        e.Handled = true;
    }

    private void Box_MouseDown(object sender, MouseButtonEventArgs e)
    {
        // While editing text, let the inner TextBox handle the mouse.
        if (_editing)
            return;

        // The selected box may be sitting on top of a smaller one (the song's
        // words cover most of the slide): the clicked box is the one to move.
        if (e.OriginalSource is not System.Windows.Controls.Primitives.Thumb)
            SelectBoxAt(e.GetPosition(Overlay));

        // Double-click writes directly on the slide.
        if (e.ClickCount == 2)
        {
            EnterEdit();
            e.Handled = true;
            return;
        }

        // Don't start a drag when grabbing a resize handle.
        if (e.OriginalSource is System.Windows.Controls.Primitives.Thumb)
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
        UpdateBoxInfo();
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

        // The smallest box of text is bigger than many a logo: a picture or a
        // shape already smaller than that must not jump to it.
        var (minWidth, minHeight) = OnElement
            ? (Math.Min(10, BoxBorder.Width), Math.Min(10, BoxBorder.Height))
            : (BoxGeometry.MinWidth, BoxGeometry.MinHeight);
        var (x, y, w, h) = BoxGeometry.Resize(handle,
            Canvas.GetLeft(BoxBorder), Canvas.GetTop(BoxBorder), BoxBorder.Width, BoxBorder.Height,
            e.HorizontalChange, e.VerticalChange, CanvasW, CanvasH, minWidth, minHeight);

        if (CurrentElement is { KeepsProportion: true } element)
        {
            // The opposite side of the handle stays where it was.
            var right = Canvas.GetLeft(BoxBorder) + BoxBorder.Width;
            var bottom = Canvas.GetTop(BoxBorder) + BoxBorder.Height;
            var (pw, ph) = element.Proportional(w / Sx, h / Sy);
            (w, h) = (pw * Sx, ph * Sy);
            x = handle.Contains('W') ? right - w : Canvas.GetLeft(BoxBorder);
            y = handle.Contains('N') ? bottom - h : Canvas.GetTop(BoxBorder);
            x = Math.Clamp(x, 0, Math.Max(0, CanvasW - w));
            y = Math.Clamp(y, 0, Math.Max(0, CanvasH - h));
        }

        Canvas.SetLeft(BoxBorder, x);
        Canvas.SetTop(BoxBorder, y);
        BoxBorder.Width = w;
        BoxBorder.Height = h;
        UpdateBoxInfo();
        CommitBox();
    }

    private void Box_KeyDown(object sender, KeyEventArgs e)
    {
        if (_editing)
            return;

        // Tab walks through the boxes of the slide (the words first), Shift+Tab backwards.
        if (e.Key == Key.Tab && Selected >= 0)
        {
            var count = (_overrides[Selected]?.TextBoxes.Count ?? 0)
                        + (_overrides[Selected]?.FreeElements.Count ?? 0) + 1;
            var shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
            var position = Target + 1;
            var next = (position + (shift ? count - 1 : 1)) % count - 1;

            CommitPendingFont();
            SelectBox(next);
            BoxBorder.Focus();
            e.Handled = true;
            return;
        }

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
        UpdateBoxInfo();
        CommitBox();
        e.Handled = true;
    }

    /// <summary>Mirrors the box the canvas shows into the numeric fields.</summary>
    private void UpdateBoxInfo()
    {
        var x = Canvas.GetLeft(BoxBorder) / Sx;
        var y = Canvas.GetTop(BoxBorder) / Sy;
        var w = BoxBorder.Width / Sx;
        var h = BoxBorder.Height / Sy;

        _syncingBox = true;
        BoxWField.Minimum = OnElement ? SlideElement.SmallestTyped : 100;
        BoxHField.Minimum = OnElement ? SlideElement.SmallestTyped : 60;
        BoxXField.SetSilently(Math.Round(x));
        BoxYField.SetSilently(Math.Round(y));
        BoxWField.SetSilently(Math.Round(w));
        BoxHField.SetSilently(Math.Round(h));
        BoxPercentField.SetSilently(Math.Round(BoxBorder.Width / CanvasW * 100));
        _syncingBox = false;
    }

    /// <summary>True while the box fields are being written from the canvas.</summary>
    private bool _syncingBox;

    // ── Tamaño porcentual y alineación de la caja ────────────────

    /// <summary>
    /// Resizes the box to a percentage of the screen, keeping its current
    /// centre so stepping 80 → 81 → 82 % grows it in place instead of
    /// snapping back to the middle of the slide.
    /// </summary>
    private void SizePercent_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || _syncingBox || Selected < 0)
            return;

        var percent = Math.Clamp(BoxPercentField.Value / 100, 0.1, 1);
        var w = CanvasW * percent;
        var h = CanvasH * percent;
        if (CurrentElement is { KeepsProportion: true } element)
            h = element.HeightFor(w, Sx, Sy);
        if (h > CanvasH)
            (w, h) = (w * CanvasH / h, CanvasH);
        var centerX = Canvas.GetLeft(BoxBorder) + BoxBorder.Width / 2;
        var centerY = Canvas.GetTop(BoxBorder) + BoxBorder.Height / 2;

        Canvas.SetLeft(BoxBorder, Math.Clamp(centerX - w / 2, 0, CanvasW - w));
        Canvas.SetTop(BoxBorder, Math.Clamp(centerY - h / 2, 0, CanvasH - h));
        BoxBorder.Width = w;
        BoxBorder.Height = h;
        CommitBox();
    }

    /// <summary>Typing an exact X / Y / width / height moves the box on the canvas.</summary>
    private void BoxField_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || _syncingBox || Selected < 0)
            return;

        var w = Math.Clamp(BoxWField.Value * Sx, 20, CanvasW);
        var h = Math.Clamp(BoxHField.Value * Sy, 20, CanvasH);
        if (CurrentElement is { } element)
        {
            // Writing the X or the Y of a thin line leaves it as thin.
            w = SlideElement.TypedSide(BoxWField.Value, BoxBorder.Width, Sx, CanvasW);
            h = SlideElement.TypedSide(BoxHField.Value, BoxBorder.Height, Sy, CanvasH);
            if (element.KeepsProportion && (w != BoxBorder.Width || h != BoxBorder.Height))
            {
                var (pw, ph) = element.Proportional(w / Sx, h / Sy);
                (w, h) = (pw * Sx, ph * Sy);
            }
        }

        Canvas.SetLeft(BoxBorder, Math.Clamp(BoxXField.Value * Sx, 0, CanvasW - w));
        Canvas.SetTop(BoxBorder, Math.Clamp(BoxYField.Value * Sy, 0, CanvasH - h));
        BoxBorder.Width = w;
        BoxBorder.Height = h;
        CommitBox();
    }

    private void AlignBox_Click(object sender, RoutedEventArgs e)
    {
        if (Selected < 0 || sender is not FrameworkElement fe)
            return;

        var w = BoxBorder.Width;
        var h = BoxBorder.Height;
        double x = Canvas.GetLeft(BoxBorder), y = Canvas.GetTop(BoxBorder);

        switch (fe.Tag as string)
        {
            case "HL": x = 0; break;
            case "HC": x = (CanvasW - w) / 2; break;
            case "HR": x = CanvasW - w; break;
            case "VT": y = 0; break;
            case "VC": y = (CanvasH - h) / 2; break;
            case "VB": y = CanvasH - h; break;
            case "CC": x = (CanvasW - w) / 2; y = (CanvasH - h) / 2; break;
        }

        Canvas.SetLeft(BoxBorder, x);
        Canvas.SetTop(BoxBorder, y);
        CommitBox();
    }

    // ── Acciones ─────────────────────────────────────────────────

    private void ApplyToAll_Click(object sender, RoutedEventArgs e)
    {
        if (Selected < 0)
            return;

        var source = _overrides[Selected];

        // A sermon's format goes only to the slides of the same kind (a title
        // to the titles, a verse to the verses), keeping their words.
        if (_song.IsSermon)
        {
            if (_editing)
                CommitEdit();
            var label = _working[Selected].Label;
            for (var i = 0; i < _overrides.Count; i++)
            {
                if (i == Selected || !SlideFormats.SameKind(label, _working[i].Label))
                    continue;
                _overrides[i] = SlideFormats.CopyFormat(source, _overrides[i]);
                _touched.Add(i);
                _thumbs[i].Slide = BuildSlide(i);
            }

            RefreshSelected();
            ListVerses();
            return;
        }

        for (var i = 0; i < _overrides.Count; i++)
        {
            // The button applies format. The extra boxes are words belonging to
            // one slide — copying them everywhere would stamp "Serie: …" across
            // the whole song — so each slide keeps its own, as it does its
            // pictures and its background.
            // A slide under the theme has no format to hand out; the button
            // then means "put them all back under the theme".
            var own = _overrides[i];
            _overrides[i] = SlideFormats.KeepOwn(source is null ? null : source with { Boxes = own?.Boxes }, own);
            _touched.Add(i);
            _thumbs[i].Slide = BuildSlide(i);
        }
        RefreshSelected();
    }

    /// <summary>
    /// Puts the slide back under the theme's control, dropping its own design.
    /// A sermon's slide goes back to its format instead (title, points,
    /// verse…), keeping its words; a verse in the Bible's look, to the Bible theme.
    /// </summary>
    private void ResetSlide_Click(object sender, RoutedEventArgs e)
    {
        if (Selected < 0)
            return;

        if (_editing)
            CommitEdit();

        if (_song.IsSermon
            && SermonSlides.Restore(_working[Selected].Label, _overrides[Selected], _theme.TextColor, SermonDesign.Of(_theme))
                is { } restored)
        {
            if (restored.Verses is { Look: VerseLook.Bible })
            {
                SetSlideDesign(Selected, restored);
                _overrides[Selected] = EnsureBox(Selected, restored);
            }
            else
            {
                _overrides[Selected] = restored;
                _touched.Add(Selected);
            }
        }
        else
        {
            // On its section too: a slide that is not touched is saved as it
            // came, and a design saved before would come back.
            SetSlideDesign(Selected, SlideFormats.Reset(_overrides[Selected]));
            _overrides[Selected] = EnsureBox(Selected, _overrides[Selected]);
        }

        _selectedBox = -1;
        _selectedElement = -1;
        RebuildBoxPicker();
        LoadControls(_overrides[Selected]!);
        RefreshSelected();
    }

    private void RedrawAll()
    {
        for (var i = 0; i < _thumbs.Count; i++)
            _thumbs[i].Slide = BuildSlide(i);

        if (Selected < 0)
            return;
        _selectedBox = -1;
        _selectedElement = -1;
        _overrides[Selected] = EnsureBox(Selected, _overrides[Selected]);
        RebuildBoxPicker();
        LoadControls(_overrides[Selected]!);
        RefreshSelected();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_editing)
            CommitEdit();

        var keep = new List<SongSection>();
        for (var i = 0; i < _working.Count; i++)
        {
            var section = _working[i];
            var text = _texts[i].Trim();
            if (text.Length == 0 && section.Id == 0
                && (_overrides[i]?.TextBoxes.All(b => string.IsNullOrWhiteSpace(b.Text)) ?? true)
                && (_overrides[i]?.FreeElements.Count ?? 0) == 0)
                continue; // a new slide left empty is not kept

            // A song keeps its words when its box is left empty; a sermon's
            // slide may well end up with none.
            if (text.Length > 0 || _song.IsSermon)
                section.Text = text;

            // Slides the operator worked on keep exactly what the panel shows;
            // the rest are left alone so they keep following the theme.
            if (_touched.Contains(i))
                section.SetOverride(Clean(_overrides[i]));
            else if (_design is not null)
                section.SetOverride(SermonSlides.Restyle(section.GetOverride(), section.Label, _design));
            keep.Add(section);
        }

        for (var i = 0; i < keep.Count; i++)
            keep[i].Order = i;
        _song.Sections = keep;

        Saved = true;
        DialogResult = true;
    }

    /// <summary>
    /// Tidies an edited slide's design without second-guessing it. It used to
    /// null out every field matching the theme, which quietly threw away
    /// deliberate choices that happened to agree with it — pick the theme's own
    /// typeface in the designer and the slide was left with none, so changing
    /// the theme later moved a song that had been designed by hand.
    ///
    /// Only decorations that are off are dropped, since false and "not set"
    /// mean the same thing for them.
    /// </summary>
    private static SlideOverride? Clean(SlideOverride? over)
    {
        if (over is null)
            return null;

        var result = over with
        {
            Underline = over.Underline == true ? true : null,
            Strikethrough = over.Strikethrough == true ? true : null,
        };

        return result.IsEmpty ? null : result;
    }
}
