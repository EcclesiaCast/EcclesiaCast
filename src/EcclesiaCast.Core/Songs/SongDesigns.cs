namespace EcclesiaCast.Core.Songs;

/// <summary>
/// What happens to the slide designs when the lyrics of a song are edited: the
/// text is read back as new slides, and each design has to find its own again.
/// </summary>
public static class SongDesigns
{
    /// <summary>
    /// <paramref name="sections"/> (the slides read from the edited lyrics) with
    /// the designs of <paramref name="existing"/>. A design stays with its words
    /// when a slide is added, split or taken out before it, and a slide with no
    /// words (only a picture), which the lyrics cannot show, stays in its place.
    /// </summary>
    public static List<SongSection> Keep(IEnumerable<SongSection> existing, List<SongSection> sections)
    {
        var before = existing.OrderBy(s => s.Order).ToList();
        var worded = before.Where(s => Words(s).Length > 0).ToList();

        // The slides with the same words in the same order (the longest run of them).
        var run = new int[worded.Count + 1, sections.Count + 1];
        for (var i = worded.Count - 1; i >= 0; i--)
            for (var j = sections.Count - 1; j >= 0; j--)
                run[i, j] = Words(worded[i]) == Words(sections[j])
                    ? run[i + 1, j + 1] + 1
                    : Math.Max(run[i + 1, j], run[i, j + 1]);

        var goesTo = new int[worded.Count];
        Array.Fill(goesTo, -1);
        var taken = new bool[sections.Count];
        void Pair(int from, int to) => (goesTo[from], taken[to]) = (to, true);

        for (int i = 0, j = 0; i < worded.Count && j < sections.Count;)
        {
            if (Words(worded[i]) == Words(sections[j]))
                Pair(i++, j++);
            else if (run[i + 1, j] >= run[i, j + 1])
                i++;
            else
                j++;
        }

        // The ones moved to another place, with the same words.
        for (var i = 0; i < worded.Count; i++)
        {
            for (var j = 0; goesTo[i] < 0 && j < sections.Count; j++)
            {
                if (!taken[j] && Words(sections[j]) == Words(worded[i]))
                    Pair(i, j);
            }
        }

        // The ones rewritten: in order, between the same neighbours as before.
        for (var i = 0; i < worded.Count; i++)
        {
            var next = i == 0 ? 0 : goesTo[i - 1] + 1;
            if (goesTo[i] < 0 && (i == 0 || goesTo[i - 1] >= 0) && next < sections.Count && !taken[next])
                Pair(i, next);
        }

        for (var i = 0; i < worded.Count; i++)
        {
            if (goesTo[i] >= 0)
                sections[goesTo[i]].StyleJson = worded[i].StyleJson;
        }

        // Each slide with no words, after the one it followed.
        var result = sections.ToList();
        SongSection? last = null;
        var passed = 0;
        foreach (var old in before)
        {
            if (Words(old).Length > 0)
            {
                last = goesTo[passed] >= 0 ? sections[goesTo[passed]] : last;
                passed++;
                continue;
            }

            if (old.GetOverride() is null)
                continue;

            var kept = new SongSection { Label = old.Label, Text = old.Text, StyleJson = old.StyleJson };
            result.Insert(last is null ? 0 : result.IndexOf(last) + 1, kept);
            last = kept;
        }

        for (var i = 0; i < result.Count; i++)
            result[i].Order = i;
        return result;
    }

    /// <summary>As the lyrics are read back: each line without its edges.</summary>
    private static string Words(SongSection section) =>
        string.Join('\n', section.Text.Split('\n').Select(l => l.Trim())).Trim();
}
