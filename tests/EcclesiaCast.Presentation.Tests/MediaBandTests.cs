using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// The rectangle dragged over the empty space of the media bar (WPF's
/// MediaScroll_…, before): which cards it picks, where it is drawn and when a
/// press clears what was picked.
/// </summary>
public sealed class MediaBandTests
{
    private static readonly MediaItem Sky = new() { Id = 1, Name = "Cielo" };
    private static readonly MediaItem Sea = new() { Id = 2, Name = "Mar" };
    private static readonly MediaItem Hill = new() { Id = 3, Name = "Cerro" };

    /// <summary>Three cards in a row, 100 wide with 10 between them.</summary>
    private static IReadOnlyList<(MediaItem, SlideBox)> Row() =>
    [
        (Sky, new SlideBox(0, 0, 100, 60)),
        (Sea, new SlideBox(110, 0, 100, 60)),
        (Hill, new SlideBox(220, 0, 100, 60)),
    ];

    [Fact]
    public void A_press_that_does_not_travel_is_a_click_that_lets_go_of_what_was_picked()
    {
        var band = new MediaBand();
        band.Press(400, 80, additive: false, picked: [Sky]);

        var (pick, rectangle) = band.Move(402, 82, Row);

        Assert.Null(pick);
        Assert.Null(rectangle);
        Assert.False(band.IsActive);
        Assert.True(band.Release());
        Assert.False(band.IsPressed);
    }

    [Fact]
    public void With_Ctrl_a_click_on_the_empty_space_keeps_what_was_picked()
    {
        var band = new MediaBand();
        band.Press(400, 80, additive: true, picked: [Sky]);

        Assert.False(band.Release());
    }

    [Fact]
    public void Dragged_far_enough_it_picks_the_cards_it_touches_and_says_where_to_draw()
    {
        var band = new MediaBand();
        band.Press(150, 70, additive: false, picked: [Hill]);

        var (pick, rectangle) = band.Move(50, 30, Row);

        Assert.True(band.IsActive);
        Assert.Equal([Sky, Sea], pick);
        Assert.Equal(new SlideBox(50, 30, 100, 40), rectangle);
        // Released after travelling, it was not a click: nothing is let go.
        Assert.False(band.Release());
    }

    [Fact]
    public void The_cards_are_asked_once_and_the_same_pick_is_not_said_again()
    {
        var asked = 0;
        IReadOnlyList<(MediaItem, SlideBox)> Cards()
        {
            asked++;
            return Row();
        }

        var band = new MediaBand();
        band.Press(5, 70, additive: false, picked: []);

        Assert.Equal([Sky], band.Move(20, 30, Cards).Pick);
        var (again, rectangle) = band.Move(25, 30, Cards);
        Assert.Null(again);
        Assert.NotNull(rectangle);
        Assert.Equal([Sky, Sea], band.Move(120, 30, Cards).Pick);
        Assert.Equal(1, asked);
    }

    [Fact]
    public void With_Ctrl_what_was_picked_stays_with_what_the_rectangle_touches()
    {
        var band = new MediaBand();
        band.Press(5, 70, additive: true, picked: [Hill]);

        Assert.Equal([Sky, Hill], band.Move(20, 30, Row).Pick);
    }

    [Fact]
    public void The_start_distance_is_the_one_given_on_either_axis()
    {
        var band = new MediaBand(startDistance: 10);
        band.Press(0, 0, additive: false, picked: []);

        Assert.Null(band.Move(9, 9, Row).Rectangle);
        Assert.NotNull(band.Move(0, 10, Row).Rectangle);
    }

    [Fact]
    public void Cancelled_it_forgets_the_press()
    {
        var band = new MediaBand();
        band.Press(0, 70, additive: false, picked: []);
        band.Move(50, 30, Row);

        band.Cancel();

        Assert.False(band.IsPressed);
        Assert.False(band.IsActive);
        var (pick, rectangle) = band.Move(60, 30, Row);
        Assert.Null(pick);
        Assert.Null(rectangle);
        Assert.False(band.Release());
    }

    [Fact]
    public void Boxes_that_only_touch_at_an_edge_count_as_touching_as_in_WPF()
    {
        Assert.True(MediaBand.Touches(new SlideBox(0, 0, 10, 10), new SlideBox(10, 0, 5, 5)));
        Assert.False(MediaBand.Touches(new SlideBox(0, 0, 10, 10), new SlideBox(10.5, 0, 5, 5)));
    }
}
