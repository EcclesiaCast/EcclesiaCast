using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Utilities;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Rendering;

namespace EcclesiaCast.Desktop.Platform;

/// <summary>
/// Measures text with Avalonia's <see cref="TextLayout"/>, the engine its
/// <c>TextBlock</c>s draw with, for the shared fitting of the slide text
/// (<see cref="SlideTextFit"/>). The font is the one really drawn on this
/// computer (<see cref="AvaloniaFontCatalog.Resolve"/>).
/// </summary>
public sealed class AvaloniaTextMetrics(AvaloniaFontCatalog fonts) : ITextMetrics
{
    public static AvaloniaTextMetrics Current => _current ??= new AvaloniaTextMetrics(AvaloniaFontCatalog.Current);

    private static AvaloniaTextMetrics? _current;

    /// <remarks>
    /// Avalonia lays text out in device-independent pixels whatever the
    /// screen, so <paramref name="pixelsPerDip"/> changes nothing here.
    /// </remarks>
    public TextMeasure Measure(string text, string fontFamily, int weight, bool italic, double fontSize,
        double maxWidth, double? lineHeight, double pixelsPerDip) =>
        Measure(text, fontFamily, weight, italic, fontSize, maxWidth, lineHeight, pixelsPerDip, null);

    /// <summary>The same with some of the words in the second letter («Letra para destacar»).</summary>
    public TextMeasure Measure(string text, string fontFamily, int weight, bool italic, double fontSize,
        double maxWidth, double? lineHeight, double pixelsPerDip, TextEmphasis? emphasis)
    {
        using var layout = Layout(text, fontFamily, weight, italic, fontSize, maxWidth, lineHeight, emphasis);
        return new TextMeasure(layout.WidthIncludingTrailingWhitespace, layout.Height);
    }

    /// <summary>The lines as the layout cuts them, without the line breaks, for the tests and the benches.</summary>
    public IReadOnlyList<string> Lines(string text, string fontFamily, int weight, bool italic, double fontSize,
        double maxWidth, double? lineHeight)
    {
        using var layout = Layout(text, fontFamily, weight, italic, fontSize, maxWidth, lineHeight);
        return layout.TextLines
            .Select(line => text.Substring(line.FirstTextSourceIndex, Math.Min(line.Length, text.Length - line.FirstTextSourceIndex))
                .TrimEnd('\r', '\n').Trim())
            .ToList();
    }

    /// <summary>
    /// The text with the space where each line wraps turned into a line break,
    /// so the lines stay the same and none ends in a space. WPF leaves that
    /// space out when it aligns a line to the right or the centre; Avalonia
    /// counts it, and a right-aligned line came out a space short of the edge.
    /// The text keeps its length (the highlighted words keep their places).
    /// </summary>
    public string BreakWhereWrapped(string text, string fontFamily, int weight, bool italic, double fontSize,
        double maxWidth, double? lineHeight, TextEmphasis? emphasis = null)
    {
        if (string.IsNullOrEmpty(text) || double.IsPositiveInfinity(maxWidth))
            return text;

        using var layout = Layout(text, fontFamily, weight, italic, fontSize, maxWidth, lineHeight, emphasis);
        char[]? chars = null;
        foreach (var line in layout.TextLines.Take(layout.TextLines.Count - 1))
        {
            var last = line.FirstTextSourceIndex + line.Length - 1;
            if (last >= 0 && last < text.Length && text[last] == ' ')
            {
                chars ??= text.ToCharArray();
                chars[last] = '\n';
            }
        }
        return chars is null ? text : new string(chars);
    }

    private TextLayout Layout(string text, string fontFamily, int weight, bool italic, double fontSize,
        double maxWidth, double? lineHeight, TextEmphasis? emphasis = null)
    {
        var face = fonts.Face(fontFamily, weight, italic);
        return new(
            text,
            face.Typeface,
            fontSize,
            Brushes.White,
            textWrapping: double.IsPositiveInfinity(maxWidth) ? TextWrapping.NoWrap : TextWrapping.Wrap,
            maxWidth: maxWidth,
            lineHeight: lineHeight ?? double.NaN,
            letterSpacing: face.LetterSpacing(fontSize),
            textStyleOverrides: emphasis is null ? null : Emphasised(emphasis, italic, fontSize));
    }

    private List<ValueSpan<TextRunProperties>> Emphasised(TextEmphasis emphasis, bool italic, double fontSize)
    {
        var face = fonts.Face(emphasis.FontFamily, emphasis.Weight, italic);
        // Avalonia spaces the letters of a whole paragraph alike, so a thickened
        // second letter keeps the spacing of the main one, here as on the screen.
        var letter = new GenericTextRunProperties(face.Typeface, fontSize, foregroundBrush: Brushes.White);
        return emphasis.Spans.OrderBy(s => s.Start)
            .Select(s => new ValueSpan<TextRunProperties>(s.Start, s.Length, letter)).ToList();
    }
}
