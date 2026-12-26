using EcclesiaCast.Core.Localization;
using System.Text.RegularExpressions;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Songs;

/// <summary>
/// One passage of a sermon as the editor lists it: «Juan 2:3-7», the slides
/// that show it (their places in the sermon, in order), how many verses go
/// on each and how they look.
/// </summary>
public sealed record SermonPassage(
    string Key,
    int BookNumber,
    string BookName,
    int Chapter,
    int First,
    int Last,
    int PerSlide,
    VerseLook Look,
    string? Version,
    IReadOnlyList<int> Slides,
    string? SecondVersion = null)
{
    public string Reference => First == Last
        ? $"{BookName} {Chapter}:{First}"
        : $"{BookName} {Chapter}:{First}-{Last}";

    /// <summary>«RVR», or «RVR + NTV» with two versions; empty when the version is not known.</summary>
    public string Versions => string.IsNullOrWhiteSpace(SecondVersion)
        ? Version ?? string.Empty
        : $"{Version} + {SecondVersion}";

    /// <summary>Where verses added before the passage go: in the place of its first slide.</summary>
    public int StartsAt => Slides[0];

    /// <summary>Where verses added after the passage go: right after its last slide.</summary>
    public int EndsAfter => Slides[^1] + 1;

    /// <summary>The same chapter with <paramref name="before"/> verses more at the start and <paramref name="after"/> at the end.</summary>
    public BibleReference Widened(int before, int after) =>
        new(BookNumber, Chapter, Math.Max(1, First - Math.Max(0, before)), Last + Math.Max(0, after));
}

/// <summary>
/// What changing a passage to another range of the same chapter means: the
/// verses to fetch and put before it and after it, and the slides left with
/// no verse inside the new range.
/// </summary>
public sealed record PassageChange(BibleReference? Before, BibleReference? After, IReadOnlyList<int> Remove)
{
    public bool IsNothing => Before is null && After is null && Remove.Count == 0;
}

/// <summary>
/// Verses of a passage that no slide shows (<see cref="Verses"/>) and where
/// their slides go: before the slide at <see cref="At"/> of the sermon.
/// </summary>
public sealed record VerseGap(BibleReference Verses, int At);

/// <summary>
/// Changing a passage to another range of the same chapter: the verses to
/// fetch and put in (before it, in the holes left by slides taken out, and
/// after it) and the slides left with no verse inside the new range.
/// </summary>
public sealed record PassageEdit(IReadOnlyList<VerseGap> Add, IReadOnlyList<int> Remove)
{
    public bool IsNothing => Add.Count == 0 && Remove.Count == 0;

    /// <summary>No slide of the passage stays: it is another passage, made again as a whole.</summary>
    public bool Replaces(SermonPassage passage) => passage.Slides.All(Remove.Contains);
}

/// <summary>
/// What goes with the verse slides left out of their passage: the numbers of
/// their verses («16, 17-18»), and whether they had codes, words or pictures put by hand.
/// </summary>
public sealed record LostWithPassage(string Verses, bool Qr, bool Boxes, bool Elements);

/// <summary>
/// The verses of a sermon as passages: making their slides in one look or the
/// other, listing them, changing a passage's range and changing its look
/// without losing what was written on them.
/// </summary>
public static partial class SermonVerses
{
    /// <summary>The verse number used for «to the end of the chapter».</summary>
    public const int EndOfChapter = 999;

    /// <summary>A key for a new passage, shared by all its slides.</summary>
    public static string NewKey() => Guid.NewGuid().ToString("N")[..10];

    /// <summary>
    /// The design of one verse slide: in the sermon's look, the format
    /// «Versículo» with <paramref name="reference"/> (or the verses') in its
    /// box; in the Bible's look, nothing but the verses, since the Bible
    /// theme draws it and the reference goes as its caption.
    /// </summary>
    public static SlideOverride Dress(SlideVerses verses, string color, SermonDesign? design = null, string? reference = null,
        string? secondText = null)
    {
        if (verses.Look == VerseLook.Bible)
            return WithSecond(new SlideOverride(Verses: verses), color, secondText);

        var over = SermonSlides.Create(SermonFormat.Verse, color, design: design).GetOverride()!;
        var box = over.TextBoxes[0] with { Text = string.IsNullOrWhiteSpace(reference) ? verses.Reference : reference };
        return WithSecond(over with { Boxes = [box], Verses = verses }, color, secondText);
    }

    /// <summary>The colour of the second version in the Bible's look, as the Bible theme draws it by default.</summary>
    public const string BibleSecondColor = "#C9D4E8";

    /// <summary>
    /// The boxes put by hand on a verse slide: all but the second version and,
    /// in the sermon's look, the reference.
    /// </summary>
    public static IReadOnlyList<SlideTextBox> AddedBoxes(SlideOverride? over) =>
        over?.Verses is not { } verses ? []
        : verses.Look == VerseLook.Sermon ? BesidesReference(over)
        : over.TextBoxes.Where(b => !b.SecondVersion).ToList();

    /// <summary>The box with the reference in the sermon's look: the first of words (a code may have gone before it).</summary>
    private static SlideTextBox? ReferenceBoxOf(SlideOverride? over) =>
        over?.TextBoxes.FirstOrDefault(b => !b.SecondVersion && !b.Qr);

    private static List<SlideTextBox> BesidesReference(SlideOverride? over)
    {
        var reference = ReferenceBoxOf(over);
        return (over?.TextBoxes ?? []).Where(b => !b.SecondVersion && !ReferenceEquals(b, reference)).ToList();
    }

    /// <summary>The boxes of a slide without the second version; in the sermon's look, the reference before the others.</summary>
    internal static List<SlideTextBox> ReferenceFirst(SlideOverride? over) =>
        over?.Verses is { Look: VerseLook.Sermon } && ReferenceBoxOf(over) is { } reference
            ? [reference, .. BesidesReference(over)]
            : (over?.TextBoxes ?? []).Where(b => !b.SecondVersion).ToList();

    /// <summary><paramref name="over"/> with these boxes after its own.</summary>
    public static SlideOverride WithBoxes(SlideOverride over, IReadOnlyList<SlideTextBox> boxes) =>
        boxes.Count == 0 ? over : over with { Boxes = [.. over.TextBoxes, .. boxes] };

    /// <summary>
    /// The first slide of a passage in the place of one of the format «Versículo»
    /// that was <paramref name="waiting"/> for it: what was put on that one (its
    /// pictures, its background, the boxes besides the reference) goes on it.
    /// </summary>
    public static SlideOverride? InPlaceOf(SlideOverride? waiting, SlideOverride? verses) =>
        SlideFormats.KeepOwn(WithBoxes(verses ?? new SlideOverride(), BesidesReference(waiting)), waiting);

    /// <summary>
    /// The slides of a passage made again with another number of verses on each:
    /// what was put on each old slide (pictures, shapes, its background, boxes)
    /// goes on the new ones with its verses, not only that of the first. For
    /// another passage altogether each slide gives it to the one in its place,
    /// and those left over to the last (of several backgrounds, the first).
    /// </summary>
    public static void CarryOver(IReadOnlyList<SlideOverride?> before, IReadOnlyList<SongSection> slides)
    {
        var old = before.OfType<SlideOverride>().ToList();
        var made = slides.Where(s => s.GetOverride()?.Verses is not null).ToList();
        var another = !made.Any(s => old.Any(o => Share(o, s.GetOverride()!)));

        var given = new HashSet<SlideOverride>(ReferenceEqualityComparer.Instance);
        for (var i = 0; i < made.Count; i++)
        {
            var design = made[i].GetOverride()!;
            var from = old.Where((o, k) => another ? Math.Min(k, made.Count - 1) == i : Share(o, design)).ToList();
            if (from.Count == 0)
                continue; // verses the passage did not have: as its first slide

            // The same code on several slides that become one is there once.
            var elements = from.SelectMany(o => o.FreeElements).Distinct().ToList();
            var boxes = from.Where(given.Add).SelectMany(AddedBoxes).Distinct().ToList();
            made[i].SetOverride(WithBoxes(design, boxes) with
            {
                Elements = elements.Count == 0 ? null : elements,
                BackgroundMediaId = from.Select(o => o.BackgroundMediaId).FirstOrDefault(id => id is not null),
            });
        }

        static bool Share(SlideOverride one, SlideOverride other) =>
            one.Verses is { } a && other.Verses is { } b && a.First <= b.Last && a.Last >= b.First;
    }

    /// <summary>
    /// The slides of a passage that would go with something put on them by
    /// hand (a box, a QR code, a picture) when the passage becomes
    /// <paramref name="wanted"/>, and that no slide that stays has too. Null
    /// when nothing is lost, also with another passage altogether: there each
    /// slide gives it to the one in its place (<see cref="CarryOver"/>).
    /// </summary>
    public static LostWithPassage? LostBy(IReadOnlyList<SlideOverride?> slides, BibleReference wanted)
    {
        var start = wanted.VerseStart ?? 1;
        var end = wanted.VerseStart is null ? int.MaxValue : wanted.VerseEnd ?? start;
        var stays = slides.OfType<SlideOverride>().ToLookup(o => o.Verses is { } v && v.Last >= start && v.First <= end);
        if (!stays[true].Any())
            return null;

        var keptBoxes = stays[true].SelectMany(AddedBoxes).ToHashSet();
        var keptElements = stays[true].SelectMany(o => o.FreeElements).ToHashSet();
        var lost = stays[false].Where(o => o.Verses is not null)
            .Select(o => (o.Verses, Boxes: AddedBoxes(o).Where(b => !keptBoxes.Contains(b)).ToList(),
                Elements: o.FreeElements.Any(e => !keptElements.Contains(e))))
            .Where(s => s.Boxes.Count > 0 || s.Elements)
            .ToList();
        return lost.Count == 0 ? null : new LostWithPassage(
            string.Join(", ", lost.Select(s => s.Verses!.First == s.Verses.Last ? $"{s.Verses.First}" : $"{s.Verses.First}-{s.Verses.Last}")),
            lost.Any(s => s.Boxes.Any(b => b.Qr)), lost.Any(s => s.Boxes.Any(b => !b.Qr)), lost.Any(s => s.Elements));
    }

    /// <summary>The box with the second version of a verse, or null.</summary>
    public static SlideTextBox? SecondBoxOf(SlideOverride? over) =>
        over?.TextBoxes.FirstOrDefault(b => b.SecondVersion);

    /// <summary>
    /// A verse slide with its second version in a box of its own (tanda N),
    /// so each version can have its own letter. The box is laid out from the
    /// main words' box: they keep the top part and the second version takes
    /// the bottom part, a little smaller and in italics, as the Bible tab
    /// draws it. With no main box (the Bible's look as it comes) the box goes
    /// low in the middle and the main words keep clear of it. A box already
    /// there is replaced; <paramref name="text"/> keeps the words it had
    /// (null: «[NTV] …» from the verses). Without a second version only the
    /// box goes, if there was one.
    /// </summary>
    public static SlideOverride WithSecond(SlideOverride over, string color, string? text = null)
    {
        var others = over.TextBoxes.Where(b => !b.SecondVersion).ToList();
        if (over.Verses is not { SecondVersion: { Length: > 0 } second } verses
            || string.IsNullOrWhiteSpace(verses.SecondText))
        {
            return over.TextBoxes.Count == others.Count
                ? over
                : over with { Boxes = others.Count == 0 ? null : others };
        }

        text = string.IsNullOrWhiteSpace(text) ? $"[{second}] {verses.SecondText}" : text;
        SlideTextBox box;
        var main = over;
        if (over.HasBox)
        {
            var (x, y, w, h) = (over.BoxX!.Value, over.BoxY!.Value, over.BoxWidth!.Value, over.BoxHeight!.Value);
            var mainHeight = Math.Round(h * 0.56);
            var gap = Math.Round(h * 0.04);
            box = new SlideTextBox(text, x, y + mainHeight + gap, w, Math.Max(60, h - mainHeight - gap),
                FontSize: Math.Round((over.FontSize ?? 80) * 0.7), FontFamily: over.FontFamily,
                Color: over.TextColor ?? (verses.Look == VerseLook.Bible ? BibleSecondColor : color),
                Italic: true, AlignH: over.AlignH ?? HAlign.Center, AlignV: VAlign.Top, SecondVersion: true);
            main = over with { BoxHeight = mainHeight, AlignV = VAlign.Bottom };
        }
        else
        {
            box = new SlideTextBox(text, 160, 600, 1600, 300, FontSize: 60,
                Color: verses.Look == VerseLook.Bible ? BibleSecondColor : color, Italic: true,
                AlignH: HAlign.Center, AlignV: VAlign.Top, SecondVersion: true);
        }

        others.Add(box);
        return main with { Boxes = others, Verses = verses with { SecondInBox = true } };
    }

    /// <summary>
    /// How the editor calls a block of a verse in two versions, so each one is
    /// found by its version: the main words (<paramref name="box"/> -1) are
    /// «Versión RVR» and the box of the second «Versión NTV». Null for any
    /// other block (it keeps its usual name).
    /// </summary>
    public static string? VersionNameOf(SlideOverride? over, int box)
    {
        if (over?.Verses is not { SecondInBox: true } verses)
            return null;
        if (box < 0)
            return string.IsNullOrWhiteSpace(verses.Version) ? Say.T("Versión principal") : Say.F("Versión {0}", verses.Version);
        return box < over.TextBoxes.Count && over.TextBoxes[box].SecondVersion
            ? Say.F("Versión {0}", verses.SecondVersion)
            : null;
    }

    /// <summary>
    /// A verse in two versions made before the tanda N (the second drawn
    /// under the first, in its letter) with its second version moved to a box
    /// of its own, as the new ones come. Anything else comes back as it was.
    /// The sermon editor does it on opening: «Guardar» keeps it.
    /// </summary>
    public static SlideOverride? Unfold(SlideOverride? over, string color) =>
        over?.Verses is { SecondInBox: false, SecondVersion.Length: > 0, SecondText.Length: > 0 }
            ? WithSecond(over, color)
            : over;

    /// <summary>
    /// The caption a verse slide in the Bible's look carries, as the Bible
    /// tab writes it: «Juan 2:3-4», and the version after it when the Bible
    /// theme shows it. Null for any other slide.
    /// </summary>
    public static string? CaptionOf(SlideOverride? over, bool showVersion)
    {
        if (over?.Verses is not { Look: VerseLook.Bible } verses)
            return null;

        // With two versions each text says its own, as in the Bible tab.
        return showVersion && !string.IsNullOrWhiteSpace(verses.Version) && string.IsNullOrWhiteSpace(verses.SecondVersion)
            ? $"{verses.Reference} · {verses.Version}"
            : verses.Reference;
    }

    /// <summary>
    /// What a slide shows: its words and, on a verse in two versions, the
    /// second version under them, each text marked with its version as the
    /// Bible tab does: «[RVR] …» and «[NTV] …». Any other slide shows its
    /// words alone.
    /// </summary>
    public static (string Main, string? Secondary) Shown(string text, SlideOverride? over)
    {
        if (over?.Verses is not { SecondVersion: { Length: > 0 } second } verses)
            return (text, null);

        var main = string.IsNullOrWhiteSpace(verses.Version) ? text : $"[{verses.Version}] {text}";

        // In a box of its own (tanda N) the second version is drawn by the box.
        return verses.SecondInBox || string.IsNullOrWhiteSpace(verses.SecondText)
            ? (main, null)
            : (main, $"[{second}] {verses.SecondText}");
    }

    /// <summary>
    /// A slide of verses: one that shows a passage, or one made with the
    /// format «Versículo» that does not have its passage yet (written by
    /// hand, or added before the format asked for the passage).
    /// </summary>
    public static bool IsVerseSlide(string? label, SlideOverride? over) =>
        over?.Verses is not null || SermonSlides.FormatOf(label) == SermonFormat.Verse;

    /// <summary>
    /// A slide of the format «Versículo» still waiting for its verses: no
    /// passage and nothing written but the sample words. Choosing a passage
    /// on it puts the verses in its place.
    /// </summary>
    public static bool IsUnfilled(string? label, string? text, SlideOverride? over) =>
        over?.Verses is null
        && SermonSlides.FormatOf(label) == SermonFormat.Verse
        && (string.IsNullOrWhiteSpace(text) || text.Trim() == SermonSlides.VerseSample);

    /// <summary>
    /// The words of the second version for a group of verses: the verses of
    /// <paramref name="second"/> with the same chapter and number, together.
    /// Null when that Bible does not have them.
    /// </summary>
    public static string? SecondTextOf(IEnumerable<BibleVerseResult> group, IReadOnlyList<BibleVerseResult>? second)
    {
        if (second is null || second.Count == 0)
            return null;

        var wanted = group.Select(v => (v.Chapter, v.Verse)).ToHashSet();
        var texts = second.Where(v => wanted.Contains((v.Chapter, v.Verse))).Select(v => v.Text.Trim()).ToList();
        return texts.Count == 0 ? null : string.Join(' ', texts);
    }

    /// <summary>
    /// A verse slide in the other look. Its words are not here (they are the
    /// slide's text, which stays); a reference corrected by hand goes along
    /// into the sermon's box. Anything that is not a verse slide, or is
    /// already in that look, comes back as it was.
    /// </summary>
    public static SlideOverride? Relook(SlideOverride? current, VerseLook look, string color, SermonDesign? design = null)
    {
        if (current?.Verses is not { } verses || verses.Look == look)
            return current;

        // The boxes put by hand stay, also in the Bible's look, where the
        // first box would otherwise be taken for the reference on the way back.
        var added = AddedBoxes(current);
        // The reference is the first box that is not the second version; the
        // second version keeps its words.
        var reference = verses.Look == VerseLook.Sermon
            ? ReferenceBoxOf(current)?.Text
            : null;
        var dressed = Dress(verses with { Look = look }, color, design, reference, SecondBoxOf(current)?.Text) with
        {
            Elements = current.Elements,
            BackgroundMediaId = current.BackgroundMediaId,
        };
        return WithBoxes(dressed, added);
    }

    /// <summary>The passages of a sermon, in the order their first slides come.</summary>
    public static IReadOnlyList<SermonPassage> Passages(IReadOnlyList<SlideOverride?> overrides)
    {
        var groups = new List<(string Key, List<int> Slides)>();
        for (var i = 0; i < overrides.Count; i++)
        {
            if (overrides[i]?.Verses is not { } verses)
                continue;
            var group = groups.FirstOrDefault(g => g.Key == verses.Passage);
            if (group.Slides is null)
                groups.Add((verses.Passage, [i]));
            else
                group.Slides.Add(i);
        }

        return groups.Select(g =>
        {
            var all = g.Slides.Select(i => overrides[i]!.Verses!).ToList();
            var first = all[0];
            return new SermonPassage(g.Key, first.BookNumber, first.BookName, first.Chapter,
                all.Min(v => v.First), all.Max(v => v.Last), first.PerSlide, first.Look, first.Version, g.Slides,
                first.SecondVersion);
        }).ToList();
    }

    /// <summary>
    /// Going from a passage to <paramref name="wanted"/>: null when it is
    /// another book or chapter (that is a new passage, not this one).
    /// «Juan 2» alone means the whole chapter.
    /// </summary>
    public static PassageChange? Change(SermonPassage passage, IReadOnlyList<SlideOverride?> overrides, BibleReference wanted)
    {
        if (wanted.BookNumber != passage.BookNumber || wanted.Chapter != passage.Chapter)
            return null;

        var start = wanted.VerseStart ?? 1;
        var end = wanted.VerseStart is null ? EndOfChapter : wanted.VerseEnd ?? start;

        var before = start < passage.First
            ? new BibleReference(passage.BookNumber, passage.Chapter, start, passage.First - 1)
            : null;
        var after = end > passage.Last
            ? new BibleReference(passage.BookNumber, passage.Chapter, passage.Last + 1, end)
            : null;

        // A slide goes only when none of its verses is left; one half inside stays.
        var remove = passage.Slides
            .Where(i => overrides[i]?.Verses is { } v && (v.Last < start || v.First > end))
            .ToList();

        return new PassageChange(before, after, remove);
    }

    /// <summary>
    /// Going from a passage to <paramref name="wanted"/>, filling every verse
    /// of the new range that no slide shows: the ones before and after it and
    /// also the holes left by slides taken out (Salmos 23:1-6 without the
    /// slide of 23:2 gets it back). The slides already there stay as they are.
    /// Null when it is another book or chapter.
    /// </summary>
    public static PassageEdit? Reshape(SermonPassage passage, IReadOnlyList<SlideOverride?> overrides, BibleReference wanted)
    {
        if (wanted.BookNumber != passage.BookNumber || wanted.Chapter != passage.Chapter)
            return null;

        var start = wanted.VerseStart ?? 1;
        var end = wanted.VerseStart is null ? EndOfChapter : wanted.VerseEnd ?? start;

        var remove = passage.Slides
            .Where(i => overrides[i]?.Verses is { } v && (v.Last < start || v.First > end))
            .ToList();
        var covered = Covered(passage, overrides, remove);

        var add = new List<VerseGap>();
        for (var verse = start; verse <= end; verse++)
        {
            if (covered.Contains(verse))
                continue;
            var last = verse;
            while (last < end && !covered.Contains(last + 1))
                last++;
            add.Add(new VerseGap(new BibleReference(passage.BookNumber, passage.Chapter, verse, last),
                PlaceFor(passage, overrides, verse)));
            verse = last;
        }

        return new PassageEdit(add, remove);
    }

    /// <summary>
    /// «＋1 antes» / «＋1 después» from one slide of the passage (or from the
    /// passage itself, <paramref name="fromSlide"/> -1): the closest verse of
    /// the passage that no slide shows, on that side. Null when there is no
    /// hole on that side: then the verse comes from outside the passage.
    /// </summary>
    public static VerseGap? NearestGap(SermonPassage passage, IReadOnlyList<SlideOverride?> overrides, int fromSlide, bool after)
    {
        var covered = Covered(passage, overrides, []);
        var anchor = passage.Slides.Contains(fromSlide) ? overrides[fromSlide]?.Verses : null;

        if (after)
        {
            for (var verse = (anchor?.Last ?? passage.First - 1) + 1; verse <= passage.Last; verse++)
            {
                if (!covered.Contains(verse))
                    return Gap(verse);
            }
        }
        else
        {
            for (var verse = (anchor?.First ?? passage.Last + 1) - 1; verse >= passage.First; verse--)
            {
                if (!covered.Contains(verse))
                    return Gap(verse);
            }
        }

        return null;

        VerseGap Gap(int verse) =>
            new(new BibleReference(passage.BookNumber, passage.Chapter, verse, verse), PlaceFor(passage, overrides, verse));
    }

    /// <summary>The verses the slides of a passage show, leaving out the ones in <paramref name="leaving"/>.</summary>
    private static HashSet<int> Covered(SermonPassage passage, IReadOnlyList<SlideOverride?> overrides, IReadOnlyCollection<int> leaving)
    {
        var covered = new HashSet<int>();
        foreach (var i in passage.Slides.Where(i => !leaving.Contains(i)))
        {
            if (overrides[i]?.Verses is { } v)
            {
                for (var verse = v.First; verse <= v.Last; verse++)
                    covered.Add(verse);
            }
        }
        return covered;
    }

    /// <summary>Where the slide of a verse goes: before the first slide of the passage with later verses, or after its last.</summary>
    private static int PlaceFor(SermonPassage passage, IReadOnlyList<SlideOverride?> overrides, int verse)
    {
        foreach (var i in passage.Slides)
        {
            if (overrides[i]?.Verses is { } v && v.First > verse)
                return i;
        }
        return passage.EndsAfter;
    }

    /// <summary>
    /// Verse slides made before the passages were kept (the 1.6.1 tests) only
    /// have their reference written in the box: «Juan 2:3-4». They are read
    /// back from it, and the ones in a row of the same chapter, one after the
    /// other, become one passage. Anything else is left as it was.
    /// </summary>
    public static IReadOnlyList<SlideOverride?> Adopt(IReadOnlyList<string> labels, IReadOnlyList<SlideOverride?> overrides)
    {
        var result = overrides.ToList();
        SlideVerses? previous = null;
        var previousIndex = -2;

        for (var i = 0; i < result.Count; i++)
        {
            var over = result[i];
            if (over is null || over.Verses is not null || SermonSlides.FormatOf(labels[i]) != SermonFormat.Verse
                || ReadReference(over.TextBoxes.FirstOrDefault()?.Text) is not { } read)
            {
                continue;
            }

            var count = read.Last - read.First + 1;
            var joins = previous is not null && previousIndex == i - 1
                        && previous.BookNumber == read.BookNumber && previous.Chapter == read.Chapter
                        && read.First == previous.Last + 1;
            var verses = joins
                ? previous! with { First = read.First, Last = read.Last }
                : read with { Passage = NewKey(), PerSlide = count };

            result[i] = over with { Verses = verses };
            previous = verses;
            previousIndex = i;
        }

        return result;
    }

    [GeneratedRegex(@"^\s*(?<book>.+?)\s+(?<chapter>\d{1,3})\s*:\s*(?<first>\d{1,3})(?:\s*-\s*(?<last>\d{1,3}))?\s*$")]
    private static partial Regex WrittenReference();

    private static SlideVerses? ReadReference(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || WrittenReference().Match(text) is not { Success: true } match)
            return null;

        var name = match.Groups["book"].Value.Trim();
        if (BibleBookCatalog.FindByName(name) is not { } book)
            return null;

        var chapter = int.Parse(match.Groups["chapter"].Value);
        var first = int.Parse(match.Groups["first"].Value);
        var last = match.Groups["last"].Success ? int.Parse(match.Groups["last"].Value) : first;
        if (chapter <= 0 || first <= 0 || last < first)
            return null;

        return new SlideVerses(string.Empty, book.Number, name, chapter, first, last);
    }
}
