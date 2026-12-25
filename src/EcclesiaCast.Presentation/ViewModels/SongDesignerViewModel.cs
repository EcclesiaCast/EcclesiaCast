using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// What the format panel of the song designer holds, as the operator left it.
/// For one of the extra boxes only the first eight fields count (typeface,
/// size, bold, italic, colour and alignment); the rest belong to the song's words.
/// </summary>
public sealed record SongStyleForm(
    string FontText,
    double FontSize,
    bool Bold,
    bool Italic,
    string Color,
    HAlign AlignH,
    VAlign AlignV,
    bool Underline = false,
    bool Strikethrough = false,
    bool Shadow = false,
    double ShadowPercent = 0,
    double OutlineWidth = 0,
    string OutlineColor = "",
    int CaseIndex = 0,
    double LineSpacing = 1,
    bool FitToWidth = false,
    string EmphasisFont = "");

/// <summary>What the format panel shows for the chosen box: the slide's own values, or the theme's where it has none.</summary>
public sealed record SongStylePanel(
    bool IsExtraBox,
    string FontFamily,
    double FontSize,
    bool Bold,
    bool Italic,
    string Color,
    HAlign AlignH,
    VAlign AlignV,
    bool Underline,
    bool Strikethrough,
    bool Shadow,
    double ShadowPercent,
    double OutlineWidth,
    string OutlineColor,
    int CaseIndex,
    double LineSpacing,
    bool FitToWidth,
    bool IsQr = false,
    string EmphasisFont = "");

/// <summary>How the text on the slide is written while the operator types on it (the sizes are those of the slide, not of the canvas).</summary>
public sealed record SongInlineEdit(
    string Text,
    string FontFamily,
    double FontSize,
    bool Bold,
    bool Italic,
    string Color,
    HAlign AlignH,
    VAlign AlignV,
    SlideContent PreviewMeanwhile);

/// <summary>A box other than the chosen one, drawn as a dotted outline with its name.</summary>
public sealed record SongGhostBox(string Label, double X, double Y, double Width, double Height);

/// <summary>
/// Backs the song designer: the slide list, the box on the canvas and the format
/// panel. It works on copies of the slides' texts and designs; the song is
/// written only by <see cref="Save"/>, so cancelling leaves it untouched.
/// The windows (WPF and Avalonia) only read the mouse and draw: where the box
/// may go is <see cref="PreviewBox"/>, and its final place is handed to
/// <see cref="CommitBox"/>.
/// </summary>
public sealed partial class SongDesignerViewModel
{
    /// <summary>The canvas of the window is half the size of the slide.</summary>
    public const double Scale = 0.5;

    /// <summary>
    /// The shape being designed in (tanda U): 16:9 unless the window says
    /// another. The boxes, the pictures and the codes are kept over 1920 ×
    /// 1080 whatever it is, so changing it moves nothing.
    /// </summary>
    public SlideCanvas Canvas { get; set; } = SlideCanvas.Design;

    /// <summary>The canvas for the shape kept with the song: the editors opened from here can change it.</summary>
    public SlideCanvas SongShape => DesignShapes.CanvasFor(_song.DesignOnScreenShape);

    private readonly Song _song;
    private SlideTheme _theme;
    private readonly SermonLook? _look;
    private readonly IColorPicker _colorPicker;
    private readonly List<SlideOverride?> _overrides;
    private readonly List<string> _texts;

    /// <summary>
    /// The slides as they will be saved, in order: the song's own ones plus
    /// any new one added here. The song is only touched by <see cref="Save"/>,
    /// so cancelling leaves it exactly as it was.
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

    /// <summary>The slides made in this session with «➕ Nueva diapositiva».</summary>
    private readonly HashSet<SongSection> _added = [];

    /// <param name="look">For a sermon (and a song) opened from the main window: its looks and its Bible (as WPF's).</param>
    public SongDesignerViewModel(
        Song song, SlideTheme theme, IColorPicker colorPicker, IFontCatalog fonts, SermonLook? look = null)
    {
        _song = song;
        _theme = theme;
        _look = look;
        if (look is not null)
            look.HasQrSlide = () => _working!.Any(s => SermonSlides.FormatOf(s.Label) == SermonFormat.QrAnnouncement);
        _colorPicker = colorPicker;
        FontNames = fonts.InstalledFamilies();
        _overrides = song.Sections.Select(s => s.GetOverride()).ToList();
        _texts = song.Sections.Select(s => s.Text).ToList();
        _working = song.Sections.ToList();
        if (look is not null)
            RememberSavedLooks();

        // After the saved looks are remembered, as WPF does (SetUpLook, then SetUpVerses).
        AdoptVerses();
    }

    /// <summary>The installed fonts, for the font box.</summary>
    public IReadOnlyList<string> FontNames { get; }

    /// <summary>True once the song was written.</summary>
    public bool Saved { get; private set; }

    /// <summary>
    /// What the box on the canvas is editing: -1 is the song's own words,
    /// 0 and up are the extra boxes of the selected slide and, after them, its
    /// pictures and shapes (<see cref="ChosenElement"/>). One box with a
    /// changing target, rather than a canvas full of boxes, keeps dragging,
    /// the handles and the arrow keys working exactly as they did.
    /// </summary>
    public int SelectedBox { get; set; } = -1;

    public int SlideCount => _working.Count;

    public string SlideLabel(int slide) => _working[slide].Label;

    /// <summary>The slide chosen when the window opens: the one asked for, kept inside the list.</summary>
    public int StartSlide(int selectIndex) => Math.Clamp(selectIndex, 0, Math.Max(0, SlideCount - 1));

    /// <summary>
    /// «➕ Nueva diapositiva»: an empty slide after the selected one (-1: at
    /// the end). It looks like the theme until it is formatted; left empty, it
    /// is not saved. Returns where it went.
    /// </summary>
    public int InsertSlideAfter(int selected) => InsertSlide(selected, new SongSection { Label = "Nueva" });

    // ── Sermones: formatos de diapositiva (tanda 28n, as WPF's designer) ──

    /// <summary>True for a sermon: «➕ Nueva diapositiva» asks the format, and the buttons work on its kinds of slide.</summary>
    public bool IsSermon => _song.IsSermon;

    /// <summary>The window's title on a sermon («Sermón: …»); null on a song, which keeps the window's own.</summary>
    public string? SermonTitle => IsSermon ? string.Format(Textos.DisenoCancion_TituloSermon, _song.Title) : null;

    /// <summary>What the editor shares with the main window about the look (null: opened without it).</summary>
    public SermonLook? Look => _look;

    /// <summary>The arrangements «➕ Nueva diapositiva» offers in a sermon, with WPF's names and in its order.</summary>
    public static IReadOnlyList<(SermonFormat Format, string Name)> SermonFormats => SermonSlides.Formats;

    /// <summary>
    /// A slide of a sermon's format after the selected one, dressed with the
    /// sermon's design. «Versículos de la Biblia…» with a Bible is
    /// <see cref="AddPassage"/>'s; with none it is this, the slide to write the
    /// verse by hand (as WPF). Returns where it went and whether it opens to
    /// write (only «En blanco», as in WPF).
    /// </summary>
    public (int At, bool Write) InsertSermonSlide(int selected, SermonFormat format)
    {
        var section = SermonSlides.Create(format, _theme.TextColor, design: SermonDesign.Of(_theme));
        return (InsertSlide(selected, section), format == SermonFormat.Blank);
    }

    /// <summary>
    /// «Anuncio con QR…» of the menu, with what its window answered: the slide
    /// after the selected one, dressed with the sermon's design.
    /// </summary>
    public int InsertQrAnnouncement(int selected, QrAnnouncementAnswer asked) => InsertSlide(selected,
        SermonSlides.QrAnnouncement(asked.Title, asked.Text, asked.Content, _theme.TextColor, SermonDesign.Of(_theme)));

    /// <summary>
    /// What the QR code carries when the chosen box of the slide is one; null
    /// otherwise. Such a box is not written on the slide: its link is asked in
    /// a window.
    /// </summary>
    public string? QrContent(int slide) =>
        slide >= 0 && slide < _overrides.Count && _overrides[slide] is { } over
        && SelectedBox >= 0 && SelectedBox < over.TextBoxes.Count && over.TextBoxes[SelectedBox].Qr
            ? over.TextBoxes[SelectedBox].Text
            : null;

    /// <summary>Another link for the chosen QR code (WPF's ChangeQr).</summary>
    public void ChangeQr(int slide, string content)
    {
        if (QrContent(slide) is null)
            return;

        _touched.Add(slide);
        _overrides[slide] = ReplaceBox(_overrides[slide]!, SelectedBox, b => b with { Text = content });
    }

    private int InsertSlide(int selected, SongSection section)
    {
        var at = selected < 0 ? _working.Count : selected + 1;
        _added.Add(section);
        _working.Insert(at, section);
        _texts.Insert(at, section.Text);
        _overrides.Insert(at, section.GetOverride());

        // Slides after it move one place: so do their «edited» marks.
        var shifted = _touched.Select(i => i >= at ? i + 1 : i).ToList();
        _touched.Clear();
        _touched.UnionWith(shifted);

        return at;
    }

    // ── El diseño o el tema desde el editor (WPF's SongDesignerWindow.Look.cs) ──

    /// <summary>The design chosen here: on saving, the slides not touched take its colours and places too.</summary>
    private SermonDesign? _design;

    /// <summary>Each slide's own design as it was saved, to go back to it («Como estaba»).</summary>
    private readonly Dictionary<SongSection, SlideOverride?> _savedOverrides = new(ReferenceEqualityComparer.Instance);

    /// <summary>The look buttons are there: the editor was opened from the main window with its looks.</summary>
    public bool HasLook => _look is not null;

    /// <summary>The theme or design editor opens as soon as the window is on screen (the right click asked for it).</summary>
    public bool StartsRetouching => _look?.StartWith == SermonLookStart.Theme;

    /// <summary>«Diseño: Vino…» or «Tema…»: what the look button says after its sign.</summary>
    public string LookButtonText
    {
        get
        {
            var what = IsSermon ? Textos.DisenoCancion_Diseno : Textos.DisenoCancion_Tema;
            var on = _look?.Choices(_look.PendingChoice).FirstOrDefault(c => c.IsOn);
            return on is null ? $"{what}…" : $"{what}: {on.Name}…";
        }
    }

    /// <summary>What «✏ Retocar» says after its sign, and its help.</summary>
    public string RetouchText => IsSermon ? Textos.DisenoCancion_RetocarDiseno : Textos.DisenoCancion_RetocarLetra;

    public string RetouchHelp => IsSermon ? Textos.DisenoCancion_RetocarDisenoAyuda : Textos.DisenoCancion_RetocarTemaAyuda;

    public string LookHelp => IsSermon ? Textos.DisenoCancion_DisenoAyuda : Textos.DisenoCancion_TemaAyuda;

    private void RememberSavedLooks()
    {
        for (var i = 0; i < _working.Count; i++)
            _savedOverrides[_working[i]] = _overrides[i];
    }

    /// <summary>
    /// «🎨 Diseño» (a sermon) or «🎨 Tema» (a song): the gallery, on the slides
    /// as they are here, the one chosen first and one of each kind. What is
    /// chosen is drawn at once and waits for saving. True when the theme
    /// editor (or the sermon's design editor) is asked to open afterwards.
    /// </summary>
    public bool ChooseLook(int selected)
    {
        if (_look is null)
            return false;

        var labels = _working.Select(s => (string?)s.Label).ToList();
        var picked = LookSamples.Pick(labels, Math.Max(0, selected), IsSermon);
        var slides = picked
            .Select(i => new GallerySlide(_working[i].Label, BuildSlide(i), _savedOverrides.GetValueOrDefault(_working[i]),
                KeepsTheme: !ReferenceEquals(ThemeAt(i), _theme)))
            .ToList();
        if (IsSermon)
            GallerySlides.AddSermonExamples(slides, labels, _theme, _song.Title);

        var answer = _look.ChooseLook(new LookGalleryRequest
        {
            Title = string.Format(IsSermon ? Textos.Looks_TituloSermon : Textos.Looks_TituloCancion, _song.Title),
            IsSermon = IsSermon,
            Choices = _look.Choices(_look.PendingChoice),
            Slides = slides,
            Focus = Math.Max(0, picked.ToList().IndexOf(Math.Max(0, selected))),
            InEditor = true,
            Canvas = Canvas,
            Backdrop = _look.Backdrop,
        });
        if (answer is null)
            return false;

        PutLook(answer.Choice);
        return answer.Retouch;
    }

    /// <summary>
    /// Draws the slides with a look from the gallery; it waits for saving. A
    /// sermon's design recolours and places the titles; going back to the
    /// look saved takes the saved colours and places again.
    /// </summary>
    private void PutLook(LookChoice choice)
    {
        _look!.PendingChoice = choice.IsSaved ? null : choice;
        _design = choice.Design;
        _theme = choice.Theme;
        if (!IsSermon)
            return;

        for (var i = 0; i < _overrides.Count; i++)
        {
            if (_overrides[i]?.Verses is { Look: VerseLook.Bible })
                continue;
            _overrides[i] = choice.Dress(_overrides[i], _savedOverrides.GetValueOrDefault(_working[i]), _working[i].Label);
        }
    }

    /// <summary>
    /// «✏ Retocar»: on a sermon, its design editor over the title, points and
    /// verse as they are here, and the slides are dressed with the design it
    /// leaves; on a song, the theme editor on its theme. Either way the slides
    /// are drawn again with what it leaves (the window redraws them all).
    /// </summary>
    public void EditTheme()
    {
        if (_look is null)
            return;

        if (IsSermon && _look.EditDesign is { } editDesign)
        {
            var labels = _working.Select(s => (string?)s.Label).ToList();
            var slides = GallerySlidesForDesign.Pick(labels, BuildSlide, _theme, _song.Title);
            var pending = _look.PendingChoice;
            var theme = editDesign(pending, slides);
            if (pending is not null)
                _look.PendingChoice = null; // saved as the theme before the design editor opened
            if (theme is null)
                return;

            _theme = theme;
            _design = SermonDesign.Of(theme);
            if (_design is not null)
            {
                for (var i = 0; i < _overrides.Count; i++)
                    _overrides[i] = SermonSlides.Restyle(_overrides[i], _working[i].Label, _design);
            }

            return;
        }

        _theme = _look.EditTheme(_look.PendingChoice);
        _look.PendingChoice = null; // saved as the theme before the theme editor opened
    }

    /// <summary>The words of a verse are the Bible's: only its reference and its format change (WPF's EnterEdit).</summary>
    public bool CanWrite(int slide) =>
        slide >= 0 && slide < _overrides.Count && ElementIndex(slide) < 0
        && (SelectedBox >= 0 || _overrides[slide]?.Verses is null);

    /// <summary>
    /// «• Viñetas» and «1. Números» of a sermon: the marks of the lines
    /// chosen in what is being written (<see cref="Bullets.Toggle"/>, as WPF).
    /// The text, where the caret goes, and how many letters were added.
    /// </summary>
    public static (string Text, int Start, int Changed) ToggleMarks(string text, int from, int length, bool numbered) =>
        Bullets.Toggle(text.Replace("\r", ""), from, length, numbered);

    /// <summary>The design of a slide (null: it follows the theme).</summary>
    public SlideOverride? OverrideOf(int slide) => _overrides[slide];

    /// <summary>
    /// The slide as the preview and the thumbnail draw it: no caption, so the
    /// box uses the whole canvas, except a verse in the Bible's look, whose
    /// caption is its reference; a verse in two versions shows both (WPF's BuildSlide).
    /// </summary>
    public SlideContent BuildSlide(int slide)
    {
        var (main, second) = SermonVerses.Shown(_texts[slide], _overrides[slide]);
        return SlideContent.FromMarked(main, CaptionAt(slide), second, ThemeAt(slide), _overrides[slide]);
    }

    /// <summary>The theme a slide is drawn with: the sermon's, or the Bible's for a verse in the Bible's look.</summary>
    private SlideTheme ThemeAt(int slide) =>
        slide >= 0 && slide < _overrides.Count
        && _overrides[slide]?.Verses is { Look: VerseLook.Bible } && _look?.BibleTheme is { } bible
            ? bible
            : _theme;

    private string? CaptionAt(int slide) =>
        slide >= 0 && slide < _overrides.Count
            ? SermonVerses.CaptionOf(_overrides[slide], ThemeAt(slide).ShowVersionName)
            : null;

    /// <summary>The slide's box made explicit for editing: its own, or the theme's margin area.</summary>
    private SlideOverride EnsureBox(int slide, SlideOverride? over)
    {
        if (over?.HasBox == true)
            return over;

        // The Bible theme may set its own text box instead of margins: a verse in its look takes it.
        var theme = ThemeAt(slide);
        var (x, y, w, h) = !ReferenceEquals(theme, _theme)
                           && theme is { BoxX: { } bx, BoxY: { } by, BoxWidth: { } bw, BoxHeight: { } bh }
            ? (bx, by, bw, bh)
            : (theme.MarginHorizontal, theme.MarginVertical,
               1920 - 2 * theme.MarginHorizontal, 1080 - 2 * theme.MarginVertical);
        return (over ?? new SlideOverride()) with { BoxX = x, BoxY = y, BoxWidth = w, BoxHeight = h };
    }

    /// <summary>
    /// Gives a slide a whole new design (a verse read back): a copy of its
    /// section carries it, so cancelling leaves the song as it was and saving
    /// keeps it even if the slide is not touched again (WPF's SetSlideDesign).
    /// </summary>
    private void SetSlideDesign(int slide, SlideOverride? design)
    {
        var old = _working[slide];
        var copy = new SongSection { Id = old.Id, SongId = old.SongId, Order = old.Order, Label = old.Label, Text = old.Text };
        copy.SetOverride(design);
        if (_added.Remove(old))
            _added.Add(copy);
        _working[slide] = copy;
        _overrides[slide] = design;
        _touched.Remove(slide);
    }

    // ── Slides and boxes ─────────────────────────────────────────

    /// <summary>
    /// A slide was chosen: changing slide always goes back to the words (the extra boxes
    /// of the slide you just left mean nothing on this one), and the slide gets a box
    /// so it can be dragged. That is not an edit.
    /// </summary>
    public SlideOverride SelectSlide(int slide)
    {
        SelectedBox = -1;
        _overrides[slide] = EnsureBox(slide, _overrides[slide]);
        return _overrides[slide]!;
    }

    /// <summary>
    /// The names in the box picker: the song's words (a sermon's main text)
    /// plus one entry per extra box and per picture or shape; on a verse in two versions, each by its
    /// version, as WPF's picker.
    /// </summary>
    public IReadOnlyList<string> BoxNames(int slide)
    {
        var here = slide >= 0 ? _overrides[slide] : null;
        var names = new List<string>
        {
            SermonVerses.VersionNameOf(here, -1) ?? (IsSermon ? Textos.DisenoCancion_TextoPrincipal : "Letra de la canción"),
        };
        var count = here?.TextBoxes.Count ?? 0;
        for (var i = 0; i < count; i++)
            names.Add(ExtraBoxName(here, i));
        var elements = here?.FreeElements ?? [];
        for (var i = 0; i < elements.Count; i++)
            names.Add(ElementName(elements, i));
        return names;
    }

    /// <summary>«Código QR», the version of a verse or «Cuadro 2» (WPF's BoxName).</summary>
    private static string ExtraBoxName(SlideOverride? over, int index) =>
        over is not null && index < over.TextBoxes.Count && over.TextBoxes[index].Qr
            ? Textos.DisenoCancion_CodigoQr
            : SermonVerses.VersionNameOf(over, index) ?? $"Cuadro {index + 1}";

    /// <summary>
    /// Remove and order buttons only mean something on an extra box, a picture
    /// or a shape, and the order ones need a neighbour of the same sort.
    /// </summary>
    public (bool Remove, bool BringForward, bool SendBack) BoxButtons(int extraCount, int elementCount = 0) =>
        SelectedBox - extraCount is >= 0 and var element && element < elementCount
            ? (true, element < elementCount - 1, element > 0)
            : (SelectedBox >= 0, SelectedBox >= 0 && SelectedBox < extraCount - 1, SelectedBox > 0);

    /// <summary>The box a Tab press goes to: the words first, then each extra box and each picture or shape; Shift goes backwards.</summary>
    public int NextBox(int slide, bool backwards)
    {
        var count = (_overrides[slide]?.TextBoxes.Count ?? 0) + (_overrides[slide]?.FreeElements.Count ?? 0) + 1;
        var position = SelectedBox + 1;
        return (position + (backwards ? count - 1 : 1)) % count - 1;
    }

    /// <summary>Adds a box to the slide, away from the ones already there, and selects it.</summary>
    public void AddTextBox(int slide)
    {
        var over = _overrides[slide]!;
        var boxes = over.TextBoxes.ToList();
        // Not on top of the ones already there: two boxes on the same spot
        // cannot be told apart with the mouse.
        boxes.Add(SlideTextBox.FreshAvoiding(boxes));

        _touched.Add(slide);
        _overrides[slide] = over with { Boxes = boxes };
        SelectedBox = boxes.Count - 1;
    }

    /// <summary>Removes the chosen extra box, picture or shape and goes back to the words. False when there was none.</summary>
    public bool RemoveTextBox(int slide)
    {
        if (ElementIndex(slide) is >= 0 and var element)
            return RemoveElement(slide, element);

        var over = _overrides[slide]!;
        var boxes = over.TextBoxes.ToList();
        if (SelectedBox < 0 || SelectedBox >= boxes.Count)
            return false;

        boxes.RemoveAt(SelectedBox);
        _touched.Add(slide);
        _overrides[slide] = over with { Boxes = boxes };
        SelectedBox = -1;
        return true;
    }

    /// <summary>
    /// Moves the chosen extra box, picture or shape one place in the drawing
    /// order of its own sort: later ones are drawn over earlier ones.
    /// </summary>
    public bool MoveBoxOrder(int slide, int direction)
    {
        if (ElementIndex(slide) is >= 0 and var element)
            return MoveElementOrder(slide, element, direction);

        var over = _overrides[slide]!;
        var boxes = over.TextBoxes.ToList();
        var target = SelectedBox + direction;
        if (SelectedBox < 0 || SelectedBox >= boxes.Count || target < 0 || target >= boxes.Count)
            return false;

        (boxes[SelectedBox], boxes[target]) = (boxes[target], boxes[SelectedBox]);
        _touched.Add(slide);
        _overrides[slide] = over with { Boxes = boxes };
        SelectedBox = target;
        return true;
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

    // ── Format panel ─────────────────────────────────────────────

    /// <summary>
    /// What the panel shows for the chosen box of this slide, with the theme
    /// the slide is drawn with (the Bible's for a verse in its look).
    /// </summary>
    public SongStylePanel Panel(SlideOverride over, int slide = -1)
    {
        var theme = ThemeAt(slide);

        // Editing one of the extra boxes: the panel shows that box's own few
        // settings instead of the song's.
        if (SelectedBox >= 0 && SelectedBox < over.TextBoxes.Count)
        {
            var extra = over.TextBoxes[SelectedBox];
            return new SongStylePanel(
                IsExtraBox: true,
                extra.FontFamily ?? theme.FontFamily, extra.FontSize, extra.Bold, extra.Italic, extra.Color,
                extra.AlignH, extra.AlignV,
                Underline: false, Strikethrough: false, Shadow: false, ShadowPercent: 0, OutlineWidth: 0,
                OutlineColor: string.Empty, CaseIndex: 0, LineSpacing: 1, FitToWidth: false,
                IsQr: extra.Qr);
        }

        return new SongStylePanel(
            IsExtraBox: false,
            over.FontFamily ?? theme.FontFamily,
            over.FontSize ?? theme.MaxFontSize,
            over.Bold ?? theme.Bold,
            over.Italic ?? theme.Italic,
            over.TextColor ?? theme.TextColor,
            over.AlignH ?? theme.AlignH,
            over.AlignV ?? theme.AlignV,
            over.Underline ?? false,
            over.Strikethrough ?? false,
            over.Shadow ?? theme.Shadow,
            (over.ShadowOpacity ?? theme.ShadowOpacity) * 100,
            over.OutlineWidth ?? theme.OutlineWidth,
            over.OutlineColor ?? theme.OutlineColor,
            (int)(over.Case ?? theme.TextCase),
            over.LineSpacing is > 0 ? over.LineSpacing.Value : 1,
            over.FitToWidth ?? theme.FitToWidth,
            EmphasisFont: over.EmphasisFontFamily ?? theme.EmphasisFontFamily ?? string.Empty);
    }

    /// <summary>Writes what the panel holds into the chosen box of the slide, and marks the slide as edited.</summary>
    public void ApplyStyle(int slide, SongStyleForm form)
    {
        // A picture or a shape has no lettering.
        if (ElementIndex(slide) >= 0)
            return;

        _touched.Add(slide);

        // An extra box carries only the handful of settings that make sense on
        // its own; the rest of the panel belongs to the song's words.
        if (SelectedBox >= 0)
        {
            _overrides[slide] = ReplaceBox(_overrides[slide]!, SelectedBox, b => b with
            {
                FontFamily = string.IsNullOrWhiteSpace(form.FontText) ? null : form.FontText.Trim(),
                FontSize = Math.Round(form.FontSize),
                Bold = form.Bold,
                Italic = form.Italic,
                Color = form.Color.Trim(),
                AlignH = form.AlignH,
                AlignV = form.AlignV,
            });
            return;
        }

        // The second letter is kept only when it is not the theme's: empty
        // goes back to the theme.
        var emphasis = form.EmphasisFont.Trim();
        _overrides[slide] = _overrides[slide]! with
        {
            EmphasisFontFamily = emphasis.Length == 0
                                 || string.Equals(emphasis, ThemeAt(slide).EmphasisFontFamily, StringComparison.OrdinalIgnoreCase)
                ? null
                : emphasis,
            FontFamily = string.IsNullOrWhiteSpace(form.FontText) ? ThemeAt(slide).FontFamily : form.FontText.Trim(),
            FontSize = Math.Round(form.FontSize),
            Bold = form.Bold,
            Italic = form.Italic,
            Underline = form.Underline,
            Strikethrough = form.Strikethrough,
            Shadow = form.Shadow,
            ShadowOpacity = form.ShadowPercent / 100,
            OutlineWidth = form.OutlineWidth,
            OutlineColor = form.OutlineColor.Trim(),
            TextColor = form.Color.Trim(),
            AlignH = form.AlignH,
            AlignV = form.AlignV,
            Case = (TextCase)Math.Clamp(form.CaseIndex, 0, 4),
            LineSpacing = form.LineSpacing,
            FitToWidth = form.FitToWidth,
        };
    }

    /// <summary>
    /// A typeface written in the box but not confirmed would be lost, or worse, land on the
    /// next box. True when it differs from the one the chosen box has, so applying it is an
    /// edit; just looking at a slide never marks it as edited.
    /// </summary>
    public bool FontDiffers(int slide, string typed)
    {
        if (slide < 0 || ElementIndex(slide) >= 0 || string.IsNullOrWhiteSpace(typed))
            return false;

        var over = _overrides[slide]!;
        var theme = ThemeAt(slide);
        var current = SelectedBox >= 0 && SelectedBox < over.TextBoxes.Count
            ? over.TextBoxes[SelectedBox].FontFamily ?? theme.FontFamily
            : over.FontFamily ?? theme.FontFamily;

        return !string.Equals(typed.Trim(), current, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The same for «Letra para destacar»: what is written differs from what
    /// the slide shows. Empty counts too (it goes back to the theme's), and an
    /// extra box has no second letter.
    /// </summary>
    public bool EmphasisFontDiffers(int slide, string typed)
    {
        if (slide < 0 || ElementIndex(slide) >= 0)
            return false;

        var over = _overrides[slide]!;
        if (SelectedBox >= 0 && SelectedBox < over.TextBoxes.Count)
            return false;

        var theme = ThemeAt(slide).EmphasisFontFamily ?? string.Empty;
        var written = typed.Trim().Length == 0 ? theme : typed.Trim();
        return !string.Equals(written, over.EmphasisFontFamily ?? theme, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Opens the colour picker on the colour shown; null when the operator cancelled.</summary>
    public string? PickColor(string current) => _colorPicker.Pick(current.Trim());

    // ── Writing on the slide ─────────────────────────────────────

    /// <summary>What the on-slide editor starts with, and what the preview behind shows meanwhile (the box being written is blanked).</summary>
    public SongInlineEdit BeginEdit(int slide)
    {
        var over = _overrides[slide]!;
        var theme = ThemeAt(slide);

        // An extra box edits its own words, on the spot, with its own look.
        if (SelectedBox >= 0 && SelectedBox < over.TextBoxes.Count)
        {
            var extra = over.TextBoxes[SelectedBox];
            var (main, second) = SermonVerses.Shown(_texts[slide], over);
            return new SongInlineEdit(
                extra.Text, extra.FontFamily ?? theme.FontFamily, extra.FontSize, extra.Bold, extra.Italic,
                extra.Color, extra.AlignH, extra.AlignV,
                SlideContent.FromMarked(main, CaptionAt(slide), second, theme,
                    ReplaceBox(over, SelectedBox, b => b with { Text = string.Empty })));
        }

        return new SongInlineEdit(
            _texts[slide], over.FontFamily ?? theme.FontFamily, over.FontSize ?? theme.MaxFontSize,
            over.Bold ?? theme.Bold, over.Italic ?? theme.Italic, over.TextColor ?? theme.TextColor,
            over.AlignH ?? theme.AlignH, over.AlignV ?? theme.AlignV,
            // Hide the rendered text behind so only the editable copy shows.
            new SlideContent(string.Empty, CaptionAt(slide), null, theme, over));
    }

    /// <summary>The operator finished writing on the slide: the words (or the extra box) take the text. False when the slide is not there.</summary>
    public bool CommitEdit(int slide, string text)
    {
        if (slide < 0 || slide >= _texts.Count)
            return false;

        if (ElementIndex(slide) >= 0)
            return false;

        if (SelectedBox >= 0)
        {
            _touched.Add(slide);
            _overrides[slide] = ReplaceBox(_overrides[slide]!, SelectedBox, b => b with { Text = text });
        }
        else
        {
            _texts[slide] = text;
        }

        return true;
    }

    // ── Where the box is ─────────────────────────────────────────

    /// <summary>Where the chosen box is, in pixels of the slide.</summary>
    public (double X, double Y, double Width, double Height) BoxRect(SlideOverride over)
    {
        var element = SelectedBox - over.TextBoxes.Count;
        if (SelectedBox >= 0 && element >= 0 && element < over.FreeElements.Count)
        {
            var e = over.FreeElements[element];
            return (e.X, e.Y, e.Width, e.Height);
        }

        return SelectedBox < 0 || element >= 0
            ? (over.BoxX ?? 0, over.BoxY ?? 0, over.BoxWidth ?? 1920, over.BoxHeight ?? 1080)
            : (over.TextBoxes[SelectedBox].X, over.TextBoxes[SelectedBox].Y,
               over.TextBoxes[SelectedBox].Width, over.TextBoxes[SelectedBox].Height);
    }

    /// <summary>
    /// Every box that is not the chosen one, for the dotted outlines. With several boxes on a
    /// slide the one on top used to hide where the others were.
    /// </summary>
    public IReadOnlyList<SongGhostBox> Ghosts(int slide)
    {
        var ghosts = new List<SongGhostBox>();
        if (slide < 0 || _overrides[slide] is not { } over)
            return ghosts;

        if (over.HasBox && SelectedBox != -1)
            ghosts.Add(new SongGhostBox(
                SermonVerses.VersionNameOf(over, -1) ?? (IsSermon ? Textos.DisenoCancion_Texto : "Letra"),
                over.BoxX ?? 0, over.BoxY ?? 0, over.BoxWidth ?? 1920, over.BoxHeight ?? 1080));

        for (var i = 0; i < over.TextBoxes.Count; i++)
        {
            if (i == SelectedBox)
                continue;

            var b = over.TextBoxes[i];
            ghosts.Add(new SongGhostBox(ExtraBoxName(over, i), b.X, b.Y, b.Width, b.Height));
        }

        for (var i = 0; i < over.FreeElements.Count; i++)
        {
            if (over.TextBoxes.Count + i == SelectedBox)
                continue;

            var e = over.FreeElements[i];
            ghosts.Add(new SongGhostBox(ElementName(over.FreeElements, i), e.X, e.Y, e.Width, e.Height));
        }

        return ghosts;
    }

    /// <summary>
    /// Which box lies under a point of the window's canvas: -1 is the song's words, 0
    /// and up the extra boxes and then the pictures and shapes, null is none. The smallest wins, so a small box
    /// sitting inside the big one of the words can still be reached.
    /// </summary>
    public int? BoxAt(int slide, double pointX, double pointY)
    {
        if (slide < 0 || _overrides[slide] is not { } over)
            return null;

        int? best = null;
        var bestArea = double.MaxValue;
        var (across, down) = (ThemePreviewBox.AcrossOf(Canvas), ThemePreviewBox.DownOf(Canvas));

        void Consider(int index, double x, double y, double w, double h)
        {
            var area = w * h;
            if (pointX >= x * across && pointX <= (x + w) * across && pointY >= y * down && pointY <= (y + h) * down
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

    /// <summary>The box was moved or stretched: its place, in pixels of the slide, is written and the slide counts as edited.</summary>
    public void SetBoxGeometry(int slide, double x, double y, double width, double height)
    {
        if (ChosenElement(slide) is { } element)
        {
            ReplaceElement(slide, ElementIndex(slide), element with { X = x, Y = y, Width = width, Height = height });
            return;
        }

        _touched.Add(slide);

        var over = _overrides[slide]!;
        _overrides[slide] = SelectedBox < 0
            ? over with { BoxX = x, BoxY = y, BoxWidth = width, BoxHeight = height }
            : ReplaceBox(over, SelectedBox, b => b with { X = x, Y = y, Width = width, Height = height });
    }

    /// <summary>
    /// The chosen box as the canvas draws it. The canvas is the theme editor's
    /// (half the slide: 960 × 540 on a 16:9 one), so dragging, the arrows (4
    /// pixels, 1 with Ctrl or ⌘) and the handles are those of <see cref="ThemePreviewBox"/>.
    /// </summary>
    public ThemePreviewBox PreviewBox(SlideOverride over)
    {
        var (x, y, w, h) = BoxRect(over);
        return OnCanvas(x, y, w, h);
    }

    /// <summary>A place in pixels of the slide, on the canvas being designed on.</summary>
    public ThemePreviewBox OnCanvas(double x, double y, double width, double height)
    {
        var placed = Canvas.Place(x, y, width, height);
        return new ThemePreviewBox(placed.X * Scale, placed.Y * Scale, placed.Width * Scale, placed.Height * Scale)
        {
            Canvas = Canvas,
        };
    }

    /// <summary>
    /// The box was left there on the canvas: its place, in whole pixels of the
    /// slide, is written. The size of a picture or a shape keeps two decimals:
    /// resized little by little, a picture would drift out of its proportion.
    /// </summary>
    public void CommitBox(int slide, ThemePreviewBox box)
    {
        var decimals = ElementIndex(slide) >= 0 ? 2 : 0;
        SetBoxGeometry(
            slide,
            Math.Round(box.X / box.Across),
            Math.Round(box.Y / box.Down),
            Math.Round(box.Width / box.Across, decimals),
            Math.Round(box.Height / box.Down, decimals));
    }

    // ── Zoom of the canvas ───────────────────────────────────────

    /// <summary>The zoom that fits the whole canvas in the space there is, with a small margin; null when there is no space yet.</summary>
    public double? FitZoom(double availableWidth, double availableHeight) =>
        availableWidth <= 0 || availableHeight <= 0
            ? null
            : Math.Max(0.1, Math.Min(availableWidth / ThemePreviewBox.WidthOf(Canvas),
                availableHeight / ThemePreviewBox.HeightOf(Canvas)) * 0.97);

    /// <summary>«+»: ten points more, up to 300 %.</summary>
    public static double ZoomIn(double zoom) => Math.Min(3, zoom + 0.1);

    /// <summary>«−»: ten points less, down to 20 %.</summary>
    public static double ZoomOut(double zoom) => Math.Max(0.2, zoom - 0.1);

    /// <summary>What the label beside the zoom buttons says.</summary>
    public static string ZoomText(double zoom) => $"{zoom * 100:0}%";

    /// <summary>The numbers the box fields show for a box on the canvas: pixels of the 1920 × 1080 it is kept over.</summary>
    public static (double X, double Y, double Width, double Height, double Percent) BoxInfo(ThemePreviewBox box) =>
        (Math.Round(box.X / box.Across), Math.Round(box.Y / box.Down),
            Math.Round(box.Width / box.Across), Math.Round(box.Height / box.Down),
            Math.Round(box.Width / box.CanvasWidth * 100));

    /// <summary>
    /// The box resized to a percentage of the screen, keeping its current
    /// centre so stepping 80 → 81 → 82 % grows it in place instead of
    /// snapping back to the middle of the slide. In canvas pixels.
    /// </summary>
    public static ThemePreviewBox ResizeToPercent(ThemePreviewBox box, double percentField)
    {
        var percent = Math.Clamp(percentField / 100, 0.1, 1);
        var w = box.CanvasWidth * percent;
        var h = box.CanvasHeight * percent;
        return (box with { Width = w, Height = h }).MovedTo(
            box.X + box.Width / 2 - w / 2, box.Y + box.Height / 2 - h / 2);
    }

    /// <summary><paramref name="box"/> with the X / Y / width / height typed (in pixels of the slide), kept inside the canvas.</summary>
    public static ThemePreviewBox FromTypedFields(ThemePreviewBox box, double x, double y, double width, double height) =>
        (box with
        {
            Width = Math.Clamp(width * box.Across, 20, box.CanvasWidth),
            Height = Math.Clamp(height * box.Down, 20, box.CanvasHeight),
        }).MovedTo(x * box.Across, y * box.Down);

    /// <summary>
    /// Where a box goes for one of the alignment buttons («HL», «HC», «HR», «VT», «VC», «VB»,
    /// «CC»); an unknown name leaves it where it is.
    /// </summary>
    public static ThemePreviewBox AlignBox(string? tag, ThemePreviewBox box) => tag switch
    {
        "HL" => box with { X = 0 },
        "HC" => box.CenteredAcross(),
        "HR" => box with { X = box.CanvasWidth - box.Width },
        "VT" => box with { Y = 0 },
        "VC" => box.CenteredDown(),
        "VB" => box with { Y = box.CanvasHeight - box.Height },
        "CC" => box.CenteredAcross().CenteredDown(),
        _ => box,
    };

    // ── Actions ──────────────────────────────────────────────────

    /// <summary>
    /// Gives every slide the design of this one. The extra boxes are words belonging to
    /// one slide — copying them everywhere would stamp "Serie: …" across the whole song —
    /// so each slide keeps its own, as it does its pictures and shapes and its own
    /// background, which are not format either. A slide under the theme has no format to hand out;
    /// the button then means "put them all back under the theme".
    /// </summary>
    public void ApplyToAll(int slide)
    {
        var source = _overrides[slide];

        // A sermon's format goes only to the slides of the same kind (a title
        // to the titles, a verse to the verses), keeping their words.
        if (IsSermon)
        {
            var label = _working[slide].Label;
            for (var i = 0; i < _overrides.Count; i++)
            {
                if (i == slide || !SlideFormats.SameKind(label, _working[i].Label))
                    continue;
                _overrides[i] = CopyFormatKeeping(source, _overrides[i]);
                _touched.Add(i);
            }

            return;
        }

        for (var i = 0; i < _overrides.Count; i++)
        {
            var own = _overrides[i];
            _overrides[i] = KeepOwn(source is null ? null : source with { Boxes = own?.Boxes }, own);
            _touched.Add(i);
        }
    }

    /// <summary>
    /// <paramref name="design"/> with the pictures, the shapes and the background
    /// of <paramref name="own"/>, which are the slide's and not format: no change
    /// of look takes them away. Null when nothing is left.
    /// </summary>
    private static SlideOverride? KeepOwn(SlideOverride? design, SlideOverride? own)
    {
        var kept = (design ?? new SlideOverride()) with { Elements = own?.Elements, BackgroundMediaId = own?.BackgroundMediaId };
        return kept.IsEmpty ? null : kept;
    }

    /// <summary>
    /// Puts the slide back under the theme's control, dropping its own design.
    /// A sermon's slide goes back to its format instead (title, points,
    /// verse…), keeping its words; a verse in the Bible's look, to the Bible theme.
    /// Its pictures, shapes, own background and the boxes and codes put by hand
    /// stay in every case: they are not format, and there is no way back here.
    /// </summary>
    public SlideOverride ResetSlide(int slide)
    {
        SelectedBox = -1;
        if (IsSermon
            && SermonSlides.Restore(_working[slide].Label, _overrides[slide], _theme.TextColor, SermonDesign.Of(_theme))
                is { } restored)
        {
            if (restored.Verses is { Look: VerseLook.Bible })
            {
                restored = WithBoxes(restored, AddedBoxes(_overrides[slide]));
                SetSlideDesign(slide, restored);
                _overrides[slide] = EnsureBox(slide, restored);
            }
            else
            {
                _overrides[slide] = restored;
                _touched.Add(slide);
            }

            return _overrides[slide]!;
        }

        // On its section too: a slide that is not touched is saved as it came,
        // and a design saved before would come back.
        var own = _overrides[slide];
        var written = (own?.TextBoxes ?? []).Where(b => !b.SecondVersion && !string.IsNullOrWhiteSpace(b.Text)).ToList();
        SetSlideDesign(slide, WithBoxes(KeepOwn(null, own), written));
        _overrides[slide] = EnsureBox(slide, _overrides[slide]);
        return _overrides[slide]!;
    }

    /// <summary>Writes the texts and the designs of the slides the operator worked on into the song.</summary>
    public void Save()
    {
        var keep = new List<SongSection>();
        for (var i = 0; i < _working.Count; i++)
        {
            var section = _working[i];
            var text = _texts[i].Trim();
            if (text.Length == 0 && _added.Contains(section)
                && (_overrides[i]?.TextBoxes.All(b => string.IsNullOrWhiteSpace(b.Text)) ?? true)
                && (_overrides[i]?.FreeElements.Count ?? 0) == 0)
                continue; // a new slide left empty is not kept

            // A song keeps its words when its box is left empty; a sermon's
            // slide may well end up with none.
            if (text.Length > 0 || IsSermon)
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
