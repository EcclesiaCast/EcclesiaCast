using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Songs;

/// <summary>The ready-made arrangements offered when a slide is added to a sermon.</summary>
public enum SermonFormat
{
    Title,
    TitleAndText,
    TitleAndPoints,
    TitlePointsAndText,
    Verse,
    Blank,
}

/// <summary>
/// Builds the slides of each <see cref="SermonFormat"/>: the main text and the
/// extra boxes already in place, with words to write over. The main text is
/// the part that can grow (the points, the verse) because it shrinks to fit
/// its box; titles and references go in extra boxes. With a
/// <see cref="SermonDesign"/> the titles take its colour and lettering and the
/// words sit where the design puts them.
/// </summary>
public static class SermonSlides
{
    public static readonly IReadOnlyList<(SermonFormat Format, string Name)> Formats =
    [
        (SermonFormat.Title, "Título"),
        (SermonFormat.TitleAndText, "Título y texto"),
        (SermonFormat.TitleAndPoints, "Título y puntos"),
        (SermonFormat.TitlePointsAndText, "Título, puntos y texto"),
        (SermonFormat.Verse, "Versículos de la Biblia…"),
        (SermonFormat.Blank, "En blanco"),
    ];

    /// <summary>The words a slide of the format «Versículo» has until its verses are chosen.</summary>
    public const string VerseSample = "Escribí o pegá el versículo";

    private const string SamplePoints =
        Bullets.Mark + "Primer punto\n" + Bullets.Mark + "Segundo punto\n" + Bullets.Mark + "Tercer punto";

    /// <summary>
    /// A new slide. <paramref name="color"/> is the theme's text colour, for the
    /// extra boxes that are not titles.
    /// </summary>
    public static SongSection Create(SermonFormat format, string color, string? title = null, SermonDesign? design = null)
    {
        var align = design?.Layout switch
        {
            SermonLayout.Centered => HAlign.Center,
            SermonLayout.Right => HAlign.Right,
            _ => HAlign.Left,
        };
        var (label, text, over) = format switch
        {
            SermonFormat.Title => ("Título", title ?? "Título",
                Main(160, 240, 1600, 600, 120, design is null ? HAlign.Center : align, VAlign.Center)),

            SermonFormat.TitleAndText => ("Texto", "Escribí o pegá el texto",
                Main(120, 300, 1680, 700, 60, align, VAlign.Top) with
                {
                    Boxes = [Heading(title ?? "Título", color, design, align)],
                }),

            SermonFormat.TitleAndPoints => ("Puntos", SamplePoints,
                Main(120, 300, 1680, 700, 68, align, VAlign.Top) with
                {
                    Boxes = [Heading(title ?? "Título", color, design, align)],
                }),

            SermonFormat.TitlePointsAndText => ("Puntos y texto", SamplePoints,
                Main(120, 290, 1680, 460, 60, align, VAlign.Top) with
                {
                    Boxes =
                    [
                        Heading(title ?? "Título", color, design, align),
                        new SlideTextBox("Texto", 120, 780, 1680, 220, FontSize: 44, Color: color,
                            AlignH: align, AlignV: VAlign.Top),
                    ],
                }),

            SermonFormat.Verse => ("Versículo", VerseSample,
                Main(180, 140, 1560, 660, 80, design is null ? HAlign.Center : align, VAlign.Center) with
                {
                    Boxes =
                    [
                        new SlideTextBox("Libro 1:1", 180, 840, 1560, 110, FontSize: 52,
                            FontFamily: design?.Font, Color: design?.Accent ?? color, Bold: true,
                            AlignH: align == HAlign.Right ? HAlign.Left : HAlign.Right),
                    ],
                }),

            _ => ("Diapositiva", string.Empty, (SlideOverride?)null),
        };

        var section = new SongSection { Label = label, Text = text };
        section.SetOverride(over);
        return section;
    }

    /// <summary>
    /// One verse slide for every <paramref name="perSlide"/> verses of the
    /// passage (two or three together make a longer slide), each with its
    /// reference in the box under the words. In the Bible's
    /// <paramref name="look"/> they are drawn as the Bible tab draws them
    /// instead. Every slide remembers the passage (<paramref name="passage"/>,
    /// a new one if none is given) so the sermon editor can list and extend it.
    /// With a <paramref name="secondVersion"/> each slide also carries the
    /// same verses of <paramref name="secondVerses"/>, shown under the first
    /// ones as the Bible tab shows two versions.
    /// </summary>
    public static IReadOnlyList<SongSection> FromVerses(
        IReadOnlyList<BibleVerseResult> verses, int perSlide, string color, SermonDesign? design = null,
        VerseLook look = VerseLook.Sermon, string? version = null, string? passage = null,
        string? secondVersion = null, IReadOnlyList<BibleVerseResult>? secondVerses = null)
    {
        if (string.IsNullOrWhiteSpace(secondVersion))
            secondVersion = null;
        perSlide = Math.Clamp(perSlide, 1, 10);
        passage ??= SermonVerses.NewKey();
        var slides = new List<SongSection>();

        foreach (var group in verses.Chunk(perSlide))
        {
            var first = group[0];
            var tag = new SlideVerses(passage, first.BookNumber, first.BookName, first.Chapter,
                first.Verse, group[^1].Verse, perSlide, look, version,
                secondVersion, secondVersion is null ? null : SermonVerses.SecondTextOf(group, secondVerses));

            var slide = new SongSection { Label = "Versículo", Text = string.Join(' ', group.Select(v => v.Text.Trim())) };
            slide.SetOverride(SermonVerses.Dress(tag, color, design, Reference(group)));
            slides.Add(slide);
        }

        return slides;
    }

    /// <summary>«Juan 2:3», «Juan 2:3-4» for neighbours in a chapter, or both ends when it crosses one.</summary>
    public static string Reference(IReadOnlyList<BibleVerseResult> group)
    {
        var first = group[0];
        var last = group[^1];
        if (group.Count == 1)
            return first.Reference;
        return first.BookNumber == last.BookNumber && first.Chapter == last.Chapter
            ? $"{first.Reference}-{last.Verse}"
            : $"{first.Reference} - {last.Reference}";
    }

    /// <summary>A point lifted out of a slide to be a slide of its own, as a title.</summary>
    public static SongSection PointAsTitle(string point, string color, SermonDesign? design = null) =>
        Create(SermonFormat.Title, color, point, design);

    /// <summary>
    /// Where a point separated from the slide at <paramref name="pointsIndex"/>
    /// goes: after that slide and after the points before it that were already
    /// separated, so the separated slides keep the order of the points. With
    /// three points, separating the third and then the second leaves
    /// puntos → 2 → 3.
    /// </summary>
    public static int WhereToSeparate(IReadOnlyList<SongSection> sections, int pointsIndex, string point)
    {
        if (pointsIndex < 0 || pointsIndex >= sections.Count)
            return sections.Count;

        var points = Bullets.Points(sections[pointsIndex].Text);
        var rank = RankOf(points, point);
        var at = pointsIndex + 1;
        while (at < sections.Count
               && FormatOf(sections[at].Label) == SermonFormat.Title
               && RankOf(points, sections[at].Text) is var earlier and >= 0
               && earlier <= rank)
            at++;
        return at;
    }

    private static int RankOf(IReadOnlyList<string> points, string text)
    {
        var wanted = text.Trim();
        for (var i = 0; i < points.Count; i++)
        {
            if (string.Equals(points[i], wanted, StringComparison.Ordinal))
                return i;
        }
        return -1;
    }

    /// <summary>
    /// The format a slide was made with, read from its label: «Título»,
    /// «Texto», «Puntos», «Puntos y texto» or «Versículo». Null for any other
    /// (a blank slide, or one renamed by hand).
    /// </summary>
    public static SermonFormat? FormatOf(string? label) => label?.Trim() switch
    {
        "Título" => SermonFormat.Title,
        "Texto" => SermonFormat.TitleAndText,
        "Puntos" => SermonFormat.TitleAndPoints,
        "Puntos y texto" => SermonFormat.TitlePointsAndText,
        "Versículo" => SermonFormat.Verse,
        _ => null,
    };

    /// <summary>
    /// «Restablecer diapositiva» on a sermon: the slide goes back to the
    /// boxes, sizes and places of its format, as when it was new, keeping the
    /// words. The main text is not part of the result (it stays as it is);
    /// each box of the format keeps the words of the box that was in its
    /// place, and boxes added by hand stay after them as they were. Null when
    /// the label says no format: the slide then follows the theme.
    /// </summary>
    public static SlideOverride? Restore(string? label, SlideOverride? current, string color, SermonDesign? design = null)
    {
        // A verse in the Bible's look goes back to the Bible theme as it is.
        if (current?.Verses is { Look: VerseLook.Bible } bible)
            return new SlideOverride(Verses: bible);

        if (FormatOf(label) is not { } format || Create(format, color, design: design).GetOverride() is not { } fresh)
            return null;

        var old = current?.TextBoxes ?? [];
        var boxes = fresh.TextBoxes
            .Select((box, i) => i < old.Count && !string.IsNullOrWhiteSpace(old[i].Text) ? box with { Text = old[i].Text } : box)
            .Concat(old.Skip(fresh.TextBoxes.Count))
            .ToList();
        return fresh with { Boxes = boxes.Count == 0 ? null : boxes, Verses = current?.Verses };
    }

    /// <summary>
    /// What the card of the slide grid says: the main text and the extra boxes,
    /// from top to bottom. The main text alone would leave out the title.
    /// </summary>
    public static string CardText(string main, SlideOverride? over)
    {
        var parts = (over?.TextBoxes ?? []).Select(b => (b.Y, b.Text)).ToList();
        var (shown, second) = SermonVerses.Shown(main, over);
        parts.Add((over?.BoxY ?? 0, shown));

        // A second version goes right under the first.
        if (second is not null)
            parts.Add(((over?.BoxY ?? 0) + 0.5, second));

        // In the Bible's look the reference is the caption, under the words.
        if (over?.Verses is { Look: VerseLook.Bible } verses)
            parts.Add((double.MaxValue, verses.Reference));
        return string.Join('\n', parts
            .Where(p => !string.IsNullOrWhiteSpace(p.Text))
            .OrderBy(p => p.Y)
            .Select(p => p.Text));
    }

    /// <summary>
    /// Puts a design's colours and lettering on the extra boxes of a slide
    /// already written: the titles and references take the accent, the rest
    /// the text colour. The words and places stay as they are.
    /// </summary>
    public static SlideOverride? Recolor(SlideOverride? over, SermonDesign design)
    {
        if (over is null || over.TextBoxes.Count == 0)
            return over;

        return over with
        {
            Boxes = over.TextBoxes
                .Select(b => IsTitleOrReference(b)
                    ? b with { Color = design.Accent, FontFamily = design.Font }
                    : b with { Color = design.TextColor })
                .ToList(),
        };
    }

    /// <summary>
    /// Puts a design on a slide already written: <see cref="Recolor"/>, and
    /// on the slides made with a format (their label says which) the words
    /// and the boxes of the format go where the design puts them (left,
    /// centred or right), as a new slide of that format would come out. The
    /// words, the sizes and the places of the boxes stay; a verse in the
    /// Bible's look and the boxes added by hand are left as they are.
    /// </summary>
    public static SlideOverride? Restyle(SlideOverride? over, string? label, SermonDesign design)
    {
        var dressed = Recolor(over, design);
        if (dressed is null || dressed.Verses is { Look: VerseLook.Bible } || FormatOf(label) is not { } format)
            return dressed;

        var align = AlignOf(design.Layout);
        var boxes = dressed.TextBoxes.ToList();

        // The boxes the format makes, in its order (see Create).
        var formatBoxes = format switch
        {
            SermonFormat.TitleAndText or SermonFormat.TitleAndPoints or SermonFormat.Verse => 1,
            SermonFormat.TitlePointsAndText => 2,
            _ => 0,
        };
        for (var i = 0; i < Math.Min(formatBoxes, boxes.Count); i++)
        {
            boxes[i] = boxes[i] with
            {
                // The reference of a verse goes on the other side from the words.
                AlignH = format == SermonFormat.Verse ? (align == HAlign.Right ? HAlign.Left : HAlign.Right) : align,
            };
        }

        return dressed with
        {
            AlignH = dressed.AlignH is null ? null : align,
            Boxes = dressed.Boxes is null ? null : boxes,
        };
    }

    /// <summary>
    /// The colours, lettering and sides of the titles and references of
    /// <paramref name="original"/> (the slide as it was saved) back on the
    /// slide as it is now, box by box; the words and the places stay as they
    /// are now. A slide that did not exist before keeps its look.
    /// </summary>
    public static SlideOverride? TakeLookFrom(SlideOverride? now, SlideOverride? original)
    {
        if (now is null || original is null || ReferenceEquals(now, original))
            return now;

        var before = original.TextBoxes;
        var boxes = now.TextBoxes
            .Select((box, i) => i < before.Count
                ? box with { Color = before[i].Color, FontFamily = before[i].FontFamily, AlignH = before[i].AlignH }
                : box)
            .ToList();
        return now with
        {
            AlignH = original.AlignH ?? now.AlignH,
            Boxes = now.Boxes is null ? null : boxes,
        };
    }

    private static HAlign AlignOf(SermonLayout layout) => layout switch
    {
        SermonLayout.Centered => HAlign.Center,
        SermonLayout.Right => HAlign.Right,
        _ => HAlign.Left,
    };

    // The titles sit at the top and the references low and bold; the plain
    // «Texto» box is the only one that is neither.
    private static bool IsTitleOrReference(SlideTextBox box) => box.Bold;

    private static SlideOverride Main(
        double x, double y, double width, double height, double size, HAlign alignH, VAlign alignV) =>
        new(x, y, width, height, FontSize: size, AlignH: alignH, AlignV: alignV);

    private static SlideTextBox Heading(string text, string color, SermonDesign? design, HAlign align) =>
        new(text, 120, 70, 1680, 200, FontSize: 80, FontFamily: design?.Font, Color: design?.Accent ?? color,
            Bold: true, AlignH: align);
}
