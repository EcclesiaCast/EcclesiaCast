using EcclesiaCast.Core.Localization;
using System.Text.Json;

namespace EcclesiaCast.Core.Media;

/// <summary>How a tab of the media bar decides where its media go.</summary>
public enum MediaTabMode
{
    /// <summary>Each media says it in its own properties.</summary>
    PerItem,

    /// <summary>Everything in the tab goes behind the text.</summary>
    Background,

    /// <summary>Everything in the tab takes the whole screen.</summary>
    Foreground,
}

/// <summary>How a tab used as a slideshow goes from one media to the next.</summary>
public enum MediaSlideshow
{
    /// <summary>The tab is not a slideshow.</summary>
    Off,

    /// <summary>One after another in the order of the tab, starting over at the end.</summary>
    Sequential,

    /// <summary>In a random order, without repeating until all have come up.</summary>
    Random,
}

/// <summary>How a slideshow tab goes from one media to the next on the screen.</summary>
public enum MediaTransition
{
    /// <summary>A plain cut.</summary>
    None,

    /// <summary>The old one fades away over the new one.</summary>
    Fade,

    /// <summary>The new one comes in from the right and pushes the old one out to the left.</summary>
    Slide,

    /// <summary>The old one grows a little as it fades away, as if the camera went through it.</summary>
    Zoom,
}

/// <summary>
/// The rule of one tab: «everything here is a foreground», for a tab of
/// announcements, or «everything here is a background», for a tab of loops.
/// It is worked out when the media goes on screen, so changing the rule never
/// rewrites the library: take it off and each media goes back to what its own
/// properties say. <paramref name="Muted"/> silences every media of the tab
/// the same way (the tab is for announcements read by someone, say).
/// <paramref name="Slideshow"/> makes the tab play on by itself, in order or at
/// random: each video until it ends, each image for <paramref name="SlideSeconds"/>
/// unless its own Propiedades say otherwise, going from one to the next with
/// <paramref name="Transition"/> over <paramref name="TransitionMs"/>.
/// </summary>
public sealed record MediaTabRule(
    MediaTabMode Mode,
    bool LogoAtEnd,
    bool Muted = false,
    MediaSlideshow Slideshow = MediaSlideshow.Off,
    int SlideSeconds = MediaTabRule.DefaultSlideSeconds,
    MediaTransition Transition = MediaTransition.Fade,
    int TransitionMs = MediaTabRule.DefaultTransitionMs,
    int Brightness = 0)
{
    /// <summary>
    /// Brightness of every media of the tab on the output, from −100 (black)
    /// to +100 (white); 0 leaves it as it is. Meant to be drawn as a black or
    /// white veil over the media and under the text, so it works for videos too.
    /// </summary>
    public const int MinBrightness = -100;

    public const int MaxBrightness = 100;

    public static int ClampBrightness(int value) => Math.Clamp(value, MinBrightness, MaxBrightness);

    /// <summary>
    /// How opaque the veil is at the far end: a little of the media always
    /// shows through, so −100 is very dark but never a plain black screen.
    /// </summary>
    public const double MaxVeilOpacity = 0.9;

    /// <summary>
    /// The opacity of the veil for <paramref name="brightness"/>: black below
    /// zero, white above, nothing at zero.
    /// </summary>
    public static double VeilOpacity(double brightness) =>
        Math.Abs(Math.Clamp(brightness, MinBrightness, MaxBrightness)) / MaxBrightness * MaxVeilOpacity;

    public const int DefaultSlideSeconds = 10;

    public const int MaxSlideSeconds = 3600;

    /// <summary>The animation between two media of a slideshow, when nothing else was chosen.</summary>
    public const int DefaultTransitionMs = 800;

    public const int MinTransitionMs = 200;

    /// <summary>Longer than this and a picture of 10 seconds would spend a third of its time animating.</summary>
    public const int MaxTransitionMs = 3000;

    /// <summary>The settings key that keeps the rule of <paramref name="tab"/>.</summary>
    public static string SettingKey(string tab) => $"media.tab.{tab.ToLowerInvariant()}.rule";

    public static MediaTabRule Default { get; } = new(MediaTabMode.PerItem, false);

    /// <summary>True when the tab goes from one media to the next by itself.</summary>
    public bool IsSlideshow => Slideshow != MediaSlideshow.Off;

    /// <summary>The media as it should play in this tab: the same object when the rule changes nothing.</summary>
    public MediaItem Resolve(MediaItem item)
    {
        var resolved = ResolveLayer(item);
        if (!IsSlideshow)
            return resolved;

        // A slideshow has to move on: a looping video would never end, and a
        // picture with no seconds would never leave.
        var seconds = item.Type == MediaType.Image && item.ShowSeconds <= 0 ? SlideSeconds : item.ShowSeconds;
        var end = item.Type == MediaType.Video && resolved.EndBehavior == VideoEndBehavior.Loop
            ? VideoEndBehavior.Stop
            : resolved.EndBehavior;
        if (seconds == resolved.ShowSeconds && end == resolved.EndBehavior)
            return resolved;

        if (ReferenceEquals(resolved, item))
            resolved = item.Clone();
        resolved.ShowSeconds = seconds;
        resolved.EndBehavior = end;
        return resolved;
    }

    private MediaItem ResolveLayer(MediaItem item)
    {
        var behavior = Mode switch
        {
            MediaTabMode.Background => MediaBehavior.Background,
            MediaTabMode.Foreground => MediaBehavior.Foreground,
            _ => item.Behavior,
        };

        // A media that names its successor keeps it; otherwise a foreground
        // tab set to show the logo ends on it.
        var end = item.EndBehavior;
        if (Mode == MediaTabMode.Foreground && LogoAtEnd && end != VideoEndBehavior.NextMedia)
            end = VideoEndBehavior.Logo;

        // Only ever silences: a media already muted, or a tab that is not
        // muted, leaves the item as it is.
        var muted = item.Muted || Muted;

        if (behavior == item.Behavior && end == item.EndBehavior && muted == item.Muted)
            return item;

        var resolved = item.Clone();
        resolved.Behavior = behavior;
        resolved.EndBehavior = end;
        resolved.Muted = muted;
        return resolved;
    }

    /// <summary>The text kept in the settings: «foreground+logo», «background+mute», «item».</summary>
    public string ToSetting()
    {
        var mode = Mode switch
        {
            MediaTabMode.Background => "background",
            MediaTabMode.Foreground => "foreground",
            _ => "item",
        };
        if (Mode == MediaTabMode.Foreground && LogoAtEnd)
            mode += "+logo";
        if (Muted)
            mode += "+mute";
        if (IsSlideshow)
        {
            mode += (Slideshow == MediaSlideshow.Random ? "+random" : "+show") + $"+secs{SlideSeconds}";
            mode += $"+fx-{TransitionName(Transition)}+fxms{TransitionMs}";
        }

        if (Brightness != 0)
            mode += $"+bright{ClampBrightness(Brightness)}";

        return mode;
    }

    /// <summary>
    /// Reads the text of <see cref="ToSetting"/>: the mode first, then the
    /// extras after a «+». The texts saved before «mute» existed still read
    /// the same; anything unreadable is the default rule.
    /// </summary>
    public static MediaTabRule Parse(string? setting)
    {
        var parts = (setting ?? string.Empty).Trim().ToLowerInvariant().Split('+');
        var mode = parts[0].Trim() switch
        {
            "background" => MediaTabMode.Background,
            "foreground" => MediaTabMode.Foreground,
            "item" => MediaTabMode.PerItem,
            _ => (MediaTabMode?)null,
        };
        if (mode is null)
            return Default;

        var extras = parts.Skip(1).Select(p => p.Trim()).ToHashSet();
        var slideshow = extras.Contains("random") ? MediaSlideshow.Random
            : extras.Contains("show") ? MediaSlideshow.Sequential
            : MediaSlideshow.Off;

        var seconds = DefaultSlideSeconds;
        var secs = extras.FirstOrDefault(e => e.StartsWith("secs", StringComparison.Ordinal));
        if (secs is not null && int.TryParse(secs.AsSpan(4), out var parsed))
            seconds = ClampSeconds(parsed);

        // Saved before there was a choice of animation: a fade, as the screen did.
        var transition = MediaTransition.Fade;
        var fx = extras.FirstOrDefault(e => e.StartsWith("fx-", StringComparison.Ordinal));
        if (fx is not null)
        {
            transition = fx[3..] switch
            {
                "none" => MediaTransition.None,
                "slide" => MediaTransition.Slide,
                "zoom" => MediaTransition.Zoom,
                _ => MediaTransition.Fade,
            };
        }

        var transitionMs = DefaultTransitionMs;
        var fxms = extras.FirstOrDefault(e => e.StartsWith("fxms", StringComparison.Ordinal));
        if (fxms is not null && int.TryParse(fxms.AsSpan(4), out var parsedMs))
            transitionMs = ClampTransitionMs(parsedMs);

        // Saved before there was a brightness: as it is.
        var brightness = 0;
        var bright = extras.FirstOrDefault(e => e.StartsWith("bright", StringComparison.Ordinal));
        if (bright is not null && int.TryParse(bright.AsSpan(6), out var parsedBright))
            brightness = ClampBrightness(parsedBright);

        return new MediaTabRule(
            mode.Value,
            mode == MediaTabMode.Foreground && extras.Contains("logo"),
            extras.Contains("mute"),
            slideshow,
            seconds,
            transition,
            transitionMs,
            brightness);
    }

    private static string TransitionName(MediaTransition transition) => transition switch
    {
        MediaTransition.None => "none",
        MediaTransition.Slide => "slide",
        MediaTransition.Zoom => "zoom",
        _ => "fade",
    };

    /// <summary>Seconds a picture stays in a slideshow, kept to something that makes sense.</summary>
    public static int ClampSeconds(int seconds) => Math.Clamp(seconds, 1, MaxSlideSeconds);

    /// <summary>The length of the animation between two media, between a blink and three seconds.</summary>
    public static int ClampTransitionMs(int milliseconds) => Math.Clamp(milliseconds, MinTransitionMs, MaxTransitionMs);
}

/// <summary>
/// The list of tabs of the media bar. A tab is the category written on its
/// media, but one with nothing in it (just created) or in a chosen order has
/// to be remembered by itself, so the list is kept apart.
/// </summary>
public static class MediaTabNames
{
    /// <summary>The tabs every library starts with, in this order.</summary>
    public static readonly IReadOnlyList<string> Starting = ["Fondos", "Anuncios", "YouTube"];

    /// <summary>
    /// The saved tabs in their order, followed by any category in use that is
    /// not among them. With nothing saved yet, the starting tabs come first and
    /// the rest follow. Never empty: a bar with no tab has nowhere to add media.
    /// </summary>
    public static List<string> Merge(IReadOnlyList<string>? saved, IEnumerable<string> categories)
    {
        var tabs = new List<string>();
        foreach (var name in (saved ?? Starting).Concat(categories))
        {
            var clean = name?.Trim();
            if (!string.IsNullOrEmpty(clean) && !tabs.Contains(clean, StringComparer.OrdinalIgnoreCase))
                tabs.Add(clean);
        }

        if (tabs.Count == 0)
            tabs.Add(Starting[0]);
        return tabs;
    }

    /// <summary>
    /// Why <paramref name="name"/> cannot be the new name of the tab
    /// <paramref name="current"/> (empty, or another tab already has it), or
    /// null when it can. Changing only the capitals of the same tab is fine.
    /// </summary>
    public static string? WhyNotRename(IEnumerable<string> tabs, string current, string? name)
    {
        var wanted = name?.Trim();
        if (string.IsNullOrEmpty(wanted))
            return Say.T("La pestaña necesita un nombre.");

        var taken = tabs.Any(t =>
            string.Equals(t, wanted, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(t, current, StringComparison.OrdinalIgnoreCase));
        return taken ? Say.F("Ya hay una pestaña llamada «{0}».", wanted) : null;
    }

    /// <summary>
    /// A name for a new tab that no other tab has: <paramref name="baseName"/>
    /// itself when it is free, otherwise «X (2)», «X (3)»… Capitals do not
    /// tell tabs apart, as everywhere else in the bar.
    /// </summary>
    public static string Unique(IEnumerable<string> tabs, string baseName)
    {
        var taken = tabs.ToList();
        var name = baseName.Trim();
        if (name.Length == 0)
            name = Starting[0];

        var candidate = name;
        for (var number = 2; taken.Contains(candidate, StringComparer.OrdinalIgnoreCase); number++)
            candidate = $"{name} ({number})";
        return candidate;
    }

    public static string Serialize(IEnumerable<string> tabs) => JsonSerializer.Serialize(tabs);

    /// <summary>The saved list, or null when nothing (or something unreadable) was saved.</summary>
    public static List<string>? Deserialize(string? setting)
    {
        if (string.IsNullOrWhiteSpace(setting))
            return null;

        try
        {
            return JsonSerializer.Deserialize<List<string>>(setting);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>
/// The «Carrusel» tab every library gets once: a slideshow of announcements
/// ready to fill, so people find out that a tab can pass its media by itself.
/// </summary>
public static class CarouselTab
{
    public const string Name = "Carrusel";

    /// <summary>Set once the tab has been offered: deleting it afterwards is the operator's choice, and it stays deleted.</summary>
    public const string OfferedKey = "media.tabs.carousel.offered";

    /// <summary>
    /// The whole screen, one after another, ten seconds each, with a fade.
    /// Foreground because announcements are meant to be seen alone and read:
    /// behind the lyrics they would be covered, and the next slide takes a
    /// foreground off the screen by itself.
    /// </summary>
    public static MediaTabRule Rule { get; } = new(
        MediaTabMode.Foreground,
        LogoAtEnd: false,
        Muted: false,
        MediaSlideshow.Sequential,
        MediaTabRule.DefaultSlideSeconds,
        MediaTransition.Fade,
        MediaTabRule.DefaultTransitionMs);

    /// <summary>
    /// Adds the tab to <paramref name="tabs"/> the first time a library is
    /// opened with this version (new or updated), right after «Anuncios» when
    /// there is one, and gives it its rule. A tab already called so is left
    /// as it is, rule and all. Never again after that first time. True when
    /// <paramref name="tabs"/> changed and has to be saved.
    /// </summary>
    public static bool AddOnce(List<string> tabs, Abstractions.ISettingsStore settings)
    {
        if (settings.Get(OfferedKey) == "1")
            return false;

        settings.Set(OfferedKey, "1");
        if (tabs.Contains(Name, StringComparer.OrdinalIgnoreCase))
            return false;

        var announcements = tabs.FindIndex(t => string.Equals(t, "Anuncios", StringComparison.OrdinalIgnoreCase));
        tabs.Insert(announcements >= 0 ? announcements + 1 : tabs.Count, Name);
        settings.Set(MediaTabRule.SettingKey(Name), Rule.ToSetting());
        return true;
    }
}
