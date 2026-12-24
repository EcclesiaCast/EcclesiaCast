using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EcclesiaCast.App.Controls;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Rendering;

namespace EcclesiaCast.App.Views;

/// <summary>
/// The sermon design editor (asked for on 10/12/2026, tanda I): «✏ Retocar»
/// used to open the song theme editor, which knows nothing of titles, points
/// and verses. Here the three kinds of slide are retouched one by one, each
/// drawn big with the sermon's own words: for every block of words (the
/// title; the title and the points; the verse and its reference) its letter,
/// size, colour, side and place, a card behind it and an accent stroke; and
/// for the whole sermon its background (a colour, a gradient or none). What is
/// left is the sermon's design, put on all its slides of each kind without
/// touching what is written.
/// </summary>
public partial class SermonDesignWindow : Window
{
    private static readonly IReadOnlyList<string> FontNames =
        Fonts.SystemFontFamilies.Select(f => f.Source).OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>The blocks of words of each kind of slide, in the order of the tabs.</summary>
    private static readonly (string Title, (SermonPartKind Kind, string Name)[] Parts)[] Kinds =
    [
        ("Diapositiva de título", [(SermonPartKind.Title, "El título")]),
        ("Diapositiva de puntos", [(SermonPartKind.Heading, "El título"), (SermonPartKind.Body, "Los puntos")]),
        ("Diapositiva de versículo", [(SermonPartKind.Verse, "El versículo"), (SermonPartKind.Reference, "La cita")]),
    ];

    private readonly SermonDesignRequest _request;
    private readonly SermonDesign _start;
    private SermonDesign _design;
    private int _kind;
    private SermonPartKind _part = SermonPartKind.Title;
    private bool _loading;

    /// <summary>The shape being designed in (tanda U); the parts are always kept over 1920×1080.</summary>
    private SlideCanvas _canvas;
    private readonly OutputCanvas _shape = new();

    public SermonDesignWindow(SermonDesignRequest request, SlideCanvas canvas, Action<bool> keepShape)
    {
        InitializeComponent();
        BigView.CanvasSource = _shape;
        ShapeBar.Chosen += onScreenShape =>
        {
            keepShape(onScreenShape);
            ApplyShape(DesignShapes.CanvasFor(onScreenShape));
            DrawBoxes();
        };
        ApplyShape(canvas);
        _request = request;
        _start = request.Design.Complete();
        _design = _start;
        Title = request.Title;
        FontCombo.ItemsSource = FontNames;
        ResetButton.Content = $"↺ Volver a «{request.Design.Name}»";
        ResetButton.ToolTip = "Deshace lo que cambiaste en esta ventana";

        BigBackdrop.Source = request.Backdrop as ImageSource;
        BigView.IsOverMedia = request.Backdrop is not null;
        foreach (var thumb in new[] { TitleThumb, PointsThumb, VerseThumb })
            thumb.Backdrop = request.Backdrop as ImageSource;

        LoadBackground();
        TitleTab.IsChecked = true;
    }

    /// <summary>The design as it was left, once saved, and whether as a design of its own.</summary>
    public SermonDesignAnswer? Answer { get; private set; }

    // ── Dibujo ───────────────────────────────────────────────────

    private void ApplyShape(SlideCanvas canvas)
    {
        _canvas = canvas;
        _shape.SetRatio(canvas.Ratio);
        BoxesCanvas.Width = canvas.Width;
        BoxesCanvas.Height = canvas.Height;
        BigBox.AspectRatio = canvas.Ratio;
        foreach (var thumb in new[] { TitleThumb, PointsThumb, VerseThumb })
        {
            thumb.CanvasShape = canvas;
            ((AspectFitBox)thumb.Parent).AspectRatio = canvas.Ratio;
        }
        ShapeBar.Show(canvas);
    }

    /// <summary>A slide of the sermon wearing the design as it is now.</summary>
    private SlideContent Dressed(int kind)
    {
        var slide = _request.Slides[Math.Clamp(kind, 0, _request.Slides.Count - 1)];
        return slide.Content with
        {
            Theme = _design.ApplyTo(_request.Theme),
            Override = SermonSlides.Restyle(slide.Content.Override, slide.Label, _design),
        };
    }

    private void Redraw()
    {
        if (_request.Slides.Count == 0)
            return;
        TitleThumb.Slide = Dressed(0);
        PointsThumb.Slide = Dressed(1);
        VerseThumb.Slide = Dressed(2);
        BigView.Slide = Dressed(_kind);
        SaveButton.IsEnabled = true;
        DrawBoxes();
    }

    /// <summary>
    /// A dashed line around each block of the slide shown big (asked for on
    /// 11/12/2026, tanda M), so it shows what the width, the height and
    /// «Arriba ↕ abajo» change; the block being retouched, brighter and with
    /// its name. It is drawn over the preview only: neither the screen nor
    /// the thumbnails have it.
    /// </summary>
    private void DrawBoxes()
    {
        BoxesCanvas.Children.Clear();
        foreach (var (kind, name) in Kinds[_kind].Parts)
        {
            var part = _design.Part(kind);
            var on = kind == _part;
            var color = on ? Color.FromRgb(0xFF, 0xC8, 0x3D) : Color.FromArgb(0xB0, 0xFF, 0xFF, 0xFF);
            var (x, y, width, height) = _canvas.Place(part.X, part.Y, part.Width, part.Height);
            var box = new System.Windows.Shapes.Rectangle
            {
                Width = Math.Max(1, width),
                Height = Math.Max(1, height),
                Stroke = new SolidColorBrush(color),
                StrokeThickness = on ? 5 : 3,
                StrokeDashArray = [4, 3],
                Fill = on ? new SolidColorBrush(Color.FromArgb(0x14, 0xFF, 0xC8, 0x3D)) : Brushes.Transparent,
            };
            Canvas.SetLeft(box, x);
            Canvas.SetTop(box, y);
            BoxesCanvas.Children.Add(box);

            // Its name on a dark tab over its top corner, so it reads on any background.
            var tab = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xCC, 0x10, 0x12, 0x18)),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(10, 2, 10, 4),
                Child = new TextBlock
                {
                    Text = name,
                    FontSize = 26,
                    FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = new SolidColorBrush(color),
                },
            };
            Canvas.SetLeft(tab, x);
            Canvas.SetTop(tab, y >= 44 ? y - 42 : y + 4);
            BoxesCanvas.Children.Add(tab);
        }
    }

    // ── Fondo ────────────────────────────────────────────────────

    private void LoadBackground()
    {
        _loading = true;
        TransparentCheck.IsChecked = _design.Transparent;
        BackgroundBox.Text = _design.Background;
        GradientCheck.IsChecked = _design.Background2 is not null;
        Background2Box.Text = _design.Background2 ?? Darker(_design.Background);
        var angle = _design.Angle;
        WaySide.IsChecked = angle is < 22.5 or > 157.5;
        WayDown.IsChecked = angle is > 67.5 and < 112.5;
        WayDiagonal.IsChecked = WaySide.IsChecked != true && WayDown.IsChecked != true;
        _loading = false;
        ShowBackground();
    }

    private void ShowBackground()
    {
        BackgroundFields.IsEnabled = TransparentCheck.IsChecked != true;
        GradientFields.IsEnabled = GradientCheck.IsChecked == true;
        BackgroundSwatch.Background = SlideDecor.Brush(BackgroundBox.Text) ?? Brushes.Transparent;
        Background2Swatch.Background = SlideDecor.Brush(Background2Box.Text) ?? Brushes.Transparent;
    }

    private void Background_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || !IsInitialized)
            return;
        ShowBackground();

        var first = SlideDecor.Brush(BackgroundBox.Text) is null ? _design.Background : BackgroundBox.Text.Trim();
        var second = GradientCheck.IsChecked == true && SlideDecor.Brush(Background2Box.Text) is not null
            ? Background2Box.Text.Trim()
            : null;
        _design = _design with
        {
            Transparent = TransparentCheck.IsChecked == true,
            Background = first,
            Background2 = second,
            Angle = WaySide.IsChecked == true ? 0 : WayDiagonal.IsChecked == true ? 45 : 90,
        };
        Redraw();
    }

    private void PickBackground_Click(object sender, RoutedEventArgs e)
    {
        if (ColorPickerHelper.Pick(BackgroundBox.Text) is { } picked && picked != ColorPickerHelper.Transparent)
            BackgroundBox.Text = picked;
    }

    private void PickBackground2_Click(object sender, RoutedEventArgs e)
    {
        if (ColorPickerHelper.Pick(Background2Box.Text) is { } picked && picked != ColorPickerHelper.Transparent)
        {
            Background2Box.Text = picked;
            GradientCheck.IsChecked = true;
        }
    }

    // ── Qué se retoca ────────────────────────────────────────────

    private void Kind_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string tag } || !int.TryParse(tag, out var kind))
            return;
        _kind = kind;
        var (title, parts) = Kinds[kind];
        KindTitle.Text = title;

        PartA.Content = parts[0].Name;
        PartB.Content = parts.Length > 1 ? parts[1].Name : null;
        PartB.Visibility = parts.Length > 1 ? Visibility.Visible : Visibility.Collapsed;
        PartChooser.Visibility = parts.Length > 1 ? Visibility.Visible : Visibility.Collapsed;
        PartA.IsChecked = false;
        PartA.IsChecked = true;
        Redraw();
    }

    private void Part_Checked(object sender, RoutedEventArgs e)
    {
        var parts = Kinds[_kind].Parts;
        _part = sender == PartB && parts.Length > 1 ? parts[1].Kind : parts[0].Kind;
        LoadPart();
        DrawBoxes();
    }

    private void LoadPart()
    {
        var part = _design.Part(_part);
        _loading = true;
        FontCombo.Text = part.Font ?? _design.Font;
        SizeField.SetSilently(part.Size);
        BoldToggle.IsChecked = part.Bold;
        ItalicToggle.IsChecked = part.Italic;
        UpperToggle.IsChecked = part.Case == TextCase.Upper;
        ColorBox.Text = part.Color;
        AlignLeft.IsChecked = part.Align == HAlign.Left;
        AlignCenter.IsChecked = part.Align == HAlign.Center;
        AlignRight.IsChecked = part.Align == HAlign.Right;
        TopSlider.Maximum = SlideTextFit.CanvasHeight - 60;
        TopSlider.Value = part.Y;
        WidthSlider.Value = part.Width;
        HeightSlider.Value = part.Height;
        FillCheck.IsChecked = part.Fill is not null;
        _fill = part.Fill ?? (SermonDesign.IsLight(_design.Background) ? "#26000000" : "#40000000");
        _bar = part.Bar ?? _design.Accent;
        BarNone.IsChecked = part.BarPlace == BarPlace.None;
        BarLeft.IsChecked = part.BarPlace == BarPlace.Left;
        BarUnder.IsChecked = part.BarPlace == BarPlace.Under;
        _loading = false;
        ShowSwatches();
    }

    private string _fill = "#40000000";
    private string _bar = "#FFFFFF";

    private void ShowSwatches()
    {
        ColorSwatch.Background = SlideDecor.Brush(ColorBox.Text) ?? Brushes.Transparent;
        FillSwatch.Background = SlideDecor.Brush(_fill) ?? Brushes.Transparent;
        BarSwatch.Background = SlideDecor.Brush(_bar) ?? Brushes.Transparent;
    }

    // ── Cambios del bloque ───────────────────────────────────────

    private void Part_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || !IsInitialized)
            return;
        ShowSwatches();

        var part = _design.Part(_part);
        var font = (FontCombo.SelectedItem as string ?? FontCombo.Text)?.Trim();
        var align = AlignRight.IsChecked == true ? HAlign.Right : AlignCenter.IsChecked == true ? HAlign.Center : HAlign.Left;
        var changed = part with
        {
            Font = string.IsNullOrWhiteSpace(font) ? part.Font : font,
            Size = Math.Clamp(SizeField.Value, 16, 260),
            Bold = BoldToggle.IsChecked == true,
            Italic = ItalicToggle.IsChecked == true,
            Case = UpperToggle.IsChecked == true ? TextCase.Upper : TextCase.None,
            Color = SlideDecor.Brush(ColorBox.Text) is null ? part.Color : ColorBox.Text.Trim(),
            Align = align,
            Fill = FillCheck.IsChecked == true ? _fill : null,
            Bar = BarNone.IsChecked == true ? null : _bar,
            BarPlace = BarLeft.IsChecked == true ? BarPlace.Left : BarUnder.IsChecked == true ? BarPlace.Under : BarPlace.None,
        };
        if (align != part.Align)
            changed = Placed(changed, changed.Width);

        _design = _design.With(_part, changed);
        Redraw();
    }

    private void Place_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading || !IsInitialized)
            return;

        var part = _design.Part(_part);
        var height = Math.Round(Math.Min(HeightSlider.Value, SlideTextFit.CanvasHeight - 20));
        var top = Math.Round(Math.Clamp(TopSlider.Value, 0, SlideTextFit.CanvasHeight - height));
        var changed = sender == WidthSlider ? Placed(part, Math.Round(WidthSlider.Value)) : part;
        _design = _design.With(_part, changed with { Y = top, Height = height });
        Redraw();
    }

    /// <summary>
    /// The block as wide as asked, against the side of its alignment (with
    /// the same margin as the designs), or in the middle when centred.
    /// </summary>
    private static SermonPart Placed(SermonPart part, double width)
    {
        width = Math.Clamp(width, 200, SlideTextFit.CanvasWidth);
        var margin = Math.Min(140, (SlideTextFit.CanvasWidth - width) / 2);
        var x = part.Align switch
        {
            HAlign.Left => margin,
            HAlign.Right => SlideTextFit.CanvasWidth - width - margin,
            _ => (SlideTextFit.CanvasWidth - width) / 2,
        };
        return part with { X = Math.Round(x), Width = width };
    }

    private void PickColor_Click(object sender, RoutedEventArgs e)
    {
        if (ColorPickerHelper.Pick(ColorBox.Text) is { } picked && picked != ColorPickerHelper.Transparent)
            ColorBox.Text = picked;
    }

    private void PickFill_Click(object sender, RoutedEventArgs e)
    {
        if (ColorPickerHelper.Pick(_fill) is not { } picked || picked == ColorPickerHelper.Transparent)
            return;

        // A colour picked solid behind the words is made see-through, so the
        // background still shows; the hex box of the picker keeps any other.
        _fill = picked.Length == 7 ? "#B3" + picked[1..] : picked;
        if (FillCheck.IsChecked == true)
            Part_Changed(sender, e);
        else
            FillCheck.IsChecked = true;
        ShowSwatches();
    }

    private void PickBar_Click(object sender, RoutedEventArgs e)
    {
        if (ColorPickerHelper.Pick(_bar) is not { } picked || picked == ColorPickerHelper.Transparent)
            return;
        _bar = picked;
        if (BarNone.IsChecked == true)
            BarUnder.IsChecked = true;
        else
            Part_Changed(sender, e);
        ShowSwatches();
    }

    // ── Botones ──────────────────────────────────────────────────

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        _design = _start;
        LoadBackground();
        LoadPart();
        Redraw();
    }

    /// <summary>«Usar sólo en este sermón»: as before, «(retocado)» and only here.</summary>
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var design = _design.Complete();
        if (design != _start && !design.Name.EndsWith("(retocado)", StringComparison.Ordinal))
        {
            design = design with
            {
                Name = $"{_request.Design.Name} (retocado)",
                Description = $"Retocado a partir de «{_request.Design.Name}»",
            };
        }

        Answer = new SermonDesignAnswer(design == _start ? _request.Design : design);
        DialogResult = true;
    }

    /// <summary>
    /// «Guardar como diseño nuevo…» (tanda M): with a name, in the gallery of
    /// every sermon. A name already used by a design of its own asks whether
    /// to replace it.
    /// </summary>
    private void SaveNew_Click(object sender, RoutedEventArgs e)
    {
        var suggested = _request.IsOwn
            ? _request.Design.Name
            : OwnSermonDesigns.UniqueName("Mi diseño", _request.OwnNames);
        var name = suggested;
        while (true)
        {
            var prompt = new TextPromptWindow("Guardar como diseño nuevo",
                "Nombre del diseño (queda en la galería para todos los sermones):", name) { Owner = this };
            if (prompt.ShowDialog() != true)
                return;
            name = string.IsNullOrWhiteSpace(prompt.Value) ? suggested : prompt.Value.Trim();

            var taken = _request.OwnNames.Any(n => string.Equals(n.Trim(), name, StringComparison.CurrentCultureIgnoreCase));
            if (!taken)
                break;
            var reply = MessageBox.Show(this,
                $"Ya tenés un diseño que se llama «{name}». ¿Lo reemplazo por este?\n\nSí: lo reemplaza.  No: elegir otro nombre.",
                "Guardar como diseño nuevo", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (reply == MessageBoxResult.Yes)
            {
                Answer = new SermonDesignAnswer(_design.Complete() with { Name = name }, name, Replace: true);
                DialogResult = true;
                return;
            }

            if (reply != MessageBoxResult.No)
                return;
        }

        Answer = new SermonDesignAnswer(_design.Complete() with { Name = name }, name);
        DialogResult = true;
    }

    /// <summary>A darker shade of a colour, to start a gradient from something that matches.</summary>
    private static string Darker(string hex)
    {
        if (SlideDecor.Brush(hex) is not SolidColorBrush { Color: var c })
            return "#000000";
        return $"#{(byte)(c.R * 0.55):X2}{(byte)(c.G * 0.55):X2}{(byte)(c.B * 0.55):X2}";
    }
}
