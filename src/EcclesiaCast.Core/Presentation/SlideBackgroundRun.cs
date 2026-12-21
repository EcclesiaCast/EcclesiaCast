using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Core.Presentation;

/// <summary>What a slide going live does to the background: nothing, or put <see cref="Media"/> (null: none).</summary>
public readonly record struct SlideBackgroundStep(bool Change, MediaItem? Media)
{
    public static SlideBackgroundStep None => default;

    public static SlideBackgroundStep Put(MediaItem? media) => new(true, media);
}

/// <summary>
/// The backgrounds of a song's own slides (asked for on 20/12/2026, as in
/// Holyrics): a slide with one puts it as it goes live, and the next slide
/// without one gives back what was there before (the song's own background,
/// or the one on the screen before the first slide changed it). A background
/// the operator changes by hand meanwhile is left alone.
/// </summary>
public sealed class SlideBackgroundRun
{
    private MediaItem? _before;

    /// <summary>The background the last slide put, while it is the slide's; null otherwise.</summary>
    public MediaItem? Put { get; private set; }

    /// <summary>
    /// A slide of a song goes live. <paramref name="own"/> is its own
    /// background; <paramref name="songOwn"/> the song's own, and
    /// <paramref name="songHasFill"/> says the song has a colour of its own
    /// instead (it shows with no media on).
    /// </summary>
    public SlideBackgroundStep Enter(MediaItem? own, MediaItem? onScreen, MediaItem? songOwn = null, bool songHasFill = false)
    {
        if (own is null)
            return Leave(onScreen, songOwn, songHasFill);

        if (Put is null)
            _before = onScreen;
        Put = own;
        return onScreen?.Id == own.Id ? SlideBackgroundStep.None : SlideBackgroundStep.Put(own);
    }

    /// <summary>
    /// The slide whose background is on goes away (to a slide without one,
    /// another song or something else): what was there before comes back.
    /// </summary>
    public SlideBackgroundStep Leave(MediaItem? onScreen, MediaItem? songOwn = null, bool songHasFill = false)
    {
        if (Put is not { } put)
            return SlideBackgroundStep.None;

        var before = _before;
        Put = null;
        _before = null;

        // Changed by hand while the slide was on: that one stays.
        if (onScreen?.Id != put.Id)
            return SlideBackgroundStep.None;

        var back = songOwn ?? (songHasFill ? null : before);
        return back?.Id == onScreen.Id ? SlideBackgroundStep.None : SlideBackgroundStep.Put(back);
    }
}
