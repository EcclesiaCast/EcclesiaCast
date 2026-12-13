namespace EcclesiaCast.Platform.Mac;

/// <summary>
/// The size in pixels of a drawn PDF page and the matrix that takes the
/// page's points to those pixels (both with the y going up, as CoreGraphics
/// draws). Plain arithmetic, so it is proved on any system.
/// </summary>
/// <param name="Width">Pixels across.</param>
/// <param name="Height">Pixels down.</param>
/// <param name="A">X = A·x + C·y + Tx.</param>
/// <param name="B">Y = B·x + D·y + Ty.</param>
internal readonly record struct PdfPageLayout(
    int Width, int Height, double A, double B, double C, double D, double Tx, double Ty)
{
    /// <summary>
    /// The page whose crop box starts at (<paramref name="x"/>, <paramref name="y"/>)
    /// and measures <paramref name="width"/> by <paramref name="height"/>
    /// points, turned <paramref name="rotation"/> degrees clockwise as the PDF
    /// asks (/Rotate), with its long edge <paramref name="longEdge"/> pixels:
    /// a portrait page is that tall, a landscape one that wide, as on Windows.
    /// </summary>
    public static PdfPageLayout For(double x, double y, double width, double height, int rotation, int longEdge)
    {
        if (width <= 0 || height <= 0)
            throw new InvalidOperationException("La página del PDF no tiene tamaño.");
        if (longEdge <= 0)
            throw new ArgumentOutOfRangeException(nameof(longEdge));

        // Only quarter turns exist in a PDF.
        var turn = ((rotation % 360) + 360) % 360 / 90 * 90;
        var sideways = turn is 90 or 270;
        var shownWidth = sideways ? height : width;
        var shownHeight = sideways ? width : height;

        var scale = longEdge / Math.Max(shownWidth, shownHeight);
        var pixelsWide = shownWidth >= shownHeight ? longEdge : Math.Max(1, (int)Math.Round(shownWidth * scale));
        var pixelsHigh = shownHeight > shownWidth ? longEdge : Math.Max(1, (int)Math.Round(shownHeight * scale));

        // The turn, for a point (u, v) measured from the box's lower left
        // corner: X = a·u + c·v + tx, Y = b·u + d·v + ty, in points.
        var (a, b, c, d, tx, ty) = turn switch
        {
            90 => (0d, -1d, 1d, 0d, 0d, width),
            180 => (-1d, 0d, 0d, -1d, width, height),
            270 => (0d, 1d, -1d, 0d, height, 0d),
            _ => (1d, 0d, 0d, 1d, 0d, 0d),
        };

        // Then u = x - box x, v = y - box y, and everything times the scale.
        return new PdfPageLayout(
            pixelsWide, pixelsHigh,
            scale * a, scale * b, scale * c, scale * d,
            scale * (tx - a * x - c * y),
            scale * (ty - b * x - d * y));
    }

    /// <summary>
    /// The part of the page a reader shows: its crop box cut to its paper (the
    /// media box), as the PDF standard asks. CoreGraphics gives each box as it
    /// is written, so a crop box bigger than the paper would add white margins.
    /// The paper itself when the two do not touch.
    /// </summary>
    public static (double X, double Y, double Width, double Height) Visible(
        (double X, double Y, double Width, double Height) crop,
        (double X, double Y, double Width, double Height) media)
    {
        var left = Math.Max(Math.Min(crop.X, crop.X + crop.Width), Math.Min(media.X, media.X + media.Width));
        var right = Math.Min(Math.Max(crop.X, crop.X + crop.Width), Math.Max(media.X, media.X + media.Width));
        var bottom = Math.Max(Math.Min(crop.Y, crop.Y + crop.Height), Math.Min(media.Y, media.Y + media.Height));
        var top = Math.Min(Math.Max(crop.Y, crop.Y + crop.Height), Math.Max(media.Y, media.Y + media.Height));

        return right > left && top > bottom ? (left, bottom, right - left, top - bottom) : media;
    }

    /// <summary>Where the page's point (<paramref name="x"/>, <paramref name="y"/>) lands, in pixels.</summary>
    public (double X, double Y) Apply(double x, double y) => (A * x + C * y + Tx, B * x + D * y + Ty);
}
