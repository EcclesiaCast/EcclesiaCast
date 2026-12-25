using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// What the «Elemento» section shows of what is chosen: a picture or a shape
/// (<see cref="Kind"/>), or the card, the shadow and the stroke of an extra
/// box. Percentages go from 0 to 100, as the sliders.
/// </summary>
public sealed record SlideElementPanel(
    ElementKind? Kind,
    bool IsQr,
    string Color,
    double OpacityPercent,
    double Corner,
    double Thickness,
    bool Behind,
    string? CardFill,
    bool HasShadow,
    double ShadowPercent,
    double ShadowDistance,
    double ShadowBlur,
    bool HasBorder,
    double BorderWidth,
    string BorderColor)
{
    public bool IsElement => Kind is not null;
}

/// <summary>
/// What the operator left in the «Elemento» section. A colour is null while it
/// is half typed: what the element has stays.
/// </summary>
public sealed record SlideElementForm(
    string? Color,
    double OpacityPercent,
    double Corner,
    double Thickness,
    bool Behind,
    bool HasCard,
    string? CardFill,
    bool HasShadow,
    double ShadowPercent,
    double ShadowDistance,
    double ShadowBlur,
    bool HasBorder,
    double BorderWidth,
    string? BorderColor);

/// <summary>
/// Pictures and shapes on a slide, the shadow and stroke of them and of cards
/// and codes, and the arrangements saved to use again (WPF's
/// SongDesignerWindow.Elements.cs).
/// </summary>
public sealed partial class SongDesignerViewModel
{
    /// <summary>What «🖼 Imagen…» asks for.</summary>
    public static OpenFileRequest ImageRequest => new(
        Textos.DisenoCancion_Imagen_Elegir,
        [new FileFilter(Textos.DisenoCancion_Imagen_Archivos, [.. SlideImages.Extensions.Select(e => "*" + e)])]);

    /// <summary>The shapes of «◼ Figura ▾», in order.</summary>
    public static IReadOnlyList<ElementKind> Shapes { get; } =
        [ElementKind.Rectangle, ElementKind.Rounded, ElementKind.Circle, ElementKind.Line];

    public static string KindName(ElementKind kind) => kind switch
    {
        ElementKind.Image => Textos.DisenoCancion_Figura_Imagen,
        ElementKind.Rectangle => Textos.DisenoCancion_Figura_Rectangulo,
        ElementKind.Rounded => Textos.DisenoCancion_Figura_Redondeado,
        ElementKind.Circle => Textos.DisenoCancion_Figura_Circulo,
        _ => Textos.DisenoCancion_Figura_Linea,
    };

    /// <summary>«Imagen», or «Imagen 2» for the second of its kind.</summary>
    private static string ElementName(IReadOnlyList<SlideElement> elements, int index)
    {
        var kind = elements[index].Kind;
        var number = elements.Take(index + 1).Count(e => e.Kind == kind);
        return number == 1 ? KindName(kind) : $"{KindName(kind)} {number}";
    }

    /// <summary>
    /// The place among the pictures and shapes of the slide of what is chosen;
    /// -1 when it is the words or an extra box (see <see cref="SelectedBox"/>).
    /// </summary>
    private int ElementIndex(int slide)
    {
        if (slide < 0 || slide >= _overrides.Count || _overrides[slide] is not { } over)
            return -1;

        var index = SelectedBox - over.TextBoxes.Count;
        return SelectedBox >= 0 && index >= 0 && index < over.FreeElements.Count ? index : -1;
    }

    /// <summary>The picture or shape chosen on the slide; null when it is something else.</summary>
    public SlideElement? ChosenElement(int slide) =>
        ElementIndex(slide) is >= 0 and var index ? _overrides[slide]!.FreeElements[index] : null;

    private void ReplaceElement(int slide, int index, SlideElement element)
    {
        var elements = _overrides[slide]!.FreeElements.ToList();
        elements[index] = element;
        PutElements(slide, elements);
    }

    private void PutElements(int slide, List<SlideElement> elements)
    {
        _touched.Add(slide);
        _overrides[slide] = _overrides[slide]! with { Elements = elements.Count == 0 ? null : elements };
    }

    // ── Agregar, quitar, ordenar y girar ─────────────────────────

    /// <summary>Puts a picture or a shape on the slide and chooses it, not exactly on top of one of the same kind.</summary>
    public void AddElement(int slide, SlideElement element)
    {
        var over = _overrides[slide]!;
        var elements = over.FreeElements.ToList();
        // The step of 40 starts again from the edge instead of leaving the slide.
        for (var tries = 0; tries < 200 && elements.Any(
                 o => o.Kind == element.Kind && o.X == element.X && o.Y == element.Y); tries++)
        {
            var (x, y) = (element.X + 40, element.Y + 40);
            element = element with
            {
                X = x + element.Width > 1920 ? 0 : x,
                Y = y + element.Height > 1080 ? 0 : y,
            };
        }

        elements.Add(element);
        PutElements(slide, elements);
        SelectedBox = over.TextBoxes.Count + elements.Count - 1;
    }

    private bool RemoveElement(int slide, int index)
    {
        var elements = _overrides[slide]!.FreeElements.ToList();
        elements.RemoveAt(index);
        PutElements(slide, elements);
        SelectedBox = -1;
        return true;
    }

    private bool MoveElementOrder(int slide, int index, int direction)
    {
        var elements = _overrides[slide]!.FreeElements.ToList();
        var target = index + direction;
        if (target < 0 || target >= elements.Count)
            return false;

        (elements[index], elements[target]) = (elements[target], elements[index]);
        PutElements(slide, elements);
        SelectedBox += direction;
        return true;
    }

    /// <summary>«⟳ Horizontal / vertical»: the line chosen turns around its middle. False when it is not a line.</summary>
    public bool TurnLine(int slide)
    {
        if (ChosenElement(slide) is not { Kind: ElementKind.Line } line)
            return false;

        var width = Math.Min(line.Height, 1920);
        var height = Math.Min(line.Width, 1080);
        ReplaceElement(slide, ElementIndex(slide), line with
        {
            X = Math.Clamp(line.X + (line.Width - width) / 2, 0, 1920 - width),
            Y = Math.Clamp(line.Y + (line.Height - height) / 2, 0, 1080 - height),
            Width = width,
            Height = height,
        });
        return true;
    }

    /// <summary>
    /// «⧉ Repetir en todas las diapositivas»: the chosen element on every other
    /// slide that does not have it already. How many got it.
    /// </summary>
    public int RepeatElement(int slide)
    {
        if (ChosenElement(slide) is not { } element)
            return 0;

        var added = 0;
        for (var i = 0; i < _overrides.Count; i++)
        {
            if (i == slide || _overrides[i]?.FreeElements.Contains(element) == true)
                continue;

            var over = _overrides[i];
            // A design chosen here goes to the untouched slides on saving:
            // writing on one now has to take it along.
            if (!_touched.Contains(i) && _design is not null)
                over = SermonSlides.Restyle(over, _working[i].Label, _design);

            over ??= new SlideOverride();
            _overrides[i] = over with { Elements = [.. over.FreeElements, element] };
            _touched.Add(i);
            added++;
        }

        return added;
    }

    /// <summary>The pictures the slides use now.</summary>
    public IReadOnlySet<string> PicturesInUse() =>
        _overrides.SelectMany(o => o?.FreeElements ?? []).Select(e => e.Image).OfType<string>().ToHashSet();

    // ── La sección «Elemento» ────────────────────────────────────

    /// <summary>What the section shows for what is chosen; null on the slide's own words, which have none.</summary>
    public SlideElementPanel? ElementPanel(int slide)
    {
        if (slide < 0 || slide >= _overrides.Count || _overrides[slide] is not { } over || SelectedBox < 0)
            return null;

        var element = ChosenElement(slide);
        var box = element is null && SelectedBox < over.TextBoxes.Count ? over.TextBoxes[SelectedBox] : null;
        if (element is null && box is null)
            return null;

        var shadow = element is null ? box!.Shadow : element.Shadow;
        var border = element is null ? box!.Border : element.Border;
        var shade = shadow ?? new ElementShadow();
        var stroke = border ?? new ElementBorder();
        var look = element ?? SlideElement.Fresh(ElementKind.Rectangle);
        return new SlideElementPanel(
            element?.Kind, box?.Qr == true,
            look.Color, look.Opacity * 100, look.Corner, look.Thickness, look.Behind,
            box?.Fill,
            shadow is not null, shade.Opacity * 100, shade.Distance, shade.Blur,
            border is not null, stroke.Width, stroke.Color);
    }

    /// <summary>Writes the section into what is chosen. False when nothing there takes it (the slide's own words).</summary>
    public bool ApplyElement(int slide, SlideElementForm form)
    {
        if (ElementPanel(slide) is not { } now)
            return false;

        var shadow = form.HasShadow
            ? new ElementShadow(form.ShadowPercent / 100, form.ShadowDistance, form.ShadowBlur)
            : null;
        var border = form.HasBorder ? new ElementBorder(form.BorderWidth, form.BorderColor ?? now.BorderColor) : null;

        if (ChosenElement(slide) is { } element)
        {
            ReplaceElement(slide, ElementIndex(slide), element with
            {
                Color = form.Color ?? element.Color,
                Opacity = form.OpacityPercent / 100,
                Corner = form.Corner,
                Thickness = form.Thickness,
                Behind = form.Behind,
                Shadow = shadow,
                Border = border,
            });
            return true;
        }

        _touched.Add(slide);
        _overrides[slide] = ReplaceBox(_overrides[slide]!, SelectedBox, b => b with
        {
            // The ground of a code is the code's, not a card.
            Fill = b.Qr ? b.Fill : !form.HasCard ? null : form.CardFill ?? b.Fill,
            Shadow = shadow,
            Border = border,
        });
        return true;
    }

    // ── El tamaño en el lienzo ───────────────────────────────────

    /// <summary>
    /// The chosen box pulled from one of its handles. A picture or a circle
    /// keeps its proportion, with the side opposite to the handle where it was.
    /// </summary>
    public ThemePreviewBox ResizeChosen(int slide, ThemePreviewBox box, string handle, double dx, double dy)
    {
        if (ChosenElement(slide) is not { } element)
            return box.Resized(handle, dx, dy);

        // The smallest box of text is bigger than many a logo: one already
        // smaller than that must not jump to it when a handle is touched.
        var (left, top, w, h) = BoxGeometry.Resize(handle, box.X, box.Y, box.Width, box.Height, dx, dy, CanvasW, CanvasH,
            Math.Min(SmallestPull, box.Width), Math.Min(SmallestPull, box.Height));
        var pulled = box with { X = left, Y = top, Width = w, Height = h };
        if (!element.KeepsProportion)
            return pulled;

        var (width, height) = Proportional(element, pulled.Width, pulled.Height);
        var x = handle.Contains('W') ? box.X + box.Width - width : box.X;
        var y = handle.Contains('N') ? box.Y + box.Height - height : box.Y;
        return pulled with
        {
            X = Math.Clamp(x, 0, CanvasW - width),
            Y = Math.Clamp(y, 0, CanvasH - height),
            Width = width,
            Height = height,
        };
    }

    /// <summary>«Tamaño de la caja (%)» on what is chosen: as <see cref="ResizeToPercent"/>, in its proportion when it keeps one.</summary>
    public ThemePreviewBox PercentChosen(int slide, ThemePreviewBox box, double percent)
    {
        if (ChosenElement(slide) is not { KeepsProportion: true, Width: > 0, Height: > 0 } element)
        {
            var (left, top, w, h) = ResizeToPercent(box.X, box.Y, box.Width, box.Height, percent);
            return box with { X = left, Y = top, Width = w, Height = h };
        }

        var width = CanvasW * Math.Clamp(percent / 100, 0.01, 1);
        var height = width * element.Height / element.Width;
        if (height > CanvasH)
            (width, height) = (width * CanvasH / height, CanvasH);
        return box with
        {
            X = Math.Clamp(box.X + (box.Width - width) / 2, 0, CanvasW - width),
            Y = Math.Clamp(box.Y + (box.Height - height) / 2, 0, CanvasH - height),
            Width = width,
            Height = height,
        };
    }

    /// <summary>
    /// The exact place and size typed, for what is chosen. On a picture or a
    /// shape, a side whose number was not changed keeps its decimals, and the
    /// proportion is kept where there is one.
    /// </summary>
    public ThemePreviewBox TypedChosen(int slide, ThemePreviewBox box, double x, double y, double width, double height)
    {
        var element = ChosenElement(slide);
        if (element is null)
        {
            var (left, top, w, h) = FromTypedFields(x, y, width, height);
            return box with { X = left, Y = top, Width = w, Height = h };
        }

        double Side(double typed, double now, double most) =>
            typed == Math.Max(SmallestElement, Math.Round(now / Scale)) ? now : Math.Clamp(typed * Scale, SmallestElement * Scale, most);

        var (newWidth, newHeight) = (Side(width, box.Width, CanvasW), Side(height, box.Height, CanvasH));
        if (newWidth != box.Width || newHeight != box.Height)
            (newWidth, newHeight) = Proportional(element, newWidth, newHeight);
        return box with
        {
            X = Math.Clamp(x * Scale, 0, Math.Max(0, CanvasW - newWidth)),
            Y = Math.Clamp(y * Scale, 0, Math.Max(0, CanvasH - newHeight)),
            Width = newWidth,
            Height = newHeight,
        };
    }

    /// <summary>
    /// The smallest side of a picture or a shape that can be typed, in pixels
    /// of the slide: a thin logo or a line is less than the smallest text box.
    /// </summary>
    public const double SmallestElement = 1;

    /// <summary>The smallest side a picture or a shape is pulled to with the mouse, in canvas pixels (20 on the slide).</summary>
    private const double SmallestPull = 10;

    /// <summary>A size in canvas pixels, in the element's proportion and never a hair over the canvas.</summary>
    private static (double Width, double Height) Proportional(SlideElement element, double width, double height)
    {
        var (w, h) = element.Proportional(width / Scale, height / Scale);
        return (Math.Min(w * Scale, CanvasW), Math.Min(h * Scale, CanvasH));
    }

    // ── Diseños propios de diapositiva ───────────────────────────

    /// <summary>
    /// «💾 Guardar como diseño…»: the slide's arrangement with a name. Null when
    /// there is nowhere to keep it.
    /// </summary>
    public SlideLayout? SaveLayout(int slide, string name, bool replace)
    {
        if (OwnSlideLayoutSettings.Current is not { } layouts || slide < 0 || _overrides[slide] is not { } over)
            return null;

        return layouts.Add(over, LayoutName(name), replace);
    }

    /// <summary>The longest name of a design: a longer one would make its menu wider than the screen.</summary>
    public const int LongestLayoutName = 60;

    /// <summary>The name a design is kept with: what was written, on one line and not too long, or the one offered when empty.</summary>
    public static string LayoutName(string? name)
    {
        var kept = string.Join(' ', (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (kept.Length > LongestLayoutName)
            kept = kept[..(char.IsHighSurrogate(kept[LongestLayoutName - 1]) ? LongestLayoutName - 1 : LongestLayoutName)].TrimEnd();
        return kept.Length == 0 ? Textos.DisenoCancion_Disenos_NombreInicial : kept;
    }

    /// <summary>
    /// True when putting <paramref name="layout"/> on the slide would take away
    /// pictures or shapes it has: the arrangement brings its own, or none, and
    /// the editor has no way back. The window asks first.
    /// </summary>
    public bool LayoutTakesElements(int slide, SlideLayout layout) =>
        _overrides[slide]?.FreeElements.Except(layout.Look.FreeElements).Any() == true;

    /// <summary>
    /// Puts a saved arrangement on the slide: its words stay (<see cref="OwnSlideLayouts.Apply"/>),
    /// also those of a box whose place in the arrangement is of the other sort
    /// (a code where the arrangement has words, or the other way round).
    /// </summary>
    public void ApplyLayout(int slide, SlideLayout layout)
    {
        _touched.Add(slide);
        var now = _overrides[slide];
        var put = OwnSlideLayouts.Apply(layout.Look, now);
        var own = (now?.TextBoxes ?? []).Where(b => !b.SecondVersion).ToList();
        var places = layout.Look.TextBoxes;
        var boxes = put.TextBoxes.ToList();
        bool Kept(int i) => i < own.Count && !string.IsNullOrWhiteSpace(own[i].Text) && own[i].Qr == places[i].Qr;
        var free = Enumerable.Range(0, places.Count).Where(i => !Kept(i)).ToList();
        for (var i = 0; i < own.Count && i < places.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(own[i].Text) || Kept(i))
                continue;

            // In a place of its own sort that still has the sample, or as it was.
            var at = free.FindIndex(p => places[p].Qr == own[i].Qr);
            if (at < 0)
            {
                boxes.Add(own[i]);
                continue;
            }

            boxes[free[at]] = boxes[free[at]] with { Text = own[i].Text };
            free.RemoveAt(at);
        }

        _overrides[slide] = EnsureBox(slide, put with { Boxes = boxes.Count == 0 ? null : boxes });
        SelectedBox = -1;
    }

    /// <summary>The rows of «Mis diseños ▾»: each one to put it on the slide, and all of them again under «Borrar un diseño».</summary>
    public static IReadOnlyList<MenuRow> LayoutMenu(Action<SlideLayout> apply, Action<SlideLayout> delete)
    {
        var all = OwnSlideLayoutSettings.Current?.All ?? [];
        if (all.Count == 0)
            return [new MenuRow(MenuRowKind.Item, Textos.DisenoCancion_Disenos_Ninguno, IsEnabled: false)];

        return
        [
            .. all.Select(l => new MenuRow(MenuRowKind.Item, l.Name, Click: () => apply(l), IsName: true)),
            MenuRow.Separator,
            new MenuRow(MenuRowKind.Item, Textos.DisenoCancion_Disenos_Borrar,
                Rows: [.. all.Select(l => new MenuRow(MenuRowKind.Item, l.Name, Click: () => delete(l), IsName: true))]),
        ];
    }
}
