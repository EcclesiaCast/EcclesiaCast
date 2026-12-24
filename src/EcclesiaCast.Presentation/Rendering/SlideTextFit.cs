using System.Globalization;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Presentation.Rendering;

/// <summary>The distance from each edge of the 1920×1080 canvas to a box on it.</summary>
public readonly record struct TextMargin(double Left, double Top, double Right, double Bottom);

/// <summary>Where the main text goes and at what size, for one slide.</summary>
public readonly record struct SlideTextLayout(TextMargin Margin, double Width, double Height, double FontSize, bool Readable);

/// <summary>
/// How the slide view fits the words into their box. It lives apart from the
/// control so the slide builder can ask the same question before a slide
/// exists: does this verse fit at a size people can read, or does it need to
/// be split over two slides? The sum is one for both interfaces; each one only
/// measures the text, through <see cref="ITextMetrics"/>.
/// </summary>
public static class SlideTextFit
{
    /// <summary>The canvas of the designs (a song's box, a sermon's boxes): see <see cref="SlideCanvas"/>.</summary>
    public const double CanvasWidth = SlideCanvas.DesignWidth;

    public const double CanvasHeight = SlideCanvas.DesignHeight;

    /// <summary>The OpenType weight of normal letters.</summary>
    public const int NormalWeight = 400;

    /// <summary>The weight a «bold» theme is drawn with: semibold, not bold.</summary>
    public const int BoldWeight = 600;

    /// <summary>Gap between the two Bible versions.</summary>
    public const double SecondarySpacing = 50;

    /// <summary>Room kept for the caption when the text area comes from the margins.</summary>
    private const double CaptionBandFactor = 1.7;

    /// <summary>Space left between the caption and a text box that would touch it.</summary>
    private const double CaptionGap = 12;

    /// <summary>
    /// Below the theme's minimum the text still shrinks rather than run off
    /// the box: a smaller verse can be read, a cut one can't. This is only
    /// the point where shrinking stops making sense at all.
    /// </summary>
    private const double SmallestSize = 8;

    /// <summary>
    /// Where the main text lives and the largest size at which all of it
    /// (and the second version, if any) fits there. <see cref="SlideTextLayout.Readable"/>
    /// is false when that took going under the theme's minimum.
    /// </summary>
    /// <param name="canvas">The canvas the slide goes on; null is the 1920×1080 of the designs.</param>
    public static SlideTextLayout Fit(ITextMetrics metrics, SlideContent? slide, string? main, string? secondary, double pixelsPerDip,
        SlideCanvas? canvas = null)
    {
        var (style, margin, width, height) = Prepare(metrics, slide, pixelsPerDip, canvas ?? SlideCanvas.Design);
        var maxSize = style.MaxFontSize;
        if (string.IsNullOrEmpty(main))
            return new SlideTextLayout(margin, width, height, maxSize, true);

        var minSize = MinimumSize(style);

        bool FitsAt(double size) => Fits(metrics, style, main, secondary, size, width, height, pixelsPerDip);

        // Sizes go down from the preferred one in steps of 2; a bigger size
        // never fits where a smaller one doesn't, so halving the range finds
        // the largest that fits in a handful of measures instead of dozens
        // (a whole chapter is measured each time one is opened).
        var steps = (int)Math.Floor((maxSize - minSize) / 2);
        if (FirstStepThatFits(steps, k => FitsAt(maxSize - 2 * k)) is int step)
            return new SlideTextLayout(margin, width, height, maxSize - 2 * step, true);

        var below = Math.Floor(minSize) - 1;
        var smaller = (int)(below - SmallestSize);
        if (smaller > 0 && FirstStepThatFits(smaller, k => FitsAt(below - k)) is int k)
            return new SlideTextLayout(margin, width, height, below - k, false);

        return new SlideTextLayout(margin, width, height, SmallestSize, false);
    }

    /// <summary>
    /// The smallest k in 0..last for which <paramref name="fits"/> holds,
    /// assuming once it holds it keeps holding; null when it never does.
    /// k counts steps down from the biggest size, so the first k is the biggest size.
    /// </summary>
    private static int? FirstStepThatFits(int last, Func<int, bool> fits)
    {
        if (last < 0 || !fits(last))
            return null;

        int low = 0, high = last;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (fits(middle))
                high = middle;
            else
                low = middle + 1;
        }
        return low;
    }

    /// <summary>
    /// True when the text fits its box at the theme's minimum size or
    /// bigger. One measure, against the handful of finding the exact size:
    /// the slide builder asks this of every verse in a chapter.
    /// </summary>
    public static bool IsReadable(ITextMetrics metrics, SlideContent slide, string? main, string? secondary,
        SlideCanvas? canvas = null)
    {
        var (style, _, width, height) = Prepare(metrics, slide, 1.0, canvas ?? SlideCanvas.Design);
        return string.IsNullOrEmpty(main) || style.FitToWidth
            || Fits(metrics, style, main, secondary, MinimumSize(style), width, height, 1.0);
    }

    private static (Style Style, TextMargin Margin, double Width, double Height) Prepare(
        ITextMetrics metrics, SlideContent? slide, double pixelsPerDip, SlideCanvas canvas)
    {
        var style = new Style(slide);
        var hasCaption = style.Theme.ShowCaption && !string.IsNullOrEmpty(slide?.Caption);
        var (margin, width, height) = TextArea(metrics, style, hasCaption ? slide!.Caption : null, pixelsPerDip, canvas);
        return (style, margin, width, height);
    }

    /// <summary>
    /// The theme's minimum. Fit-to-width can shrink well below it, since its
    /// whole point is to keep long lines unbroken.
    /// </summary>
    private static double MinimumSize(Style style) =>
        style.FitToWidth ? SmallestSize : Math.Min(style.Theme.MinFontSize, style.MaxFontSize);

    /// <summary>
    /// Splits a text that can't be read in one slide into as few slides as
    /// make each one readable, cutting at the end of a sentence when possible.
    /// The second version, if any, is split in the same number of parts so
    /// the two keep walking together.
    /// </summary>
    public static IReadOnlyList<(string Main, string? Secondary)> SplitToFit(
        ITextMetrics metrics, SlideContent slide, Func<string, string>? label = null, Func<string, string>? secondaryLabel = null,
        int maxParts = 6, SlideCanvas? canvas = null)
    {
        label ??= text => text;
        secondaryLabel ??= text => text;

        List<(string, string?)> parts = [];
        for (var count = 1; count <= maxParts; count++)
        {
            var mains = SplitEvenly(slide.MainText, count);
            var seconds = slide.SecondaryText is { } s ? SplitEvenly(s, count) : null;
            if (mains.Count == 0)
                mains = [slide.MainText];
            if (seconds is { Count: 0 })
                seconds = null;

            // A short text can come back in fewer pieces than asked for: the
            // leftovers of the longer one join its last piece, so no words
            // are lost and the two stay side by side.
            if (seconds is not null && seconds.Count > mains.Count)
                seconds = [.. seconds.Take(mains.Count - 1), string.Join(" ", seconds.Skip(mains.Count - 1))];
            else if (seconds is not null && mains.Count > seconds.Count)
                mains = [.. mains.Take(seconds.Count - 1), string.Join(" ", mains.Skip(seconds.Count - 1))];

            parts = mains
                .Select((text, i) => (label(text), seconds is null ? null : secondaryLabel(seconds[i])))
                .ToList();

            var readable = parts.All(p => IsReadable(metrics, slide, ApplyCase(p.Item1, slide), ApplyCase(p.Item2, slide), canvas));
            if (readable)
                break;
        }

        return parts;
    }

    /// <summary>
    /// Cuts a text in <paramref name="count"/> pieces of about the same length,
    /// preferring the end of a sentence, then a comma or semicolon, then any
    /// space near each cut.
    /// </summary>
    public static IReadOnlyList<string> SplitEvenly(string text, int count)
    {
        if (count <= 1 || text.Length < count * 2)
            return [text];

        var pieces = new List<string>();
        var start = 0;
        for (var k = 1; k < count; k++)
        {
            var target = text.Length * k / count;
            var window = text.Length / (count * 3);
            var cut = BestCut(text, target, window, start);
            if (cut <= start)
                continue;
            pieces.Add(text[start..cut].Trim());
            start = cut;
        }
        pieces.Add(text[start..].Trim());
        return pieces.Where(p => p.Length > 0).ToList();
    }

    private static int BestCut(string text, int target, int window, int notBefore)
    {
        int? Nearest(Func<char, bool> endsHere)
        {
            int? best = null;
            for (var i = Math.Max(notBefore + 1, target - window); i < Math.Min(text.Length - 1, target + window); i++)
            {
                // A cut sits right after the punctuation and its space.
                if (text[i] == ' ' && endsHere(text[i - 1])
                    && (best is null || Math.Abs(i - target) < Math.Abs(best.Value - target)))
                    best = i + 1;
            }
            return best;
        }

        return Nearest(c => c is '.' or '?' or '!' or '»' or '"' or '”')
            ?? Nearest(c => c is ';' or ':' or ',')
            ?? Nearest(_ => true)
            ?? target;
    }

    /// <summary>The text as the theme asks to show it (ALL CAPS, Title…).</summary>
    public static string? ApplyCase(string? text, SlideContent? slide) =>
        ApplyCase(text, slide?.Override?.Case ?? (slide?.Theme ?? SlideTheme.Fallback).TextCase);

    public static string? ApplyCase(string? text, TextCase textCase)
    {
        if (text is null)
            return null;

        var culture = CultureInfo.CurrentCulture;
        return textCase switch
        {
            TextCase.Upper => text.ToUpper(culture),
            TextCase.Title => culture.TextInfo.ToTitleCase(text.ToLower(culture)),
            TextCase.Sentence => ToSentenceCase(text, culture),
            TextCase.Lower => text.ToLower(culture),
            _ => text,
        };
    }

    private static string ToSentenceCase(string text, CultureInfo culture)
    {
        var chars = text.ToCharArray();
        var startOfSentence = true;
        for (var i = 0; i < chars.Length; i++)
        {
            if (startOfSentence && char.IsLetter(chars[i]))
            {
                chars[i] = char.ToUpper(chars[i], culture);
                startOfSentence = false;
            }
            else if (chars[i] is '.' or '!' or '?' or '\n')
            {
                startOfSentence = true;
            }
        }
        return new string(chars);
    }

    /// <summary>
    /// Where the main text lives: the slide's own box if it has one, then the
    /// theme's box, else the theme margins. Either way it keeps clear of the
    /// caption, so the reference and the verse never sit on each other.
    /// A box is drawn over 1920×1080 and stretched to the canvas; the margins
    /// keep their pixels, so a wider screen gives the words more width.
    /// </summary>
    private static (TextMargin Margin, double Width, double Height) TextArea(
        ITextMetrics metrics, Style style, string? caption, double pixelsPerDip, SlideCanvas canvas)
    {
        var (canvasWidth, canvasHeight) = (canvas.Width, canvas.Height);
        var theme = style.Theme;
        var over = style.Override;

        double? bx = over?.BoxX ?? theme.BoxX;
        double? by = over?.BoxY ?? theme.BoxY;
        double? bw = over?.BoxWidth ?? theme.BoxWidth;
        double? bh = over?.BoxHeight ?? theme.BoxHeight;

        if (bx is not null && by is not null && bw is not null && bh is not null)
        {
            var x = Math.Clamp(bx.Value, 0, CanvasWidth - 100);
            var y = Math.Clamp(by.Value, 0, CanvasHeight - 60);
            var w = Math.Clamp(bw.Value, 100, CanvasWidth - x);
            var h = Math.Clamp(bh.Value, 60, CanvasHeight - y);
            (x, y, w, h) = canvas.Place(x, y, w, h);

            if (caption is not null && CaptionBounds(metrics, theme, caption, pixelsPerDip, canvas) is var c
                && c.Left < x + w && c.Right > x && c.Top < y + h && c.Bottom > y)
            {
                // The box was drawn over the caption: give the caption its
                // strip and keep the text in what is left.
                if (IsCaptionOnTop(theme.CaptionPosition))
                {
                    var top = Math.Min(c.Bottom + CaptionGap, y + h - 60);
                    h -= top - y;
                    y = top;
                }
                else
                {
                    h = Math.Max(60, c.Top - CaptionGap - y);
                }
            }

            (x, y, w, h) = AvoidExtraBoxes(over, x, y, w, h, canvas);
            return (new TextMargin(x, y, canvasWidth - x - w, canvasHeight - y - h), w, h);
        }

        var marginTop = theme.MarginVertical;
        var marginBottom = theme.MarginVertical;
        if (caption is not null)
        {
            var band = theme.CaptionFontSize * CaptionBandFactor;
            if (IsCaptionOnTop(theme.CaptionPosition))
                marginTop += band;
            else
                marginBottom += band;
        }

        var width = Math.Max(200, canvasWidth - 2 * theme.MarginHorizontal);
        var height = Math.Max(150, canvasHeight - marginTop - marginBottom);

        var (ax, ay, aw, ah) = AvoidExtraBoxes(over, theme.MarginHorizontal, marginTop, width, height, canvas);
        return (new TextMargin(ax, ay, canvasWidth - ax - aw, canvasHeight - ay - ah), aw, ah);
    }

    /// <summary>
    /// Takes the area the slide's extra text boxes occupy out of the words'
    /// area (see <see cref="TextAreaCarver"/>): without it a long verse was
    /// drawn right over a box sitting under it. The boxes are measured at the
    /// size the slide view draws them.
    /// </summary>
    private static (double X, double Y, double W, double H) AvoidExtraBoxes(
        SlideOverride? over, double x, double y, double w, double h, SlideCanvas canvas)
    {
        if (over is null || over.TextBoxes.Count == 0)
            return (x, y, w, h);

        var carved = TextAreaCarver.Carve(
            new BoxRect(x, y, w, h),
            over.TextBoxes.Select(canvas.Place)
                .Select(b => new BoxRect(b.X, b.Y, Math.Max(20, b.Width), Math.Max(20, b.Height))));
        return (carved.X, carved.Y, carved.W, carved.H);
    }

    /// <summary>Where the slide view draws the caption, on the slide's canvas.</summary>
    private static (double Left, double Top, double Right, double Bottom) CaptionBounds(
        ITextMetrics metrics, SlideTheme theme, string caption, double pixelsPerDip, SlideCanvas canvas)
    {
        var (canvasWidth, canvasHeight) = (canvas.Width, canvas.Height);
        // The caption is measured in plain letters, whatever the theme's weight.
        var text = metrics.Measure(
            caption, theme.CaptionFontFamily ?? theme.FontFamily, NormalWeight, false,
            theme.CaptionFontSize, double.PositiveInfinity, null, pixelsPerDip);

        var inset = theme.MarginVertical * 0.5;
        var width = Math.Min(text.Width, canvasWidth - 2 * theme.MarginHorizontal);
        var left = theme.CaptionPosition switch
        {
            CaptionPosition.TopLeft or CaptionPosition.BottomLeft => theme.MarginHorizontal,
            CaptionPosition.TopCenter or CaptionPosition.BottomCenter => (canvasWidth - width) / 2,
            _ => canvasWidth - theme.MarginHorizontal - width,
        };
        var top = IsCaptionOnTop(theme.CaptionPosition) ? inset : canvasHeight - inset - text.Height;
        return (left, top, left + width, top + text.Height);
    }

    public static bool IsCaptionOnTop(CaptionPosition position) =>
        position is CaptionPosition.TopLeft or CaptionPosition.TopCenter or CaptionPosition.TopRight;

    private static bool Fits(ITextMetrics metrics, Style style, string main, string? secondary, double size,
        double width, double height, double pixelsPerDip)
    {
        // The words in the second letter are measured in it: a wider letter
        // must not push a long verse out of its box.
        var emphasis = style.EmphasisFor(main);
        var mainHeight = MeasureHeight(metrics, style, main, size, width, pixelsPerDip, emphasis);
        if (mainHeight > height)
            return false;
        if (style.FitToWidth && WidestLine(metrics, style, main, size, pixelsPerDip, emphasis) > width)
            return false;

        if (string.IsNullOrEmpty(secondary))
            return true;

        var secondarySize = Math.Max(20, size * style.SecondaryScale);
        if (MeasureHeight(metrics, style, secondary, secondarySize, width, pixelsPerDip) + SecondarySpacing > height - mainHeight)
            return false;
        return !style.FitToWidth || WidestLine(metrics, style, secondary, secondarySize, pixelsPerDip) <= width;
    }

    /// <summary>Width of the longest line (split on hard breaks) at a given size, unwrapped.</summary>
    private static double WidestLine(ITextMetrics metrics, Style style, string text, double fontSize, double pixelsPerDip,
        TextEmphasis? emphasis = null)
    {
        var widest = 0d;
        var offset = 0;
        foreach (var line in text.Split('\n'))
        {
            var measured = Format(metrics, style, line.Length == 0 ? " " : line, fontSize, double.PositiveInfinity, pixelsPerDip,
                line.Length == 0 ? null : emphasis, offset);
            widest = Math.Max(widest, measured.Width);
            offset += line.Length + 1;
        }
        return widest;
    }

    private static double MeasureHeight(ITextMetrics metrics, Style style, string text, double fontSize, double maxWidth, double pixelsPerDip,
        TextEmphasis? emphasis = null) =>
        Format(metrics, style, text, fontSize, maxWidth, pixelsPerDip, emphasis).Height;

    /// <summary>
    /// The text measured as the screen will lay it out; <paramref name="emphasis"/>
    /// (places in the whole main text, of which this is the part starting at
    /// <paramref name="offset"/>) goes in the second letter.
    /// </summary>
    private static TextMeasure Format(ITextMetrics metrics, Style style, string text, double fontSize, double maxWidth, double pixelsPerDip,
        TextEmphasis? emphasis = null, int offset = 0)
    {
        // Same line height the text on the screen uses, or the measure and
        // the screen disagree as soon as a slide has its own line spacing.
        double? lineHeight = style.LineSpacing is double spacing && spacing > 0 ? fontSize * spacing : null;
        if (PartOf(emphasis, offset, text.Length) is { } here)
            return metrics.Measure(text, style.FontFamily, style.Weight, style.Italic, fontSize, maxWidth, lineHeight, pixelsPerDip, here);
        return metrics.Measure(text, style.FontFamily, style.Weight, style.Italic, fontSize, maxWidth, lineHeight, pixelsPerDip);
    }

    /// <summary>The emphasised words that fall in a part of the main text, with their places in that part; null for none.</summary>
    private static TextEmphasis? PartOf(TextEmphasis? emphasis, int offset, int length)
    {
        if (emphasis is null)
            return null;

        var spans = new List<TextSpan>();
        foreach (var span in emphasis.Spans)
        {
            var start = Math.Max(span.Start, offset) - offset;
            var end = Math.Min(span.End, offset + length) - offset;
            if (end > start)
                spans.Add(new TextSpan(start, end - start));
        }
        return spans.Count == 0 ? null : emphasis with { Spans = spans };
    }

    /// <summary>
    /// The OpenType weight of the emphasised words. With no second letter
    /// chosen they are the main letter, heavier: black over a bold text, bold
    /// over a plain one.
    /// </summary>
    public static int EmphasisWeight(EmphasisLook look, bool mainBold) => look.Heavier
        ? (mainBold ? 900 : 700)
        : (mainBold ? BoldWeight : NormalWeight);

    /// <summary>The theme with the slide's own changes applied.</summary>
    private sealed class Style(SlideContent? slide)
    {
        public SlideTheme Theme { get; } = slide?.Theme ?? SlideTheme.Fallback;
        public SlideOverride? Override { get; } = slide?.Override;

        public double MaxFontSize => Override?.FontSize ?? Theme.MaxFontSize;
        public bool FitToWidth => Override?.FitToWidth ?? Theme.FitToWidth;
        public double? LineSpacing => Override?.LineSpacing;
        public double SecondaryScale => Theme.SecondaryMatchesPrimary ? 1.0 : Theme.SecondaryScale;

        public string FontFamily => Override?.FontFamily ?? Theme.FontFamily;
        public bool Italic => Override?.Italic ?? Theme.Italic;
        public bool Bold => Override?.Bold ?? Theme.Bold;
        public int Weight => Bold ? BoldWeight : NormalWeight;

        private readonly SlideContent? _slide = slide;

        /// <summary>
        /// The emphasised words of the slide, when <paramref name="main"/> is its
        /// whole text (with the casing applied); a part of it, as a verse cut in
        /// two, has none.
        /// </summary>
        public TextEmphasis? EmphasisFor(string main)
        {
            if (_slide is not { Emphasis.Count: > 0 } s || s.MainText.Length != main.Length)
                return null;

            var look = EmphasisLook.Of(Theme, Override);
            return new TextEmphasis(s.Emphasis, look.FontFamily, EmphasisWeight(look, Bold));
        }
    }
}
