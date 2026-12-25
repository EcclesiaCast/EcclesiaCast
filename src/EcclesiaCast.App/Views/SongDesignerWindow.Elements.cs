using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using Serilog;

namespace EcclesiaCast.App.Views;

/// <summary>
/// Pictures and shapes on a slide, the shadow and stroke of them and of cards
/// and codes, and the arrangements saved to use again.
/// </summary>
public partial class SongDesignerWindow
{
    private SlideElement? CurrentElement =>
        OnElement && Selected >= 0 && _overrides[Selected] is { } over && _selectedElement < over.FreeElements.Count
            ? over.FreeElements[_selectedElement]
            : null;

    /// <summary>The box on the canvas of a target (-1 the words, then boxes, then elements).</summary>
    private static (double X, double Y, double Width, double Height) RectOf(SlideOverride over, int target)
    {
        var boxes = over.TextBoxes.Count;
        if (target >= 0 && target < boxes)
        {
            var b = over.TextBoxes[target];
            return (b.X, b.Y, b.Width, b.Height);
        }

        if (target >= boxes && target - boxes < over.FreeElements.Count)
        {
            var e = over.FreeElements[target - boxes];
            return (e.X, e.Y, e.Width, e.Height);
        }

        return (over.BoxX ?? 0, over.BoxY ?? 0, over.BoxWidth ?? 1920, over.BoxHeight ?? 1080);
    }

    private static string KindName(ElementKind kind) => kind switch
    {
        ElementKind.Image => "Imagen",
        ElementKind.Rectangle => "Rectángulo",
        ElementKind.Rounded => "Rectángulo redondeado",
        ElementKind.Circle => "Círculo",
        _ => "Línea",
    };

    /// <summary>«Imagen», or «Imagen 2» for the second of its kind.</summary>
    private static string ElementName(IReadOnlyList<SlideElement> elements, int index)
    {
        var kind = elements[index].Kind;
        var number = elements.Take(index + 1).Count(e => e.Kind == kind);
        return number == 1 ? KindName(kind) : $"{KindName(kind)} {number}";
    }

    private static SlideOverride ReplaceElement(SlideOverride over, int index, Func<SlideElement, SlideElement> change)
    {
        var elements = over.FreeElements.ToList();
        if (index < 0 || index >= elements.Count)
            return over;

        elements[index] = change(elements[index]);
        return over with { Elements = elements };
    }

    // ── Agregar, quitar y ordenar ────────────────────────────────

    private void AddImage_Click(object sender, RoutedEventArgs e)
    {
        if (Selected < 0)
            return;

        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Elegir una imagen",
            Filter = "Imágenes (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp",
        };
        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            // Looked at where it is: one that is no use is never copied into the folder.
            if (!Controls.SlideDecor.CanRead(dialog.FileName))
            {
                NotAPicture();
                return;
            }

            // Some phones and programs write whole pictures that look cut: the operator decides.
            if (!SlideImages.IsWhole(dialog.FileName)
                && !Notice.Confirm("La imagen parece estar incompleta (una descarga o una copia que se cortó). "
                                   + "Si la agregás, fijate que se vea entera.", "Agregarla igual"))
                return;

            var name = SlideImages.Import(dialog.FileName, SlideImages.Folder, out var added);
            if (added)
                _brought.Add(name);
            if (Controls.SlideDecor.Picture(name) is not { } picture)
            {
                NotAPicture();
                return;
            }

            AddElement(SlideElement.Picture(name, picture.PixelWidth, picture.PixelHeight));
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Log.Error(ex, "No se pudo copiar la imagen {Path}", dialog.FileName);
            Notice.Show(ex.Message, "No se pudo agregar la imagen", NoticeKind.Error);
        }
    }

    private static void NotAPicture() => Notice.Show(
        "El archivo no se pudo leer como imagen, o es demasiado grande (más de 12000×12000).",
        "No se pudo agregar la imagen", NoticeKind.Error);

    /// <summary>Whether a song or a sermon of the library has a picture; asked before taking it out of the folder.</summary>
    public required Func<string, bool> PictureInUse { get; init; }

    /// <summary>The pictures this window copied into the folder, which nothing had used before.</summary>
    private readonly HashSet<string> _brought = [];

    /// <summary>
    /// A picture brought here and not kept (the window was cancelled, or it was
    /// taken off again) would travel in every backup. Never one a slide kept, a
    /// saved design or another song uses: the folder may have lost the picture
    /// of another song, and adding it here brought it back.
    /// </summary>
    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        if (_brought.Count == 0)
            return;

        var kept = (OwnSlideLayoutSettings.Current?.All ?? []).Select(l => l.Look)
            .Concat(_song.Sections.Select(s => s.GetOverride()).OfType<SlideOverride>());
        if (Saved)
            kept = kept.Concat(_overrides.OfType<SlideOverride>());
        try
        {
            SlideImages.DropUnused(_brought.Where(name => !PictureInUse(name)).ToList(),
                kept.SelectMany(o => o.FreeElements).Select(el => el.Image), SlideImages.Folder);
        }
        catch (Exception ex)
        {
            // Not known whether they are used: they stay.
            Log.Warning(ex, "No se pudo comprobar qué imágenes sobran");
        }
    }

    private void AddShape_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = (UIElement)sender };
        foreach (var kind in new[] { ElementKind.Rectangle, ElementKind.Rounded, ElementKind.Circle, ElementKind.Line })
        {
            var item = new MenuItem { Header = KindName(kind) };
            item.Click += (_, _) => AddElement(SlideElement.Fresh(kind));
            menu.Items.Add(item);
        }

        menu.IsOpen = true;
    }

    private void AddElement(SlideElement element)
    {
        if (Selected < 0)
            return;

        if (_editing)
            CommitEdit();
        CommitPendingFont();

        var over = _overrides[Selected]!;
        var elements = over.FreeElements.ToList();
        // Not exactly on top of one of the same kind.
        while (elements.Any(o => o.Kind == element.Kind && o.X == element.X && o.Y == element.Y))
            element = element with { X = element.X + 40, Y = element.Y + 40 };
        elements.Add(element);

        _touched.Add(Selected);
        _overrides[Selected] = over with { Elements = elements };
        SelectBox(over.TextBoxes.Count + elements.Count - 1);
        ElementSectionPill.IsChecked = true;
    }

    private void RemoveElement()
    {
        if (CurrentElement is null)
            return;

        var over = _overrides[Selected]!;
        var elements = over.FreeElements.ToList();
        elements.RemoveAt(_selectedElement);
        _touched.Add(Selected);
        _overrides[Selected] = over with { Elements = elements.Count == 0 ? null : elements };
        SelectBox(-1);
    }

    private void MoveElementOrder(int direction)
    {
        if (CurrentElement is null)
            return;

        var over = _overrides[Selected]!;
        var elements = over.FreeElements.ToList();
        var target = _selectedElement + direction;
        if (target < 0 || target >= elements.Count)
            return;

        (elements[_selectedElement], elements[target]) = (elements[target], elements[_selectedElement]);
        _touched.Add(Selected);
        _overrides[Selected] = over with { Elements = elements };
        SelectBox(over.TextBoxes.Count + target);
    }

    private void TurnLine_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentElement is not { Kind: ElementKind.Line } line)
            return;

        var width = Math.Min(line.Height, 1920);
        var height = Math.Min(line.Width, 1080);
        var x = Math.Clamp(line.X + (line.Width - width) / 2, 0, 1920 - width);
        var y = Math.Clamp(line.Y + (line.Height - height) / 2, 0, 1080 - height);
        _touched.Add(Selected);
        _overrides[Selected] = ReplaceElement(_overrides[Selected]!, _selectedElement,
            l => l with { X = x, Y = y, Width = width, Height = height });
        PlaceBox(_overrides[Selected]!);
        RefreshSelected();
    }

    /// <summary>Puts the chosen element on every other slide that does not have it already.</summary>
    private void RepeatElement_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentElement is not { } element)
            return;

        var added = 0;
        for (var i = 0; i < _overrides.Count; i++)
        {
            if (i == Selected || _overrides[i]?.FreeElements.Contains(element) == true)
                continue;

            var over = _overrides[i];
            // A design chosen here goes to the untouched slides on saving:
            // writing on one now has to take it along.
            if (!_touched.Contains(i) && _design is not null)
                over = SermonSlides.Restyle(over, _working[i].Label, _design);

            over ??= new SlideOverride();
            _overrides[i] = over with { Elements = [.. over.FreeElements, element] };
            _touched.Add(i);
            _thumbs[i].Slide = BuildSlide(i);
            added++;
        }

        Notice.Show(added == 0 ? "Las demás diapositivas ya lo tenían." : $"Se puso en {added} diapositivas más.",
            KindName(element.Kind));
    }

    // ── El panel «Elemento» ──────────────────────────────────────

    /// <summary>
    /// Fills the «Elemento» panel for what is chosen. True when it is a
    /// picture or a shape: there is no lettering to load then.
    /// </summary>
    private bool LoadElementPanel(SlideOverride over)
    {
        var element = CurrentElement;
        var box = !OnElement && _selectedBox >= 0 && _selectedBox < over.TextBoxes.Count
            ? over.TextBoxes[_selectedBox]
            : null;
        var any = element is not null || box is not null;

        ElementSectionPill.Visibility = any ? Visibility.Visible : Visibility.Collapsed;
        TextSectionPill.IsEnabled = element is null;
        if (!any && ElementSectionPill.IsChecked == true)
            TextSectionPill.IsChecked = true;
        if (element is not null && TextSectionPill.IsChecked == true)
            ElementSectionPill.IsChecked = true;

        static Visibility Show(bool on) => on ? Visibility.Visible : Visibility.Collapsed;
        ShapeColorPanel.Visibility = Show(element is { Kind: not ElementKind.Image });
        OpacityPanel.Visibility = Show(element is not null);
        CornerPanel.Visibility = Show(element is { Kind: ElementKind.Rounded });
        ThicknessPanel.Visibility = Show(element is { Kind: ElementKind.Line });
        LayerPanel.Visibility = Show(element is not null);
        CardPanel.Visibility = Show(box is { Qr: false });
        CardHint.Visibility = CardPanel.Visibility;

        if (!any)
            return false;

        var shadow = element?.Shadow ?? box?.Shadow;
        var border = element?.Border ?? box?.Border;
        ElementShadowCheck.IsChecked = shadow is not null;
        var values = shadow ?? new ElementShadow();
        ShadowStrengthSlider.Value = values.Opacity * 100;
        ShadowDistanceSlider.Value = values.Distance;
        ShadowBlurSlider.Value = values.Blur;
        BorderCheck.IsChecked = border is not null;
        BorderWidthSlider.Value = border?.Width ?? new ElementBorder().Width;
        BorderColorBox.Text = border?.Color ?? new ElementBorder().Color;

        if (element is not null)
        {
            ShapeColorBox.Text = element.Color;
            OpacitySlider.Value = element.Opacity * 100;
            CornerSlider.Value = element.Corner;
            ThicknessSlider.Value = element.Thickness;
            BehindCheck.IsChecked = element.Behind;
        }
        else
        {
            var fill = ColorOf(box!.Fill);
            CardCheck.IsChecked = fill is not null;
            var card = fill ?? Color.FromArgb(0xB3, 0, 0, 0);
            CardColorBox.Text = $"#{card.R:X2}{card.G:X2}{card.B:X2}";
            CardOpacitySlider.Value = card.A / 255.0 * 100;
        }

        UpdateElementSwatches();
        if (element is null)
            return false;

        EnableSongOnlyControls(false);
        EnableLetterControls(false);
        UpdateBoxButtons(over.TextBoxes.Count);
        return true;
    }

    private void Element_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || _loading || Selected < 0)
            return;

        var shadow = ElementShadowCheck.IsChecked == true
            ? new ElementShadow(ShadowStrengthSlider.Value / 100, ShadowDistanceSlider.Value, ShadowBlurSlider.Value)
            : null;
        ElementBorder? BorderOf(string current) => BorderCheck.IsChecked == true
            ? new ElementBorder(BorderWidthSlider.Value,
                ColorOf(BorderColorBox.Text) is null ? current : BorderColorBox.Text.Trim())
            : null;

        if (CurrentElement is { } element)
        {
            var changed = element with
            {
                // A colour half typed keeps the one it had.
                Color = ColorOf(ShapeColorBox.Text) is null ? element.Color : ShapeColorBox.Text.Trim(),
                Opacity = OpacitySlider.Value / 100,
                Corner = CornerSlider.Value,
                Thickness = ThicknessSlider.Value,
                Behind = BehindCheck.IsChecked == true,
                Shadow = shadow,
                Border = BorderOf(element.Border?.Color ?? "#FFFFFF"),
            };
            _overrides[Selected] = ReplaceElement(_overrides[Selected]!, _selectedElement, _ => changed);
        }
        else if (!OnElement && _selectedBox >= 0)
        {
            _overrides[Selected] = ReplaceBox(_overrides[Selected]!, _selectedBox, b => b with
            {
                Fill = b.Qr ? b.Fill
                    : CardCheck.IsChecked != true ? null
                    : ColorOf(CardColorBox.Text) is { } rgb
                        ? $"#{(byte)Math.Round(CardOpacitySlider.Value * 2.55):X2}{rgb.R:X2}{rgb.G:X2}{rgb.B:X2}"
                        : b.Fill,
                Shadow = shadow,
                Border = BorderOf(b.Border?.Color ?? "#FFFFFF"),
            });
        }
        else
        {
            return;
        }

        _touched.Add(Selected);
        UpdateElementSwatches();
        RefreshSelected();
    }

    private static Color? ColorOf(string? hex) =>
        Controls.SlideDecor.Brush(hex) is SolidColorBrush brush ? brush.Color : null;

    private void UpdateElementSwatches()
    {
        ShapeSwatch.Background = Controls.SlideDecor.Brush(ShapeColorBox.Text);
        CardSwatch.Background = Controls.SlideDecor.Brush(CardColorBox.Text);
        BorderSwatch.Background = Controls.SlideDecor.Brush(BorderColorBox.Text);
    }

    private static void PickInto(TextBox box)
    {
        if (ColorPickerHelper.Pick(box.Text.Trim()) is { } picked)
            box.Text = picked;
    }

    private void PickShapeColor_Click(object sender, RoutedEventArgs e) => PickInto(ShapeColorBox);

    private void PickCardColor_Click(object sender, RoutedEventArgs e) => PickInto(CardColorBox);

    private void PickBorderColor_Click(object sender, RoutedEventArgs e) => PickInto(BorderColorBox);

    // ── Diseños propios de diapositiva ───────────────────────────

    private void SaveLayout_Click(object sender, RoutedEventArgs e)
    {
        if (Selected < 0 || OwnSlideLayoutSettings.Current is not { } layouts)
            return;

        if (_editing)
            CommitEdit();
        CommitPendingFont();

        var prompt = new TextPromptWindow("Guardar como diseño", "Nombre del diseño:", "Mi diseño") { Owner = this };
        if (prompt.ShowDialog() != true)
            return;

        // Esc and closing the question keep nothing.
        if (layouts.Add(_overrides[Selected]!, prompt.Value,
                () => Notice.Choose($"Ya hay un diseño que se llama «{prompt.Value}».", "Reemplazarlo", "Guardar los dos"))
            is not { } saved)
            return;

        Notice.Show($"Quedó guardado como «{saved.Name}». Lo encontrás en «Mis diseños».", "Diseño guardado");
    }

    private void Layouts_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = (UIElement)sender };
        var all = OwnSlideLayoutSettings.Current?.All ?? [];
        foreach (var layout in all)
        {
            // Underscores would be read as keyboard shortcuts.
            var item = new MenuItem { Header = layout.Name.Replace("_", "__") };
            item.Click += (_, _) => ApplyLayout(layout);
            menu.Items.Add(item);
        }

        if (all.Count == 0)
        {
            menu.Items.Add(new MenuItem { Header = "Todavía no guardaste ninguno", IsEnabled = false });
        }
        else
        {
            var delete = new MenuItem { Header = "Borrar un diseño" };
            foreach (var layout in all)
            {
                var item = new MenuItem { Header = layout.Name.Replace("_", "__") };
                item.Click += (_, _) =>
                {
                    if (Notice.Confirm($"¿Borrar el diseño «{layout.Name}»? Las diapositivas que ya lo usan no cambian.", "Borrar"))
                        OwnSlideLayoutSettings.Current?.Delete(layout.Name);
                };
                delete.Items.Add(item);
            }

            menu.Items.Add(new Separator());
            menu.Items.Add(delete);
        }

        menu.IsOpen = true;
    }

    private void ApplyLayout(SlideLayout layout)
    {
        if (Selected < 0)
            return;

        if (_editing)
            CommitEdit();

        // The design brings its own pictures and shapes, and there is no undo.
        if (OwnSlideLayouts.TakesElements(layout.Look, _overrides[Selected])
            && !Notice.Confirm($"Poner «{layout.Name}» saca las imágenes y figuras que tiene esta diapositiva. No se puede deshacer.",
                "Ponerlo igual", destructive: true))
            return;

        _touched.Add(Selected);
        _overrides[Selected] = EnsureBox(Selected, OwnSlideLayouts.Apply(layout.Look, _overrides[Selected]));
        SelectBox(-1);
    }
}
