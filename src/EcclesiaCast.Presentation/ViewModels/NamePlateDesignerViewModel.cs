using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>What the preview of the name plate designer shows: the plate (null: none) and whether it comes or goes with its movement.</summary>
public sealed record NamePlatePreview(NamePlate? Plate, bool Animate);

/// <summary>
/// Backs «✏ Diseñar…» of the «Placas» tab: the church's name plate styles,
/// the one chosen and the preview that shows it over a sample lyric. It works
/// on a copy of the styles; nothing is kept until the window hands
/// <see cref="Design"/> back on «Guardar». The window only reads its fields
/// into a style (<see cref="Apply"/>) and draws <see cref="Preview"/>.
/// </summary>
public sealed class NamePlateDesignerViewModel
{
    /// <summary>The lyric drawn behind the plate, as on the projector.</summary>
    public const string SampleLyric = "Cantad alegres al Señor,\nmortales todos por doquier";

    /// <summary>How long after the way out the plate comes back, beyond the movement itself.</summary>
    public const int BackAfterExitMs = 900;

    private readonly List<NamePlateStyle> _styles;
    private readonly NamePlate _sample;
    private readonly IColorPicker _colorPicker;
    private readonly IUiTimerFactory _timers;
    private readonly IUiDispatcher _dispatcher;

    /// <param name="sample">The plate written in the tab, to see each style with it.</param>
    /// <param name="styles">The church's styles as they are now (<see cref="NamePlateStyleSettings.Current"/>).</param>
    public NamePlateDesignerViewModel(
        NamePlate sample, IReadOnlyList<NamePlateStyle> styles, IColorPicker colorPicker, IFontCatalog fonts,
        IUiTimerFactory timers, IUiDispatcher dispatcher)
    {
        _sample = sample;
        _styles = [.. styles];
        _colorPicker = colorPicker;
        _timers = timers;
        _dispatcher = dispatcher;
        FontNames = fonts.InstalledFamilies();

        var start = _styles.FindIndex(s => string.Equals(s.Name, sample.StyleName, StringComparison.CurrentCultureIgnoreCase));
        Index = _styles.Count == 0 ? -1 : Math.Max(0, start);
        Preview = Still();
    }

    /// <summary>The installed fonts, for the font box.</summary>
    public IReadOnlyList<string> FontNames { get; }

    /// <summary>The ways in, in the order of their box.</summary>
    public static IReadOnlyList<string> EnterNames { get; } = [.. NamePlateMedia.Animations.Select(a => CoreTexts.NamePlateEnterName(a.Animation))];

    /// <summary>The ways out, in the order of their box.</summary>
    public static IReadOnlyList<string> ExitNames { get; } = [.. NamePlateMedia.Exits.Select(a => CoreTexts.NamePlateExitName(a.Exit))];

    /// <summary>The designs, in the order of <see cref="NamePlateDesign"/>: the index is the value.</summary>
    public static IReadOnlyList<string> DesignNames { get; } =
    [
        Textos.Placas_Diseno_Clasica, Textos.Placas_Diseno_FotoDegrade, Textos.Placas_Diseno_Bloques,
        Textos.Placas_Diseno_Tarjeta, Textos.Placas_Diseno_Evento, Textos.Placas_Diseno_Mensaje,
        Textos.Placas_Diseno_Cancion, Textos.Placas_Diseno_Redes, Textos.Placas_Diseno_Elegante,
    ];

    /// <summary>The icons, in the order of <see cref="NamePlateIcon"/>: the index is the value.</summary>
    public static IReadOnlyList<string> IconNames { get; } =
    [
        Textos.Placas_Icono_Ninguno, Textos.Placas_Icono_Biblia, Textos.Placas_Icono_Musica,
        Textos.Placas_Icono_Navidad, Textos.Placas_Icono_Cruz, Textos.Placas_Icono_Corazon,
        Textos.Placas_Icono_Estrella, Textos.Placas_Icono_Calendario,
    ];

    /// <summary>
    /// Which groups of options the design draws: the classic plate is built
    /// piece by piece (accent, height); the others have their own options.
    /// </summary>
    public static bool IsClassic(NamePlateDesign design) => design == NamePlateDesign.Classic;

    /// <summary>The styles as they were left (read after «Guardar»).</summary>
    public IReadOnlyList<NamePlateStyle> Styles => _styles;

    /// <summary>The names of the list, in order.</summary>
    public IReadOnlyList<string> StyleNames => [.. _styles.Select(s => s.Name)];

    /// <summary>The style chosen in the list (-1: none).</summary>
    public int Index { get; private set; }

    /// <summary>The style chosen in the list.</summary>
    public NamePlateStyle Selected => _styles[Index];

    /// <summary>«🗑 Borrar» is on while more than one style is left.</summary>
    public bool CanDelete => _styles.Count > 1;

    /// <summary>The style selected when the window closed: the tab chooses it.</summary>
    public string ChosenStyle => Index >= 0 && Index < _styles.Count ? _styles[Index].Name : NamePlateStyle.Classic.Name;

    /// <summary>What «Guardar» hands back.</summary>
    public NamePlateDesignerResult Design => new(Styles, ChosenStyle);

    /// <summary>What the preview shows now.</summary>
    public NamePlatePreview Preview { get; private set; }

    /// <summary>Raised when <see cref="Preview"/> changes.</summary>
    public event EventHandler? PreviewChanged;

    // ── The list ─────────────────────────────────────────────────

    /// <summary>Another style chosen in the list: the options and the preview show it.</summary>
    public void Select(int index)
    {
        if (index < 0 || index >= _styles.Count)
            return;

        Index = index;
        ShowStill();
    }

    /// <summary>«➕ Nuevo estilo»: a new one, starting from the classic.</summary>
    public void New() => Add(NamePlateStyle.Classic with { Name = "Estilo nuevo" });

    /// <summary>«⧉ Duplicar»: a copy of the chosen style, to try changes without touching it.</summary>
    public void Duplicate()
    {
        if (Index >= 0)
            Add(Selected);
    }

    private void Add(NamePlateStyle style)
    {
        _styles.Add(style with { Name = NamePlateStyleList.FreeName(_styles, style.Name) });
        Select(_styles.Count - 1);
    }

    /// <summary>
    /// «🗑 Borrar», after asking: the plates that used it go to the first one left.
    /// The last style cannot go. True when it was removed.
    /// </summary>
    public bool Delete()
    {
        if (Index < 0 || _styles.Count <= 1)
            return false;

        if (!Notice.Confirm(string.Format(Textos.Placas_Disenador_BorrarPregunta, FactoryNames.Name(FactoryKind.NamePlate, Selected.Name),
                    FactoryNames.Name(FactoryKind.NamePlate, _styles.First(s => s != Selected).Name)),
                Textos.Galeria_Borrar, title: Textos.Placas_Disenador_BorrarTitulo, destructive: true))
            return false;

        _styles.RemoveAt(Index);
        Select(Math.Min(Index, _styles.Count - 1));
        return true;
    }

    /// <summary>
    /// «↺ Volver a los estilos listos»: brings back the ready styles that were deleted
    /// (or renamed), next to the church's own. False when all of them were there.
    /// </summary>
    public bool Restore()
    {
        var missing = NamePlateStyle.Presets
            .Where(p => _styles.All(s => !string.Equals(s.Name, p.Name, StringComparison.CurrentCultureIgnoreCase)))
            .ToList();
        if (missing.Count == 0)
        {
            Notice.Show(Textos.Placas_Disenador_EstanTodos, Textos.Placas_Disenador_EstilosTitulo);
            return false;
        }

        _styles.AddRange(missing);
        Select(_styles.Count - missing.Count);
        return true;
    }

    // ── The options ──────────────────────────────────────────────

    /// <summary>
    /// Any option touched: the chosen style takes what the fields hold, inside its ranges.
    /// Two styles cannot share a name: one already taken keeps the old name. True when the
    /// name changed, so the list has to be written again.
    /// </summary>
    public bool Apply(NamePlateStyle fields)
    {
        if (Index < 0)
            return false;

        var style = fields.Clamped();
        var renamed = style.Name != Selected.Name;
        if (renamed && _styles.Where((_, i) => i != Index).Any(s => string.Equals(s.Name, style.Name, StringComparison.CurrentCultureIgnoreCase)))
            style = style with { Name = Selected.Name };

        _styles[Index] = style;
        ShowStill();
        return renamed;
    }

    /// <summary>The place of a way in in its box (-1 when it is not there).</summary>
    public static int EnterIndex(NamePlateAnimation enter) =>
        NamePlateMedia.Animations.ToList().FindIndex(a => a.Animation == enter);

    /// <summary>The place of a way out in its box (-1 when it is not there).</summary>
    public static int ExitIndex(NamePlateExit exit) =>
        NamePlateMedia.Exits.ToList().FindIndex(a => a.Exit == exit);

    /// <summary>The way in chosen in its box; nothing chosen is the first one.</summary>
    public static NamePlateAnimation EnterAt(int index) => NamePlateMedia.Animations[Math.Max(0, index)].Animation;

    /// <summary>The way out chosen in its box; nothing chosen is the first one.</summary>
    public static NamePlateExit ExitAt(int index) => NamePlateMedia.Exits[Math.Max(0, index)].Exit;

    /// <summary>An option of a box (target, band, place) as its number; nothing chosen is the first one.</summary>
    public static int Option(int index) => Math.Max(0, index);

    /// <summary>The colour a swatch paints for what is typed beside it: black when it is not a colour.</summary>
    public static string Swatch(string? typed) => NamePlateStyle.Hex(typed, "#000000");

    /// <summary>Opens the colour picker on what a colour field holds; null when the operator cancelled.</summary>
    public string? PickColor(string? current) => _colorPicker.Pick((current ?? string.Empty).Trim());

    // ── The preview ──────────────────────────────────────────────

    private NamePlatePreview Still() =>
        new(Index < 0 ? null : SampleFor(Selected) with { Style = Selected }, Animate: false);

    /// <summary>The plate shown with <paramref name="style"/>: a design that draws a QR needs a link to show one.</summary>
    private NamePlate SampleFor(NamePlateStyle style) =>
        style.Design != NamePlateDesign.Social ? _sample
            : _sample with { ImagePath = null, Link = _sample.Link.Length > 0 ? _sample.Link : "https://ecclesiacast.org" };

    private void Show(NamePlatePreview preview)
    {
        Preview = preview;
        PreviewChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ShowStill()
    {
        if (Index >= 0)
            Show(Still());
    }

    /// <summary>
    /// «▶ Ver cómo entra»: the plate goes at once and, once the screen has drawn
    /// it gone, comes in with its movement.
    /// </summary>
    public void PlayIn()
    {
        if (Index < 0)
            return;

        Show(new NamePlatePreview(null, Animate: false));
        _dispatcher.Post(() => Show(Still() with { Animate = true }), UiPriority.Background);
    }

    /// <summary>
    /// «◼ Ver cómo sale»: the plate leaves with its movement and, a little after it
    /// has gone (<see cref="BackAfterExitMs"/>), comes back still, so the style stays in sight.
    /// </summary>
    public void PlayOut()
    {
        if (Index < 0)
            return;

        Show(new NamePlatePreview(null, Animate: true));

        var back = _timers.Create(TimeSpan.FromMilliseconds(Selected.ExitMs + BackAfterExitMs));
        back.Tick += (_, _) =>
        {
            back.Stop();
            ShowStill();
        };
        back.Start();
    }
}
