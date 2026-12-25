using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Songs;

/// <summary>
/// «Copiar formato» and «Pegar formato» on a sermon's slides: the boxes,
/// lettering, colours and places of one slide go to another of the same kind
/// (a title to a title, a verse to a verse, points to points), and the words
/// of the one receiving them stay as they were.
/// </summary>
public static class SlideFormats
{
    /// <summary>
    /// What kind of slide it is, read from its label: the format it was made
    /// with, or the label itself for a slide renamed by hand.
    /// </summary>
    public static string KindOf(string? label) =>
        SermonSlides.FormatOf(label)?.ToString() ?? (label ?? string.Empty).Trim();

    public static bool SameKind(string? one, string? other) =>
        string.Equals(KindOf(one), KindOf(other), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// <paramref name="design"/> with the pictures, the shapes and the background
    /// of <paramref name="own"/>, which are the slide's and not format: no change
    /// of look takes them away. Null when nothing is left.
    /// </summary>
    public static SlideOverride? KeepOwn(SlideOverride? design, SlideOverride? own)
    {
        var kept = (design ?? new SlideOverride()) with { Elements = own?.Elements, BackgroundMediaId = own?.BackgroundMediaId };
        return kept.IsEmpty ? null : kept;
    }

    /// <summary>
    /// «Restablecer diapositiva» on a song: its format goes, and its pictures,
    /// shapes, own background and the boxes and codes put on it stay.
    /// </summary>
    public static SlideOverride? Reset(SlideOverride? own)
    {
        var written = (own?.TextBoxes ?? []).Where(b => !b.SecondVersion && !string.IsNullOrWhiteSpace(b.Text)).ToList();
        return written.Count == 0 ? KeepOwn(null, own) : KeepOwn(null, own) is { } kept
            ? kept with { Boxes = written }
            : new SlideOverride(Boxes: written);
    }

    /// <summary>
    /// <paramref name="target"/> with the look of <paramref name="source"/>:
    /// the main box and its lettering, and each extra box in its place and
    /// with its letter, keeping the words of the box it replaces. Boxes the
    /// source does not have stay as they were; a box of the source with no
    /// words to take on the target is not added, except the reference of a
    /// verse, which the target always has. The verses of the target stay its
    /// own, in the look of the source.
    /// </summary>
    public static SlideOverride? CopyFormat(SlideOverride? source, SlideOverride? target)
    {
        var verses = target?.Verses is { } own && source?.Verses is { } theirs
            ? own with { Look = theirs.Look }
            : target?.Verses;

        // The second version of a verse goes to the other's second version,
        // whatever their places in the list of boxes (tanda N).
        // The reference of a passage goes first, also when a code was before it.
        var theirBoxes = SermonVerses.ReferenceFirst(source);
        var ownBoxes = SermonVerses.ReferenceFirst(target);
        var theirSecond = SermonVerses.SecondBoxOf(source);
        // The reference is a box in the sermon's look and the caption in the
        // Bible's: going from one to the other, it does not pair with a box put by hand.
        if (verses is not null && target?.Verses is { } before && before.Look != verses.Look)
        {
            if (verses.Look == VerseLook.Bible)
                ownBoxes = SermonVerses.AddedBoxes(target).ToList();
            else if (theirBoxes.Count > 0)
                ownBoxes.Insert(0, theirBoxes[0] with { Text = verses.Reference, Qr = false });
        }

        var ownSecond = SermonVerses.SecondBoxOf(target);
        var boxes = new List<SlideTextBox>();
        for (var i = 0; i < theirBoxes.Count; i++)
        {
            // A code never takes the words of a box, nor the other way round.
            if (i < ownBoxes.Count)
                boxes.Add(theirBoxes[i].Qr == ownBoxes[i].Qr ? theirBoxes[i] with { Text = ownBoxes[i].Text } : ownBoxes[i]);
            else if (i == 0 && verses is { Look: VerseLook.Sermon })
                boxes.Add(theirBoxes[i] with { Text = verses.Reference });
        }

        boxes.AddRange(ownBoxes.Skip(theirBoxes.Count));

        // The letter of the second version on the target's own words. A verse
        // of before the tanda N (its second version still under the first)
        // takes the box of the source with its own words.
        var second = ownSecond is not null
            ? theirSecond is null ? ownSecond : theirSecond with { Text = ownSecond.Text }
            : theirSecond is not null && verses is { SecondInBox: false, SecondVersion.Length: > 0, SecondText.Length: > 0 }
                ? theirSecond with { Text = $"[{verses.SecondVersion}] {verses.SecondText}" }
                : null;
        if (second is not null)
        {
            boxes.Add(second);
            verses = verses is null ? null : verses with { SecondInBox = true };
        }

        var result = (source ?? new SlideOverride()) with
        {
            Boxes = boxes.Count == 0 ? null : boxes,
            Verses = verses,
            BackgroundMediaId = target?.BackgroundMediaId,
            // Pictures and shapes are not format: each slide keeps its own.
            Elements = target?.Elements,
        };

        // A verse in one version does not take the place the source leaves to
        // its second (nor the other way round): its words keep their own box.
        if ((theirSecond is null) != (second is null) && target is not null)
        {
            result = result with
            {
                BoxX = target.BoxX,
                BoxY = target.BoxY,
                BoxWidth = target.BoxWidth,
                BoxHeight = target.BoxHeight,
                AlignV = target.AlignV,
            };
        }

        return result.IsEmpty ? null : result;
    }
}
