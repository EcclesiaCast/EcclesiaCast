using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Interactivity;
using Avalonia.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The sermon design editor (tanda 28n, WPF's SermonDesignWindow): the three
/// kinds of slide retouched one by one, each drawn big with the sermon's own
/// words. What it decides is in <see cref="SermonDesignEditor"/>; here only
/// the fields and the drawing. The big preview is the slide view of the
/// output, so it looks as it will on the screen.
/// </summary>
public sealed partial class SermonDesignWindow : Window
{
    private readonly SermonDesignEditor _editor;
    private readonly IColorPicker _colorPicker;
    private readonly Func<string, string?> _askName;
    private readonly Func<string, bool?> _askReplace;
    private bool _loading;

    /// <summary>The shape being designed in (tanda U); the parts are always kept over 1920×1080.</summary>
    private readonly OutputCanvas _shape = new();

    /// <summary>The window as the bench and the tests make it: without a picker and without questions.</summary>
    public SermonDesignWindow() : this(
        new SermonDesignEditor(
            new SermonDesignRequest
            {
                Title = string.Empty, Song = new(), Design = SermonDesigns.All[0], Theme = new(), Slides = [],
            }, ColorOf),
        [], new NoPicker())
    {
    }

    /// <param name="askName">Asks the name of a new design (null: cancelled); by default, the window of a short text.</param>
    /// <param name="askReplace">Asks about a name already taken: replace (true), another (false), stop (null).</param>
    /// <param name="canvas">The shape to design in; null is 16:9.</param>
    /// <param name="keepShape">Keeps with the sermon the shape chosen here.</param>
    public SermonDesignWindow(SermonDesignEditor editor, IReadOnlyList<string> fonts, IColorPicker colorPicker,
        Func<string, string?>? askName = null, Func<string, bool?>? askReplace = null,
        SlideCanvas? canvas = null, Action<bool>? keepShape = null)
    {
        InitializeComponent();
        _editor = editor;
        BigView.CanvasSource = _shape;
        ShapeBar.Chosen += onScreenShape =>
        {
            keepShape?.Invoke(onScreenShape);
            ApplyShape(DesignShapes.CanvasFor(onScreenShape));
            DrawBoxes();
        };
        ApplyShape(canvas ?? SlideCanvas.Design);
        _colorPicker = colorPicker;
        _askName = askName ?? AskName;
        _askReplace = askReplace ?? (name => Notice.Choose(SermonDesignEditor.TakenQuestion(name),
            Textos.DisenoSermon_Si, Textos.DisenoSermon_No, Textos.DisenoSermon_Cancelar, Textos.DisenoSermon_GuardarNuevo));

        if (!string.IsNullOrEmpty(editor.Request.Title))
            Title = editor.Request.Title;
        FontCombo.ItemsSource = fonts;
        ResetButton.Content = editor.ResetText;
        ToolTip.SetTip(ResetButton, Textos.DisenoSermon_VolverAAyuda);

        var backdrop = editor.Request.Backdrop as IImage;
        BigBackdrop.Source = backdrop;
        BigView.IsOverMedia = backdrop is not null;
        foreach (var thumb in new[] { TitleThumb, PointsThumb, VerseThumb })
            thumb.Backdrop = backdrop;

        // The background of the whole sermon.
        TransparentCheck.IsCheckedChanged += (_, _) => BackgroundChanged();
        GradientCheck.IsCheckedChanged += (_, _) => BackgroundChanged();
        foreach (var box in new[] { BackgroundBox, Background2Box })
            box.PropertyChanged += (_, e) =>
            {
                if (e.Property == TextBox.TextProperty)
                    BackgroundChanged();
            };
        foreach (var way in new[] { WaySide, WayDown, WayDiagonal })
            way.IsCheckedChanged += (_, _) =>
            {
                if (way.IsChecked == true)
                    BackgroundChanged();
            };

        // What is retouched.
        foreach (var tab in new[] { TitleTab, PointsTab, VerseTab })
            tab.IsCheckedChanged += (_, _) =>
            {
                if (tab.IsChecked == true)
                    KindChosen(int.Parse((string)tab.Tag!, System.Globalization.CultureInfo.InvariantCulture));
            };
        foreach (var part in new[] { PartA, PartB })
            part.IsCheckedChanged += (_, _) =>
            {
                if (part.IsChecked == true)
                    PartChosen(part == PartB ? 1 : 0);
            };

        // The block.
        FontCombo.SelectionChanged += (_, _) => PartChanged();
        FontCombo.LostFocus += (_, _) => PartChanged();
        SizeField.ValueChanged += (_, _) => PartChanged();
        foreach (var toggle in new[] { BoldToggle, ItalicToggle, UpperToggle })
            toggle.IsCheckedChanged += (_, _) => PartChanged();
        ColorBox.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
                PartChanged();
        };
        foreach (var radio in new[] { AlignLeft, AlignCenter, AlignRight, BarNone, BarLeft, BarUnder })
            radio.IsCheckedChanged += (_, _) =>
            {
                if (radio.IsChecked == true)
                    PartChanged();
            };
        FillCheck.IsCheckedChanged += (_, _) => PartChanged();
        TopSlider.ValueChanged += (_, _) => PlaceChanged(widthMoved: false);
        WidthSlider.ValueChanged += (_, _) => PlaceChanged(widthMoved: true);
        HeightSlider.ValueChanged += (_, _) => PlaceChanged(widthMoved: false);

        // Enter on a box goes to «Usar sólo en este sermón», as WPF's IsDefault.
        WpfEnter.ReachesTheDefaultButton(this, Save);

        LoadBackground();
        TitleTab.IsChecked = true;
    }

    /// <summary>The design as it was left, once saved, and whether as a design of its own.</summary>
    public SermonDesignAnswer? Answer { get; private set; }

    /// <summary>A colour as the screen reads it (null: not one).</summary>
    public static (byte R, byte G, byte B)? ColorOf(string? text) =>
        !string.IsNullOrWhiteSpace(text) && Color.TryParse(text.Trim(), out var color) ? (color.R, color.G, color.B) : null;

    /// <summary>A swatch: empty for what the design would not take (as WPF's, for what it cannot read).</summary>
    private static IBrush BrushOf(string? hex) =>
        SermonDesignEditor.ReadOnBoth(hex) && Color.TryParse(hex!.Trim(), out var color)
            ? new SolidColorBrush(color)
            : Brushes.Transparent;

    // ── Dibujo ───────────────────────────────────────────────────

    private void ApplyShape(SlideCanvas canvas)
    {
        _shape.SetRatio(canvas.Ratio);
        BoxesCanvas.Width = canvas.Width;
        BoxesCanvas.Height = canvas.Height;
        BigBox.AspectRatio = canvas.Ratio;
        foreach (var thumb in new[] { TitleThumb, PointsThumb, VerseThumb })
        {
            thumb.CanvasShape = canvas;
            ((AspectFitBox)thumb.Parent!).AspectRatio = canvas.Ratio;
        }

        ShapeBar.Show(canvas);
    }

    private void Redraw()
    {
        if (_editor.Dressed(_editor.Kind) is not { } big)
            return;
        TitleThumb.Slide = _editor.Dressed(0);
        PointsThumb.Slide = _editor.Dressed(1);
        VerseThumb.Slide = _editor.Dressed(2);
        BigView.Slide = big;
        SaveButton.IsEnabled = true;
        DrawBoxes();
    }

    /// <summary>A dashed line around each block of the slide shown big; the one retouched, brighter and with its name.</summary>
    private void DrawBoxes()
    {
        BoxesCanvas.Children.Clear();
        foreach (var outline in _editor.Outlines(_shape.Current))
        {
            var color = outline.IsRetouched ? Color.FromRgb(0xFF, 0xC8, 0x3D) : Color.FromArgb(0xB0, 0xFF, 0xFF, 0xFF);
            var box = new Rectangle
            {
                Width = outline.Width,
                Height = outline.Height,
                Stroke = new SolidColorBrush(color),
                StrokeThickness = outline.IsRetouched ? 5 : 3,
                // WPF counts the dashes in strokes; Avalonia too (StrokeDashArray is relative to the thickness).
                StrokeDashArray = [4, 3],
                Fill = outline.IsRetouched ? new SolidColorBrush(Color.FromArgb(0x14, 0xFF, 0xC8, 0x3D)) : Brushes.Transparent,
            };
            Canvas.SetLeft(box, outline.X);
            Canvas.SetTop(box, outline.Y);
            BoxesCanvas.Children.Add(box);

            // Its name on a dark tab over its top corner, so it reads on any background.
            var tab = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xCC, 0x10, 0x12, 0x18)),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(10, 2, 10, 4),
                Child = new TextBlock
                {
                    Text = outline.Name,
                    FontSize = 26,
                    FontWeight = outline.IsRetouched ? FontWeight.SemiBold : FontWeight.Normal,
                    Foreground = new SolidColorBrush(color),
                },
            };
            Canvas.SetLeft(tab, outline.X);
            Canvas.SetTop(tab, outline.Y >= 44 ? outline.Y - 42 : outline.Y + 4);
            BoxesCanvas.Children.Add(tab);
        }
    }

    // ── Fondo ────────────────────────────────────────────────────

    private void LoadBackground()
    {
        _loading = true;
        var form = _editor.Background();
        TransparentCheck.IsChecked = form.Transparent;
        BackgroundBox.Text = form.Background;
        GradientCheck.IsChecked = form.Gradient;
        Background2Box.Text = form.Background2;
        WaySide.IsChecked = form.Way == GradientWay.Side;
        WayDown.IsChecked = form.Way == GradientWay.Down;
        WayDiagonal.IsChecked = form.Way == GradientWay.Diagonal;
        _loading = false;
        ShowBackground();
    }

    private void ShowBackground()
    {
        BackgroundFields.IsEnabled = TransparentCheck.IsChecked != true;
        GradientFields.IsEnabled = GradientCheck.IsChecked == true;
        BackgroundSwatch.Background = BrushOf(BackgroundBox.Text);
        Background2Swatch.Background = BrushOf(Background2Box.Text);
    }

    private void BackgroundChanged()
    {
        if (_loading)
            return;
        ShowBackground();
        _editor.SetBackground(TransparentCheck.IsChecked == true, BackgroundBox.Text, GradientCheck.IsChecked == true,
            Background2Box.Text,
            WaySide.IsChecked == true ? GradientWay.Side : WayDiagonal.IsChecked == true ? GradientWay.Diagonal : GradientWay.Down);
        Redraw();
    }

    private void PickBackground_Click(object? sender, RoutedEventArgs e)
    {
        if (_colorPicker.Pick(BackgroundBox.Text) is { } picked && picked != _colorPicker.Transparent)
            BackgroundBox.Text = picked;
    }

    private void PickBackground2_Click(object? sender, RoutedEventArgs e)
    {
        if (_colorPicker.Pick(Background2Box.Text) is { } picked && picked != _colorPicker.Transparent)
        {
            Background2Box.Text = picked;
            GradientCheck.IsChecked = true;
        }
    }

    // ── Qué se retoca ────────────────────────────────────────────

    private void KindChosen(int kind)
    {
        _editor.ChooseKind(kind);
        var (title, parts) = SermonDesignEditor.Kinds[_editor.Kind];
        KindTitle.Text = title;

        PartA.Content = parts[0].Name;
        PartB.Content = parts.Count > 1 ? parts[1].Name : null;
        PartB.IsVisible = parts.Count > 1;
        PartChooser.IsVisible = parts.Count > 1;
        PartA.IsChecked = false;
        PartA.IsChecked = true;
        Redraw();
    }

    private void PartChosen(int index)
    {
        _editor.ChoosePart(index);
        LoadPart();
        DrawBoxes();
    }

    private void LoadPart()
    {
        _loading = true;
        var form = _editor.LoadPart();
        FontCombo.SelectedItem = null;
        FontCombo.Text = form.Font;
        SizeField.SetSilently(form.Size);
        BoldToggle.IsChecked = form.Bold;
        ItalicToggle.IsChecked = form.Italic;
        UpperToggle.IsChecked = form.Upper;
        ColorBox.Text = form.Color;
        AlignLeft.IsChecked = form.Align == HAlign.Left;
        AlignCenter.IsChecked = form.Align == HAlign.Center;
        AlignRight.IsChecked = form.Align == HAlign.Right;
        TopSlider.Maximum = form.TopMaximum;
        TopSlider.Value = form.Top;
        WidthSlider.Value = form.Width;
        HeightSlider.Value = form.Height;
        FillCheck.IsChecked = form.Filled;
        BarNone.IsChecked = form.BarPlace == BarPlace.None;
        BarLeft.IsChecked = form.BarPlace == BarPlace.Left;
        BarUnder.IsChecked = form.BarPlace == BarPlace.Under;
        _loading = false;
        ShowSwatches();
    }

    private void ShowSwatches()
    {
        ColorSwatch.Background = BrushOf(ColorBox.Text);
        FillSwatch.Background = BrushOf(_editor.Fill);
        BarSwatch.Background = BrushOf(_editor.Bar);
    }

    // ── Cambios del bloque ───────────────────────────────────────

    private void PartChanged()
    {
        if (_loading)
            return;
        ShowSwatches();

        var align = AlignRight.IsChecked == true ? HAlign.Right : AlignCenter.IsChecked == true ? HAlign.Center : HAlign.Left;
        _editor.SetPart(new SermonPartChange(
            FontCombo.SelectedItem as string ?? FontCombo.Text,
            SizeField.Value,
            BoldToggle.IsChecked == true,
            ItalicToggle.IsChecked == true,
            UpperToggle.IsChecked == true,
            ColorBox.Text,
            align,
            FillCheck.IsChecked == true,
            BarLeft.IsChecked == true ? BarPlace.Left : BarUnder.IsChecked == true ? BarPlace.Under : BarPlace.None));
        Redraw();
    }

    private void PlaceChanged(bool widthMoved)
    {
        if (_loading)
            return;
        _editor.Place(TopSlider.Value, WidthSlider.Value, HeightSlider.Value, widthMoved);
        Redraw();
    }

    private void PickColor_Click(object? sender, RoutedEventArgs e)
    {
        if (_colorPicker.Pick(ColorBox.Text) is { } picked && picked != _colorPicker.Transparent)
            ColorBox.Text = picked;
    }

    private void PickFill_Click(object? sender, RoutedEventArgs e)
    {
        if (_colorPicker.Pick(_editor.Fill) is not { } picked || picked == _colorPicker.Transparent)
            return;

        _editor.PickedFill(picked);
        if (FillCheck.IsChecked == true)
            PartChanged();
        else
            FillCheck.IsChecked = true;
        ShowSwatches();
    }

    private void PickBar_Click(object? sender, RoutedEventArgs e)
    {
        if (_colorPicker.Pick(_editor.Bar) is not { } picked || picked == _colorPicker.Transparent)
            return;

        _editor.PickedBar(picked);
        if (BarNone.IsChecked == true)
            BarUnder.IsChecked = true;
        else
            PartChanged();
        ShowSwatches();
    }

    // ── Botones ──────────────────────────────────────────────────

    private void Reset_Click(object? sender, RoutedEventArgs e)
    {
        _editor.Reset();
        LoadBackground();
        LoadPart();
        Redraw();
    }

    private void Save_Click(object? sender, RoutedEventArgs e) => Save();

    /// <summary>«Usar sólo en este sermón».</summary>
    private void Save()
    {
        Answer = _editor.OnlyHere();
        Close();
    }

    /// <summary>«Guardar como diseño nuevo…»: with a name, in the gallery of every sermon.</summary>
    private void SaveNew_Click(object? sender, RoutedEventArgs e)
    {
        if (_editor.SaveAsNew(_askName, _askReplace) is not { } answer)
            return;
        Answer = answer;
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();

    private static string? AskName(string start)
    {
        var prompt = new TextPromptWindow(Textos.DisenoSermon_GuardarNuevo, Textos.DisenoSermon_NombreDelDiseno, start);
        Modal.Run(prompt);
        return prompt.Accepted ? prompt.Value ?? string.Empty : null;
    }

    /// <summary>No picker: what the bench uses.</summary>
    private sealed class NoPicker : IColorPicker
    {
        public string Transparent => "Transparent";

        public string? Pick(string? currentHex, bool allowTransparent = false) => null;
    }
}
