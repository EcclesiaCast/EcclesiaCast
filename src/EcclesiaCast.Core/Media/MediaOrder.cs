namespace EcclesiaCast.Core.Media;

/// <summary>
/// The order of the cards inside a tab of the media bar (tanda S de la 1.6.1):
/// the one the bar shows, the one the carousel «en orden» follows and the one
/// saved. Kept in <see cref="MediaItem.SortOrder"/>, with ties by id.
/// </summary>
public static class MediaOrder
{
    /// <summary>
    /// The place for an item that comes in now: after every other one, so a new
    /// card (or one moved from another tab) goes to the end of its tab.
    /// </summary>
    public static int Next(IEnumerable<MediaItem> all)
    {
        var orders = all.Select(m => m.SortOrder).ToList();
        return orders.Count == 0 ? 1 : Math.Max(0, orders.Max()) + 1;
    }

    /// <summary>
    /// The tab's ids after dropping <paramref name="moving"/> into
    /// <paramref name="gap"/>: 0 is before the first card, the count of cards
    /// is after the last, counted on the order before the move. The moved
    /// cards keep their order among themselves. Null when nothing changes.
    /// </summary>
    public static IReadOnlyList<int>? Move(IReadOnlyList<int> order, IReadOnlyCollection<int> moving, int gap)
    {
        var moved = order.Where(moving.Contains).ToList();
        if (moved.Count == 0)
            return null;

        gap = Math.Clamp(gap, 0, order.Count);

        // The gap counts the moved cards too: the ones before it no longer are.
        var insertAt = gap - order.Take(gap).Count(moving.Contains);
        var result = order.Where(id => !moving.Contains(id)).ToList();
        result.InsertRange(insertAt, moved);

        return result.SequenceEqual(order) ? null : result;
    }
}
