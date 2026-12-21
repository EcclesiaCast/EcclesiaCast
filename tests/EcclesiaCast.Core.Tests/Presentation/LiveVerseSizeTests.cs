using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Tests.Presentation;

public class LiveVerseSizeTests
{
    private static readonly SlideTheme Bible = new() { MaxFontSize = 80 };

    [Fact]
    public void Starts_at_the_theme_size_and_leaves_the_slide_untouched()
    {
        var size = new LiveVerseSize();
        var slide = new SlideContent("Jesús lloró.", "Juan 11:35", Theme: Bible);

        Assert.False(size.IsChanged);
        Assert.Equal("100 %", size.Label);
        Assert.Same(slide, size.Apply(slide));
    }

    [Fact]
    public void Bigger_scales_the_theme_size()
    {
        var size = new LiveVerseSize();
        size.Nudge(+1);
        size.Nudge(+1);
        size.Nudge(+1);

        var shown = size.Apply(new SlideContent("Jesús lloró.", Theme: Bible));

        Assert.Equal("130 %", size.Label);
        Assert.Equal(104, shown.Override?.FontSize);
        Assert.Equal("Jesús lloró.", shown.MainText);
    }

    [Fact]
    public void Scales_the_size_of_the_slide_itself_and_keeps_the_rest_of_its_design()
    {
        var slide = new SlideContent("Orad sin cesar.", Theme: Bible,
            Override: new SlideOverride(FontSize: 60, TextColor: "#FFCC00"));

        var shown = LiveVerseSize.Apply(slide, 1.5);

        Assert.Equal(90, shown.Override?.FontSize);
        Assert.Equal("#FFCC00", shown.Override?.TextColor);
    }

    [Fact]
    public void Smaller_goes_below_the_theme()
    {
        var size = new LiveVerseSize();
        size.Nudge(-1);
        size.Nudge(-1);

        Assert.Equal(64, size.Apply(new SlideContent("x", Theme: Bible)).Override?.FontSize);
    }

    [Fact]
    public void Stops_at_both_ends()
    {
        var size = new LiveVerseSize();
        while (size.Nudge(+1)) { }
        Assert.Equal(LiveVerseSize.Max, size.Scale, 3);
        Assert.False(size.Nudge(+1));

        while (size.Nudge(-1)) { }
        Assert.Equal(LiveVerseSize.Min, size.Scale, 3);
    }

    [Fact]
    public void Steps_never_drift()
    {
        var size = new LiveVerseSize();
        for (var i = 0; i < 7; i++)
            size.Nudge(+1);
        for (var i = 0; i < 7; i++)
            size.Nudge(-1);

        Assert.False(size.IsChanged);
        Assert.Equal(1.0, size.Scale);
    }

    [Fact]
    public void Lasts_through_the_same_chapter()
    {
        var size = new LiveVerseSize();
        size.Enter(43, 11);
        size.Nudge(+1);

        Assert.False(size.Enter(43, 11));
        Assert.True(size.IsChanged);
    }

    [Fact]
    public void Another_chapter_goes_back_to_the_theme_size()
    {
        var size = new LiveVerseSize();
        size.Enter(43, 11);
        size.Nudge(+1);

        Assert.True(size.Enter(43, 12));
        Assert.False(size.IsChanged);
    }

    [Fact]
    public void A_size_chosen_before_the_first_verse_is_kept_for_it()
    {
        var size = new LiveVerseSize();
        size.Nudge(+1);

        Assert.False(size.Enter(19, 23));
        Assert.True(size.IsChanged);
    }

    [Fact]
    public void Reset_goes_back_to_the_theme_size()
    {
        var size = new LiveVerseSize();
        Assert.False(size.Reset());

        size.Nudge(+1);
        Assert.True(size.Reset());
        Assert.Equal("100 %", size.Label);
    }

    [Fact]
    public void Never_goes_beyond_what_the_theme_editor_allows()
    {
        var huge = new SlideContent("x", Theme: new SlideTheme { MaxFontSize = 300 });

        Assert.Equal(400, LiveVerseSize.Apply(huge, LiveVerseSize.Max).Override?.FontSize);
    }
}
