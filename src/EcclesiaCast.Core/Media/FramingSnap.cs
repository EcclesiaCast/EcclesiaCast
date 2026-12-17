namespace EcclesiaCast.Core.Media;

/// <summary>
/// Where the «Correr» of a media puts the picture against an edge of the screen
/// or in its middle: what the edge buttons of Propiedades write and what the
/// magnet of the dragged preview holds on to.
///
/// A shift is a fraction of the screen, and both the picture and the area it is
/// aligned to are centred on the screen when it is zero.
/// </summary>
public static class FramingSnap
{
    public enum Hold
    {
        None,

        /// <summary>Left or top edge.</summary>
        Start,

        Center,

        /// <summary>Right or bottom edge.</summary>
        End,
    }

    /// <summary>
    /// The size the picture is drawn at (screen units), and the area its edges
    /// are aligned to: the screen, or the window of a fixed size under
    /// «Rellenar», which stays put while the picture moves behind it.
    /// </summary>
    public static (double PictureWidth, double PictureHeight, double AreaWidth, double AreaHeight) Measure(
        double sourceWidth, double sourceHeight,
        double screenWidth, double screenHeight,
        int? frameWidth, int? frameHeight,
        MediaScaling scaling, double zoom)
    {
        var (boxWidth, boxHeight) = FillFraming.BoxSize(screenWidth, screenHeight, frameWidth, frameHeight);
        var fit = Math.Min(boxWidth / sourceWidth, boxHeight / sourceHeight);
        var cover = Math.Max(boxWidth / sourceWidth, boxHeight / sourceHeight);

        var (width, height) = scaling switch
        {
            MediaScaling.Fill => (sourceWidth * cover, sourceHeight * cover),
            MediaScaling.Fit => (sourceWidth * fit, sourceHeight * fit),
            _ => (boxWidth, boxHeight),
        };

        var window = scaling == MediaScaling.Fill && frameWidth is > 0 && frameHeight is > 0;
        return (width * zoom, height * zoom,
            window ? boxWidth : screenWidth,
            window ? boxHeight : screenHeight);
    }

    /// <summary>The shift that leaves the picture held that way, along one axis.</summary>
    public static double Offset(Hold hold, double picture, double area, double screen) => hold switch
    {
        Hold.Start => (picture - area) / (2 * screen),
        Hold.End => (area - picture) / (2 * screen),
        _ => 0,
    };

    /// <summary>
    /// The shift pulled to the middle or to an edge when it is within
    /// <paramref name="tolerance"/> of it (the closest wins, the middle on a
    /// tie), and what it is held by.
    /// </summary>
    public static (double Offset, Hold Hold) Snap(
        double offset, double picture, double area, double screen, double tolerance)
    {
        var best = (Offset: offset, Hold: Hold.None);
        var distance = tolerance;
        foreach (var hold in new[] { Hold.Center, Hold.Start, Hold.End })
        {
            var target = Offset(hold, picture, area, screen);
            var away = Math.Abs(offset - target);
            if (away < distance || (best.Hold == Hold.None && away <= tolerance))
            {
                best = (target, hold);
                distance = away;
            }
        }

        return best;
    }

    /// <summary>Where the guide line of a hold goes, as a fraction of the screen.</summary>
    public static double Guide(Hold hold, double area, double screen) => hold switch
    {
        Hold.Start => (screen - area) / (2 * screen),
        Hold.End => (screen + area) / (2 * screen),
        _ => 0.5,
    };
}
