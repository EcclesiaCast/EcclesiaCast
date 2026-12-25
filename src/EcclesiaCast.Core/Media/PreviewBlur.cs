namespace EcclesiaCast.Core.Media;

/// <summary>The blur of a media drawn smaller than it goes out.</summary>
public static class PreviewBlur
{
    /// <summary>
    /// The amount (0 to 100) to use on a picture <paramref name="shownWidth"/>
    /// wide so it looks as <paramref name="amount"/> does on a screen
    /// <paramref name="canvasWidth"/> wide: the blur is measured in pixels, and
    /// the whole amount on a small picture looks far blurrier.
    /// </summary>
    public static double Amount(double amount, double shownWidth, double canvasWidth) =>
        canvasWidth > 0 ? Math.Clamp(amount, 0, 100) * shownWidth / canvasWidth : 0;
}
