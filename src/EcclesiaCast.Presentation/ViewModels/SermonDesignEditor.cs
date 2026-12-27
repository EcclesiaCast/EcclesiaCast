using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Rendering;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>Which way the gradient of the sermon's background goes.</summary>
public enum GradientWay
{
    Side,
    Down,
    Diagonal,
}

/// <summary>What the background fields of the sermon design editor show.</summary>
public sealed record SermonBackgroundForm(
    bool Transparent, string Background, bool Gradient, string Background2, GradientWay Way);

/// <summary>What the fields of the block being retouched show.</summary>
public sealed record SermonPartForm(
    string Font,
    double Size,
    bool Bold,
    bool Italic,
    bool Upper,
    string Color,
    HAlign Align,
    double Top,
    double TopMaximum,
    double Width,
    double Height,
    bool Filled,
    BarPlace BarPlace);

/// <summary>What the operator left in the fields of the block (the colours of the card and the stroke are kept apart).</summary>
public sealed record SermonPartChange(
    string? Font,
    double Size,
    bool Bold,
    bool Italic,
    bool Upper,
    string? Color,
    HAlign Align,
    bool Filled,
    BarPlace BarPlace);

/// <summary>A dashed outline over the big preview: where a block of words of the slide shown big goes.</summary>
public sealed record SermonBlockOutline(string Name, double X, double Y, double Width, double Height, bool IsRetouched);

/// <summary>
/// The sermon design editor (WPF's <c>SermonDesignWindow</c>, tanda I and M,
/// brought to the Mac in tanda 28n): the three kinds of slide retouched one by
/// one, each block of words with its letter, size, colour, side, place, card
/// and accent stroke, and the sermon's background. The WPF window keeps this
/// logic in its code-behind; this is the same logic, for the Mac, and
/// <c>SermonDesignParityTests</c> reads WPF's file to keep the two the same
/// (options, defaults and limits).
/// </summary>
public sealed class SermonDesignEditor
{
    /// <summary>The limits of the size of the letter (the field and the clamp).</summary>
    public const double MinSize = 16;

    public const double MaxSize = 260;

    /// <summary>A block is never narrower than this.</summary>
    public const double MinWidth = 200;

    /// <summary>The margin at the side of the alignment, as the designs have it.</summary>
    public const double SideMargin = 140;

    /// <summary>The top slider ends this far from the bottom.</summary>
    public const double TopRoom = 60;

    /// <summary>A block always leaves this much of the screen under it.</summary>
    public const double HeightRoom = 20;

    /// <summary>A colour picked solid behind the words is made see-through with this alpha.</summary>
    public const string FillAlpha = "#B3";

    /// <summary>The card a block starts with: darker on a light background, a little more on a dark one.</summary>
    public const string FillOnLight = "#26000000";

    public const string FillOnDark = "#40000000";

    /// <summary>How dark the second colour of a new gradient starts, from the first.</summary>
    public const double DarkerFactor = 0.55;

    /// <summary>What a design retouched only for one sermon is called after its name.</summary>
    public const string RetouchedMark = "(retocado)"; // no se traduce: lo guarda la biblioteca, igual que Windows

    /// <summary>The three kinds of slide, in the order of the tabs, with their blocks of words.</summary>
    public static IReadOnlyList<(string Title, IReadOnlyList<(SermonPartKind Kind, string Name)> Parts)> Kinds =>
    [
        (Textos.DisenoSermon_DiapositivaTitulo, [(SermonPartKind.Title, Textos.DisenoSermon_ElTitulo)]),
        (Textos.DisenoSermon_DiapositivaPuntos,
            [(SermonPartKind.Heading, Textos.DisenoSermon_ElTitulo), (SermonPartKind.Body, Textos.DisenoSermon_LosPuntos)]),
        (Textos.DisenoSermon_DiapositivaVersiculo,
            [(SermonPartKind.Verse, Textos.DisenoSermon_ElVersiculo), (SermonPartKind.Reference, Textos.DisenoSermon_LaCita)]),
    ];

    private readonly SermonDesignRequest _request;
    private readonly Func<string?, (byte R, byte G, byte B)?> _colorOf;
    private string _fill = FillOnDark;
    private string _bar = "#FFFFFF";

    /// <param name="colorOf">How the screen reads a colour as written (null: it is not one).</param>
    public SermonDesignEditor(SermonDesignRequest request, Func<string?, (byte R, byte G, byte B)?> colorOf)
    {
        _request = request;
        _colorOf = colorOf;
        Start = request.Design.Complete();
        Design = Start;
    }

    public SermonDesignRequest Request => _request;

    /// <summary>The design the window opened with, complete.</summary>
    public SermonDesign Start { get; }

    /// <summary>The design as it is now.</summary>
    public SermonDesign Design { get; private set; }

    /// <summary>The kind of slide retouched (0 title, 1 points, 2 verse).</summary>
    public int Kind { get; private set; }

    /// <summary>The block of words retouched.</summary>
    public SermonPartKind Part { get; private set; } = SermonPartKind.Title;

    /// <summary>The colour of the card behind the block, kept even while the card is off.</summary>
    public string Fill => _fill;

    /// <summary>The colour of the stroke of the block, kept even while there is none.</summary>
    public string Bar => _bar;

    /// <summary>«↺ Volver a «…»».</summary>
    public string ResetText => string.Format(Textos.DisenoSermon_VolverA, FactoryNames.Name(FactoryKind.SermonDesign, _request.Design.Name));

    /// <summary>
    /// True when the text is a colour the screen can draw and Windows reads
    /// too: «#…» or a colour's name. The Mac's screen also reads «rgb(…)» and
    /// «hsl(…)», which WPF's would not, so a design saved with them would lose
    /// that colour on Windows (the same library is opened on both).
    /// </summary>
    public bool IsColor(string? text) => ReadOnBoth(text) && _colorOf(text) is not null;

    /// <summary>The ways of writing a colour that both WPF and Avalonia read: «#…» or letters only (a name).</summary>
    public static bool ReadOnBoth(string? text) =>
        text?.Trim() is { Length: > 0 } t && (t[0] == '#' || t.All(char.IsAsciiLetter));

    // ── Qué se retoca ────────────────────────────────────────────

    /// <summary>A tab was chosen: its first block is retouched.</summary>
    public void ChooseKind(int kind)
    {
        Kind = Math.Clamp(kind, 0, Kinds.Count - 1);
        Part = Kinds[Kind].Parts[0].Kind;
    }

    /// <summary>The first (0) or the second (1) block of the slide retouched.</summary>
    public void ChoosePart(int index)
    {
        var parts = Kinds[Kind].Parts;
        Part = index == 1 && parts.Count > 1 ? parts[1].Kind : parts[0].Kind;
    }

    // ── Dibujo ───────────────────────────────────────────────────

    /// <summary>A slide of the sermon wearing the design as it is now; null when there is none to show.</summary>
    public SlideContent? Dressed(int kind)
    {
        if (_request.Slides.Count == 0)
            return null;
        var slide = _request.Slides[Math.Clamp(kind, 0, _request.Slides.Count - 1)];
        return slide.Content with
        {
            Theme = Design.ApplyTo(_request.Theme),
            Override = SermonSlides.Restyle(slide.Content.Override, slide.Label, Design),
        };
    }

    /// <summary>
    /// A dashed line around each block of the slide shown big (tanda M), so
    /// it shows what the width, the height and «Arriba ↕ abajo» change; the
    /// block retouched is marked. Only over the preview.
    /// </summary>
    /// <param name="canvas">The shape being designed in; null is 16:9. The parts are always kept over 1920×1080.</param>
    public IReadOnlyList<SermonBlockOutline> Outlines(SlideCanvas? canvas = null) =>
        Kinds[Kind].Parts
            .Select(p => (p, part: Design.Part(p.Kind)))
            .Select(x => (x.p, place: (canvas ?? SlideCanvas.Design).Place(x.part.X, x.part.Y, x.part.Width, x.part.Height)))
            .Select(x => new SermonBlockOutline(x.p.Name, x.place.X, x.place.Y,
                Math.Max(1, x.place.Width), Math.Max(1, x.place.Height), x.p.Kind == Part))
            .ToList();

    // ── Fondo ────────────────────────────────────────────────────

    public SermonBackgroundForm Background()
    {
        var angle = Design.Angle;
        var way = angle is < 22.5 or > 157.5 ? GradientWay.Side
            : angle is > 67.5 and < 112.5 ? GradientWay.Down
            : GradientWay.Diagonal;
        return new SermonBackgroundForm(Design.Transparent, Design.Background, Design.Background2 is not null,
            Design.Background2 ?? Darker(Design.Background), way);
    }

    /// <summary>The background fields changed: a colour that is not one keeps what there was.</summary>
    public void SetBackground(bool transparent, string? first, bool gradient, string? second, GradientWay way)
    {
        Design = Design with
        {
            Transparent = transparent,
            Background = IsColor(first) ? first!.Trim() : Design.Background,
            Background2 = gradient && IsColor(second) ? second!.Trim() : null,
            Angle = way switch { GradientWay.Side => 0, GradientWay.Diagonal => 45, _ => 90 },
        };
    }

    // ── El bloque ────────────────────────────────────────────────

    /// <summary>The fields of the block retouched; it also starts the colours of its card and its stroke.</summary>
    public SermonPartForm LoadPart()
    {
        var part = Design.Part(Part);
        _fill = part.Fill ?? (SermonDesign.IsLight(Design.Background) ? FillOnLight : FillOnDark);
        _bar = part.Bar ?? Design.Accent;
        return new SermonPartForm(part.Font ?? Design.Font, part.Size, part.Bold, part.Italic, part.Case == TextCase.Upper,
            part.Color, part.Align, part.Y, SlideTextFit.CanvasHeight - TopRoom, part.Width, part.Height,
            part.Fill is not null, part.BarPlace);
    }

    /// <summary>The fields of the block changed: written into the design (a new side moves the block to it).</summary>
    public void SetPart(SermonPartChange change)
    {
        var part = Design.Part(Part);
        var font = change.Font?.Trim();
        var changed = part with
        {
            Font = string.IsNullOrWhiteSpace(font) ? part.Font : font,
            Size = Math.Clamp(change.Size, MinSize, MaxSize),
            Bold = change.Bold,
            Italic = change.Italic,
            Case = change.Upper ? TextCase.Upper : TextCase.None,
            Color = IsColor(change.Color) ? change.Color!.Trim() : part.Color,
            Align = change.Align,
            Fill = change.Filled ? _fill : null,
            Bar = change.BarPlace == BarPlace.None ? null : _bar,
            BarPlace = change.BarPlace,
        };
        if (change.Align != part.Align)
            changed = Placed(changed, changed.Width);

        Design = Design.With(Part, changed);
    }

    /// <summary>The three sliders of the place: the top, the width (from the side of the alignment) and the height.</summary>
    public void Place(double top, double width, double height, bool widthMoved)
    {
        var part = Design.Part(Part);
        height = Math.Round(Math.Min(height, SlideTextFit.CanvasHeight - HeightRoom));
        top = Math.Round(Math.Clamp(top, 0, SlideTextFit.CanvasHeight - height));
        var changed = widthMoved ? Placed(part, Math.Round(width)) : part;
        Design = Design.With(Part, changed with { Y = top, Height = height });
    }

    /// <summary>
    /// The block as wide as asked, against the side of its alignment (with
    /// the same margin as the designs), or in the middle when centred.
    /// </summary>
    public static SermonPart Placed(SermonPart part, double width)
    {
        width = Math.Clamp(width, MinWidth, SlideTextFit.CanvasWidth);
        var margin = Math.Min(SideMargin, (SlideTextFit.CanvasWidth - width) / 2);
        var x = part.Align switch
        {
            HAlign.Left => margin,
            HAlign.Right => SlideTextFit.CanvasWidth - width - margin,
            _ => (SlideTextFit.CanvasWidth - width) / 2,
        };
        return part with { X = Math.Round(x), Width = width };
    }

    /// <summary>
    /// A colour picked for the card: a solid one is made see-through, so the
    /// background still shows (the hex box of the picker keeps any other).
    /// </summary>
    public void PickedFill(string picked) => _fill = picked.Length == 7 ? FillAlpha + picked[1..] : picked;

    public void PickedBar(string picked) => _bar = picked;

    // ── Botones ──────────────────────────────────────────────────

    /// <summary>«↺ Volver a …»: what was changed in the window is undone.</summary>
    public void Reset() => Design = Start;

    /// <summary>«Usar sólo en este sermón»: as before, «(retocado)» and only here.</summary>
    public SermonDesignAnswer OnlyHere()
    {
        var design = Design.Complete();
        if (design != Start && !design.Name.EndsWith(RetouchedMark, StringComparison.Ordinal))
        {
            design = design with
            {
                Name = $"{_request.Design.Name} {RetouchedMark}",
                Description = string.Format(Textos.DisenoSermon_RetocadoDe, _request.Design.Name),
            };
        }

        return new SermonDesignAnswer(design == Start ? _request.Design : design);
    }

    /// <summary>The name «Guardar como diseño nuevo…» starts with: the design's own, or a free «Mi diseño».</summary>
    public string SuggestedName => _request.IsOwn
        ? _request.Design.Name
        : OwnSermonDesigns.UniqueName(Textos.DisenoSermon_MiDiseno, _request.OwnNames);

    /// <summary>A design of its own already has that name (as the gallery compares them).</summary>
    public bool IsTaken(string name) =>
        _request.OwnNames.Any(n => string.Equals(n.Trim(), name, StringComparison.CurrentCultureIgnoreCase));

    /// <summary>
    /// «Guardar como diseño nuevo…» (tanda M): with a name, in the gallery of
    /// every sermon. A name already used by a design of its own asks whether
    /// to replace it (true), to choose another (false) or to stop (null).
    /// </summary>
    /// <param name="askName">Asks the name, starting with the one given; null when cancelled.</param>
    /// <param name="askReplace">Asks about a name taken (its text is <see cref="TakenQuestion"/>).</param>
    public SermonDesignAnswer? SaveAsNew(Func<string, string?> askName, Func<string, bool?> askReplace)
    {
        var suggested = SuggestedName;
        var name = suggested;
        while (true)
        {
            if (askName(name) is not { } typed)
                return null;
            name = string.IsNullOrWhiteSpace(typed) ? suggested : typed.Trim();

            if (!IsTaken(name))
                break;
            switch (askReplace(name))
            {
                case true:
                    return new SermonDesignAnswer(Design.Complete() with { Name = name }, name, Replace: true);
                case null:
                    return null;
            }
        }

        return new SermonDesignAnswer(Design.Complete() with { Name = name }, name);
    }

    /// <summary>The question about a name already taken.</summary>
    public static string TakenQuestion(string name) => string.Format(Textos.DisenoSermon_YaTenes, name);

    /// <summary>A darker shade of a colour, to start a gradient from something that matches.</summary>
    public string Darker(string hex) =>
        _colorOf(hex) is { } c
            ? $"#{(byte)(c.R * DarkerFactor):X2}{(byte)(c.G * DarkerFactor):X2}{(byte)(c.B * DarkerFactor):X2}"
            : "#000000";
}
