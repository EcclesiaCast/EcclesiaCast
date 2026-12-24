using System.Windows;
using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.App.Services;

/// <summary>
/// «¿En qué forma querés diseñar?» (tanda U): the window that asks it, with a
/// screen that is not 16:9. What is done with the answer is <see cref="DesignShapes"/>.
/// </summary>
public static class DesignShapeQuestion
{
    /// <summary>
    /// The canvas to design a song or a sermon on. The first time the screen
    /// is not 16:9 it asks, and the answer is kept with it.
    /// </summary>
    public static SlideCanvas For(Song song, ISongRepository songs, Window? owner)
    {
        var what = song.IsSermon ? "este sermón" : "esta canción";
        if (song.DesignOnScreenShape is null && Ask(owner, what, remembered: true) is { } answer)
            DesignShapes.Keep(song, answer, songs);

        return DesignShapes.CanvasFor(song.DesignOnScreenShape);
    }

    /// <summary>
    /// «¿En qué forma querés diseñar?»: true the screen's, false 16:9. Null
    /// with a 16:9 screen (nothing to ask) or when the question was closed.
    /// </summary>
    public static bool? Ask(Window? owner, string what, bool remembered = false)
    {
        var screen = DesignShapes.Screen;
        if (screen.IsDesign)
            return null;

        var shape = screen.ShapeName;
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
}
