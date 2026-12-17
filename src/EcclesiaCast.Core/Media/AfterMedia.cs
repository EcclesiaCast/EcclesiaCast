namespace EcclesiaCast.Core.Media;

/// <summary>What the program does once a media ran out (a video ended, an image's seconds are up).</summary>
public enum MediaFollowUp
{
    /// <summary>Nothing: the media stays as it is (a video on its last frame).</summary>
    Nothing,

    /// <summary>The media its Propiedades name as the next one.</summary>
    NamedNext,

    /// <summary>The next one of its carrusel tab.</summary>
    SlideshowNext,

    /// <summary>The next one of its tab that plays through («▶▶ continua»).</summary>
    ContinuousNext,

    /// <summary>The church logo.</summary>
    Logo,

    /// <summary>The media comes off the screen (an image whose seconds are up).</summary>
    TakeOff,
}

/// <summary>
/// Decides what follows a media that ran out. With the output switched off
/// nothing follows: a carrusel stops there instead of putting the next one up
/// and turning the output back on (Alexis, 1.6.1-prueba.9). The checks are
/// asked lazily and in order, so a carrusel al azar draws only when it is its
/// turn.
/// </summary>
public static class AfterMedia
{
    public static MediaFollowUp Decide(
        bool outputOn,
        bool isImage,
        VideoEndBehavior end,
        Func<bool> hasNamedNext,
        Func<bool> isSlideshow,
        Func<bool> isContinuous)
    {
        if (!outputOn)
            return MediaFollowUp.Nothing;

        // A looping video never ends; an image that «loops» just stays.
        if (end == VideoEndBehavior.Loop && !isImage)
            return MediaFollowUp.Nothing;

        if (end == VideoEndBehavior.NextMedia && hasNamedNext())
            return MediaFollowUp.NamedNext;

        if (isSlideshow())
            return MediaFollowUp.SlideshowNext;

        // Playing a tab through is for videos; an image has its seconds.
        if (!isImage && isContinuous())
            return MediaFollowUp.ContinuousNext;

        if (end == VideoEndBehavior.Logo)
            return MediaFollowUp.Logo;

        return isImage ? MediaFollowUp.TakeOff : MediaFollowUp.Nothing;
    }
}
