using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Tests.Presentation;

public class TextTransitionsTests
{
    private static SlideTheme Theme(ThemeKind kind) => new()
    {
        Kind = kind,
        EnterTransition = SlideTransition.SlideUp,
        EnterTransitionMs = 800,
        Transition = SlideTransition.Fade,
        TransitionMs = 200,
        ExitTransition = SlideTransition.Zoom,
        ExitTransitionMs = 600,
    };

    private static readonly TextMove Enter = new(SlideTransition.SlideUp, 800);
    private static readonly TextMove Change = new(SlideTransition.Fade, 200);
    private static readonly TextMove Exit = new(SlideTransition.Zoom, 600);

    private static SlideContent Verse(string text = "En el principio") =>
        new(text, Theme: Theme(ThemeKind.Bible));

    [Fact]
    public void The_first_verse_on_a_screen_without_words_uses_the_entrance()
    {
        Assert.Equal(new TextChange(null, Enter), TextTransitions.Between(null, Verse()));
    }

    [Fact]
    public void A_slide_without_words_counts_as_nothing_written()
    {
        var blank = Verse(" ");

        Assert.Equal(new TextChange(null, Enter), TextTransitions.Between(blank, Verse()));
        Assert.Equal(new TextChange(Exit, null), TextTransitions.Between(Verse(), blank));
    }

    [Fact]
    public void From_one_verse_to_the_next_both_move_with_the_change()
    {
        Assert.Equal(new TextChange(Change, Change), TextTransitions.Between(Verse(), Verse("Y la tierra")));
    }

    [Fact]
    public void Taking_the_words_off_uses_the_exit()
    {
        Assert.Equal(new TextChange(Exit, null), TextTransitions.Between(Verse(), null));
    }

    [Fact]
    public void From_a_song_to_a_verse_the_song_leaves_and_the_verse_enters_each_with_its_theme()
    {
        var songTheme = Theme(ThemeKind.Song);
        songTheme.ExitTransition = SlideTransition.SlideLeft;
        songTheme.ExitTransitionMs = 300;
        var song = new SlideContent("Santo, santo, santo", Theme: songTheme);

        Assert.Equal(
            new TextChange(new TextMove(SlideTransition.SlideLeft, 300), Enter),
            TextTransitions.Between(song, Verse()));
    }

    [Fact]
    public void A_slide_with_only_extra_text_boxes_has_words()
    {
        var boxed = new SlideContent(string.Empty, Theme: Theme(ThemeKind.Song),
            Override: new SlideOverride(Boxes: [new SlideTextBox("Serie: Salmos", 0, 0, 400, 100)]));

        Assert.Equal(new TextChange(null, Enter), TextTransitions.Between(null, boxed));
    }

    [Theory]
    [InlineData(SlideTransition.None, 300, true)]
    [InlineData(SlideTransition.Fade, 0, true)]
    [InlineData(SlideTransition.Fade, 300, false)]
    public void No_kind_or_no_time_is_a_cut(SlideTransition kind, double milliseconds, bool cut)
    {
        Assert.Equal(cut, new TextMove(kind, milliseconds).IsCut);
    }

    [Fact]
    public void No_movement_takes_more_than_five_seconds()
    {
        var theme = new SlideTheme { EnterTransitionMs = 60000, ExitTransitionMs = -3 };

        Assert.Equal(5000, TextTransitions.Entrance(theme).Milliseconds);
        Assert.Equal(0, TextTransitions.Exit(theme).Milliseconds);
    }
}
