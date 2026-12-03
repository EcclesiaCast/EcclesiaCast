using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

public sealed class PlaylistGesturesTests
{
    // Three rows of 20, the first at 4.
    private static readonly (double, double)?[] Rows = [(4, 20), (24, 20), (44, 20)];

    [Theory]
    // Above everything, and on the upper half of the first row.
    [InlineData(0, 0, 4)]
    [InlineData(13.9, 0, 4)]
    // On the lower half of a row: before the next one.
    [InlineData(14, 1, 24)]
    [InlineData(40, 2, 44)]
    // Past the middle of the last one: after it.
    [InlineData(54, 3, 64)]
    [InlineData(500, 3, 64)]
    public void A_drop_goes_before_the_row_whose_upper_half_is_under_the_pointer(double pointer, int index, double line) =>
        Assert.Equal((index, line), PlaylistGestures.DropPoint(Rows, pointer));

    [Fact]
    public void Rows_not_on_show_do_not_count_but_keep_their_place()
    {
        // Scrolled: the first two are not drawn.
        (double, double)?[] scrolled = [null, null, (0, 20), (20, 20), null];

        Assert.Equal((2, 0d), PlaylistGestures.DropPoint(scrolled, 5));
        Assert.Equal((3, 20d), PlaylistGestures.DropPoint(scrolled, 15));
        Assert.Equal((5, 40d), PlaylistGestures.DropPoint(scrolled, 100));
    }

    [Fact]
    public void An_empty_playlist_takes_the_drop_at_its_start() =>
        Assert.Equal((0, 0d), PlaylistGestures.DropPoint([], 80));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1.5, 0)]
    [InlineData(24, 22.5)]
    public void The_line_is_centred_on_its_place_without_leaving_the_list(double line, double top) =>
        Assert.Equal(top, PlaylistGestures.DropLineTop(line));

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(7.9, -7.9, false)]
    [InlineData(8, 0, true)]
    [InlineData(0, -8, true)]
    [InlineData(-30, 2, true)]
    public void A_press_is_a_drag_once_it_travels_eight_across_or_down(double x, double y, bool drag) =>
        Assert.Equal(drag, PlaylistGestures.IsDrag(x, y));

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
