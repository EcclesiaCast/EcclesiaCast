namespace EcclesiaCast.Core.Presentation;

/// <summary>What a free element of a slide is.</summary>
public enum ElementKind
{
    Image,
    Rectangle,
    Rounded,
    Circle,
    Line,
}

/// <summary>A drop shadow. On a picture with transparency it follows its outline.</summary>
public sealed record ElementShadow(double Opacity = 0.6, double Distance = 12, double Blur = 24);

/// <summary>A stroke around an element, a card or a QR code.</summary>
public sealed record ElementBorder(double Width = 4, string Color = "#FFFFFF");

/// <summary>
/// A picture or a shape on a slide, beside its words: a logo, a frame behind a
/// title, a rule between two blocks. Positions are over the 1920×1080 canvas,
/// as the extra text boxes are. They are kept apart from those boxes, whose
/// places in their list mean something (the heading of a sermon's slide, the
/// reference of a verse).
/// </summary>
public sealed record SlideElement(
    ElementKind Kind,
    double X,
    double Y,
    double Width,
    double Height,

    /// <summary>The colour of a shape or a line; a picture has its own.</summary>
    string Color = "#3B82F6",

    /// <summary>From 0 (not seen) to 1.</summary>
    double Opacity = 1,

    /// <summary>The radius of the corners of a rounded rectangle.</summary>
    double Corner = 40,

    /// <summary>How thick a line is; it runs along the longer side of its box.</summary>
    double Thickness = 8,

    /// <summary>The file of a picture in the program's images folder (see <see cref="SlideImages"/>).</summary>
    string? Image = null,

    /// <summary>Drawn under all the words of the slide instead of over them.</summary>
    bool Behind = false,

    ElementShadow? Shadow = null,
    ElementBorder? Border = null)
{
    private const double CanvasWidth = 1920;
    private const double CanvasHeight = 1080;

    /// <summary>A new shape in the middle of the screen, behind the words.</summary>
    public static SlideElement Fresh(ElementKind kind) => kind switch
    {
        ElementKind.Circle => new(kind, 760, 340, 400, 400, Behind: true),
        ElementKind.Line => new(kind, 560, 700, 800, 40, Color: "#FFFFFF"),
        _ => new(kind, 560, 340, 800, 400, Behind: true),
    };

    /// <summary>
    /// A new picture in the middle of the screen, in its own proportion, no
    /// bigger than it is and no bigger than half the screen.
    /// </summary>
    public static SlideElement Picture(string image, double pixelWidth, double pixelHeight)
    {
        pixelWidth = Math.Max(1, pixelWidth);
        pixelHeight = Math.Max(1, pixelHeight);
        var scale = Math.Min(1, Math.Min(CanvasWidth / 2 / pixelWidth, CanvasHeight / 2 / pixelHeight));
        var width = Math.Max(20, Math.Round(pixelWidth * scale));
        var height = Math.Max(20, Math.Round(pixelHeight * scale));
        return new(ElementKind.Image, Math.Round((CanvasWidth - width) / 2), Math.Round((CanvasHeight - height) / 2),
            width, height, Image: image);
    }

    /// <summary>Pictures and circles keep their proportion when resized.</summary>
    public bool KeepsProportion => Kind is ElementKind.Image or ElementKind.Circle;

    /// <summary>
    /// The size asked for while resizing, back in this element's proportion:
    /// the side that changed the most rules, and it stays on the canvas.
    /// </summary>
    public (double Width, double Height) Proportional(double width, double height)
    {
        if (!KeepsProportion || Width <= 0 || Height <= 0)
            return (width, height);

        var ratio = Width / Height;
        if (Math.Abs(width - Width) / Width >= Math.Abs(height - Height) / Height)
            height = width / ratio;
        else
            width = height * ratio;

        var fit = Math.Min(1, Math.Min(CanvasWidth / width, CanvasHeight / height));
        return (width * fit, height * fit);
    }

    /// <summary>
    /// The height that keeps this element's proportion at <paramref name="width"/>
    /// on an editor canvas that draws one slide pixel as <paramref name="scaleX"/>
    /// across and <paramref name="scaleY"/> down. The proportion is the one of its
    /// box over 1920×1080: on a screen of another shape the box is drawn stretched.
    /// </summary>
    public double HeightFor(double width, double scaleX, double scaleY) =>
        width / scaleX * Height / Width * scaleY;

    /// <summary>
    /// A side typed in the numeric fields, in canvas units. One whose number was
    /// not changed keeps its decimals, and a thin line is not made thicker.
    /// </summary>
    public static double TypedSide(double typed, double now, double scale, double most) =>
        typed == Math.Max(SmallestTyped, Math.Round(now / scale)) ? now : Math.Clamp(typed * scale, SmallestTyped * scale, most);

    /// <summary>The smallest side the fields take for a picture or a shape, in slide pixels.</summary>
    public const double SmallestTyped = 1;

    /// <summary>
    /// This element on another canvas: its box stretched with the screen, but
    /// a picture or a circle keeps its shape, in the middle of that box.
    /// </summary>
    public SlideElement On(SlideCanvas canvas)
    {
        if (canvas.IsDesign)
            return this;

        var (x, y, w, h) = canvas.Place(X, Y, Width, Height);
        if (KeepsProportion && Width > 0 && Height > 0)
        {
            var ratio = Width / Height;
            var width = Math.Min(w, h * ratio);
            var height = width / ratio;
            (x, y, w, h) = (x + (w - width) / 2, y + (h - height) / 2, width, height);
        }

        return this with { X = x, Y = y, Width = w, Height = h };
    }
}
