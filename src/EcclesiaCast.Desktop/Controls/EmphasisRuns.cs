using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Rendering;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The words written between asterisks, drawn in the second letter («Letra
/// para destacar»), as WPF's <c>EmphasisRuns</c>: the same dressing for the
/// screen, the previews and the cards.
/// </summary>
internal static class EmphasisRuns
{
    /// <summary>
    /// The emphasised words of <paramref name="shown"/>, the main text as it is
    /// drawn, with their letter; null when there are none. Their places are in
    /// the slide's text: a text of another length has none.
    /// </summary>
    public static TextEmphasis? Of(SlideContent? slide, string? shown)
    {
        if (slide is null || slide.Emphasis.Count == 0 || shown is null || shown.Length != slide.MainText.Length)
            return null;

        var spans = EmphasisText.Within(slide.Emphasis, shown.Length);
        if (spans.Count == 0)
            return null;

        var look = EmphasisLook.Of(slide.Theme, slide.Override);
        return new TextEmphasis(spans, look.FontFamily, SlideTextFit.EmphasisWeight(look, new SlideStyle(slide).Bold));
    }

    /// <summary>Gives a piece of the main words the second letter, and its colour when it is another.</summary>
    public static void Dress(Run run, TextEmphasis emphasis, SlideContent? slide)
    {
        var style = new SlideStyle(slide);
        var face = AvaloniaFontCatalog.Current.Face(emphasis.FontFamily, emphasis.Weight, style.Italic);
        run.FontFamily = face.Family;
        run.FontWeight = face.Weight;
        run.FontStyle = face.Style;
        run.FontStretch = face.Stretch;

        var look = EmphasisLook.Of(slide?.Theme, slide?.Override);
        if (!string.Equals(look.Color, style.TextColor, StringComparison.OrdinalIgnoreCase)
            && ThumbnailDecor.Brush(look.Color) is { } brush)
            run.Foreground = brush;
    }

    /// <summary>Writes <paramref name="text"/> in the block, its emphasised words dressed.</summary>
    public static void Fill(TextBlock block, string text, TextEmphasis emphasis, SlideContent? slide)
    {
        var inlines = new InlineCollection();
        var at = 0;
        foreach (var span in emphasis.Spans.OrderBy(s => s.Start))
        {
            if (span.Start < at)
                continue;
            if (span.Start > at)
                inlines.Add(new Run(text[at..span.Start]));
            var run = new Run(text.Substring(span.Start, span.Length));
            Dress(run, emphasis, slide);
            inlines.Add(run);
            at = span.End;
        }

        if (at < text.Length)
            inlines.Add(new Run(text[at..]));
        block.Text = null;
        block.Inlines = inlines;
    }
}
