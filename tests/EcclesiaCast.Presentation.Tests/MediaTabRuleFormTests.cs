using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

public sealed class MediaTabRuleFormTests
{
    private static MediaTabRuleForm Usual => MediaTabRuleForm.Of(MediaTabRule.Default, presentation: false);

    [Fact]
    public void The_window_names_the_tab()
    {
        Assert.Equal("Configurar «Anuncios»", MediaTabRuleForm.Title("Anuncios"));
        Assert.Equal("¿Cómo se usan los medios de la pestaña «Anuncios»?", MediaTabRuleForm.Heading("Anuncios"));
    }

    [Fact]
    public void The_logo_at_the_end_is_only_for_a_foreground()
    {
        var ticked = Usual with { Mode = MediaTabMode.Background, LogoAtEnd = true };

        Assert.False(ticked.CanEndOnLogo);
        Assert.False(ticked.Settled().LogoAtEnd);
        Assert.False(ticked.ToRule().LogoAtEnd);

        var foreground = ticked with { Mode = MediaTabMode.Foreground };
        Assert.True(foreground.CanEndOnLogo);
        Assert.True(foreground.Settled().LogoAtEnd);
        Assert.True(foreground.ToRule().LogoAtEnd);
    }

    [Theory]
    [InlineData(MediaSlideshow.Off, false, true)]
    [InlineData(MediaSlideshow.Sequential, true, false)]
    [InlineData(MediaSlideshow.Random, true, false)]
    public void Passing_by_itself_asks_for_seconds_and_rules_out_the_presentation(
        MediaSlideshow slideshow, bool seconds, bool presentation)
    {
        var form = Usual with { Slideshow = slideshow, Presentation = true };

        Assert.Equal(seconds, form.HasSeconds);
        Assert.Equal(presentation, form.CanBePresentation);
        Assert.Equal(presentation, form.Settled().Presentation);
    }

    [Theory]
    [InlineData(" 25 ", 25)]
    [InlineData("0", 1)]
    [InlineData("99999", MediaTabRule.MaxSlideSeconds)]
    [InlineData("", MediaTabRule.DefaultSlideSeconds)]
    [InlineData("diez", MediaTabRule.DefaultSlideSeconds)]
    public void The_seconds_are_read_and_kept_in_range(string written, int seconds) =>
        Assert.Equal(seconds, (Usual with { SecondsText = written }).ToRule().SlideSeconds);

    [Fact]
    public void A_rule_opens_and_saves_as_it_was()
    {
        var rule = new MediaTabRule(MediaTabMode.Foreground, true, true, MediaSlideshow.Random, 8);

        Assert.Equal(rule, MediaTabRuleForm.Of(rule, presentation: false).ToRule());
        Assert.False(MediaTabRuleForm.Of(rule, presentation: true).Presentation);
        Assert.True(MediaTabRuleForm.Of(MediaTabRule.Default, presentation: true).Presentation);
    }
}
