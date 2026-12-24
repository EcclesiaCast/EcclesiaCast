using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// The quick text and a name plate on the screen together: the preacher's name
/// on the plate and the subject of the message in the quick text. Songs and
/// verses go under a plate (it hides them, decided on 30/11); the quick text is
/// the exception, and moves up to the space above the plate, shrinking if it
/// does not fit there. Neither covers the other.
/// </summary>
public static class QuickTextBesidePlate
{
    public const double CanvasWidth = 1920;
    public const double CanvasHeight = 1080;

    /// <summary>Space left between the last line of the words and the top of the plate.</summary>
    public const double Gap = 30;

    /// <summary>The words are never squeezed into less than this height.</summary>
    public const double MinHeight = 120;

    /// <summary>True when a plate on the screen hides these words; false for the quick text, which stays.</summary>
    public static bool HiddenByPlate(SlideContent? slide) => slide?.BesideNamePlate != true;

    /// <summary>
    /// The slide with its words kept above <paramref name="plateTop"/> (the
    /// top edge of the plate on the 1920×1080 canvas). Its text box, the
    /// theme's one or the margins, is cut at the plate; everything else stays.
    /// A plate lower than the words already end changes nothing.
    /// </summary>
    public static SlideContent Room(SlideContent slide, double plateTop)
    {
        if (!slide.BesideNamePlate || double.IsNaN(plateTop) || plateTop >= CanvasHeight)
            return slide;

        var area = AreaOf(slide);
        var bottom = Math.Max(area.Y + MinHeight, plateTop - Gap);
        if (bottom >= area.Bottom)
            return slide;

        var over = slide.Override ?? new SlideOverride();
        return slide with
        {
            Override = over with { BoxX = area.X, BoxY = area.Y, BoxWidth = area.W, BoxHeight = bottom - area.Y },
        };
    }

    /// <summary>Where the words go without a plate: the slide's own box, the theme's, or the theme's margins.</summary>
    public static BoxRect AreaOf(SlideContent slide)
    {
        var theme = slide.Theme ?? SlideTheme.Fallback;
        var over = slide.Override;
        double? x = over?.BoxX ?? theme.BoxX;
        double? y = over?.BoxY ?? theme.BoxY;
        double? w = over?.BoxWidth ?? theme.BoxWidth;
        double? h = over?.BoxHeight ?? theme.BoxHeight;
        if (x is not null && y is not null && w is not null && h is not null)
            return new BoxRect(x.Value, y.Value, w.Value, h.Value);

        return new BoxRect(
            theme.MarginHorizontal,
            theme.MarginVertical,
            Math.Max(200, CanvasWidth - 2 * theme.MarginHorizontal),
            Math.Max(150, CanvasHeight - 2 * theme.MarginVertical));
    }
}
