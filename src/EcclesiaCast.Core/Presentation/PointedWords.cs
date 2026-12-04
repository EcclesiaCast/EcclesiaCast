namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// Which words are meant by pointing at a projected text with the mouse, as
/// the operator does over the Live preview: a click takes the word under it, a
/// drag the phrase it swept. Which letter is under each point is asked to the
/// engine that drew the text; from there on, both windows decide here.
/// </summary>
public static class PointedWords
{
    /// <summary>
    /// The stretch between two places of <paramref name="text"/> (each the
    /// position between two letters, or null for a point off the text),
    /// widened to whole words. With one place off the text, the other counts
    /// twice. Null when both are, or when there is nothing there to paint.
    /// This is what is drawn as selected while the mouse is down.
    /// </summary>
    public static TextSpan? Swept(string text, int? from, int? to)
    {
        if (text.Length == 0 || (from is null && to is null))
            return null;

        var a = from ?? to!.Value;
        var b = to ?? from!.Value;
        var start = Math.Clamp(Math.Min(a, b), 0, text.Length);
        var end = Math.Clamp(Math.Max(a, b), 0, text.Length);

        // A click lands between two letters, or just after the last one.
        if (start == end && start > 0 && (start == text.Length || !IsWordChar(text[start])))
            start = end = start - 1;

        while (start > 0 && IsWordChar(text[start - 1]))
            start--;
        while (end < text.Length && IsWordChar(text[end]))
            end++;

        return start < end ? new TextSpan(start, end - start) : null;
    }

    /// <summary>
    /// What gets marked when the mouse is let go: <see cref="Swept"/> without
    /// the spaces at its edges, and null when it has no letter or digit.
    /// </summary>
    public static TextSpan? Marked(string text, int? from, int? to)
    {
        if (Swept(text, from, to) is not { } swept)
            return null;

        var phrase = text.Substring(swept.Start, swept.Length);
        if (!phrase.Any(char.IsLetterOrDigit))
            return null;

        // The edges are trimmed so a drag that took a space marks the words only.
        var lead = phrase.Length - phrase.TrimStart().Length;
        return new TextSpan(swept.Start + lead, phrase.Trim().Length);
    }

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c is '\'' or '’' or '-';
}
