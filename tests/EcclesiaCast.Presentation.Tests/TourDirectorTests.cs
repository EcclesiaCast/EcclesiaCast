using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>What a run of the tour asks of the window at each step, and how it leaves it at the end.</summary>
public sealed class TourDirectorTests : IDisposable
{
    private readonly ViewModelWorld _world = new();
    private readonly MainViewModel _vm;
    private readonly MainLayout _layout = new();
    private readonly Window _window = new();

    public TourDirectorTests() => _vm = _world.Build();

    public void Dispose() => _world.Dispose();

    /// <summary>A window that only writes down what it is asked.</summary>
    private sealed class Window : ITourStage
    {
        private static readonly Dictionary<string, string[]> Inside = new()
        {
            ["TabPlates"] = ["ToolsPanel"],
            ["SongsList"] = ["LibraryBody", "LibraryPanel"],
            ["SongsAddButton"] = ["LibraryPanel"],
            ["LibraryPanel"] = [],
            ["PlaylistList"] = ["PlaylistPanel"],
            ["MediaDiceButton"] = ["MediaPanel"],
            ["LiveView"] = ["LivePanel"],
        };

        public List<string> Asked { get; } = [];

        public string? ChosenToolTab { get; private set; } = "TabQuick";

        public bool IsInside(string element, string section) =>
            Inside.TryGetValue(element, out var around) && (element == section || around.Contains(section));

        public void ChooseToolTab(string name)
        {
            ChosenToolTab = name;
            Asked.Add("tab " + name);
        }

        public void CaptureSizes() => Asked.Add("capture");

        public void ApplyLayout() => Asked.Add("apply");

        public void SaveLayout() => Asked.Add("save");

        public void CloseOpened() => Asked.Add("close");

        public void OpenMenu(string name) => Asked.Add("menu " + name);

        public void OpenAddMenu() => Asked.Add("add");

        public void OpenBibleHistory() => Asked.Add("history");

        public void OpenWindow(string id) => Asked.Add("window " + id);

        public void Highlight(string? element)
        {
            if (element is not null)
                Asked.Add("frame " + element);
        }
    }

    private static TourStep Step(string? target, string? open = null, string? highlight = null) =>
        new(target, "t", "x", open, highlight);

    private TourDirector Director() => new(_vm, _layout, _window);

    [Fact]
    public void What_is_folded_around_a_part_opens_and_folds_again_at_the_end()
    {
        _layout.ToolsCollapsed = _layout.LibraryCollapsed = _layout.PlaylistCollapsed = _layout.PlaylistFoldedByGrid = true;
        _layout.MediaCollapsed = true;
        var director = Director();

        director.Prepare(Step("TabPlates"));
        Assert.False(_layout.ToolsCollapsed);
        Assert.True(_layout.LibraryCollapsed);
        // The step opens nothing, as the one before: there is nothing to close.
        Assert.Equal(["capture", "apply"], _window.Asked);

        director.Prepare(Step("SongsList"));
        Assert.False(_layout.LibraryCollapsed);
        director.Prepare(Step("PlaylistList"));
        Assert.False(_layout.PlaylistCollapsed);
        Assert.False(_layout.PlaylistFoldedByGrid);
        director.Prepare(Step("MediaDiceButton"));
        Assert.False(_layout.MediaCollapsed);

        _window.Asked.Clear();
        director.Prepare(null);

        Assert.True(_layout.ToolsCollapsed && _layout.LibraryCollapsed && _layout.PlaylistCollapsed
            && _layout.PlaylistFoldedByGrid && _layout.MediaCollapsed);
        Assert.Equal(["close", "capture", "apply", "save"], _window.Asked);
    }

    [Fact]
    public void The_rail_gives_way_and_the_library_itself_opens_when_lit()
    {
        _layout.LeftRail = _layout.LibraryCollapsed = true;
        var director = Director();

        director.Prepare(Step("LibraryPanel"));

        Assert.False(_layout.LeftRail);
        Assert.False(_layout.LibraryCollapsed);
        director.Prepare(null);
        Assert.True(_layout.LeftRail);
    }

    [Fact]
    public void A_part_of_the_welcome_tour_opens_nothing()
    {
        _layout.ToolsCollapsed = true;

        Director().Prepare(Step(WelcomeTour.Tools));

        Assert.True(_layout.ToolsCollapsed);
        Assert.Empty(_window.Asked);
    }

    [Fact]
    public void The_tab_of_the_library_is_the_one_the_step_needs_and_comes_back_at_the_end()
    {
        Assert.False(_vm.IsBibleTabActive);
        var director = Director();

        director.Prepare(Step(WelcomeTour.Bible));
        Assert.True(_vm.IsBibleTabActive);
        director.Prepare(Step(WelcomeTour.Media));
        Assert.True(_vm.IsBibleTabActive);

        director.Prepare(null);
        Assert.False(_vm.IsBibleTabActive);
    }

    [Fact]
    public void What_a_step_opens_stays_for_the_next_one_that_opens_the_same()
    {
        var director = Director();

        director.Prepare(Step(null, "ventana:editor", "TitleBox"));
        director.Prepare(Step(null, "ventana:editor", "LyricsBox"));
        director.Prepare(Step(null, "menu:MenuSongs"));
        director.Prepare(Step(null, TourActions.AddMenu));
        director.Prepare(Step(null, TourActions.BibleHistory));

        Assert.Equal(
            ["close", "window editor", "frame TitleBox", "frame LyricsBox", "close", "menu MenuSongs",
             "close", "add", "close", "history"],
            _window.Asked);
    }

    [Fact]
    public void The_tab_of_the_tools_chosen_before_comes_back_at_the_end()
    {
        var director = Director();

        director.Prepare(Step(null, "herramienta:TabPlates"));
        director.Prepare(Step(null, "herramienta:TabMusic"));
        director.Prepare(null);

        Assert.Equal("TabQuick", _window.ChosenToolTab);
    }

    [Fact]
    public void The_grid_of_books_a_step_shows_goes_back_to_the_list()
    {
        _vm.IsBibleGridView = false;
        var director = Director();

        director.Prepare(Step(null, TourActions.BibleGrid));
        Assert.True(_vm.IsBibleGridView);
        director.Prepare(Step(null, TourActions.BibleList));
        Assert.False(_vm.IsBibleGridView);
        director.Prepare(Step(null, TourActions.BibleGrid));
        director.Prepare(null);

        Assert.False(_vm.IsBibleGridView);
    }

    [Fact]
    public void The_live_shows_in_the_box_it_shares_and_the_tab_comes_back()
    {
        Assert.True(_vm.IsOutputMerged);
        _vm.MergedTab = 1;
        var director = Director();

        director.Prepare(Step("LiveView"));
        Assert.Equal(0, _vm.MergedTab);
        director.Prepare(null);

        Assert.Equal(1, _vm.MergedTab);
    }
}
