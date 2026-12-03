using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>What the slide grid and the bar over it decide, the same on both windows.</summary>
public sealed class SlideGridRulesTests
{
    // Three cards of 100 × 60 in a row.
    private static SlideBox? Row(int index) => new SlideBox(index * 100, 0, 100, 60);

    [Theory]
    [InlineData(1, 120, 1, 98)] // left half of the second card: before it
    [InlineData(1, 180, 2, 198)] // right half: after it
    [InlineData(null, 900, 3, 298)] // empty space: after the last
    public void A_dragged_card_falls_into_the_gap_beside_the_pointer(int? hovered, double x, int index, double barLeft)
    {
        var gap = SlideGestures.DropGap(3, hovered, x, Row);

        Assert.NotNull(gap);
        Assert.Equal(index, gap.Value.Index);
        Assert.Equal(new SlideBox(barLeft, 8, 4, 44), gap.Value.Bar);
    }

    [Fact]
    public void With_no_cards_or_no_place_for_the_card_there_is_no_gap()
    {
        Assert.Null(SlideGestures.DropGap(0, null, 10, Row));
        Assert.Null(SlideGestures.DropGap(3, 1, 10, _ => null));
    }

    [Theory]
    [InlineData(0, -12)]
    [InlineData(35, -12)]
    [InlineData(36, 0)]
    [InlineData(200, 0)]
    [InlineData(364, 0)]
    [InlineData(365, 12)]
    public void The_grid_scrolls_while_the_card_is_near_an_edge(double y, double step) =>
        Assert.Equal(step, SlideGestures.EdgeScroll(y, 400));

    [Fact]
    public void The_text_of_a_card_gets_smaller_until_it_fits()
    {
        Assert.Equal(14, CardTextFit.Size(14, 100, _ => 90));
        Assert.Equal(10, CardTextFit.Size(14, 100, size => size * 10));
        Assert.Equal(CardTextFit.MinSize, CardTextFit.Size(14, 1, size => size * 10));
    }

    [Theory]
    [InlineData(LyricsSearchKey.Enter, true, false, false, LyricsSearchAction.Project)]
    [InlineData(LyricsSearchKey.Down, true, false, false, LyricsSearchAction.Next)]
    [InlineData(LyricsSearchKey.Up, true, false, false, LyricsSearchAction.Previous)]
    [InlineData(LyricsSearchKey.F3, true, false, false, LyricsSearchAction.Next)]
    [InlineData(LyricsSearchKey.F3, false, true, false, LyricsSearchAction.Previous)]
    [InlineData(LyricsSearchKey.F3, false, false, false, LyricsSearchAction.LeaveIt)]
    [InlineData(LyricsSearchKey.Escape, true, false, false, LyricsSearchAction.Clear)]
    [InlineData(LyricsSearchKey.Escape, true, false, true, LyricsSearchAction.LeaveIt)]
    public void Each_key_of_the_search_box_does_its_own(
        LyricsSearchKey key, bool withoutModifiers, bool onlyShift, bool empty, LyricsSearchAction action) =>
        Assert.Equal(action, LyricsSearchKeys.For(key, withoutModifiers, onlyShift, empty));

    [Fact]
    public void The_keys_move_through_the_slides_found_and_Escape_clears_the_box()
    {
        using var world = new ViewModelWorld();
        world.Songs.Save(new Song
        {
            Title = "Gracia",
            Sections =
            {
                new SongSection { Order = 0, Label = "Verso 1", Text = "Sublime gracia" },
                new SongSection { Order = 1, Label = "Coro", Text = "Su gracia me salvó" },
            },
        });
        var vm = world.Build();
        vm.SelectedSong = vm.Songs.Single();
        vm.LyricsSearchText = "gracia";

        Assert.True(vm.PressLyricsSearchKey(LyricsSearchKey.Down, true, false));
        Assert.Equal("2 de 2", vm.LyricsSearchStatus);
        Assert.True(vm.PressLyricsSearchKey(LyricsSearchKey.F3, false, true));
        Assert.Equal("1 de 2", vm.LyricsSearchStatus);
        Assert.True(vm.PressLyricsSearchKey(LyricsSearchKey.Enter, true, false));
        Assert.Equal(0, vm.LiveSlideIndex);
        Assert.True(vm.PressLyricsSearchKey(LyricsSearchKey.Escape, true, false));
        Assert.Equal(string.Empty, vm.LyricsSearchText);
        Assert.False(vm.PressLyricsSearchKey(LyricsSearchKey.Escape, true, false));
    }
}
