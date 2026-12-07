namespace EcclesiaCast.Core.Songs;

/// <summary>
/// Bulleted lines written as plain text («• Primer punto»), so they project,
/// copy and search like any other words.
/// </summary>
public static class Bullets
{
    public const string Mark = "• ";

    /// <summary>
    /// Puts a bullet on every written line the selection touches, or takes
    /// them off when all of those lines already have one. Returns the new text
    /// and where the changed lines are, to leave them selected.
    /// </summary>
    public static (string Text, int Start, int Length) Toggle(string text, int start, int length)
    {
        text = text.Replace("\r\n", "\n");
        start = Math.Clamp(start, 0, text.Length);
        var end = Math.Clamp(start + length, start, text.Length);
        // A selection that ends right after a line break does not touch the next line.
        if (end > start && text[end - 1] == '\n')
            end--;

        var from = start == 0 ? 0 : text.LastIndexOf('\n', start - 1) + 1;
        var to = text.IndexOf('\n', end);
        if (to < 0)
            to = text.Length;

        var lines = text[from..to].Split('\n');
        var written = lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
        var remove = written.Count > 0 && written.All(HasMark);

        for (var i = 0; i < lines.Length; i++)
        {
            if (remove)
                lines[i] = HasMark(lines[i]) ? lines[i].TrimStart()[1..].TrimStart() : lines[i];
            else if (!HasMark(lines[i]) && (!string.IsNullOrWhiteSpace(lines[i]) || lines.Length == 1))
                lines[i] = Mark + lines[i].TrimStart();
        }

        var changed = string.Join('\n', lines);
        return (text[..from] + changed + text[to..], from, changed.Length);
    }

    /// <summary>
    /// What Enter does on a bulleted line: the next line starts with a bullet,
    /// and Enter on an empty bullet ends the list. Null on any other line.
    /// </summary>
    public static (string Text, int Caret)? Enter(string text, int caret)
    {
        caret = Math.Clamp(caret, 0, text.Length);
        var from = caret == 0 ? 0 : text.LastIndexOf('\n', caret - 1) + 1;
        var to = text.IndexOf('\n', caret);
        if (to < 0)
            to = text.Length;

        var line = text[from..to].TrimEnd('\r');
        if (!HasMark(line) || caret - from < Mark.Length)
            return null;

        if (line.TrimStart()[1..].Trim().Length == 0)
            return (text[..from] + text[(from + line.Length)..], from);

        var added = "\n" + Mark;
        return (text[..caret] + added + text[caret..].TrimStart(' '), caret + added.Length);
    }

    /// <summary>The bulleted lines of a slide, without their bullets.</summary>
    public static IReadOnlyList<string> Points(string text) =>
        text.Split('\n')
            .Where(HasMark)
            .Select(l => l.Trim()[1..].Trim())
            .Where(l => l.Length > 0)
            .ToList();

    private static bool HasMark(string line) => line.TrimStart().StartsWith('•');
}
