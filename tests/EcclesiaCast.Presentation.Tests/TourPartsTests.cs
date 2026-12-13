using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>Which parts of the window the tour and the tutorials talk about, and which steps there are on each system.</summary>
public class TourPartsTests
{
    private static readonly Feature[] NotOnTheMac =
        [Feature.YouTubeBrowser, Feature.WebPanel, Feature.WindowCapture];

    [Theory]
    [InlineData(WelcomeTour.Songs, "LibraryPanel")]
    [InlineData(WelcomeTour.Bible, "LibraryPanel")]
    [InlineData(WelcomeTour.Playlist, "PlaylistPanel")]
    [InlineData(WelcomeTour.Slides, "SlidesPanel")]
    [InlineData(WelcomeTour.Media, "MediaPanel")]
    [InlineData(WelcomeTour.Tools, "ToolsPanel")]
    [InlineData(WelcomeTour.Output, "RightPanel")]
    [InlineData(WelcomeTour.ScreenButtons, "ScreenButtons")]
    [InlineData(WelcomeTour.GoLive, "OutputControls")]
    [InlineData("MenuBroadcast", "MenuBroadcast")]
    public void A_part_is_an_element_of_the_window(string part, string element) =>
        Assert.Equal(element, TourParts.ElementOf(part));

    [Theory]
    [InlineData(WelcomeTour.Songs, null, false)]
    [InlineData(WelcomeTour.Bible, null, true)]
    [InlineData("SongsList", null, false)]
    [InlineData("VersionsRow", null, true)]
    [InlineData("MediaPanel", null, null)]
    [InlineData(null, TourActions.BibleHistory, true)]
    [InlineData(null, TourActions.BibleGrid, true)]
    [InlineData(null, TourActions.BibleTab, true)]
    [InlineData("VersionsRow", TourActions.SongsTab, false)]
    [InlineData(null, TourActions.AddMenu, false)]
    [InlineData(null, "ventana:editor", false)]
    [InlineData(null, "ventana:importar-holyrics", false)]
    [InlineData(null, "ventana:celular", null)]
    public void A_step_asks_for_the_tab_of_the_library_it_talks_about(string? target, string? open, bool? bible) =>
        Assert.Equal(bible, TourParts.WantsBibleTab(new TourStep(target, "t", "x", open)));

    [Fact]
    public void A_step_talks_about_what_it_lights_and_what_it_opens()
    {
        Assert.Equal(["LyricsBox"], TourParts.ElementsOf(new TourStep("LyricsBox", "t", "x")));
        Assert.Equal(["ToolsPanel", "TabPlates"], TourParts.ElementsOf(new TourStep("ToolsPanel", "t", "x", "herramienta:TabPlates")));
        Assert.Equal(["SongsAddButton"], TourParts.ElementsOf(new TourStep(null, "t", "x", TourActions.AddMenu)));
        Assert.Equal(["BibleHistoryButton"], TourParts.ElementsOf(new TourStep(null, "t", "x", TourActions.BibleHistory)));
    }

    [Fact]
    public void Where_everything_exists_no_step_is_skipped()
    {
        Assert.All(TutorialFile.LoadBuiltIn(), tutorial =>
            Assert.Equal(tutorial.Steps, TourParts.StepsHere(tutorial.Steps, new AllFeatures())));
    }

    [Fact]
    public void A_step_about_a_button_that_is_not_there_is_skipped()
    {
        var more = TutorialFile.LoadBuiltIn().Single(t => t.Id.StartsWith("09", StringComparison.Ordinal));

        var here = TourParts.StepsHere(more.Steps, new AllFeatures(NotOnTheMac));

        // 🔗 and YouTube in Música are on the Mac since batch 24b.
        Assert.Equal(["MediaButtons", "MediaLinkButton", "YouTubeMusicSearch", "MediaPixabayButton", "MediaDiceButton"],
            here.Select(s => s.Target));
        Assert.Equal(["MediaButtons", "MediaPixabayButton", "MediaDiceButton"],
            TourParts.StepsHere(more.Steps, new AllFeatures([.. NotOnTheMac, Feature.YouTubeTools])).Select(s => s.Target));
    }

    [Fact]
    public void Every_other_tutorial_keeps_all_its_steps_on_the_Mac_and_none_is_left_too_short()
    {
        Assert.All(TutorialFile.LoadBuiltIn(), tutorial =>
        {
            var here = TourParts.StepsHere(tutorial.Steps, new AllFeatures(NotOnTheMac));
            Assert.True(here.Count >= TutorialFile.MinSteps, tutorial.Id);
            if (!tutorial.Id.StartsWith("09", StringComparison.Ordinal))
                Assert.Equal(tutorial.Steps.Count, here.Count);
        });
    }

    [Fact]
    public void The_menu_of_tutorials_has_one_row_each_with_those_dropped_in_the_folder()
    {
        using var world = new ViewModelWorld();
        var vm = world.Build();
        var started = new List<Tutorial>();

        var rows = TutorialMenus.Rows(vm, started.Add);

        var built = TutorialFile.LoadBuiltIn();
        Assert.Equal(built.Select(t => $"{t.Icon}  {t.Title}"), rows.Select(r => r.Header));
        Assert.Equal(built[0].Summary, rows[0].ToolTip);
        Assert.True(rows[0].IsName);
        rows[0].Click!();
        Assert.Equal(built[0].Id, Assert.Single(started).Id);
    }
}
