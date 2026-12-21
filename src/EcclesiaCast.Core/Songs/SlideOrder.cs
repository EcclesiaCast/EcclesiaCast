using EcclesiaCast.Core.Abstractions;

namespace EcclesiaCast.Core.Songs;

/// <summary>
/// The lock (🔒) that keeps the slides of a song or a sermon from being moved
/// by accident. Songs and sermons have one each (asked for on 9/12/2026):
/// unlocking a sermon to arrange it does not leave the songs unlocked for the
/// service. Both start locked; each remembers how it was left.
/// </summary>
public sealed class SlideOrderLocks(ISettingsStore settings)
{
    /// <summary>The songs' lock. Before 1.6.1 it was the only one, for sermons too.</summary>
    public const string SongsKey = "slides.order.locked";

    public const string SermonsKey = "sermons.order.locked";

    public bool IsLocked(bool sermon)
    {
        // A sermon never set on its own follows the lock as it was left
        // before there were two, so updating changes nothing by itself.
        var value = sermon ? settings.Get(SermonsKey) ?? settings.Get(SongsKey) : settings.Get(SongsKey);
        return value != "0";
    }

    public void Set(bool sermon, bool locked)
    {
        // The sermons keep the lock they had before the songs' one changes:
        // from the first change on, each goes its own way.
        if (!sermon && settings.Get(SermonsKey) is null)
            settings.Set(SermonsKey, IsLocked(sermon: true) ? "1" : "0");

        settings.Set(sermon ? SermonsKey : SongsKey, locked ? "1" : "0");
    }
}

/// <summary>
/// Where a slide ends up after it is moved, duplicated or deleted, counted
/// among the blocks of the song or sermon: the grid puts the focus there
/// instead of going back to the first slide.
/// </summary>
public static class SlidePlaces
{
    /// <summary>
    /// The place a block at <paramref name="from"/> takes when it is dropped in
    /// the gap before the block at <paramref name="gap"/> (0 = first, the count
    /// = after the last). Null when it would stay where it is.
    /// </summary>
    public static int? MoveTarget(int count, int from, int gap)
    {
        if (count <= 0 || from < 0 || from >= count)
            return null;

        // Taking it out shifts every gap after it one place to the left.
        var to = Math.Clamp(gap > from ? gap - 1 : gap, 0, count - 1);
        return to == from ? null : to;
    }

    /// <summary>
    /// The gap among the blocks that matches the gap before the card at
    /// <paramref name="cardGap"/> of the grid (0 = first card, the number of
    /// cards = after the last). The grid may have more cards than blocks: a
    /// long block is cut into several cards, and the title and end slides
    /// (<paramref name="cardSections"/> 0) are no block at all. The gap falls
    /// after every block that has a card before it.
    /// </summary>
    public static int BlockGap(IReadOnlyList<int> cardSections, int cardGap)
    {
        var gap = 0;
        var last = 0;
        for (var i = 0; i < Math.Min(cardGap, cardSections.Count); i++)
        {
            var id = cardSections[i];
            if (id == 0 || id == last)
                continue;
            last = id;
            gap++;
        }

        return gap;
    }

    /// <summary>
    /// The block that takes the focus after the one at <paramref name="removed"/>
    /// is deleted from <paramref name="countBefore"/>: the one that came after
    /// it, or the one before when it was the last. -1 when none is left.
    /// </summary>
    public static int AfterDelete(int countBefore, int removed)
    {
        var left = countBefore - 1;
        if (left <= 0)
            return -1;
        return Math.Clamp(removed, 0, left - 1);
    }
}
