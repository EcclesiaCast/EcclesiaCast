using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>A line of the «Versículos» list: a passage, or one of its slides under it (WPF's VerseRow).</summary>
public sealed record VerseRow(string Text, string Key, int Slide, bool IsPassage);

/// <summary>The lines of the «Versículos» list and the one chosen among them (null: none).</summary>
public sealed record VerseList(IReadOnlyList<VerseRow> Rows, VerseRow? Chosen);

/// <summary>Which buttons of the «Versículos» tab work for the line chosen, and which look is ticked.</summary>
public sealed record VerseButtons(
    bool Remove, bool Change, bool OneBefore, bool OneAfter, bool SermonLook, bool BibleLook, VerseLook? Ticked);

/// <summary>
/// What a change to the slide list leaves: the slide to choose and, when it
/// was a passage's, the passage and the slide to keep chosen in its list.
/// </summary>
public sealed record ListChange(int Selected, string? PassageKey = null, int PassageSlide = -1);

/// <summary>
/// The sermon editor's «Versículos» (WPF's SongDesignerWindow.Verses.cs): the
/// passages of the sermon and their slides, adding, taking out, editing and
/// extending one, the look of a passage, «Copiar formato» and «Pegar formato»,
/// and the changes to the slide list that go with them (Duplicar, Eliminar,
/// moving a slide). The window only asks and draws again.
/// </summary>
public sealed partial class SongDesignerViewModel
{
    /// <summary>The slide chosen while a change is made; the change leaves it where it belongs (WPF's list selection).</summary>
    private int _cursor;

    /// <summary>
    /// Verse slides made before the passages were kept are read back from their
    /// reference, and a verse in two versions gets its second version in a box
    /// of its own. Copies: the song is only touched on «Guardar».
    /// </summary>
    private void AdoptVerses()
    {
        if (!_song.IsSermon)
            return;

        var adopted = SermonVerses.Adopt(_working.Select(s => s.Label).ToList(), _overrides);
        for (var i = 0; i < adopted.Count; i++)
        {
            var unfolded = SermonVerses.Unfold(adopted[i], _theme.TextColor);
            if (!ReferenceEquals(unfolded, _overrides[i]))
                SetSlideDesign(i, unfolded);
        }
    }

    /// <summary>The passages the sermon has now, in order.</summary>
    public IReadOnlyList<SermonPassage> Passages => SermonVerses.Passages(_overrides);

    /// <summary>Verses can be added from here: the editor came with a Bible.</summary>
    public bool HasBible => _look?.HasBible == true;

    /// <summary>The passage a line belongs to; null for none.</summary>
    public SermonPassage? PassageOf(VerseRow? row) =>
        row is { Key.Length: > 0 } ? Passages.FirstOrDefault(p => p.Key == row.Key) : null;

    /// <summary>
    /// The «Versículos» tab is there only on a verse slide: one with its
    /// passage, or one of the format «Versículo» still waiting for it (to fill
    /// it from the tab).
    /// </summary>
    public bool ShowsVersesTab(int slide) =>
        _song.IsSermon && slide >= 0 && slide < _overrides.Count
        && SermonVerses.IsVerseSlide(_working[slide].Label, _overrides[slide]);

    /// <summary>The slide a verse slide's tab goes to: its passage and itself (-1: only the passage).</summary>
    public (string? Passage, int Slide) VerseSlideKey(int slide) =>
        (_overrides[slide]?.Verses?.Passage, _overrides[slide]?.Verses is null ? -1 : slide);

    /// <summary>
    /// The lines of the list, keeping the one that was chosen when it is still
    /// there (<paramref name="keepKey"/> and <paramref name="keepSlide"/> say
    /// which; without them, <paramref name="chosen"/>).
    /// </summary>
    public VerseList ListVerses(int selected, VerseRow? chosen, string? keepKey = null, int keepSlide = -1)
    {
        keepKey ??= chosen?.Key;
        if (keepSlide < 0 && chosen is { IsPassage: false })
            keepSlide = chosen.Slide;

        var rows = new List<VerseRow>();

        // A slide of the format «Versículo» still without its passage says how to fill it.
        if (selected >= 0 && selected < _working.Count
            && SermonVerses.IsUnfilled(_working[selected].Label, _texts[selected], _overrides[selected]))
        {
            rows.Add(new VerseRow(Textos.DisenoCancion_Versiculos_SinPasaje, string.Empty, -1, false));
        }

        foreach (var passage in Passages)
        {
            var look = passage.Look == VerseLook.Bible
                ? Textos.DisenoCancion_Versiculos_LookBiblia
                : Textos.DisenoCancion_Versiculos_LookSermon;
            var versions = passage.Versions.Length > 0 ? $"  ·  {passage.Versions}" : string.Empty;
            rows.Add(new VerseRow($"{passage.Reference}{versions}  ·  {look}", passage.Key, passage.StartsAt, true));
            foreach (var slide in passage.Slides)
            {
                var verses = _overrides[slide]!.Verses!;
                var numbers = verses.First == verses.Last ? $"{verses.First}" : $"{verses.First}-{verses.Last}";
                var text = _texts[slide].Replace('\n', ' ').Trim();
                if (text.Length > 46)
                    text = text[..45].TrimEnd() + "…";
                rows.Add(new VerseRow($"{verses.Chapter}:{numbers}  {text}", passage.Key, slide, false));
            }
        }

        var now = rows.FirstOrDefault(r => r.Key == keepKey && !r.IsPassage && r.Slide == keepSlide)
                  ?? rows.FirstOrDefault(r => r.Key == keepKey && r.IsPassage);

        if (rows.Count == 0)
            rows.Add(new VerseRow(Textos.DisenoCancion_Versiculos_SinVersiculos, string.Empty, -1, false));

        return new VerseList(rows, now);
    }

    /// <summary>Which buttons of the tab work for the line chosen.</summary>
    public VerseButtons ButtonsFor(VerseRow? chosen)
    {
        var passage = PassageOf(chosen);
        var has = passage is not null;
        var bible = HasBible;
        return new VerseButtons(
            Remove: has, Change: has && bible, OneBefore: has && bible, OneAfter: has && bible,
            SermonLook: has, BibleLook: has && _look?.BibleTheme is not null, Ticked: passage?.Look);
    }

    // ── Agregar, sacar, extender ─────────────────────────────────

    /// <summary>
    /// «➕ Agregar pasaje…», and «Versículos de la Biblia…» of «➕ Nueva
    /// diapositiva»: asks for the passage (also how many a slide, the look and
    /// a second version) and puts its slides after <paramref name="selected"/>.
    /// On a slide of the format «Versículo» still without its passage, they go
    /// in its place. Null when nothing was added.
    /// </summary>
    public ListChange? AddPassage(int selected)
    {
        if (_look is not { HasBible: true } look)
            return null;

        if (look.AskVerses!(Textos.Sermones_Versiculos_Titulo, Textos.Sermones_Versiculos_Pasaje,
                new VersesRequest(string.Empty), true) is not { } asked
            || look.ReadPassage!(asked.Passage) is not { } reference)
        {
            return null;
        }

        var version = string.IsNullOrWhiteSpace(asked.Version) ? look.Version : asked.Version;
        var verses = VersesFor(reference, version);
        if (verses.Count == 0)
            return null;

        _cursor = selected;
        var slides = MakeVerseSlides(reference, verses, asked.PerSlide, asked.Look, version, null, asked.Second);
        var fills = selected >= 0 && selected < _working.Count
                    && SermonVerses.IsUnfilled(_working[selected].Label, _texts[selected], _overrides[selected]);
        var at = selected < 0 ? _working.Count : fills ? selected : selected + 1;
        if (fills)
        {
            // What was put on it (pictures, its background) goes to the slide that takes its place.
            slides[0].SetOverride(KeepOwn(slides[0].GetOverride(), _overrides[selected]));
            RemoveSlides([selected]);
        }

        InsertSlides(at, slides);
        return new ListChange(_cursor, slides[0].GetOverride()!.Verses!.Passage, at);
    }

    /// <summary>
    /// The slides of some verses, in the sermon's design, with the same verses
    /// of a <paramref name="second"/> version when one is given and that Bible has them.
    /// </summary>
    private IReadOnlyList<SongSection> MakeVerseSlides(
        BibleReference reference, IReadOnlyList<BibleVerseResult> verses, int perSlide,
        VerseLook look, string? version, string? passage, string? second, SlideOverride? sample = null)
    {
        var secondVerses = !string.IsNullOrWhiteSpace(second) && _look?.GetVersesIn is { } getIn
            ? getIn(reference, second)
            : [];
        var slides = SermonSlides.FromVerses(verses, perSlide, _theme.TextColor, SermonDesign.Of(_theme), look, version,
            passage, secondVerses.Count > 0 ? second : null, secondVerses);

        // Verses added to a passage look like its other slides: the letter of
        // each version, the places and the colours (tanda N). Its pictures and
        // its own background go on them too, also when the look changes.
        if (sample is not null)
        {
            foreach (var slide in slides)
            {
                var own = slide.GetOverride();
                slide.SetOverride(KeepOwn(sample.Verses?.Look == look ? SlideFormats.CopyFormat(sample, own) : own, sample));
            }
        }

        return slides;
    }

    /// <summary>
    /// The verses of a passage in a version (its abbreviation): the Bible in use
    /// when it is that one or none is said, and also when that Bible is no
    /// longer installed, so a passage can still be extended.
    /// </summary>
    private IReadOnlyList<BibleVerseResult> VersesFor(BibleReference reference, string? version)
    {
        var look = _look!;
        if (!string.IsNullOrWhiteSpace(version) && version != look.Version && look.GetVersesIn is { } getIn
            && getIn(reference, version) is { Count: > 0 } verses)
        {
            return verses;
        }

        return look.GetVerses!(reference);
    }

    /// <summary>The whole passage, or only the slide chosen under it («🗑 Sacar»).</summary>
    public ListChange? RemoveVerses(int selected, VerseRow? row)
    {
        if (row is not { Key.Length: > 0 } || PassageOf(row) is not { } passage)
            return null;

        _cursor = selected;
        RemoveSlides(row.IsPassage ? passage.Slides : [row.Slide]);
        return new ListChange(_cursor, passage.Key);
    }

    /// <summary>
    /// «✏ Editar pasaje…» (or a double click on the passage): its reference, how
    /// many verses go on each slide and its look, as when it was added. The
    /// slides already there stay as they are; the verses missing from the new
    /// range are added (also the ones whose slide was taken out) and the ones
    /// left outside go. Another number of verses a slide makes them again.
    /// </summary>
    public ListChange? EditPassage(int selected, VerseRow? row)
    {
        if (_look is not { HasBible: true } look || PassageOf(row) is not { } passage)
            return null;

        var asked = look.AskVerses!(Textos.DisenoCancion_Versiculos_EditarTitulo,
            string.Format(Textos.DisenoCancion_Versiculos_EditarMensaje, passage.Reference, passage.BookName,
                passage.Chapter, Math.Max(1, passage.First - 2), passage.Last + 2),
            new VersesRequest(passage.Reference, passage.PerSlide, passage.Look, passage.SecondVersion,
                passage.Version ?? look.Version), true);
        if (asked is null || look.ReadPassage!(asked.Passage) is not { } wanted)
            return null;

        if (wanted.BookNumber != passage.BookNumber || wanted.Chapter != passage.Chapter)
        {
            Notice.Show(string.Format(Textos.DisenoCancion_Versiculos_OtroCapitulo, asked.Passage),
                Textos.DisenoCancion_Versiculos_EditarTitulo);
            return null;
        }

        _cursor = selected;

        // Another number of verses a slide, another version or another second
        // version: the slides are made again, in the look asked, with the
        // letter of each version as the passage had it.
        var sample = _overrides[passage.StartsAt]!.Verses!;
        var version = string.IsNullOrWhiteSpace(asked.Version) ? sample.Version ?? look.Version : asked.Version;
        if (asked.PerSlide != passage.PerSlide || !SameVersion(asked.Second, passage.SecondVersion)
            || !SameVersion(version, sample.Version ?? look.Version))
        {
            var verses = VersesFor(wanted, version);
            if (verses.Count == 0)
                return null;
            var slides = MakeVerseSlides(wanted, verses, asked.PerSlide, asked.Look, version, passage.Key,
                SameVersion(asked.Second, version) ? null : asked.Second, _overrides[passage.StartsAt]);
            CarryOver(passage.Slides.Select(i => _overrides[i]!).ToList(), slides);
            var at = passage.StartsAt;
            RemoveSlides(passage.Slides);
            InsertSlides(at, slides);
            return new ListChange(_cursor, passage.Key);
        }

        if (SermonVerses.Reshape(passage, _overrides, wanted) is { IsNothing: false } edit)
            ApplyEdit(passage, edit);

        if (asked.Look != passage.Look && Passages.FirstOrDefault(p => p.Key == passage.Key) is { } now)
            Relook(now, asked.Look);
        return new ListChange(_cursor, passage.Key);
    }

    private static bool SameVersion(string? a, string? b) =>
        string.Equals(string.IsNullOrWhiteSpace(a) ? null : a, string.IsNullOrWhiteSpace(b) ? null : b,
            StringComparison.Ordinal);

    /// <summary>
    /// «＋1 antes» and «＋1 después»: one verse more, the closest one missing
    /// inside the passage on that side of the chosen slide (a slide taken out
    /// comes back), and only when none is missing, the next one outside the passage.
    /// </summary>
    public ListChange? Widen(int selected, VerseRow? row, bool after)
    {
        if (_look is not { HasBible: true } || PassageOf(row) is not { } passage)
            return null;

        _cursor = selected;
        var from = row is { IsPassage: false } ? row.Slide : -1;
        if (SermonVerses.NearestGap(passage, _overrides, from, after) is { } gap
            && VersesFor(gap.Verses, passage.Version).Count > 0)
        {
            ApplyEdit(passage, new PassageEdit([gap], []));
            return new ListChange(_cursor, passage.Key, gap.At);
        }

        // Only the verse outside: a hole on the other side is not this button's.
        var wanted = passage.Widened(after ? 0 : 1, after ? 1 : 0);
        if (SermonVerses.Reshape(passage, _overrides, wanted) is not { } edit
            || !ApplyEdit(passage, edit with
            {
                Add = edit.Add.Where(g => after ? g.Verses.VerseStart > passage.Last : g.Verses.VerseEnd < passage.First).ToList(),
            }))
        {
            Notice.Show(string.Format(Textos.DisenoCancion_Versiculos_SinMas, passage.BookName, passage.Chapter),
                Textos.DisenoCancion_Versiculos_ExtenderTitulo);
            return null;
        }

        return new ListChange(_cursor, passage.Key);
    }

    /// <summary>
    /// Puts in the verses missing (made like the rest of the passage: as many on
    /// each slide and in the same look) and takes out the slides left with none.
    /// False when nothing changed: the chapter has no such verses.
    /// </summary>
    private bool ApplyEdit(SermonPassage passage, PassageEdit edit)
    {
        var look = _look!;
        var sample = _overrides[passage.StartsAt]!.Verses!;
        var sampleLook = _overrides[passage.StartsAt];

        // From the end, so the places counted before stay right; on the same
        // place the slide taken out goes first, so the new one lands there.
        var steps = edit.Remove.Select(i => (At: i, Remove: true, Gap: (VerseGap?)null))
            .Concat(edit.Add.Select(g => (At: g.At, Remove: false, Gap: (VerseGap?)g)))
            .OrderByDescending(s => s.At)
            .ThenByDescending(s => s.Remove)
            .ToList();

        var changed = false;
        foreach (var step in steps)
        {
            if (step.Remove)
            {
                RemoveSlides([step.At]);
                changed = true;
                continue;
            }

            var version = sample.Version ?? look.Version;
            var verses = VersesFor(step.Gap!.Verses, version);
            if (verses.Count == 0)
                continue;
            InsertSlides(step.At, MakeVerseSlides(step.Gap.Verses, verses, passage.PerSlide, passage.Look,
                version, passage.Key, passage.SecondVersion, sampleLook));
            changed = true;
        }

        return changed;
    }

    // ── Formato del pasaje ───────────────────────────────────────

    /// <summary>
    /// The chosen passage in the sermon's look or the Bible's: its slides are made
    /// again in that look. Their words stay (they are the slide's text), and a
    /// reference corrected by hand goes along into the sermon's box. False when
    /// the passage already has it.
    /// </summary>
    public bool RelookPassage(VerseRow? row, VerseLook look)
    {
        if (PassageOf(row) is not { } passage || look == passage.Look)
            return false;

        Relook(passage, look);
        return true;
    }

    private void Relook(SermonPassage passage, VerseLook look)
    {
        var design = SermonDesign.Of(_theme);
        foreach (var i in passage.Slides)
        {
            var added = AddedBoxes(_overrides[i]);
            // Without them: in the Bible's look the first would be taken for the reference.
            SetSlideDesign(i, WithBoxes(SermonVerses.Relook(WithoutBoxes(_overrides[i], added), look, _theme.TextColor, design), added));
        }
    }

    /// <summary>
    /// The boxes put by hand on a verse slide: all but the second version and,
    /// in the sermon's look, the reference, which is the first.
    /// </summary>
    private static List<SlideTextBox> AddedBoxes(SlideOverride? over) =>
        over?.Verses is not { } verses
            ? []
            : over.TextBoxes.Where(b => !b.SecondVersion).Skip(verses.Look == VerseLook.Sermon ? 1 : 0).ToList();

    private static SlideOverride? WithoutBoxes(SlideOverride? over, List<SlideTextBox> boxes) =>
        over is null || boxes.Count == 0 ? over
            : over with { Boxes = over.TextBoxes.Where(b => !boxes.Any(x => ReferenceEquals(x, b))).ToList() };

    private static SlideOverride? WithBoxes(SlideOverride? over, List<SlideTextBox> boxes) =>
        boxes.Count == 0 ? over : (over ?? new SlideOverride()) with { Boxes = [.. over?.TextBoxes ?? [], .. boxes] };

    /// <summary>
    /// The slides of a passage made again with another number of verses on each:
    /// what was put on each old slide (pictures, shapes, its background, boxes)
    /// goes on the new ones with its verses, not only that of the first.
    /// </summary>
    private static void CarryOver(IReadOnlyList<SlideOverride> before, IReadOnlyList<SongSection> slides)
    {
        var given = new HashSet<SlideOverride>(ReferenceEqualityComparer.Instance);
        foreach (var slide in slides)
        {
            if (slide.GetOverride() is not { Verses: { } verses } design)
                continue;

            var from = before.Where(o => o.Verses!.First <= verses.Last && o.Verses.Last >= verses.First).ToList();
            if (from.Count == 0)
                continue; // verses the passage did not have: as its first slide

            var elements = from.SelectMany(o => o.FreeElements).Distinct().ToList();
            var boxes = from.Where(given.Add).SelectMany(AddedBoxes).ToList();
            slide.SetOverride(WithBoxes(design, boxes)! with
            {
                Elements = elements.Count == 0 ? null : elements,
                BackgroundMediaId = from.Select(o => o.BackgroundMediaId).FirstOrDefault(id => id is not null),
            });
        }
    }

    /// <summary>
    /// <see cref="SlideFormats.CopyFormat"/> without losing boxes: a code never
    /// takes the words of a box (nor the other way round), and the boxes put
    /// by hand stay when the verse goes to the Bible's look.
    /// </summary>
    private static SlideOverride? CopyFormatKeeping(SlideOverride? source, SlideOverride? target)
    {
        var copied = SlideFormats.CopyFormat(source, target);
        var theirs = (source?.TextBoxes ?? []).Where(b => !b.SecondVersion).ToList();
        var own = (target?.TextBoxes ?? []).Where(b => !b.SecondVersion).ToList();
        if (copied is not null)
        {
            var boxes = copied.TextBoxes.ToList();
            for (var i = 0; i < theirs.Count && i < own.Count; i++)
            {
                if (theirs[i].Qr != own[i].Qr)
                    boxes[i] = own[i];
            }

            if (boxes.Count > 0)
                copied = copied with { Boxes = boxes };
        }

        return copied?.Verses?.Look == VerseLook.Bible && target?.Verses?.Look == VerseLook.Sermon
            ? WithBoxes(copied, AddedBoxes(target).Skip(Math.Max(0, theirs.Count - 1)).ToList())
            : copied;
    }

    // ── Copiar y pegar formato ───────────────────────────────────

    /// <summary>Copies the format of a slide («Copiar formato de «Título»»), for it or another sermon's.</summary>
    public void CopyFormat(int slide)
    {
        if (slide < 0 || slide >= _working.Count)
            return;
        SlideFormatClipboard.Copy(_working[slide].Label, _overrides[slide]);
    }

    /// <summary>The slides of a kind that the format copied goes on (all those that fit).</summary>
    public IReadOnlyList<int> SlidesForPaste() =>
        Enumerable.Range(0, _working.Count).Where(i => SlideFormatClipboard.FitsOn(_working[i].Label)).ToList();

    /// <summary>The copied format on these slides (the ones of another kind are skipped), keeping their words.</summary>
    public void PasteFormat(IReadOnlyList<int> slides)
    {
        if (SlideFormatClipboard.Current is not { } copied)
            return;

        foreach (var i in slides.Where(i => i >= 0 && i < _working.Count
                                            && SlideFormats.SameKind(copied.Label, _working[i].Label)))
            SetSlideDesign(i, CopyFormatKeeping(copied.Format, _overrides[i]));
    }

    // ── La lista de diapositivas ─────────────────────────────────

    /// <summary>
    /// The menu of the right click (or Control + click) on a slide of the list,
    /// as WPF's: «Duplicar», «Eliminar» (Supr) and, on a sermon, «Copiar
    /// formato», «Pegar formato» and «Pegar formato en todas las de…». What
    /// each row does is the window's, which also redraws.
    /// </summary>
    public IReadOnlyList<MenuRow> SlideListMenu(
        int at, Action duplicate, Action delete, Action copyFormat, Action<IReadOnlyList<int>> pasteFormat)
    {
        var rows = new List<MenuRow>
        {
            new(MenuRowKind.Item, Textos.DisenoCancion_Lista_Duplicar, Click: duplicate),
            new(MenuRowKind.Item, Textos.DisenoCancion_Lista_Eliminar, Click: delete,
                Gesture: Textos.DisenoCancion_Lista_EliminarTecla),
        };
        if (!IsSermon || at < 0 || at >= _working.Count)
            return rows;

        rows.Add(MenuRow.Separator);
        var label = _working[at].Label;
        rows.Add(new MenuRow(MenuRowKind.Item, string.Format(Textos.DisenoCancion_Lista_CopiarFormatoDe, label),
            Click: copyFormat, IsName: true));

        var kind = SlideFormatClipboard.KindName;
        var fits = SlideFormatClipboard.FitsOn(label);
        rows.Add(new MenuRow(MenuRowKind.Item,
            kind is null ? Textos.Diapositivas_Sermon_PegarFormato
            : fits ? string.Format(Textos.Diapositivas_Sermon_PegarFormatoDe, kind)
            : string.Format(Textos.Diapositivas_Sermon_PegarFormatoEsDe, kind),
            Click: () => pasteFormat([at]), IsEnabled: fits, IsName: true));

        if (kind is not null)
        {
            rows.Add(new MenuRow(MenuRowKind.Item, string.Format(Textos.Diapositivas_Sermon_PegarFormatoEnTodas, kind),
                Click: () => pasteFormat(SlidesForPaste()), IsName: true));
        }

        return rows;
    }

    /// <summary>A copy of the slide right after it, with its words and its format; where it went.</summary>
    public int? DuplicateSlide(int slide)
    {
        if (slide < 0 || slide >= _working.Count)
            return null;

        var source = _working[slide];
        var copy = new SongSection { Label = source.Label, Text = _texts[slide] };

        // What was changed here is in the panel; the rest is still on the slide.
        copy.SetOverride(_touched.Contains(slide) ? Clean(_overrides[slide]) : source.GetOverride());
        _cursor = slide;
        InsertSlides(slide + 1, [copy]);
        return _cursor;
    }

    /// <summary>
    /// Takes the slide out; the one after it (or before, when it was the last)
    /// is chosen. -1 when none is left, null when there was no such slide.
    /// </summary>
    public int? DeleteSlide(int slide)
    {
        if (slide < 0 || slide >= _working.Count)
            return null;

        _cursor = slide;
        RemoveSlides([slide]);
        return _cursor;
    }

    /// <summary>Moves a slide to another place of the list, with its marks of «edited». False when nothing moved.</summary>
    public bool MoveSlide(int from, int to)
    {
        if (from == to || from < 0 || to < 0 || from >= _working.Count || to >= _working.Count)
            return false;

        Move(_working, from, to);
        Move(_texts, from, to);
        Move(_overrides, from, to);

        var moved = _touched.Select(i =>
            i == from ? to
            : from < to && i > from && i <= to ? i - 1
            : to < from && i >= to && i < from ? i + 1
            : i).ToList();
        _touched.Clear();
        _touched.UnionWith(moved);
        return true;

        static void Move<T>(List<T> list, int a, int b)
        {
            var item = list[a];
            list.RemoveAt(a);
            list.Insert(b, item);
        }
    }

    /// <summary>
    /// Ready-made slides at a place of the list, without opening one to write;
    /// the first is chosen. They are new (WPF's sections with no Id), so one
    /// left empty is not kept on «Guardar», as a duplicated empty slide in WPF.
    /// </summary>
    private void InsertSlides(int at, IReadOnlyList<SongSection> sections)
    {
        at = Math.Clamp(at, 0, _working.Count);
        ShiftTouched(at, sections.Count);
        for (var k = 0; k < sections.Count; k++)
        {
            _added.Add(sections[k]);
            _working.Insert(at + k, sections[k]);
            _texts.Insert(at + k, sections[k].Text);
            _overrides.Insert(at + k, sections[k].GetOverride());
        }

        _cursor = at;
    }

    /// <summary>Takes slides out of the list (they go on «Guardar»); the one chosen stays chosen, or the one next to it.</summary>
    private void RemoveSlides(IEnumerable<int> slides)
    {
        var chosen = _cursor;
        foreach (var i in slides.Distinct().OrderByDescending(i => i))
        {
            if (i < 0 || i >= _working.Count)
                continue;
            _working.RemoveAt(i);
            _texts.RemoveAt(i);
            _overrides.RemoveAt(i);
            _touched.Remove(i);
            ShiftTouched(i + 1, -1);
            if (i < chosen)
                chosen--;
        }

        _cursor = _working.Count == 0 ? -1 : Math.Clamp(chosen, 0, _working.Count - 1);
    }

    /// <summary>The «edited» marks of the slides from <paramref name="from"/> on move with them.</summary>
    private void ShiftTouched(int from, int by)
    {
        var shifted = _touched.Select(i => i >= from ? i + by : i).ToList();
        _touched.Clear();
        _touched.UnionWith(shifted);
    }
}
