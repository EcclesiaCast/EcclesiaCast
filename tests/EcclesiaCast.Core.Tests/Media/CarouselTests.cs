using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Tests.Updates;

namespace EcclesiaCast.Core.Tests.Media;

public class CarouselTests
{
    [Fact]
    public void The_animation_of_a_slideshow_is_saved_and_read_back()
    {
        var rule = new MediaTabRule(MediaTabMode.Foreground, false, false, MediaSlideshow.Random, 7, MediaTransition.Slide, 1500);

        var read = MediaTabRule.Parse(rule.ToSetting());

        Assert.Equal(rule, read);
    }

    [Theory]
    [InlineData(MediaTransition.None)]
    [InlineData(MediaTransition.Fade)]
    [InlineData(MediaTransition.Slide)]
    [InlineData(MediaTransition.Zoom)]
    public void Every_animation_survives_being_saved(MediaTransition transition)
    {
        var rule = new MediaTabRule(MediaTabMode.Background, false, true, MediaSlideshow.Sequential, 10, transition, 500);

        Assert.Equal(transition, MediaTabRule.Parse(rule.ToSetting()).Transition);
    }

    [Fact]
    public void A_slideshow_saved_before_there_were_animations_fades_as_before()
    {
        var read = MediaTabRule.Parse("foreground+show+secs12");

        Assert.Equal(MediaSlideshow.Sequential, read.Slideshow);
        Assert.Equal(12, read.SlideSeconds);
        Assert.Equal(MediaTransition.Fade, read.Transition);
        Assert.Equal(MediaTabRule.DefaultTransitionMs, read.TransitionMs);
    }

    [Fact]
    public void A_tab_that_is_not_a_slideshow_saves_the_same_text_as_before()
    {
        Assert.Equal("foreground+logo", new MediaTabRule(MediaTabMode.Foreground, true).ToSetting());
    }

    [Theory]
    [InlineData("item+show+fxms5", MediaTabRule.MinTransitionMs)]
    [InlineData("item+show+fxms99999", MediaTabRule.MaxTransitionMs)]
    [InlineData("item+show+fx-zoom+fxmsabc", MediaTabRule.DefaultTransitionMs)]
    public void The_length_of_the_animation_is_kept_sensible(string setting, int expected)
    {
        Assert.Equal(expected, MediaTabRule.Parse(setting).TransitionMs);
    }

    [Fact]
    public void An_unknown_animation_reads_as_a_fade()
    {
        Assert.Equal(MediaTransition.Fade, MediaTabRule.Parse("item+show+fx-spin").Transition);
    }

    [Fact]
    public void A_new_library_gets_the_carousel_tab_after_the_announcements_with_its_rule()
    {
        var settings = new MemorySettings();
        var tabs = MediaTabNames.Merge(null, []);

        var changed = CarouselTab.AddOnce(tabs, settings);

        Assert.True(changed);
        Assert.Equal(["Fondos", "Anuncios", "Carrusel", "YouTube"], tabs);
        var rule = MediaTabRule.Parse(settings.Get(MediaTabRule.SettingKey("Carrusel")));
        Assert.Equal(CarouselTab.Rule, rule);
        Assert.Equal(MediaTabMode.Foreground, rule.Mode);
        Assert.Equal(MediaSlideshow.Sequential, rule.Slideshow);
        Assert.Equal(10, rule.SlideSeconds);
        Assert.Equal(MediaTransition.Fade, rule.Transition);
    }

    [Fact]
    public void An_updated_library_gets_it_once_at_the_end_when_it_has_no_announcements()
    {
        var settings = new MemorySettings();
        var tabs = new List<string> { "Fondos", "Loops" };

        Assert.True(CarouselTab.AddOnce(tabs, settings));
        Assert.False(CarouselTab.AddOnce(tabs, settings));

        Assert.Equal(["Fondos", "Loops", "Carrusel"], tabs);
        Assert.Single(tabs, t => t == "Carrusel");
    }

    [Fact]
    public void A_deleted_carousel_tab_does_not_come_back()
    {
        var settings = new MemorySettings();
        var tabs = new List<string> { "Fondos", "Anuncios" };
        CarouselTab.AddOnce(tabs, settings);

        tabs.Remove("Carrusel");
        var changed = CarouselTab.AddOnce(tabs, settings);

        Assert.False(changed);
        Assert.DoesNotContain("Carrusel", tabs);
    }

    [Fact]
    public void A_tab_already_called_so_is_left_as_it_is()
    {
        var settings = new MemorySettings();
        var own = new MediaTabRule(MediaTabMode.Background, false);
        settings.Set(MediaTabRule.SettingKey("carrusel"), own.ToSetting());
        var tabs = new List<string> { "Fondos", "carrusel" };

        var changed = CarouselTab.AddOnce(tabs, settings);

        Assert.False(changed);
        Assert.Equal(["Fondos", "carrusel"], tabs);
        Assert.Equal(own, MediaTabRule.Parse(settings.Get(MediaTabRule.SettingKey("Carrusel"))));
    }
}
