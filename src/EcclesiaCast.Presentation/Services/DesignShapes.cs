using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The shape the design editors draw in (tanda U, asked for on 15/12/2026):
/// with a screen that is not 16:9 (an LED wall), the operator chooses between
/// the screen's shape and 16:9. With a 16:9 screen nothing is asked and
/// everything looks as it always did. The question is of each interface.
/// </summary>
public static class DesignShapes
{
    /// <summary>The shape of the main output.</summary>
    public static SlideCanvas Screen => OutputCanvas.Main.Current;

    /// <summary>The canvas for a choice: 16:9 only when it was chosen.</summary>
    public static SlideCanvas CanvasFor(bool? onScreenShape) =>
        onScreenShape == false ? SlideCanvas.Design : Screen;

    /// <summary>
    /// The name of a shape (<see cref="SlideCanvas.ShapeName"/>, «2,5:1») with
    /// the decimal sign of the program's language: «2.5:1» in English.
    /// </summary>
    public static string NameOf(SlideCanvas canvas) =>
        canvas.ShapeName.Replace(",", (Textos.Culture ?? System.Globalization.CultureInfo.InvariantCulture)
            .NumberFormat.NumberDecimalSeparator);

    public static void Keep(Song song, bool onScreenShape, ISongRepository songs)
    {
        song.DesignOnScreenShape = onScreenShape;
        if (song.Id != 0)
            songs.SetDesignShape(song.Id, onScreenShape);
    }

    /// <summary>The biggest size of the canvas's shape inside a card of a list.</summary>
    public static (double Width, double Height) Fit(SlideCanvas canvas, double maxWidth, double maxHeight)
    {
        var width = Math.Min(maxWidth, maxHeight * canvas.Ratio);
        return (width, width / canvas.Ratio);
    }
}
