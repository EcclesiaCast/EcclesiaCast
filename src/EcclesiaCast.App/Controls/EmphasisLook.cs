using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// How the stressed words of a song (written between asterisks) are drawn:
/// in the theme's second typeface, or, when it has none, in italics (upright
/// when the theme is italic), with the theme's emphasis colour if it has one.
/// The same rule for the screen, the cards and the measure that fits the text.
/// </summary>
internal sealed class EmphasisLook
{
    private EmphasisLook(FontFamily? family, FontStyle? style, Brush? foreground)
    {
        Family = family;
        Style = style;
        Foreground = foreground;
    }

    public FontFamily? Family { get; }

    public FontStyle? Style { get; }

    public Brush? Foreground { get; }

    public static EmphasisLook Of(SlideTheme theme, bool italic)
    {
        FontFamily? family = null;
        FontStyle? style = null;
        if (string.IsNullOrWhiteSpace(theme.EmphasisFontFamily))
            style = italic ? FontStyles.Normal : FontStyles.Italic;
        else
            family = new FontFamily(theme.EmphasisFontFamily.Trim());

        Brush? foreground = null;
        if (!string.IsNullOrWhiteSpace(theme.EmphasisColor))
        {
            try
            {
                var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.EmphasisColor.Trim()));
                brush.Freeze();
                foreground = brush;
            }
            catch (FormatException)
            {
            }
        }

        return new EmphasisLook(family, style, foreground);
    }

    /// <summary>The marks of a slide that fall inside its text as shown.</summary>
    public static IReadOnlyList<TextSpan> MarksOf(SlideContent? slide, string? text) =>
        slide?.Emphasis is { IsEmpty: false } marks && !string.IsNullOrEmpty(text)
            ? marks.Within(text.Length)
            : [];

    public void Dress(Run run, bool keepColor = false)
    {
        if (Family is not null)
            run.FontFamily = Family;
        if (Style is { } style)
            run.FontStyle = style;
        if (!keepColor && Foreground is not null)
            run.Foreground = Foreground;
    }

    /// <summary>Gives the stressed stretches of a measured text their typeface.</summary>
    public void Dress(FormattedText text, IEnumerable<TextSpan> marks, int offset = 0, int length = int.MaxValue)
    {
        foreach (var mark in marks)
        {
            var start = Math.Max(mark.Start - offset, 0);
            var end = Math.Min(mark.End - offset, Math.Min(length, text.Text.Length));
            if (end <= start)
                continue;

            if (Family is not null)
                text.SetFontFamily(Family, start, end - start);
            if (Style is { } style)
                text.SetFontStyle(style, start, end - start);
        }
    }

    /// <summary>
    /// Fills a text block with <paramref name="text"/>, its stressed words dressed.
    /// </summary>
    public void Fill(InlineCollection inlines, string text, IReadOnlyList<TextSpan> marks)
    {
        inlines.Clear();
        var position = 0;
        foreach (var mark in marks)
        {
            if (mark.Start < position)
                continue;
            if (mark.Start > position)
                inlines.Add(new Run(text[position..mark.Start]));

            var run = new Run(text.Substring(mark.Start, mark.Length));
            Dress(run);
            inlines.Add(run);
            position = mark.End;
        }

        if (position < text.Length)
            inlines.Add(new Run(text[position..]));
    }
}
