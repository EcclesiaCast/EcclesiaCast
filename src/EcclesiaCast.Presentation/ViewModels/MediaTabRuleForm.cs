using EcclesiaCast.Core.Localization;
using System.Globalization;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Strings;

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
    /// <summary>The lengths offered for the animation between media, in milliseconds.</summary>
    public static readonly IReadOnlyList<int> TransitionLengths = [300, 500, 800, 1000, 1500, 2000, 3000];

    public static string Title(string tab) => string.Format(Textos.Medios_Regla_Titulo, FactoryNames.Tab(tab));

    public static string Heading(string tab) => string.Format(Textos.Medios_Regla_Encabezado, FactoryNames.Tab(tab));

    /// <summary>Whether its media go out on OBS / vMix (the 📡 of the tab).</summary>
    public bool Stream { get; init; }

    /// <summary>How the tab goes from one media to the next while it passes them by itself.</summary>
    public MediaTransition Transition { get; init; } = MediaTransition.Fade;

    /// <summary>How long that animation lasts, in milliseconds.</summary>
    public int TransitionMs { get; init; } = MediaTabRule.DefaultTransitionMs;

    /// <summary>Brightness of every media of the tab on the output, from −100 to +100.</summary>
    public int Brightness { get; init; }

    /// <summary>The fields of a tab with this rule, as the window opens them.</summary>
    public static MediaTabRuleForm Of(MediaTabRule rule, bool presentation, bool stream = false) =>
        new MediaTabRuleForm(
            rule.Mode, rule.LogoAtEnd, rule.Muted, rule.Slideshow, rule.SlideSeconds.ToString(), presentation)
            {
                Stream = stream,
                Transition = rule.Transition,
                TransitionMs = rule.TransitionMs,
                Brightness = rule.Brightness,
            }
            .Settled();

    /// <summary>
    /// The lengths to offer, with <paramref name="current"/> among them even if
    /// it is not a usual one, in order.
    /// </summary>
    public static IReadOnlyList<int> TransitionLengthsWith(int current) =>
        TransitionLengths.Contains(current) ? TransitionLengths : TransitionLengths.Append(current).Order().ToArray();

    /// <summary>A length as the list shows it, in seconds («0,3», «1,5»).</summary>
    public static string TransitionLengthText(int milliseconds) =>
        (milliseconds / 1000.0).ToString("0.#", Say.Formats ?? CultureInfo.GetCultureInfo("es-AR"));

    /// <summary>The logo at the end only makes sense for a foreground.</summary>
    public bool CanEndOnLogo => Mode == MediaTabMode.Foreground;

    /// <summary>The seconds and the animation only matter while the tab passes its media by itself.</summary>
    public bool HasSeconds => Slideshow != MediaSlideshow.Off;

    /// <summary>A cut has no length.</summary>
    public bool HasTransitionLength => Transition != MediaTransition.None;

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
            : MediaTabRule.DefaultSlideSeconds,
        Transition,
        MediaTabRule.ClampTransitionMs(TransitionMs),
        MediaTabRule.ClampBrightness(Brightness));
}
