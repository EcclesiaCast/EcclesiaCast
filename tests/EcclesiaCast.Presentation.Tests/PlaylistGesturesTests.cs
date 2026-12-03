using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

public sealed class PlaylistGesturesTests
{
    [Theory]
    [InlineData(0, 3, 0)]
    [InlineData(1, 3, 1)]
    // The last one was removed: the one above.
    [InlineData(3, 3, 2)]
    [InlineData(1, 1, 0)]
    // Nothing left.
    [InlineData(0, 0, -1)]
    public void After_removing_a_row_the_one_in_its_place_stays_selected(int removed, int left, int selected) =>
        Assert.Equal(selected, PlaylistGestures.SelectedAfterRemoving(removed, left));
}
