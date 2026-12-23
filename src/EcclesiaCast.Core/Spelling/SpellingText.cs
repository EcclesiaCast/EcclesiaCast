using System.Text;
using System.Text.RegularExpressions;

namespace EcclesiaCast.Core.Spelling;

/// <summary>A stretch of a text: a word, or the part of it to look at again.</summary>
public readonly record struct TextRange(int Start, int Length)
{
    public int End => Start + Length;

    /// <summary>True for a caret inside the word or at either of its ends.</summary>
    public bool Touches(int caret) => caret >= Start && caret <= End;
}

/// <summary>
/// Which words of a text the spelling checker looks at. What Windows' checker
/// leaves alone in WPF is left alone here too: words with a number («x2»),
/// all in capitals, links, addresses and #labels. On top of that, what is not
/// prose in a song: the <c>[Coro]</c> lines and the chords.
/// </summary>
public static partial class SpellingText
{
    /// <summary>The same line LyricsParser takes as the label of the paragraphs below it.</summary>
    [GeneratedRegex(@"^\s*\[[^\]]+\]\s*$")]
    private static partial Regex TagLine();

    /// <summary>Everything between spaces, with what is stuck to it.</summary>
    [GeneratedRegex(@"\S+")]
    private static partial Regex Chunk();

    /// <summary>Letters and numbers together, with an apostrophe inside («O'Higgins»).</summary>
    [GeneratedRegex(@"[\p{L}\p{M}\p{N}]+(?:['’][\p{L}\p{M}\p{N}]+)*")]
    private static partial Regex Word();

    [GeneratedRegex(@"://|@|_|^[^\p{L}\p{N}]*(?:www\.|#)|[\p{L}\p{N}]\.(?:com|org|net|app|info|edu|gob|gov|tv|io)(?![\p{L}\p{N}])", RegexOptions.IgnoreCase)]
    private static partial Regex LinkOrLabel();

    private const string ChordName =
        @"(?:[A-G]|Do|Re|Mi|Fa|Sol|La|Si)[#b♯♭]?(?:maj|min|dim|aug|sus|add|m|M)?\d{0,2}(?:(?:sus|add)\d{1,2})?(?:/(?:[A-G]|Do|Re|Mi|Fa|Sol|La|Si)[#b♯♭]?)?";

    /// <summary>A line with nothing but chords, over the words of a song.</summary>
    [GeneratedRegex(@"^[\s|\-]*" + ChordName + @"(?:[\s|\-]+" + ChordName + @")*[\s|\-]*$")]
    private static partial Regex ChordLine();

    /// <summary>A chord written inside the words: «[G]Santo».</summary>
    [GeneratedRegex(@"\[" + ChordName + @"\]")]
    private static partial Regex InlineChord();

    /// <summary>The words to check in the lines <paramref name="range"/> touches.</summary>
    public static List<TextRange> Words(string text, TextRange range)
    {
        var words = new List<TextRange>();
        var whole = WholeLines(text, range);
        var start = whole.Start;
        while (start < whole.End)
        {
            var end = text.AsSpan(start, whole.End - start).IndexOfAny('\n', '\r');
            end = end < 0 ? whole.End : start + end;
            AddLine(text, start, end, words);
            start = end + 1;
        }

        return words;
    }

    public static List<TextRange> Words(string text) => Words(text, new TextRange(0, text.Length));

    /// <summary>
    /// <paramref name="range"/> grown to whole lines: whether a word counts
    /// depends on its line (a label, chords).
    /// </summary>
    public static TextRange WholeLines(string text, TextRange range)
    {
        var start = Math.Clamp(range.Start, 0, text.Length);
        var end = Math.Clamp(range.End, start, text.Length);
        while (start > 0 && text[start - 1] is not ('\n' or '\r'))
            start--;
        while (end < text.Length && text[end] is not ('\n' or '\r'))
            end++;
        return new TextRange(start, end - start);
    }

    /// <summary>
    /// The word as the dictionaries have it: accents in one piece (a Mac may
    /// paste «é» as «e» and an accent) and the straight apostrophe.
    /// </summary>
    public static string Plain(string word) => word.Normalize(NormalizationForm.FormC).Replace('’', '\'');

    private static void AddLine(string text, int start, int end, List<TextRange> words)
    {
        var line = text[start..end];
        if (string.IsNullOrWhiteSpace(line) || TagLine().IsMatch(line) || ChordLine().IsMatch(line))
            return;

        // Blanked, not taken out, so every place in the line stays the same.
        line = InlineChord().Replace(line, chord => new string(' ', chord.Length));

        foreach (Match chunk in Chunk().Matches(line))
        {
            if (LinkOrLabel().IsMatch(chunk.Value))
                continue;

            foreach (Match word in Word().Matches(chunk.Value))
            {
                if (IsChecked(word.Value))
                    words.Add(new TextRange(start + chunk.Index + word.Index, word.Length));
            }
        }
    }

    /// <summary>Not a loose letter, nor with a number in it, nor all in capitals.</summary>
    private static bool IsChecked(string word)
    {
        var letters = 0;
        var small = false;
        foreach (var c in word)
        {
            if (char.IsNumber(c))
                return false;
            if (!char.IsLetter(c))
                continue;
            letters++;
            small |= !char.IsUpper(c);
        }

        return letters > 1 && small;
    }
}
