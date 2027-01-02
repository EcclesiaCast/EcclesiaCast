using System.Windows;
using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.App.Services;

/// <summary>
/// The shape the design editors draw in (tanda U, asked for on 15/12/2026):
/// with a screen that is not 16:9 (an LED wall), the operator chooses between
/// the screen's shape and 16:9. With a 16:9 screen nothing is asked and
/// everything looks as it always did.
/// </summary>
public static class DesignShapes
{
    /// <summary>The shape of the main output.</summary>
    public static SlideCanvas Screen => OutputCanvas.Main.Current;

    /// <summary>The canvas for a choice: 16:9 only when it was chosen.</summary>
    public static SlideCanvas CanvasFor(bool? onScreenShape) =>
        onScreenShape == false ? SlideCanvas.Design : Screen;

    /// <summary>
    /// The canvas to design a song or a sermon on. The first time the screen
    /// is not 16:9 it asks, and the answer is kept with it.
    /// </summary>
    public static SlideCanvas For(Song song, ISongRepository songs, Window? owner)
    {
        var what = song.IsSermon ? "este sermón" : "esta canción";
        if (song.DesignOnScreenShape is null && Ask(owner, what, remembered: true) is { } answer)
            Keep(song, answer, songs);

        return CanvasFor(song.DesignOnScreenShape);
    }

    public static void Keep(Song song, bool onScreenShape, ISongRepository songs)
    {
        song.DesignOnScreenShape = onScreenShape;
        if (song.Id != 0)
            songs.SetDesignShape(song.Id, onScreenShape);
    }

    /// <summary>
    /// «¿En qué forma querés diseñar?»: true the screen's, false 16:9. Null
    /// with a 16:9 screen (nothing to ask) or when the question was closed.
    /// </summary>
    public static bool? Ask(Window? owner, string what, bool remembered = false)
    {
        if (Screen.IsDesign)
            return null;

        var shape = Screen.ShapeName;
        var message = $"Tu pantalla no es 16:9 (es {shape}). ¿En qué forma querés diseñar {what}?"
                      + (remembered ? "\n\nQueda guardado; en el editor se puede cambiar cuando quieras." : string.Empty);
        var window = new ChoiceWindow("Forma del diseño", message,
            [$"En la forma de tu pantalla ({shape})", "En 16:9, como siempre"])
        {
            Owner = owner ?? Application.Current.MainWindow,
        };
        window.ShowDialog();
        return window.Chosen switch
        {
            0 => true,
            1 => false,
            _ => null,
        };
    }

    /// <summary>The biggest size of the canvas's shape inside a card of a list.</summary>
    public static Size Fit(SlideCanvas canvas, double maxWidth, double maxHeight)
    {
        var width = Math.Min(maxWidth, maxHeight * canvas.Ratio);
        return new Size(width, width / canvas.Ratio);
    }
}
