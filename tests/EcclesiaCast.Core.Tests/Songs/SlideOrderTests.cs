using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Tests.Updates;

namespace EcclesiaCast.Core.Tests.Songs;

public class SlideOrderTests
{
    [Fact]
    public void Both_locks_start_locked()
    {
        var locks = new SlideOrderLocks(new MemorySettings());

        Assert.True(locks.IsLocked(sermon: false));
        Assert.True(locks.IsLocked(sermon: true));
    }

    [Fact]
    public void Unlocking_the_sermons_leaves_the_songs_locked_and_the_other_way_round()
    {
        var locks = new SlideOrderLocks(new MemorySettings());

        locks.Set(sermon: true, locked: false);
        Assert.False(locks.IsLocked(sermon: true));
        Assert.True(locks.IsLocked(sermon: false));

        locks.Set(sermon: true, locked: true);
        locks.Set(sermon: false, locked: false);
        Assert.True(locks.IsLocked(sermon: true));
        Assert.False(locks.IsLocked(sermon: false));
    }

    [Fact]
    public void A_sermon_never_set_follows_the_lock_left_before_there_were_two()
    {
        var settings = new MemorySettings();
        settings.Set(SlideOrderLocks.SongsKey, "0");
        var locks = new SlideOrderLocks(settings);

        Assert.False(locks.IsLocked(sermon: true));

        // From the first change on, each one goes its own way.
        locks.Set(sermon: false, locked: true);
        Assert.False(locks.IsLocked(sermon: true));
        Assert.True(locks.IsLocked(sermon: false));
    }

    [Theory]
    [InlineData(5, 0, 3, 2)]  // the first, dropped before the fourth, is third
    [InlineData(5, 4, 0, 0)]  // the last, dropped before the first
    [InlineData(5, 1, 5, 4)]  // dropped after the last
    [InlineData(5, 2, 9, 4)]  // a gap past the end is the end
    public void A_moved_block_lands_where_it_was_dropped(int count, int from, int gap, int expected) =>
        Assert.Equal(expected, SlidePlaces.MoveTarget(count, from, gap));

    [Theory]
    [InlineData(5, 2, 2)] // dropped just before itself
    [InlineData(5, 2, 3)] // or just after
    [InlineData(1, 0, 1)]
    [InlineData(3, 7, 0)] // a block that is not there
    public void Dropping_a_block_beside_itself_moves_nothing(int count, int from, int gap) =>
        Assert.Null(SlidePlaces.MoveTarget(count, from, gap));

    [Theory]
    [InlineData(5, 0, 0)] // the first: the one after it, now first
    [InlineData(5, 2, 2)] // a middle one: the one after it
    [InlineData(5, 4, 3)] // the last: the one before it
    [InlineData(2, 1, 0)]
    [InlineData(1, 0, -1)] // nothing left
    public void After_deleting_the_focus_goes_to_the_one_beside_it(int countBefore, int removed, int expected) =>
        Assert.Equal(expected, SlidePlaces.AfterDelete(countBefore, removed));
}
