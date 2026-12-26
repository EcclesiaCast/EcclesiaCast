using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.Views;

/// <summary>
/// The sermon editor's «Versículos»: the Bible passages of the sermon and
/// their slides, to see them, correct one, take them out, add another
/// passage, extend one and switch between the sermon's look and the Bible's.
/// Also «Copiar formato» / «Pegar formato» on the slide list.
/// </summary>
public partial class SongDesignerWindow
{
    /// <summary>A line of the list: a passage, or one of its slides under it.</summary>
    public sealed record VerseRow(string Text, string Key, int Slide, bool IsPassage)
    {
        public Thickness Indent => IsPassage ? new Thickness(0, 4, 0, 1) : new Thickness(14, 0, 0, 0);

        public FontWeight Weight => IsPassage ? FontWeights.SemiBold : FontWeights.Normal;

        public Brush Brush => IsPassage ? Brushes.White : new SolidColorBrush(Color.FromRgb(0xB9, 0xC6, 0xDE));
    }

    private bool _listingVerses;

    /// <summary>Sets up the tab and the slide list's right click. Sermons only.</summary>
    private void SetUpVerses()
    {
        if (!_song.IsSermon)
            return;

        AddPassageButton.IsEnabled = _look?.HasBible == true;
        if (_look?.HasBible != true)
            AddPassageButton.ToolTip = "No hay una Biblia instalada";

        // Verse slides made before the passages were kept are read back from
        // their reference. Copies: the song is only touched on «Guardar».
        // Verses in two versions of the 1.6.1 tests get their second version in
        // a box of its own, to give each version its letter (tanda N).
        var adopted = SermonVerses.Adopt(_working.Select(s => s.Label).ToList(), _overrides);
        for (var i = 0; i < adopted.Count; i++)
        {
            var unfolded = SermonVerses.Unfold(adopted[i], _theme.TextColor);
            if (!ReferenceEquals(unfolded, _overrides[i]))
                SetSlideDesign(i, unfolded);
        }

        ListVerses();
    }

    private IReadOnlyList<SermonPassage> CurrentPassages() => SermonVerses.Passages(_overrides);

    /// <summary>Fills the list again, keeping the line that was chosen when it is still there.</summary>
    private void ListVerses(string? keepKey = null, int keepSlide = -1)
    {
        if (!_song.IsSermon)
            return;

        var chosen = VersesList.SelectedItem as VerseRow;
        keepKey ??= chosen?.Key;
        if (keepSlide < 0 && chosen is { IsPassage: false })
            keepSlide = chosen.Slide;

        var rows = new List<VerseRow>();

        // A slide of the format «Versículo» still without its passage says how to fill it.
        if (Selected >= 0 && Selected < _working.Count
            && SermonVerses.IsUnfilled(_working[Selected].Label, _texts[Selected], _overrides[Selected]))
        {
            rows.Add(new VerseRow("Esta diapositiva de versículo todavía no tiene pasaje. «➕ Agregar pasaje…» "
                                  + "pone los versículos en su lugar.", string.Empty, -1, false));
        }

        foreach (var passage in CurrentPassages())
        {
            var look = passage.Look == VerseLook.Bible ? "formato de la Biblia" : "formato del sermón";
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

        _listingVerses = true;
        VersesList.ItemsSource = rows;
        VersesList.SelectedItem =
            rows.FirstOrDefault(r => r.Key == keepKey && !r.IsPassage && r.Slide == keepSlide)
            ?? rows.FirstOrDefault(r => r.Key == keepKey && r.IsPassage);
        _listingVerses = false;

        if (rows.Count == 0)
        {
            VersesList.ItemsSource = new[]
            {
                new VerseRow("Este sermón todavía no tiene versículos de la Biblia. «➕ Agregar pasaje…» los suma.",
                    string.Empty, -1, false),
            };
        }

        UpdateVerseButtons();
    }

    private SermonPassage? ChosenPassage =>
        VersesList.SelectedItem is VerseRow { Key.Length: > 0 } row
            ? CurrentPassages().FirstOrDefault(p => p.Key == row.Key)
            : null;

    private void UpdateVerseButtons()
    {
        var passage = ChosenPassage;
        var has = passage is not null;
        var bible = _look?.HasBible == true;
        RemoveVersesButton.IsEnabled = has;
        ChangePassageButton.IsEnabled = has && bible;
        OneBeforeButton.IsEnabled = has && bible;
        OneAfterButton.IsEnabled = has && bible;
        SermonLookRadio.IsEnabled = has;
        BibleLookRadio.IsEnabled = has && _look?.BibleTheme is not null;

        _listingVerses = true;
        SermonLookRadio.IsChecked = passage?.Look == VerseLook.Sermon;
        BibleLookRadio.IsChecked = passage?.Look == VerseLook.Bible;
        _listingVerses = false;
    }

    /// <summary>
    /// The «Versículos» tab is there only on a verse slide: one with its
    /// passage, or one of the format «Versículo» still waiting for it (to
    /// fill it from the tab). Leaving one for another kind goes back to
    /// «Texto». On a verse, the list goes to that slide.
    /// </summary>
    private void ShowVersesTabFor(int index)
    {
        if (!_song.IsSermon)
            return;

        var here = index >= 0 && index < _overrides.Count;
        var verse = here && SermonVerses.IsVerseSlide(_working[index].Label, _overrides[index]);
        if (!verse && VersesSectionPill.IsChecked == true)
            TextSectionPill.IsChecked = true;
        VersesSectionPill.Visibility = verse ? Visibility.Visible : Visibility.Collapsed;

        if (verse && !_listingVerses && !_followingVerses)
            ListVerses(_overrides[index]?.Verses?.Passage, _overrides[index]?.Verses is null ? -1 : index);
    }

    private void VersesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_listingVerses)
            return;

        UpdateVerseButtons();
        if (VersesList.SelectedItem is VerseRow { Slide: >= 0 } row && row.Slide < _thumbs.Count)
        {
            // The line chosen here stays chosen (a passage stays the passage).
            _followingVerses = true;
            try
            {
                SlidesList.SelectedIndex = row.Slide;
            }
            finally
            {
                _followingVerses = false;
            }
            SlidesList.ScrollIntoView(SlidesList.SelectedItem);
        }
    }

    /// <summary>The slide list is following a line chosen in «Versículos».</summary>
    private bool _followingVerses;

    // ── Agregar, sacar, extender ─────────────────────────────────

    private void AddPassage_Click(object sender, RoutedEventArgs e) => AskForPassage();

    /// <summary>
    /// «➕ Agregar pasaje…», and «Versículos de la Biblia…» of «➕ Nueva
    /// diapositiva»: asks for the passage (also how many a slide, the look
    /// and a second version) and puts its slides after the chosen one. On a
    /// slide of the format «Versículo» still without its passage, they go in
    /// its place. False when nothing was added.
    /// </summary>
    private bool AskForPassage()
    {
        if (_look is not { HasBible: true } look)
            return false;
        if (_editing)
            CommitEdit();

        if (look.AskVerses!("Versículos de la Biblia", "Pasaje (por ejemplo Juan 2:3-7 o Salmo 23):",
                new VersesRequest(string.Empty), true) is not { } asked
            || look.ReadPassage!(asked.Passage) is not { } reference)
        {
            return false;
        }

        var version = string.IsNullOrWhiteSpace(asked.Version) ? look.Version : asked.Version;
        var verses = VersesFor(reference, version);
        if (verses.Count == 0)
            return false;

        var slides = MakeVerseSlides(reference, verses, asked.PerSlide, asked.Look, version, null, asked.Second);
        var fills = Selected >= 0 && Selected < _working.Count
                    && SermonVerses.IsUnfilled(_working[Selected].Label, _texts[Selected], _overrides[Selected]);
        var at = Selected < 0 ? _working.Count : fills ? Selected : Selected + 1;
        if (fills)
        {
            // What was put on it goes to the slide that takes its place.
            slides[0].SetOverride(SermonVerses.InPlaceOf(_overrides[Selected], slides[0].GetOverride()));
            RemoveSlides([Selected]);
        }

        InsertSlides(at, slides);
        ListVerses(slides[0].GetOverride()!.Verses!.Passage, at);
        return true;
    }

    /// <summary>
    /// The slides of some verses, in the sermon's design, with the same
    /// verses of a <paramref name="second"/> version when one is given and
    /// that Bible has them.
    /// </summary>
    private IReadOnlyList<SongSection> MakeVerseSlides(
        Core.Bible.BibleReference reference, IReadOnlyList<Core.Abstractions.BibleVerseResult> verses, int perSlide,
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
                slide.SetOverride(SlideFormats.KeepOwn(
                    sample.Verses?.Look == look ? SlideFormats.CopyFormat(sample, own) : own, sample));
            }
        }

        return slides;
    }

    /// <summary>
    /// The verses of a passage in a version (its abbreviation): the Bible in
    /// use when it is that one or none is said, and also when that Bible is
    /// no longer installed, so a passage can still be extended.
    /// </summary>
    private IReadOnlyList<Core.Abstractions.BibleVerseResult> VersesFor(Core.Bible.BibleReference reference, string? version)
    {
        var look = _look!;
        if (!string.IsNullOrWhiteSpace(version) && version != look.Version && look.GetVersesIn is { } getIn
            && getIn(reference, version) is { Count: > 0 } verses)
        {
            return verses;
        }

        return look.GetVerses!(reference);
    }

    /// <summary>The whole passage, or only the slide chosen under it.</summary>
    private void RemoveVerses_Click(object sender, RoutedEventArgs e)
    {
        if (VersesList.SelectedItem is not VerseRow { Key.Length: > 0 } row || ChosenPassage is not { } passage)
            return;
        if (_editing)
            CommitEdit();

        RemoveSlides(row.IsPassage ? passage.Slides : [row.Slide]);
        ListVerses(passage.Key);
    }

    /// <summary>
    /// «✏ Editar pasaje…» (or a double click on the passage): its reference,
    /// how many verses go on each slide and its look, as when it was added.
    /// The slides already there stay as they are; the verses missing from the
    /// new range are added (also the ones whose slide was taken out) and the
    /// ones left outside go. Another number of verses a slide makes them again.
    /// </summary>
    private void ChangePassage_Click(object sender, RoutedEventArgs e) => EditPassage();

    private void VersesList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (VersesList.SelectedItem is VerseRow { IsPassage: true, Key.Length: > 0 })
            EditPassage();
    }

    private void EditPassage()
    {
        if (_look is not { HasBible: true } look || ChosenPassage is not { } passage)
            return;
        if (_editing)
            CommitEdit();

        var asked = look.AskVerses!("Editar el pasaje",
            $"Escribí el pasaje como lo querés. Hoy es {passage.Reference}: por ejemplo "
            + $"«{passage.BookName} {passage.Chapter}:{Math.Max(1, passage.First - 2)}-{passage.Last + 2}» suma dos versículos antes y dos después. "
            + "Lo que ya tiene queda como está.",
            new VersesRequest(passage.Reference, passage.PerSlide, passage.Look, passage.SecondVersion,
                passage.Version ?? look.Version), true);
        if (asked is null || look.ReadPassage!(asked.Passage) is not { } wanted)
            return;

        if (wanted.BookNumber != passage.BookNumber || wanted.Chapter != passage.Chapter)
        {
            Notice.Show($"«{asked.Passage}» es de otro capítulo. Para sumarlo usá «➕ Agregar pasaje…».",
                "Editar el pasaje");
            return;
        }

        // A verse left outside takes its slide with it: not without saying what was on it.
        if (SermonVerses.LostBy(passage.Slides.Select(i => _overrides[i]).ToList(), wanted) is { } lost && !ConfirmLosing(passage, lost))
            return;

        // Another number of verses a slide, another version or another second
        // version: the slides are made again, in the look asked, with the
        // letter of each version as the passage had it. Also with none of its
        // verses left: what was put on each slide goes to the one in its place.
        var sample = _overrides[passage.StartsAt]!.Verses!;
        var version = string.IsNullOrWhiteSpace(asked.Version) ? sample.Version ?? look.Version : asked.Version;
        var edit = SermonVerses.Reshape(passage, _overrides, wanted);
        if (edit?.Replaces(passage) == true || asked.PerSlide != passage.PerSlide || !SameVersion(asked.Second, passage.SecondVersion)
            || !SameVersion(version, sample.Version ?? look.Version))
        {
            var verses = VersesFor(wanted, version);
            if (verses.Count == 0)
                return;
            var slides = MakeVerseSlides(wanted, verses, asked.PerSlide, asked.Look, version, passage.Key,
                SameVersion(asked.Second, version) ? null : asked.Second, _overrides[passage.StartsAt]);
            SermonVerses.CarryOver(passage.Slides.Select(i => _overrides[i]).ToList(), slides);
            var at = passage.StartsAt;
            RemoveSlides(passage.Slides);
            InsertSlides(at, slides);
            ListVerses(passage.Key);
            return;
        }

        if (edit is { IsNothing: false })
            ApplyEdit(passage, edit);

        if (asked.Look != passage.Look && CurrentPassages().FirstOrDefault(p => p.Key == passage.Key) is { } now)
            Relook(now, asked.Look);
        ListVerses(passage.Key);
    }

    private static bool ConfirmLosing(SermonPassage passage, LostWithPassage lost)
    {
        var things = new List<string>();
        if (lost.Qr)
            things.Add("un código QR");
        if (lost.Elements)
            things.Add("imágenes o figuras");
        if (lost.Boxes)
            things.Add("cuadros de texto");
        var verses = lost.Verses.First == lost.Verses.Last ? $"{lost.Verses.First}" : $"{lost.Verses.First}-{lost.Verses.Last}";
        return Notice.Confirm(
            $"{passage.BookName} {passage.Chapter}:{verses} queda afuera del pasaje nuevo, y su diapositiva tiene cosas que "
            + $"agregaste vos: {string.Join(", ", things)}.\n\nSi seguís, se van con ella.",
            "Cambiar igual", "Cancelar", "Editar el pasaje", destructive: true);
    }

    private static bool SameVersion(string? a, string? b) =>
        string.Equals(string.IsNullOrWhiteSpace(a) ? null : a, string.IsNullOrWhiteSpace(b) ? null : b,
            StringComparison.Ordinal);

    private void OneBefore_Click(object sender, RoutedEventArgs e) => Widen(after: false);

    private void OneAfter_Click(object sender, RoutedEventArgs e) => Widen(after: true);

    /// <summary>
    /// One verse more: the closest one missing inside the passage on that
    /// side of the chosen slide (a slide taken out comes back), and only when
    /// none is missing, the next one outside the passage.
    /// </summary>
    private void Widen(bool after)
    {
        if (_look is not { HasBible: true } look || ChosenPassage is not { } passage)
            return;
        if (_editing)
            CommitEdit();

        var from = VersesList.SelectedItem is VerseRow { IsPassage: false } row ? row.Slide : -1;
        if (SermonVerses.NearestGap(passage, _overrides, from, after) is { } gap
            && VersesFor(gap.Verses, passage.Version).Count > 0)
        {
            ApplyEdit(passage, new PassageEdit([gap], []));
            ListVerses(passage.Key, gap.At);
            return;
        }

        // Only the verse outside: a hole on the other side is not this button's.
        var wanted = passage.Widened(after ? 0 : 1, after ? 1 : 0);
        if (SermonVerses.Reshape(passage, _overrides, wanted) is not { } edit
            || !ApplyEdit(passage, edit with
            {
                Add = edit.Add.Where(g => after ? g.Verses.VerseStart > passage.Last : g.Verses.VerseEnd < passage.First).ToList(),
            }))
        {
            Notice.Show($"{passage.BookName} {passage.Chapter} no tiene más versículos de ese lado.", "Extender el pasaje");
            return;
        }

        ListVerses(passage.Key);
    }

    /// <summary>
    /// Puts in the verses missing (made like the rest of the passage: as many
    /// on each slide and in the same look) and takes out the slides left with
    /// none. False when nothing changed: the chapter has no such verses.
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
    /// The chosen passage in the sermon's look or the Bible's: its slides are
    /// made again in that look. Their words stay (they are the slide's text),
    /// and a reference corrected by hand goes along into the sermon's box.
    /// </summary>
    private void VerseLook_Checked(object sender, RoutedEventArgs e)
    {
        if (_listingVerses || ChosenPassage is not { } passage)
            return;

        var look = BibleLookRadio.IsChecked == true ? VerseLook.Bible : VerseLook.Sermon;
        if (look == passage.Look)
            return;
        if (_editing)
            CommitEdit();

        Relook(passage, look);
        ListVerses(passage.Key);
    }

    private void Relook(SermonPassage passage, VerseLook look)
    {
        var design = SermonDesign.Of(_theme);
        foreach (var i in passage.Slides)
            SetSlideDesign(i, SermonVerses.Relook(_overrides[i], look, _theme.TextColor, design));

        ReloadSelected();
    }

    // ── Copiar y pegar formato ───────────────────────────────────

    /// <summary>A sermon's right click on a slide of the list: «Copiar formato» and «Pegar formato».</summary>
    private void AddFormatItems(ContextMenu menu)
    {
        var label = _working[Selected].Label;
        var copy = new MenuItem { Header = new TextBlock { Text = $"Copiar formato de «{label}»" } };
        copy.Click += (_, _) => CopyFormat();
        menu.Items.Add(copy);

        var kind = SlideFormatClipboard.KindName;
        var fits = SlideFormatClipboard.FitsOn(label);
        var paste = new MenuItem
        {
            Header = new TextBlock
            {
                Text = kind is null ? "Pegar formato" : fits ? $"Pegar formato de «{kind}»" : $"Pegar formato (es de «{kind}»)",
            },
            IsEnabled = fits,
        };
        paste.Click += (_, _) => PasteFormat([Selected]);
        menu.Items.Add(paste);

        if (kind is not null)
        {
            var all = new MenuItem { Header = new TextBlock { Text = $"Pegar formato en todas las de «{kind}»" } };
            all.Click += (_, _) => PasteFormat(Enumerable.Range(0, _working.Count)
                .Where(i => SlideFormatClipboard.FitsOn(_working[i].Label)).ToList());
            menu.Items.Add(all);
        }
    }

    private void CopyFormat()
    {
        if (Selected < 0)
            return;
        if (_editing)
            CommitEdit();
        SlideFormatClipboard.Copy(_working[Selected].Label, _overrides[Selected]);
    }

    /// <summary>The copied format on these slides (the ones of another kind are skipped), keeping their words.</summary>
    private void PasteFormat(IReadOnlyList<int> slides)
    {
        if (SlideFormatClipboard.Current is not { } copied)
            return;
        if (_editing)
            CommitEdit();

        foreach (var i in slides.Where(i => SlideFormats.SameKind(copied.Label, _working[i].Label)))
            SetSlideDesign(i, SlideFormats.CopyFormat(copied.Format, _overrides[i]));

        ReloadSelected();
        ListVerses();
    }

    // ── Cambios en la lista de diapositivas ──────────────────────

    /// <summary>
    /// Gives a slide a whole new design (a look, a pasted format, a verse read
    /// back): a copy of its section carries it, so «Cancelar» leaves the song
    /// as it was and «Guardar» keeps it even if the slide is not touched again.
    /// </summary>
    private void SetSlideDesign(int index, SlideOverride? design)
    {
        var old = _working[index];
        var copy = new SongSection { Id = old.Id, SongId = old.SongId, Order = old.Order, Label = old.Label, Text = old.Text };
        copy.SetOverride(design);
        _working[index] = copy;
        _overrides[index] = design;
        _touched.Remove(index);
        if (index < _thumbs.Count)
            _thumbs[index].Slide = BuildSlide(index);
    }

    /// <summary>The slide being edited drawn again from its design, with its box ready to move.</summary>
    private void ReloadSelected()
    {
        if (Selected < 0)
            return;
        _selectedBox = -1;
        _selectedElement = -1;
        _overrides[Selected] = EnsureBox(Selected, _overrides[Selected]);
        RebuildBoxPicker();
        LoadControls(_overrides[Selected]!);
        RefreshSelected();
    }

    /// <summary>Ready-made slides at a place of the list, without opening one to write.</summary>
    private void InsertSlides(int at, IReadOnlyList<SongSection> sections)
    {
        at = Math.Clamp(at, 0, _working.Count);
        ShiftTouched(at, sections.Count);
        for (var k = 0; k < sections.Count; k++)
        {
            _working.Insert(at + k, sections[k]);
            _texts.Insert(at + k, sections[k].Text);
            _overrides.Insert(at + k, sections[k].GetOverride());
            _thumbs.Insert(at + k, new Thumb(sections[k].Label, BuildSlide(at + k)));
        }

        SlidesList.SelectedIndex = at;
        SlidesList.ScrollIntoView(SlidesList.SelectedItem);
    }

    /// <summary>Takes slides out of the list (they go on «Guardar»).</summary>
    private void RemoveSlides(IEnumerable<int> slides)
    {
        var chosen = Selected;
        foreach (var i in slides.Distinct().OrderByDescending(i => i))
        {
            if (i < 0 || i >= _working.Count)
                continue;
            _working.RemoveAt(i);
            _texts.RemoveAt(i);
            _overrides.RemoveAt(i);
            _thumbs.RemoveAt(i);
            _touched.Remove(i);
            ShiftTouched(i + 1, -1);
            if (i < chosen)
                chosen--;
        }

        SlidesList.SelectedIndex = _thumbs.Count == 0 ? -1 : Math.Clamp(chosen, 0, _thumbs.Count - 1);
        if (_thumbs.Count == 0)
        {
            Preview.Slide = null;
            GhostLayer.Children.Clear();
        }
    }

    /// <summary>The «edited» marks of the slides from <paramref name="from"/> on move with them.</summary>
    private void ShiftTouched(int from, int by)
    {
        var shifted = _touched.Select(i => i >= from ? i + by : i).ToList();
        _touched.Clear();
        _touched.UnionWith(shifted);
    }
}
