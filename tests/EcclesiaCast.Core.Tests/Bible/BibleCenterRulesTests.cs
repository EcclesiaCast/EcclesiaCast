using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;

namespace EcclesiaCast.Core.Tests.Bible;

public class BibleCenterRulesTests
{
    [Theory]
    [InlineData("Right", true, 1)]
    [InlineData("Left", true, -1)]
    [InlineData("Right", false, 1)]
    [InlineData("Left", false, -1)]
    [InlineData("Down", true, 1)]
    [InlineData("Up", true, -1)]
    public void Arrows_step_through_the_verses(string key, bool reading, int expected) =>
        Assert.Equal(expected, BibleCenterRules.ArrowStep(key, reading));

    [Theory]
    [InlineData("Down")]
    [InlineData("Up")]
    public void Up_and_down_are_left_alone_outside_the_reading(string key) =>
        Assert.Null(BibleCenterRules.ArrowStep(key, bibleReading: false));

    [Fact]
    public void Other_keys_are_not_ours() =>
        Assert.Null(BibleCenterRules.ArrowStep("Enter", bibleReading: true));

    [Fact]
    public void Choosing_the_Bible_tab_brings_the_chapter_back_when_the_centre_has_a_song() =>
        Assert.Equal(TabCenterAction.ReloadPassage,
            BibleCenterRules.OnTabChosen(true, bibleOpen: false, songOpen: true, presentationOpen: false,
                hasLastPassage: true, hasLastSong: true, songSelected: true));

    [Fact]
    public void Choosing_the_Songs_tab_brings_the_song_back_when_the_centre_has_a_chapter() =>
        Assert.Equal(TabCenterAction.ReloadSong,
            BibleCenterRules.OnTabChosen(false, bibleOpen: true, songOpen: false, presentationOpen: false,
                hasLastPassage: true, hasLastSong: true, songSelected: false));

    [Fact]
    public void A_section_already_in_the_centre_is_not_reloaded()
    {
        Assert.Equal(TabCenterAction.None,
            BibleCenterRules.OnTabChosen(true, bibleOpen: true, songOpen: false, presentationOpen: false, true, true, false));
        Assert.Equal(TabCenterAction.None,
            BibleCenterRules.OnTabChosen(false, bibleOpen: false, songOpen: true, presentationOpen: false, true, true, true));
    }

    [Theory]
    [InlineData(true, TabCenterAction.ReloadSong)]
    [InlineData(false, TabCenterAction.ClearSong)]
    public void A_song_left_chosen_does_not_stay_under_the_other_library_tab(bool hasLast, TabCenterAction expected) =>
        Assert.Equal(expected,
            BibleCenterRules.OnTabChosen(false, bibleOpen: false, songOpen: true, presentationOpen: false,
                hasLastPassage: false, hasLastSong: hasLast, songSelected: true, otherKindSelected: true));

    [Fact]
    public void Nothing_to_bring_back_or_a_presentation_leaves_the_centre_alone()
    {
        Assert.Equal(TabCenterAction.None,
            BibleCenterRules.OnTabChosen(true, false, true, false, hasLastPassage: false, hasLastSong: true, songSelected: true));
        Assert.Equal(TabCenterAction.None,
            BibleCenterRules.OnTabChosen(false, true, false, false, hasLastPassage: true, hasLastSong: false, songSelected: false));
        Assert.Equal(TabCenterAction.None,
            BibleCenterRules.OnTabChosen(true, false, false, presentationOpen: true, true, true, false));
    }

    [Fact]
    public void Grouping_keeps_the_verses_of_a_chapter_in_order_from_the_first()
    {
        var verses = Enumerable.Range(1, 25)
            .Select(n => new BibleVerseResult(43, "Juan", 2, n, $"Texto {n}"))
            .ToList();

        var groups = VerseGrouping.Group(verses);

        Assert.Equal(Enumerable.Range(1, 25), groups.Select(g => g.FirstVerse));
        Assert.Equal("Texto 1", groups[0].Text);
    }
}
