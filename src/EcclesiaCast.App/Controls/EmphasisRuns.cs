using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// The words written between asterisks, drawn in the second letter: the
/// same dressing for the screen, the previews and the thumbnails.
/// </summary>
internal static class EmphasisRuns
{
    /// <summary>
    /// The weight of the emphasised words. With no second letter chosen they
    /// are the main letter, heavier: black over a bold text, bold over a plain one.
    /// </summary>
    public static FontWeight Weight(EmphasisLook look, bool mainBold) => look.Heavier
        ? (mainBold ? FontWeights.Black : FontWeights.Bold)
        : (mainBold ? FontWeights.SemiBold : FontWeights.Normal);

    public static void Dress(Run run, EmphasisLook look, bool mainBold, string mainColor)
    {
        run.FontFamily = new FontFamily(look.FontFamily);
        run.FontWeight = Weight(look, mainBold);
        if (!string.Equals(look.Color, mainColor, StringComparison.OrdinalIgnoreCase) && BrushOf(look.Color) is { } brush)
            run.Foreground = brush;
    }

    /// <summary>
    /// Fills <paramref name="inlines"/> with <paramref name="text"/>, its
    /// emphasised words dressed. Spans past the end of the text are left out.
    /// </summary>
    public static void Fill(InlineCollection inlines, string text, IReadOnlyList<TextSpan> spans,
        EmphasisLook look, bool mainBold, string mainColor)
    {
        inlines.Clear();
        var at = 0;
        foreach (var span in EmphasisText.Within(spans, text.Length).OrderBy(s => s.Start))
        {
            if (span.Start < at)
                continue;
            if (span.Start > at)
                inlines.Add(new Run(text[at..span.Start]));
            var run = new Run(text.Substring(span.Start, span.Length));
            Dress(run, look, mainBold, mainColor);
            inlines.Add(run);
            at = span.End;
        }
        if (at < text.Length)
            inlines.Add(new Run(text[at..]));
    }

    private static Brush? BrushOf(string? hex)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(hex) && ColorConverter.ConvertFromString(hex) is Color color)
            {
                var brush = new SolidColorBrush(color);
                brush.Freeze();
                return brush;
            }
        }
        catch (FormatException)
        {
        }
        return null;
    }
}
