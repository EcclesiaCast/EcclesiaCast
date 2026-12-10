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

        var theirBoxes = source?.TextBoxes ?? [];
        var ownBoxes = target?.TextBoxes ?? [];
        var boxes = new List<SlideTextBox>();
        for (var i = 0; i < theirBoxes.Count; i++)
        {
            if (i < ownBoxes.Count)
                boxes.Add(theirBoxes[i] with { Text = ownBoxes[i].Text });
            else if (i == 0 && verses is { Look: VerseLook.Sermon })
                boxes.Add(theirBoxes[i] with { Text = verses.Reference });
        }

        // In the Bible's look the reference is the caption: the box that held it goes.
        var keepOwn = !(verses?.Look == VerseLook.Bible && target?.Verses?.Look != VerseLook.Bible);
        if (keepOwn)
            boxes.AddRange(ownBoxes.Skip(theirBoxes.Count));

        var result = (source ?? new SlideOverride()) with
        {
            Boxes = boxes.Count == 0 ? null : boxes,
            Verses = verses,
        };
        return result.IsEmpty ? null : result;
    }
}
