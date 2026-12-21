using System.Text;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Songs;

/// <summary>
/// Words of a lyric drawn in the theme's second typeface, to stress them.
/// They are written between asterisks in the song text: «Santo es el
/// *Señor*». Only a pair on the same line counts, with a letter right after
/// the first one and right before the second, so a lone «*» or «x2 *» in an
/// imported song stays as it is.
/// </summary>
public static class LyricEmphasis
{
    public const char Mark = '*';

    /// <summary>
    /// The text without its marks, and where the stressed words fall in it.
    /// </summary>
    public static (string Text, EmphasisMarks Marks) Parse(string? text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf(Mark) < 0)
            return (text ?? string.Empty, EmphasisMarks.None);

        var plain = new StringBuilder(text.Length);
        var spans = new List<TextSpan>();
        var i = 0;
        while (i < text.Length)
        {
            if (text[i] == Mark && ClosingOf(text, i) is int close)
            {
                var start = plain.Length;
                plain.Append(text, i + 1, close - i - 1);
                spans.Add(new TextSpan(start, close - i - 1));
                i = close + 1;
                continue;
            }

            plain.Append(text[i]);
            i++;
        }

        return (plain.ToString(), new EmphasisMarks(spans));
    }

    /// <summary>The text as it is read or searched: marks taken off.</summary>
    public static string Strip(string? text) => Parse(text).Text;

    /// <summary>Whether the text has any stressed word.</summary>
    public static bool HasMarks(string? text) => !Parse(text).Marks.IsEmpty;

    /// <summary>
    /// The «Destacar» button of the song editor: stresses the words selected
    /// in <paramref name="text"/> (widened to whole words), or takes the marks
    /// off when the selection is already inside stressed words. Returns the new
    /// text and the selection that covers the same words in it.
    /// </summary>
    public static (string Text, int Start, int Length) Toggle(string text, int start, int length)
    {
        text ??= string.Empty;
        start = Math.Clamp(start, 0, text.Length);
        length = Math.Clamp(length, 0, text.Length - start);

        // Inside an existing pair: take that pair off.
        if (PairAround(text, start, start + length) is var (open, close))
        {
            var without = text.Remove(close, 1).Remove(open, 1);
            return (without, open, close - open - 1);
        }

        // Spaces at the edges stay out; then widen to whole words, never across a line.
        var from = start;
        var to = start + length;
        while (from < to && char.IsWhiteSpace(text[from]))
            from++;
        while (to > from && char.IsWhiteSpace(text[to - 1]))
            to--;
        while (from > 0 && IsWordChar(text[from - 1]))
            from--;
        while (to < text.Length && IsWordChar(text[to]))
            to++;

        if (from >= to || text.AsSpan(from, to - from).IndexOfAny('\n', '\r') >= 0)
            return (text, start, length);

        var words = text[from..to];
        var marked = text[..from] + Mark + words + Mark + text[to..];
        return (marked, from + 1, words.Length);
    }

    private static (int Open, int Close)? PairAround(string text, int from, int to)
    {
        var i = 0;
        while (i < text.Length)
        {
            if (text[i] == Mark && ClosingOf(text, i) is int close)
            {
                if (from >= i && to <= close + 1)
                    return (i, close);
                i = close + 1;
                continue;
            }
            i++;
        }
        return null;
    }

    /// <summary>Where the mark at <paramref name="open"/> closes, or null when it is not an opening.</summary>
    private static int? ClosingOf(string text, int open)
    {
        if (open + 1 >= text.Length || char.IsWhiteSpace(text[open + 1]) || text[open + 1] == Mark)
            return null;

        for (var j = open + 2; j < text.Length; j++)
        {
            var c = text[j];
            if (c is '\n' or '\r')
                return null;
            if (c == Mark && !char.IsWhiteSpace(text[j - 1]))
                return j;
        }
        return null;
    }

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c is '\'' or '’' or '-';
}
