namespace EcclesiaCast.Core.Songs;

/// <summary>
/// Which slides of a song or a sermon the gallery of looks shows, so a look is
/// judged on more than one kind of slide: a sermon's title, points and verse;
/// a song's verse, chorus and bridge.
/// </summary>
public static class LookSamples
{
    /// <summary>How many slides the gallery shows under its big preview.</summary>
    public const int Max = 4;

    /// <summary>
    /// The slides to show, by their labels, in the order they come. A sermon
    /// shows the first of each kind (title, text, points, verse); a song the
    /// first of each part (verse, chorus…). The slide chosen in the editor
    /// (<paramref name="selected"/>) is always among them.
    /// </summary>
    public static IReadOnlyList<int> Pick(IReadOnlyList<string?> labels, int selected, bool sermon, int max = Max)
    {
        max = Math.Max(1, max);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var picked = new List<int>();
        for (var i = 0; i < labels.Count && picked.Count < max; i++)
        {
            if (seen.Add(KindOf(labels[i], sermon)))
                picked.Add(i);
        }

        if (selected >= 0 && selected < labels.Count && !picked.Contains(selected))
        {
            if (picked.Count >= max)
                picked.RemoveAt(picked.Count - 1);
            picked.Add(selected);
            picked.Sort();
        }

        return picked;
    }

    /// <summary>
    /// The kinds of slide a sermon does not have yet among title, points and
    /// verse, so the gallery can show them with words of example: a new
    /// sermon with nothing but its title is judged on all three.
    /// </summary>
    public static IReadOnlyList<SermonFormat> MissingKinds(IReadOnlyList<string?> labels)
    {
        var kinds = labels.Select(l => KindOf(l, sermon: true)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new[] { SermonFormat.Title, SermonFormat.TitleAndPoints, SermonFormat.Verse }
            .Where(f => !kinds.Contains(KindOf(f)))
            .ToList();
    }

    /// <summary>A slide of example for a kind the sermon does not have, with words that read well.</summary>
    public static SongSection Example(SermonFormat format, string color, string? sermonTitle)
    {
        var title = string.IsNullOrWhiteSpace(sermonTitle) ? "Título del mensaje" : sermonTitle.Trim();
        var slide = SermonSlides.Create(format, color, title);
        if (format == SermonFormat.Verse && slide.GetOverride() is { } over)
        {
            slide.Text = "Jehová es mi pastor; nada me faltará.";
            slide.SetOverride(over with { Boxes = [over.TextBoxes[0] with { Text = "Salmo 23:1" }] });
        }
        else if (format is SermonFormat.TitleAndPoints or SermonFormat.TitlePointsAndText)
        {
            slide.Text = Bullets.Mark + "Dios nos busca\n" + Bullets.Mark + "Nos llama por nombre\n"
                         + Bullets.Mark + "Nos envía";
        }

        return slide;
    }

    /// <summary>
    /// The three kinds of slide the sermon design editor retouches, in its
    /// order: a title, a slide of points (or of text) and a verse.
    /// </summary>
    public static IReadOnlyList<SermonFormat> DesignKinds { get; } =
        [SermonFormat.Title, SermonFormat.TitleAndPoints, SermonFormat.Verse];

    /// <summary>
    /// For each of <see cref="DesignKinds"/>, the first slide of the sermon
    /// of that kind, or -1 when it has none (the editor then shows one of
    /// example). <paramref name="inBibleLook"/> says which slides are verses in
    /// the Bible's look: they keep the Bible theme, so they do not show a design.
    /// </summary>
    public static IReadOnlyList<int> ForDesign(IReadOnlyList<string?> labels, Func<int, bool>? inBibleLook = null)
    {
        return DesignKinds.Select(kind =>
        {
            for (var i = 0; i < labels.Count; i++)
            {
                if (SermonSlides.FormatOf(labels[i]) is { } format && KindOf(format) == KindOf(kind)
                    && !(inBibleLook?.Invoke(i) ?? false))
                    return i;
            }
            return -1;
        }).ToList();
    }

    private static string KindOf(string? label, bool sermon)
    {
        if (sermon && SermonSlides.FormatOf(label) is { } format)
            return KindOf(format);

        // «Verso 1» and «Verso 2» are the same part of a song; «Coro» is another.
        var text = (label ?? string.Empty).Trim();
        var end = text.Length;
        while (end > 0 && (char.IsDigit(text[end - 1]) || text[end - 1] == ' '))
            end--;
        return end == 0 ? text : text[..end];
    }

    private static string KindOf(SermonFormat format) => format switch
    {
        SermonFormat.TitleAndPoints or SermonFormat.TitlePointsAndText => "puntos",
        _ => format.ToString(),
    };
}
