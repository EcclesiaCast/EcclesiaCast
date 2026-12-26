using EcclesiaCast.Core.Localization;

namespace EcclesiaCast.Platform.Mac;

/// <summary>
/// The size in pixels of a drawn PDF page, and how many pixels each of its
/// points takes. Plain arithmetic, so it is proved on any system.
/// </summary>
/// <param name="Width">Pixels across.</param>
/// <param name="Height">Pixels down.</param>
/// <param name="Scale">Pixels for each point of the page.</param>
internal readonly record struct PdfPageLayout(int Width, int Height, double Scale)
{
    /// <summary>
    /// The page whose shown part measures <paramref name="width"/> by
    /// <paramref name="height"/> points before being turned
    /// <paramref name="rotation"/> degrees (/Rotate), with its long edge
    /// <paramref name="longEdge"/> pixels: a portrait page is that tall, a
    /// landscape one that wide, as on Windows.
    /// </summary>
    public static PdfPageLayout For(double width, double height, int rotation, int longEdge)
    {
        if (width <= 0 || height <= 0)
            throw new InvalidOperationException(Say.T("La página del PDF no tiene tamaño."));
        if (longEdge <= 0)
            throw new ArgumentOutOfRangeException(nameof(longEdge));

        // A quarter turn either way changes which side is the long one.
        var sideways = Math.Abs(rotation % 180) == 90;
        var shownWidth = sideways ? height : width;
        var shownHeight = sideways ? width : height;

        var scale = longEdge / Math.Max(shownWidth, shownHeight);
        var pixelsWide = shownWidth >= shownHeight ? longEdge : Math.Max(1, (int)Math.Round(shownWidth * scale));
        var pixelsHigh = shownHeight > shownWidth ? longEdge : Math.Max(1, (int)Math.Round(shownHeight * scale));

        return new PdfPageLayout(pixelsWide, pixelsHigh, scale);
    }
}
