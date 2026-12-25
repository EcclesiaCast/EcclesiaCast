using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// Words written between asterisks in the lyrics, <c>Cristo *vive* en mí</c>,
/// the way WhatsApp marks bold: they are projected in the theme's second
/// letter («Letra para destacar»). Asked for on 19/12/2026 from Copiapó.
/// <para>
/// The rules keep ordinary asterisks as they are: a pair only counts when it
/// sits on one line, holds something, and its words touch both asterisks
/// (<c>*vive*</c> yes, <c>5 * 3 * 2</c> no). A lone asterisk stays written.
/// </para>
/// </summary>
public static class EmphasisText
{
    public const char Mark = '*';

    /// <summary>
    /// The text without the asterisks that mark emphasis, and where the
    /// emphasised words fall in that clean text.
    /// </summary>
    public static (string Text, IReadOnlyList<TextSpan> Spans) Parse(string? marked)
    {
        if (string.IsNullOrEmpty(marked) || marked.IndexOf(Mark) < 0)
            return (marked ?? string.Empty, []);

        var text = new System.Text.StringBuilder(marked.Length);
        var spans = new List<TextSpan>();
        var i = 0;
        while (i < marked.Length)
        {
            var c = marked[i];
            if (c == Mark && ClosingOf(marked, i) is int close)
            {
                var inner = marked.Substring(i + 1, close - i - 1);
                spans.Add(new TextSpan(text.Length, inner.Length));
                text.Append(inner);
                i = close + 1;
                continue;
            }

            text.Append(c);
            i++;
        }
        return (text.ToString(), spans);
    }

    /// <summary>The text as it is projected: the marking asterisks taken out.</summary>
    public static string Strip(string? marked) => Parse(marked).Text;

    /// <summary>True when the text has at least one emphasised word.</summary>
    public static bool HasEmphasis(string? marked) => Parse(marked).Spans.Count > 0;

    /// <summary>
    /// The asterisk that closes the one at <paramref name="open"/>, or null
    /// when that one is just an asterisk: no partner on the same line, nothing
    /// between them, or space touching either of them.
    /// </summary>
    private static int? ClosingOf(string text, int open)
    {
        var close = -1;
        for (var j = open + 1; j < text.Length; j++)
        {
            if (text[j] is '\n' or '\r')
                return null;
            if (text[j] == Mark)
            {
                close = j;
                break;
            }
        }

        if (close < 0 || close == open + 1)
            return null;
        if (char.IsWhiteSpace(text[open + 1]) || char.IsWhiteSpace(text[close - 1]))
            return null;
        return close;
    }

    /// <summary>
    /// What the editor's «Destacar» button does to a selection: puts it
    /// between asterisks, or takes them away when it already was. Spaces at
    /// the edges of the selection stay outside (a pair touching a space would
    /// not count). Returns the new text and the selection over the words.
    /// With nothing selected, the word under the caret is taken.
    /// </summary>
    public static (string Text, int Start, int Length) Toggle(string text, int start, int length)
    {
        text ??= string.Empty;
        start = Math.Clamp(start, 0, text.Length);
        length = Math.Clamp(length, 0, text.Length - start);

        if (length == 0)
            (start, length) = WordAt(text, start);

        // Spaces and line breaks at the edges stay out.
        while (length > 0 && char.IsWhiteSpace(text[start]))
        {
            start++;
            length--;
        }
        while (length > 0 && char.IsWhiteSpace(text[start + length - 1]))
            length--;
        if (length == 0)
            return (text, start, 0);

        var end = start + length;

        // Already marked, with the asterisks just outside or taken in the selection.
        if (start > 0 && end < text.Length && text[start - 1] == Mark && text[end] == Mark
            && ClosingOf(text, start - 1) == end)
        {
            var bare = text.Remove(end, 1).Remove(start - 1, 1);
            return (bare, start - 1, length);
        }
        if (length >= 3 && text[start] == Mark && text[end - 1] == Mark && ClosingOf(text, start) == end - 1)
        {
            var bare = text.Remove(end - 1, 1).Remove(start, 1);
            return (bare, start, length - 2);
        }

        // Marks inside the selection go: the whole of it gets one pair.
        var piece = text.Substring(start, length);
        if (piece.Contains('\n') || piece.Contains('\r'))
        {
            // A pair can't cross a line: each line gets its own.
            var lines = piece.Split('\n').Select(l => Wrap(Strip(l.TrimEnd('\r')).Trim(), l)).ToList();
            var wrapped = string.Join("\n", lines);
            return (text[..start] + wrapped + text[end..], start, wrapped.Length);
        }

        var inner = Strip(piece);
        var marked = Mark + inner + Mark;
        return (text[..start] + marked + text[end..], start, marked.Length);

        static string Wrap(string clean, string original)
        {
            if (clean.Length == 0)
                return original;
            var lead = original.Length - original.TrimStart().Length;
            var trail = original.Length - original.TrimEnd().Length;
            return original[..lead] + Mark + clean + Mark + original[(original.Length - trail)..];
        }
    }

    /// <summary>
    /// The toggle of the new interface: as <see cref="Toggle"/>, but it never
    /// leaves loose asterisks. A selection that touches a marked group takes
    /// the whole group (part of <c>*uno dos*</c> unmarks it), several lines
    /// already marked are all unmarked, the section lines (<c>[Coro]</c>) are
    /// left as they are, and what a pair cannot mark is not touched. The WPF
    /// editor keeps <see cref="Toggle"/> (docs/pendientes.md).
    /// </summary>
    public static (string Text, int Start, int Length) ToggleGroups(string text, int start, int length)
    {
        text ??= string.Empty;
        start = Math.Clamp(start, 0, text.Length);
        length = Math.Clamp(length, 0, text.Length - start);
        if (length == 0)
            (start, length) = WordAt(text, start);

        var pieces = PiecesOf(text, start, start + length);
        if (pieces.Count == 0)
            return (text, start, length);

        var unmark = pieces.TrueForAll(p => p.Marked);
        var (from, to) = (pieces[0].Start, pieces[^1].End);
        for (var i = pieces.Count - 1; i >= 0; i--)
        {
            var piece = pieces[i];
            if (piece.Marked && !unmark)
                continue;

            var words = text[piece.Start..piece.End];
            var put = unmark ? words[1..^1] : Mark + Strip(words) + Mark;
            text = text[..piece.Start] + put + text[piece.End..];
            to += put.Length - words.Length;
        }

        return (text, from, to - from);
    }

    /// <summary>A stretch of one line to mark or unmark; <see cref="Marked"/> when it is exactly one marked group.</summary>
    private readonly record struct Piece(int Start, int End, bool Marked);

    /// <summary>What the selection takes of each line, with the marked groups it touches whole.</summary>
    private static List<Piece> PiecesOf(string text, int from, int to)
    {
        var pieces = new List<Piece>();
        for (var line = 0; line < text.Length && line < to;)
        {
            var next = text.IndexOf('\n', line);
            var end = next < 0 ? text.Length : next;
            var (start, stop) = (Math.Max(from, line), Math.Min(to, end));
            while (start < stop && char.IsWhiteSpace(text[start]))
                start++;
            while (start < stop && char.IsWhiteSpace(text[stop - 1]))
                stop--;

            if (start < stop && !LyricsTags.IsTagLine(text[line..end]))
            {
                var marked = false;
                for (var i = line; i < end; i++)
                {
                    if (text[i] != Mark || ClosingOf(text, i) is not int close)
                        continue;
                    if (i < stop && close >= start)
                    {
                        (start, stop) = (Math.Min(start, i), Math.Max(stop, close + 1));
                        marked = start == i && stop == close + 1;
                    }
                    i = close;
                }

                // An asterisk of the song inside the words can make the pair fail.
                if (marked || Parse(Mark + Strip(text[start..stop]) + Mark) is { Spans: [{ Start: 0 } only], Text: var clean }
                    && only.Length == clean.Length)
                    pieces.Add(new Piece(start, stop, marked));
            }

            line = end + 1;
        }

        return pieces;
    }

    private static (int Start, int Length) WordAt(string text, int at)
    {
        var start = at;
        var end = at;
        while (start > 0 && IsWordChar(text[start - 1]))
            start--;
        while (end < text.Length && IsWordChar(text[end]))
            end++;
        return (start, end - start);

        static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c is '\'' or '’' or '-';
    }

    /// <summary>
    /// Keeps the spans that fall inside a text of <paramref name="length"/>
    /// characters, cutting the ones that run past its end.
    /// </summary>
    public static IReadOnlyList<TextSpan> Within(IReadOnlyList<TextSpan> spans, int length)
    {
        if (spans.Count == 0)
            return spans;
        var kept = new List<TextSpan>(spans.Count);
        foreach (var span in spans)
        {
            if (span.Start >= length)
                continue;
            kept.Add(new TextSpan(span.Start, Math.Min(span.End, length) - span.Start));
        }
        return kept;
    }
}

/// <summary>
/// How the emphasised words of a slide look: the second letter of the
/// slide's own design or of its theme; with none chosen, the main letter made
/// heavier. Each drawing (the screen, the previews, the web output) turns this
/// into its own kind of letter.
/// </summary>
public readonly record struct EmphasisLook(string FontFamily, bool Heavier, string Color)
{
    public static EmphasisLook Of(SlideTheme? theme, SlideOverride? over)
    {
        theme ??= SlideTheme.Fallback;
        var chosen = Clean(over?.EmphasisFontFamily) ?? Clean(theme.EmphasisFontFamily);
        var main = over?.FontFamily ?? theme.FontFamily;
        var color = Clean(theme.EmphasisColor) ?? over?.TextColor ?? theme.TextColor;
        return new EmphasisLook(chosen ?? main, chosen is null, color);

        static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
