using System.Text;
using System.Text.RegularExpressions;

namespace EcclesiaCast.Core.Songs;

public sealed record ChordToken(string Chord, int Position, string? Detail = null, bool DetailBefore = false);

public sealed record ChordLine(string Text, IReadOnlyList<ChordToken> Chords);

public sealed record ChordChart(IReadOnlyList<ChordLine> Lines);

public static partial class ChordParser
{
    private const string ChordPattern =
        @"[A-G](?:#|b)?(?:maj|min|dim|aug|sus|add|no|M|m)?(?:\d+(?:[#b]\d+)*)?(?:/[A-G](?:#|b)?)?";

    [GeneratedRegex(@"\[(?<chord>" + ChordPattern + @")\]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ChordMarker();

    [GeneratedRegex(@"\{crd\}(?<detail>.*?)\{/crd\}", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ChordDetail();

    [GeneratedRegex(@"(?<![A-Za-z])(?<note>[A-G](?:#|b)?)(?![A-Za-z])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DetailNote();

    public static ChordChart Parse(string? text)
    {
        var lines = (text ?? string.Empty).Replace("\r\n", "\n").Split('\n');
        return new ChordChart(lines.Select(ParseLine).ToList());
    }

    public static string ToPublicText(string? text)
    {
        var clean = ChordMarker().Replace(text ?? string.Empty, string.Empty);
        return ChordDetail().Replace(clean, string.Empty);
    }

    public static string Transpose(string? text, int semitones)
    {
        if (semitones == 0 || string.IsNullOrEmpty(text))
            return text ?? string.Empty;

        var transposed = ChordMarker().Replace(text, match =>
            "[" + ChordTransposer.Transpose(match.Groups["chord"].Value, semitones) + "]");

        return ChordDetail().Replace(transposed, match =>
            "{crd}" + TransposeDetail(match.Groups["detail"].Value, semitones) + "{/crd}");
    }

    public static string TransposeDetail(string? detail, int semitones) =>
        DetailNote().Replace(detail ?? string.Empty,
            note => ChordTransposer.Transpose(note.Groups["note"].Value, semitones));

    public static bool IsChord(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var match = ChordMarker().Match($"[{value.Trim()}]");
        return match.Success && match.Length == value.Trim().Length + 2;
    }

    private static ChordLine ParseLine(string line)
    {
        var matches = ChordMarker().Matches(line)
            .Cast<Match>()
            .Concat(ChordDetail().Matches(line).Cast<Match>())
            .OrderBy(m => m.Index)
            .ToList();

        var text = new StringBuilder();
        var chords = new List<ChordToken>();
        var cursor = 0;

        for (var i = 0; i < matches.Count; i++)
        {
            var match = matches[i];
            text.Append(line, cursor, match.Index - cursor);
            cursor = match.Index + match.Length;

            if (!match.Groups["chord"].Success)
                continue;

            var detail = FindDetail(matches, i);
            chords.Add(new ChordToken(
                match.Groups["chord"].Value,
                text.Length,
                detail?.Match.Groups["detail"].Value,
                detail?.Before == true));
        }

        text.Append(line, cursor, line.Length - cursor);
        return new ChordLine(text.ToString(), chords);
    }

    private static (Match Match, bool Before)? FindDetail(IReadOnlyList<Match> matches, int chordIndex)
    {
        if (chordIndex > 0
            && matches[chordIndex - 1].Groups["detail"].Success
            && matches[chordIndex - 1].Index + matches[chordIndex - 1].Length == matches[chordIndex].Index)
            return (matches[chordIndex - 1], true);

        if (chordIndex + 1 < matches.Count
            && matches[chordIndex + 1].Groups["detail"].Success
            && matches[chordIndex].Index + matches[chordIndex].Length == matches[chordIndex + 1].Index)
            return (matches[chordIndex + 1], false);

        return null;
    }
}
