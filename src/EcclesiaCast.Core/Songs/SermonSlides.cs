using EcclesiaCast.Core.Localization;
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

    /// <summary>A big title, a short text if wanted and a QR code (tanda X).</summary>
    QrAnnouncement,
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
    public static IReadOnlyList<(SermonFormat Format, string Name)> Formats =>
    [
        (SermonFormat.Title, Say.T("Título")),
        (SermonFormat.TitleAndText, Say.T("Título y texto")),
        (SermonFormat.TitleAndPoints, Say.T("Título y puntos")),
        (SermonFormat.TitlePointsAndText, Say.T("Título, puntos y texto")),
        (SermonFormat.Verse, Say.T("Versículos de la Biblia…")),
        (SermonFormat.QrAnnouncement, Say.T("Anuncio con QR…")),
        (SermonFormat.Blank, Say.T("En blanco")),
    ];

    /// <summary>The label of the slides made as an announcement with a QR code.</summary>
    public const string QrLabel = "Anuncio con QR";

    /// <summary>
    /// An announcement with a QR code: the title as the main words, the short
    /// text in a box of its own (left empty when there is none) and the code of
    /// <paramref name="content"/>.
    /// </summary>
    public static SongSection QrAnnouncement(
        string title, string? text, string content, string color, SermonDesign? design = null)
    {
        var over = Main(0, 0, 0, 0, 120, HAlign.Left, VAlign.Bottom) with
        {
            Boxes =
            [
                new SlideTextBox(text?.Trim() ?? string.Empty, 0, 0, 0, 0, FontSize: 52, Color: color,
                    AlignH: HAlign.Left),
                new SlideTextBox(content.Trim(), 0, 0, 0, 0, Color: color, Qr: true),
            ],
        };

        var section = new SongSection { Label = QrLabel, Text = title.Trim() };
        section.SetOverride(design is null ? PlaceQr(over, QrPlace.Right) : RestyleQr(over, design));
        return section;
    }

    /// <summary>The boxes of an announcement in their places, without a design's lettering.</summary>
    private static SlideOverride PlaceQr(SlideOverride over, QrPlace place)
    {
        var hasText = HasQrText(over);
        var at = QrLayout.For(place, hasText);
        var align = place == QrPlace.Below ? HAlign.Center : HAlign.Left;
        var textSeen = false;
        var boxes = over.TextBoxes.Select(box =>
        {
            if (box.Qr)
                return Put(box, at.Code);
            if (textSeen)
                return box;
            textSeen = true;
            return Put(box, at.Text) with { AlignH = align, AlignV = VAlign.Top };
        }).ToList();

        return over with
        {
            BoxX = at.Title.X,
            BoxY = at.Title.Y,
            BoxWidth = at.Title.Width,
            BoxHeight = at.Title.Height,
            AlignH = align,
            AlignV = hasText ? VAlign.Bottom : VAlign.Center,
            Boxes = boxes,
        };
    }

    private static bool HasQrText(SlideOverride over) =>
        over.TextBoxes.Any(b => !b.Qr && !string.IsNullOrWhiteSpace(b.Text));

    private static SlideTextBox Put(SlideTextBox box, QrRect at) =>
        box with { X = at.X, Y = at.Y, Width = at.Width, Height = at.Height };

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
        if (format == SermonFormat.QrAnnouncement)
            return QrAnnouncement(title ?? "Título", null, string.Empty, color, design);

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
        section.SetOverride(design is null ? over : Restyle(over, label, design));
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
        QrLabel => SermonFormat.QrAnnouncement,
        _ => null,
    };

    /// <summary>
    /// «Restablecer diapositiva» on a sermon: the slide goes back to the
    /// boxes, sizes and places of its format, as when it was new, keeping the
    /// words. The main text is not part of the result (it stays as it is);
    /// each box of the format keeps the words of the box that was in its
    /// place, and boxes added by hand stay after them as they were. Its
    /// pictures, shapes and own background are not format: they stay. Null when
    /// the label says no format: the slide then follows the theme.
    /// </summary>
    public static SlideOverride? Restore(string? label, SlideOverride? current, string color, SermonDesign? design = null)
    {
        // A verse in the Bible's look goes back to the Bible theme as it is.
        // The second version of a verse goes back under the words, keeping its words.
        var second = SermonVerses.SecondBoxOf(current)?.Text;
        if (current?.Verses is { Look: VerseLook.Bible } bible)
        {
            var plain = new SlideOverride(Verses: bible, Elements: current.Elements, BackgroundMediaId: current.BackgroundMediaId);
            return SermonVerses.WithSecond(SermonVerses.WithBoxes(plain, SermonVerses.AddedBoxes(current)), color, second);
        }

        if (FormatOf(label) is not { } format || Create(format, color, design: design).GetOverride() is not { } fresh)
            return null;

        // Words to words and code to code: a link never ends up written as a title.
        var old = (current?.TextBoxes ?? []).Where(b => !b.SecondVersion).ToList();
        var boxes = new List<SlideTextBox>();
        foreach (var box in fresh.TextBoxes)
        {
            var at = old.FindIndex(b => b.Qr == box.Qr);
            boxes.Add(at >= 0 && !string.IsNullOrWhiteSpace(old[at].Text) ? box with { Text = old[at].Text } : box);
            if (at >= 0)
                old.RemoveAt(at);
        }

        boxes.AddRange(old);
        var restored = fresh with
        {
            Boxes = boxes.Count == 0 ? null : boxes,
            Verses = current?.Verses,
            Elements = current?.Elements,
            BackgroundMediaId = current?.BackgroundMediaId,
        };

        // The places of an announcement depend on whether it has a text: again with its words.
        if (format == SermonFormat.QrAnnouncement)
            return design is null ? PlaceQr(restored, QrPlace.Right) : RestyleQr(restored, design);
        return restored.Verses is null ? restored : SermonVerses.WithSecond(restored, color, second);
    }

    /// <summary>
    /// What the card of the slide grid says: the main text and the extra boxes,
    /// from top to bottom. The main text alone would leave out the title.
    /// </summary>
    public static string CardText(string main, SlideOverride? over)
    {
        // The link of a QR code is not words of the slide.
        var parts = (over?.TextBoxes ?? []).Where(b => !b.Qr).Select(b => (b.Y, b.Text)).ToList();
        var (shown, second) = SermonVerses.Shown(EmphasisText.Strip(main), over);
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
    /// that are not part of its format (added by hand, or on a slide renamed):
    /// the bold ones (titles, references) take the accent, the rest the text
    /// colour. The words and places stay as they are.
    /// </summary>
    public static SlideOverride? Recolor(SlideOverride? over, SermonDesign design)
    {
        if (over is null || over.TextBoxes.Count == 0)
            return over;

        return over with { Boxes = over.TextBoxes.Select(b => Recolor(b, design)).ToList() };
    }

    private static SlideTextBox Recolor(SlideTextBox box, SermonDesign design) =>
        IsTitleOrReference(box)
            ? box with { Color = design.Accent, FontFamily = design.TitleFont ?? design.Font }
            : box with { Color = design.TextColor };

    /// <summary>
    /// Puts a design on a slide already written. On the slides made with a
    /// format (their label says which) the words and the boxes of the format
    /// take what the design says for that kind of slide: their place, size,
    /// lettering, colour, side, card and accent stroke, as a new slide of that
    /// format would come out (asked for on 10/12/2026: what is retouched in
    /// the design goes to every slide of the kind). What is written is not
    /// touched. A verse in the Bible's look is left as it is, and the boxes
    /// added by hand only take the colours (<see cref="Recolor"/>).
    /// </summary>
    public static SlideOverride? Restyle(SlideOverride? over, string? label, SermonDesign design)
    {
        if (over is null || over.Verses is { Look: VerseLook.Bible })
            return over;

        // A verse with its second version in a box: the rest as always, and
        // the box laid out again under the words, in their letter (tanda N).
        if (over.Verses is not null && SermonVerses.SecondBoxOf(over) is { } second
            && FormatOf(label) == SermonFormat.Verse)
        {
            var others = over.TextBoxes.Where(b => !b.SecondVersion).ToList();
            var plain = Restyle(over with { Boxes = others.Count == 0 ? null : others }, label, design)!;
            return SermonVerses.WithSecond(plain, design.TextColor, second.Text);
        }

        if (FormatOf(label) is not { } format)
            return Recolor(over, design);
        if (format == SermonFormat.QrAnnouncement)
            return RestyleQr(over, design);

        var boxes = over.TextBoxes.ToList();
        SermonPart main;
        var styles = new List<SermonPart>();
        switch (format)
        {
            case SermonFormat.Title:
                main = design.Part(SermonPartKind.Title);
                break;
            case SermonFormat.TitleAndText or SermonFormat.TitleAndPoints:
                main = design.Part(SermonPartKind.Body);
                styles.Add(design.Part(SermonPartKind.Heading));
                break;
            case SermonFormat.TitlePointsAndText:
            {
                var body = design.Part(SermonPartKind.Body);
                main = body with { Height = Math.Round(body.Height * 0.66) };
                styles.Add(design.Part(SermonPartKind.Heading));
                var noteY = body.Y + Math.Round(body.Height * 0.70);
                styles.Add(body with
                {
                    Y = noteY,
                    Height = Math.Max(80, Math.Min(body.Y + body.Height, 1060) - noteY),
                    Size = Math.Round(body.Size * 0.7),
                    Color = design.TextColor,
                    Bold = false,
                    Fill = null,
                    Bar = null,
                    BarPlace = BarPlace.None,
                });
                break;
            }
            default:
                main = design.Part(SermonPartKind.Verse);
                styles.Add(design.Part(SermonPartKind.Reference));
                break;
        }

        for (var i = 0; i < boxes.Count; i++)
            boxes[i] = i < styles.Count ? Dress(boxes[i], styles[i], design) : Recolor(boxes[i], design);

        return Dress(over, main) with { Boxes = over.Boxes is null ? null : boxes };
    }

    /// <summary>
    /// An announcement wearing a design: the title as the design's titles, the
    /// text as its points, and the code where the design puts it. The code
    /// keeps its own colours whatever the design.
    /// </summary>
    private static SlideOverride RestyleQr(SlideOverride over, SermonDesign design)
    {
        var place = design.QrSide;
        var hasText = HasQrText(over);
        var at = QrLayout.For(place, hasText);
        var align = place == QrPlace.Below ? HAlign.Center
            : design.Align == HAlign.Center ? HAlign.Left : design.Align;

        var title = design.Part(SermonPartKind.Title);
        var main = title with
        {
            X = at.Title.X,
            Y = at.Title.Y,
            Width = at.Title.Width,
            Height = at.Title.Height,
            Size = Math.Min(title.Size, place == QrPlace.Below ? 100 : 130),
            Font = title.Font ?? design.Font,
            Align = align,
            AlignV = hasText ? VAlign.Bottom : VAlign.Center,
        };
        var body = design.Part(SermonPartKind.Body);
        var note = body with
        {
            X = at.Text.X,
            Y = at.Text.Y,
            Width = at.Text.Width,
            Height = at.Text.Height,
            Size = Math.Min(body.Size, 60),
            Color = design.TextColor,
            Align = align,
            AlignV = VAlign.Top,
            Fill = null,
            Bar = null,
            BarPlace = BarPlace.None,
        };

        var textSeen = false;
        var boxes = over.TextBoxes.Select(box =>
        {
            if (box.Qr)
                return Put(box, at.Code);
            if (textSeen)
                return Recolor(box, design);
            textSeen = true;
            return Dress(box, note, design);
        }).ToList();

        return Dress(over, main) with { Boxes = over.Boxes is null ? null : boxes };
    }

    /// <summary>The main words of a slide wearing a block of a design; the words themselves are elsewhere.</summary>
    private static SlideOverride Dress(SlideOverride over, SermonPart part) => over with
    {
        BoxX = part.X,
        BoxY = part.Y,
        BoxWidth = part.Width,
        BoxHeight = part.Height,
        FontSize = part.Size,
        FontFamily = part.Font,
        Bold = part.Bold,
        Italic = part.Italic,
        TextColor = part.Color,
        AlignH = part.Align,
        AlignV = part.AlignV,
        Case = part.Case == TextCase.None ? null : part.Case,
        Fill = part.Fill,
        Bar = part.BarPlace == BarPlace.None ? null : part.Bar,
        BarPlace = part.BarPlace == BarPlace.None ? null : part.BarPlace,
    };

    /// <summary>A box of a format wearing a block of a design, with its words.</summary>
    private static SlideTextBox Dress(SlideTextBox box, SermonPart part, SermonDesign design) => box with
    {
        X = part.X,
        Y = part.Y,
        Width = part.Width,
        Height = part.Height,
        FontSize = part.Size,
        FontFamily = part.Font ?? design.Font,
        Color = part.Color,
        Bold = part.Bold,
        Italic = part.Italic,
        AlignH = part.Align,
        AlignV = part.AlignV,
        Fill = part.Fill,
        Bar = part.BarPlace == BarPlace.None ? null : part.Bar,
        BarPlace = part.BarPlace,
        Case = part.Case == TextCase.None ? null : part.Case,
    };

    /// <summary>
    /// The slide's look as it was saved (<paramref name="original"/>) back on
    /// the slide as it is now: places, sizes, lettering, colours, cards and
    /// strokes of the main words and of each box, box by box; the words
    /// written now stay, and so do the boxes added since. A slide that did
    /// not exist before keeps its look.
    /// </summary>
    public static SlideOverride? TakeLookFrom(SlideOverride? now, SlideOverride? original)
    {
        if (now is null || original is null || ReferenceEquals(now, original))
            return now;

        var before = original.TextBoxes;
        var boxes = now.TextBoxes
            .Select((box, i) => i < before.Count ? before[i] with { Text = box.Text } : box)
            .ToList();
        return original with
        {
            Boxes = boxes.Count == 0 ? null : boxes,
            Verses = now.Verses,
            BackgroundMediaId = now.BackgroundMediaId,
            Elements = now.Elements,
        };
    }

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
