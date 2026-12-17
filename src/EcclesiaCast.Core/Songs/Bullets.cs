using System.Text.RegularExpressions;

namespace EcclesiaCast.Core.Songs;

/// <summary>
/// Bulleted («• Primer punto») or numbered («1. Primer punto») lines written
/// as plain text, so they project, copy and search like any other words.
/// </summary>
public static partial class Bullets
{
    public const string Mark = "• ";

    [GeneratedRegex(@"^\s*(\d+)[.)]\s*")]
    private static partial Regex NumberMark();

    /// <summary>
    /// Puts a bullet (or a number, with <paramref name="numbered"/>) on every
    /// written line the selection touches, or takes them off when all of those
    /// lines already have that kind. A list of the other kind changes to this
    /// one. Returns the new text and where the changed lines are, to leave
    /// them selected.
    /// </summary>
    public static (string Text, int Start, int Length) Toggle(string text, int start, int length, bool numbered = false)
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
        var remove = written.Count > 0 && written.All(l => numbered ? IsNumbered(l) : IsBullet(l));

        var number = 1;
        for (var i = 0; i < lines.Length; i++)
        {
            if (remove)
            {
                lines[i] = Strip(lines[i]);
            }
            else if (!string.IsNullOrWhiteSpace(lines[i]) || lines.Length == 1)
            {
                lines[i] = (numbered ? $"{number++}. " : Mark) + Strip(lines[i]);
            }
        }

        var changed = string.Join('\n', lines);
        return (text[..from] + changed + text[to..], from, changed.Length);
    }

    /// <summary>
    /// What Enter does on a marked line: the next line starts with a bullet
    /// (or the next number), and Enter on an empty one ends the list. Null on
    /// any other line.
    /// </summary>
    public static (string Text, int Caret)? Enter(string text, int caret)
    {
        caret = Math.Clamp(caret, 0, text.Length);
        var from = caret == 0 ? 0 : text.LastIndexOf('\n', caret - 1) + 1;
        var to = text.IndexOf('\n', caret);
        if (to < 0)
            to = text.Length;

        var line = text[from..to].TrimEnd('\r');
        var prefix = PrefixOf(line);
        if (prefix is null || caret - from < prefix.Length)
            return null;

        if (Strip(line).Trim().Length == 0)
            return (text[..from] + text[(from + line.Length)..], from);

        var next = NumberMark().Match(line) is { Success: true } m
            ? $"{int.Parse(m.Groups[1].Value) + 1}. "
            : Mark;
        var added = "\n" + next;
        return (text[..caret] + added + text[caret..].TrimStart(' '), caret + added.Length);
    }

    /// <summary>The marked lines of a slide, without their bullets or numbers.</summary>
    public static IReadOnlyList<string> Points(string text) =>
        text.Split('\n')
            .Where(l => PrefixOf(l.TrimEnd('\r')) is not null)
            .Select(l => Strip(l.TrimEnd('\r')).Trim())
            .Where(l => l.Length > 0)
            .ToList();

    private static bool IsBullet(string line) => line.TrimStart().StartsWith('•');

    private static bool IsNumbered(string line) => NumberMark().IsMatch(line);

    /// <summary>The bullet or number a line starts with, or null.</summary>
    private static string? PrefixOf(string line)
    {
        if (IsBullet(line))
            return Mark;
        return NumberMark().Match(line) is { Success: true } m ? m.Value.TrimStart() : null;
    }

    /// <summary>The line without its bullet or number.</summary>
    private static string Strip(string line)
    {
        if (IsBullet(line))
            return line.TrimStart()[1..].TrimStart();
        return NumberMark().Replace(line, string.Empty).TrimStart();
    }
}
