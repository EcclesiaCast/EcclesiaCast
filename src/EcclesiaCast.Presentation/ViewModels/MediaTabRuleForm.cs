using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// What the window of a media tab's rule says: which choices can be made with
/// the others, and the rule that comes out of them.
/// </summary>
public sealed record MediaTabRuleForm(
    MediaTabMode Mode,
    bool LogoAtEnd,
    bool Muted,
    MediaSlideshow Slideshow,
    string SecondsText,
    bool Presentation)
{
    public static string Title(string tab) => $"Configurar «{tab}»";

    public static string Heading(string tab) => $"¿Cómo se usan los medios de la pestaña «{tab}»?";

    /// <summary>The fields of a tab with this rule, as the window opens them.</summary>
    public static MediaTabRuleForm Of(MediaTabRule rule, bool presentation) =>
        new MediaTabRuleForm(
            rule.Mode, rule.LogoAtEnd, rule.Muted, rule.Slideshow, rule.SlideSeconds.ToString(), presentation)
            .Settled();

    /// <summary>The logo at the end only makes sense for a foreground.</summary>
    public bool CanEndOnLogo => Mode == MediaTabMode.Foreground;

    /// <summary>The seconds only matter while the tab passes its media by itself.</summary>
    public bool HasSeconds => Slideshow != MediaSlideshow.Off;

    /// <summary>A tab that passes its media by itself is not a presentation.</summary>
    public bool CanBePresentation => Slideshow == MediaSlideshow.Off;

    /// <summary>The same fields with the ticks that cannot be made taken off.</summary>
    public MediaTabRuleForm Settled() => this with
    {
        LogoAtEnd = LogoAtEnd && CanEndOnLogo,
        Presentation = Presentation && CanBePresentation,
    };

    /// <summary>The rule these fields make; seconds that cannot be read are the usual ones.</summary>
    public MediaTabRule ToRule() => new(
        Mode,
        LogoAtEnd && CanEndOnLogo,
        Muted,
        Slideshow,
        int.TryParse(SecondsText.Trim(), out var typed)
            ? MediaTabRule.ClampSeconds(typed)
            : MediaTabRule.DefaultSlideSeconds);
}
