using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

public sealed class MainLayoutTests
{
    private sealed class MemorySettings : ISettingsStore
    {
        public Dictionary<string, string> Values { get; } = [];

        public string? Get(string key) => Values.GetValueOrDefault(key);

        public void Set(string key, string value) => Values[key] = value;
    }

    [Fact]
    public void Out_of_the_box_the_library_is_on_the_left_and_live_and_preview_share_one_box()
    {
        var plan = new MainLayout().Plan();

        Assert.Equal((0, 4), (plan.LeftColumn, plan.RightColumn));
        Assert.Equal((270, 200), (plan.LeftWidth, plan.LeftMinWidth));
        Assert.Equal((320, 260), (plan.RightWidth, plan.RightMinWidth));
        Assert.Equal((0, 2), (plan.ContentRow, plan.MediaRow));
        Assert.Equal(LayoutLength.Pixels(170), plan.MediaHeight);
        Assert.Equal(86, plan.MediaMinHeight);
        Assert.Equal("▾  MEDIOS", plan.MediaTitle);
        Assert.Equal(0, plan.MediaColumn);
        Assert.Equal(LayoutLength.Fill, plan.ToolsHeight);
        Assert.Equal((0, 2), (plan.LibraryRow, plan.PlaylistRow));
        Assert.Equal(LayoutLength.Fill, plan.LibraryHeight);
        Assert.Equal(LayoutLength.Pixels(240), plan.PlaylistHeight);
        Assert.Equal(120, plan.PlaylistMinHeight);
        Assert.True(plan.LeftPanelVisible && !plan.RailVisible && plan.PlaylistSplitterVisible);
        Assert.False(plan.LeftSplitterFull);
        Assert.True(plan.OutputMerged);
    }

    [Fact]
    public void Each_choice_of_the_view_menu_moves_its_block()
    {
        var layout = new MainLayout { Mirrored = true, PlaylistOnTop = true, MediaOnTop = true, OutputSplit = true };

        var plan = layout.Plan();
        Assert.Equal((4, 0), (plan.LeftColumn, plan.RightColumn));
        Assert.Equal((2, 0), (plan.ContentRow, plan.MediaRow));
        Assert.Equal(2, plan.MediaColumn);
        Assert.True(plan.LeftSplitterFull);
        Assert.Equal((2, 0), (plan.LibraryRow, plan.PlaylistRow));
        Assert.False(plan.OutputMerged);
    }

    /// <summary>A library sized on a taller screen: the boxes give up height so the tabs stay in sight.</summary>
    [Theory]
    // There is room: as chosen.
    [InlineData(150d, 200d, 400d, 150d, 200d)]
    // 300 over, shared by what each has over the minimum (310 and 410).
    [InlineData(400d, 500d, 600d, 270d, 329d)]
    // Not even the minimums fit: the minimums.
    [InlineData(400d, 500d, 100d, 90d, 90d)]
    // A box nobody sized is left alone; the other one gives it all.
    [InlineData(null, 500d, 300d, null, 300d)]
    [InlineData(700d, null, 250d, 250d, null)]
    // Already at the minimum or under: nothing to give.
    [InlineData(80d, null, 50d, 80d, null)]
    public void Boxes_too_tall_for_the_window_give_up_their_share(
        double? first, double? second, double room, double? fitFirst, double? fitSecond)
    {
        Assert.Equal((fitFirst, fitSecond), MainLayout.FitOutputBoxes(first, second, room));
    }

    [Fact]
    public void Live_at_the_bottom_means_nothing_with_one_box()
    {
        var layout = new MainLayout { LiveAtBottom = true };

        Assert.False(layout.IsEnabled(MainWindowSettings.LiveBottomKey));
        Assert.True(layout.IsEnabled(MainWindowSettings.MirroredKey));

        layout.Toggle(MainWindowSettings.OutputSplitKey);
        Assert.True(layout.IsEnabled(MainWindowSettings.LiveBottomKey));
    }

    [Fact]
    public void Folded_blocks_shrink_to_their_header()
    {
        var layout = new MainLayout
        {
            MediaCollapsed = true,
            ToolsCollapsed = true,
            AudioListCollapsed = true,
            LibraryCollapsed = true,
        };

        var plan = layout.Plan();
        Assert.Equal(LayoutLength.Auto, plan.MediaHeight);
        Assert.Equal(0, plan.MediaMinHeight);
        Assert.False(plan.MediaOpen);
        Assert.Equal("▸  MEDIOS", plan.MediaTitle);
        Assert.Equal(LayoutLength.Auto, plan.ToolsHeight);
        Assert.False(plan.ToolsOpen);
        Assert.Equal("▸", plan.ToolsFoldSign);
        Assert.Equal("▸  AUDIOS", plan.AudioTitle);
        Assert.Equal(LayoutLength.Auto, plan.LibraryHeight);
        Assert.Equal("▸", plan.LibraryFoldSign);

        // The library folded: the open playlist takes the whole column.
        Assert.Equal(LayoutLength.Fill, plan.PlaylistHeight);
        Assert.Equal(0, plan.PlaylistMinHeight);
        Assert.False(plan.PlaylistSplitterVisible);

        layout.LibraryCollapsed = false;
        layout.PlaylistCollapsed = true;
        plan = layout.Plan();
        Assert.Equal(LayoutLength.Auto, plan.PlaylistHeight);
        Assert.Equal("▸  PLAYLIST", plan.PlaylistTitle);
        Assert.False(plan.PlaylistOpen);
    }

    [Fact]
    public void The_rail_takes_the_place_of_the_library_and_its_splitter_cannot_be_dragged()
    {
        var layout = new MainLayout { LeftRail = true };

        var plan = layout.Plan();
        Assert.Equal((44, 44), (plan.LeftWidth, plan.LeftMinWidth));
        Assert.False(plan.LeftPanelVisible);
        Assert.True(plan.RailVisible);
        Assert.False(plan.LeftSplitterEnabled);
        Assert.True(plan.RightSplitterEnabled);

        layout.Mirrored = true;
        plan = layout.Plan();
        Assert.True(plan.LeftSplitterEnabled);
        Assert.False(plan.RightSplitterEnabled);
    }

    [Fact]
    public void Leaving_the_rail_opens_only_the_part_whose_icon_was_pressed()
    {
        var layout = new MainLayout { LeftRail = true, LibraryCollapsed = true, PlaylistCollapsed = true };

        layout.LeaveRail(RailTarget.Library);
        Assert.False(layout.LeftRail);
        Assert.False(layout.LibraryCollapsed);
        Assert.True(layout.PlaylistCollapsed);

        layout.LeftRail = true;
        layout.LeaveRail(RailTarget.Playlist);
        Assert.False(layout.PlaylistCollapsed);
    }

    [Fact]
    public void The_bible_grid_has_a_width_of_its_own_and_folds_the_playlist_while_it_shows()
    {
        var layout = new MainLayout();

        Assert.True(layout.ShowGrid(true));
        Assert.False(layout.ShowGrid(true));
        Assert.Equal(420, layout.Plan().LeftWidth);
        Assert.True(layout.PlaylistCollapsed);
        Assert.False(layout.PlaylistCollapsedByOperator);

        layout.LibraryWidth = 500;
        layout.ShowGrid(false);
        Assert.Equal(270, layout.Plan().LeftWidth);
        Assert.False(layout.PlaylistCollapsed);
        Assert.Equal(500, layout.BibleGridWidth);

        // Folded by hand in the grid, it stays folded after it.
        layout.ShowGrid(true);
        layout.Toggle(MainWindowSettings.PlaylistCollapsedKey);
        layout.Toggle(MainWindowSettings.PlaylistCollapsedKey);
        Assert.True(layout.PlaylistCollapsedByOperator);
        layout.ShowGrid(false);
        Assert.True(layout.PlaylistCollapsed);
    }

    [Fact]
    public void Capturing_keeps_the_sizes_dragged_but_not_those_of_a_folded_block()
    {
        var layout = new MainLayout { Mirrored = true, MediaOnTop = true };
        double[] columns = [300, 6, 500, 6, 280];
        double[] rows = [150, 6, 400];
        double[] leftRows = [400, 6, 200];

        layout.Capture(i => columns[i], i => rows[i], i => leftRows[i]);
        Assert.Equal(280, layout.LibraryListWidth);
        Assert.Equal(300, layout.RightWidth);
        Assert.Equal(150, layout.MediaHeight);
        Assert.Equal(200, layout.PlaylistHeight);

        // Folded, on the rail or not laid out yet: the sizes chosen stay.
        layout.MediaCollapsed = layout.LeftRail = true;
        layout.Capture(i => 0, i => 40, i => 30);
        Assert.Equal(280, layout.LibraryListWidth);
        Assert.Equal(300, layout.RightWidth);
        Assert.Equal(150, layout.MediaHeight);
        Assert.Equal(200, layout.PlaylistHeight);
    }

    [Fact]
    public void Places_folds_and_sizes_are_remembered_but_not_the_fold_of_the_grid()
    {
        var store = new MemorySettings();
        var settings = new MainWindowSettings(store);
        var first = new MainLayout { Mirrored = true, OutputSplit = true, ToolsCollapsed = true, RightWidth = 333 };
        first.ShowGrid(true);
        first.SaveOptions(settings);
        first.SaveSizes(settings);

        Assert.Equal("0", store.Values[MainWindowSettings.PlaylistCollapsedKey]);
        Assert.Equal("333", store.Values[MainWindowSettings.PreviewWidthKey]);

        var next = new MainLayout();
        next.RestoreSizes(settings);
        next.RestoreOptions(settings, grid: false);
        Assert.True(next.Mirrored && next.OutputSplit && next.ToolsCollapsed);
        Assert.False(next.PlaylistCollapsed);
        Assert.Equal(333, next.RightWidth);

        // Opening on the grid folds the playlist again, as the grid's own.
        var onGrid = new MainLayout();
        onGrid.RestoreOptions(settings, grid: true);
        Assert.True(onGrid.PlaylistCollapsed && onGrid.PlaylistFoldedByGrid);
    }

    [Fact]
    public void Reset_puts_everything_back_as_it_comes()
    {
        var layout = new MainLayout { RightWidth = 400, MediaHeight = 90 };
        foreach (var key in MainLayout.ChoiceKeys.Concat(MainLayout.FoldKeys))
            layout.Toggle(key);

        layout.Reset();

        Assert.All(MainLayout.ChoiceKeys.Concat(MainLayout.FoldKeys), key => Assert.False(layout.IsOn(key)));
        Assert.Equal(new MainLayout().Plan(), layout.Plan());
    }
}
