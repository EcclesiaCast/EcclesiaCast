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
    /// A numbered slide does not take the name of the one before it.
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

        var unchanged = (int[])goesTo.Clone();

        // The ones moved to another place, with the same words.
        for (var i = 0; i < worded.Count; i++)
        {
            for (var j = 0; goesTo[i] < 0 && j < sections.Count; j++)
            {
                if (!taken[j] && Words(sections[j]) == Words(worded[i]))
                    Pair(i, j);
            }
        }

        // The ones corrected, split or joined: the slide with most of their words.
        // Between the same neighbours as before half of the shorter one is enough.
        var likely =
            from i in Enumerable.Range(0, worded.Count).Where(i => goesTo[i] < 0)
            from j in Enumerable.Range(0, sections.Count).Where(j => !taken[j])
            let shared = Shared(worded[i], sections[j])
            let between = !unchanged.Where((to, k) => to >= 0 && (k < i) != (to < j)).Any()
            where between ? shared.OfShorter >= 0.5 : shared.OfBoth >= 0.6
            orderby shared.OfBoth descending, between descending, i, j
            select (i, j);
        foreach (var (i, j) in likely.ToList())
        {
            if (goesTo[i] < 0 && !taken[j])
                Pair(i, j);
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

        // Two joined into one: the design of the shorter is not lost when the longer has none.
        for (var i = 0; i < worded.Count; i++)
        {
            if (goesTo[i] >= 0 || worded[i].StyleJson is null)
                continue;

            for (var k = 0; k < worded.Count; k++)
            {
                if (goesTo[k] < 0 || sections[goesTo[k]] is not { StyleJson: null } joined || Words(joined) == Words(worded[k]))
                    continue;

                var both = new SongSection { Text = worded[i].Text + "\n" + worded[k].Text };
                if (Shared(worded[i], joined).OfShorter >= 0.5 && Shared(both, joined).OfBoth > Shared(worded[k], joined).OfBoth)
                {
                    joined.StyleJson = worded[i].StyleJson;
                    break;
                }
            }
        }

        // A numbered slide behind one with a name of its own (added or moved in
        // the designer) is read back with that name: it goes on being a number.
        string? named = null;
        for (var i = 0; i < worded.Count; i++)
        {
            if (!int.TryParse(worded[i].Label, out _))
                named = worded[i].Label;
            else if (goesTo[i] >= 0 && named is not null && sections[goesTo[i]].Label == named)
                sections[goesTo[i]].Label = (goesTo[i] + 1).ToString();
        }

        // Each slide with no words, after the one it followed (after all of it, when it was split).
        var result = sections.ToList();
        SongSection? last = null;
        var passed = 0;
        foreach (var old in before)
        {
            if (Words(old).Length > 0)
            {
                var to = goesTo[passed++];
                if (to < 0)
                    continue;

                while (Words(old) != Words(sections[to]) && to + 1 < sections.Count && !taken[to + 1]
                       && Shared(old, sections[to + 1]).OfSecond >= 0.5)
                    to++;
                last = sections[to];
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

    /// <summary>How much two slides have the same words: of the shorter one, of both together and of the second one.</summary>
    private static (double OfShorter, double OfBoth, double OfSecond) Shared(SongSection one, SongSection other)
    {
        var words = LyricsSearch.Normalize(one.Text).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        var others = LyricsSearch.Normalize(other.Text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Count == 0 || others.Length == 0)
            return default;

        double count = words.Count;
        double same = others.Count(words.Remove);
        return (same / Math.Min(count, others.Length), 2 * same / (count + others.Length), same / others.Length);
    }

    /// <summary>As the lyrics are read back: each line without its edges.</summary>
    private static string Words(SongSection section) =>
        string.Join('\n', section.Text.Split('\n').Select(l => l.Trim())).Trim();
}
