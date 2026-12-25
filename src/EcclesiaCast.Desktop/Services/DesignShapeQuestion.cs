using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// «¿En qué forma querés diseñar?» (tanda U; the WPF service of the same
/// name): asked with a screen that is not 16:9. What is done with the answer
/// is <see cref="DesignShapes"/>.
/// </summary>
public static class DesignShapeQuestion
{
    /// <summary>
    /// The canvas to design a song or a sermon on. The first time the screen
    /// is not 16:9 it asks, and the answer is kept with it.
    /// </summary>
    public static SlideCanvas For(Song song, ISongRepository songs, ITextPrompt prompt)
    {
        if (song.DesignOnScreenShape is null
            && Ask(prompt, song.IsSermon ? Textos.FormaDiseno_PreguntaSermon : Textos.FormaDiseno_PreguntaCancion,
                remembered: true) is { } answer)
            DesignShapes.Keep(song, answer, songs);

        return DesignShapes.CanvasFor(song.DesignOnScreenShape);
    }

    /// <summary>The canvas for the themes or the plates, which ask every time (nothing keeps their answer).</summary>
    /// <param name="question">The question with the place of the shape, «{0}».</param>
    public static SlideCanvas Each(ITextPrompt prompt, string question) =>
        DesignShapes.CanvasFor(Ask(prompt, question));

    /// <summary>
    /// True the screen's shape, false 16:9. Null with a 16:9 screen (nothing
    /// to ask) or when the question was closed.
    /// </summary>
    private static bool? Ask(ITextPrompt prompt, string question, bool remembered = false)
    {
        var screen = DesignShapes.Screen;
        if (screen.IsDesign)
            return null;

        var shape = DesignShapes.NameOf(screen);
        var message = string.Format(question, shape)
                      + (remembered ? "\n\n" + Textos.FormaDiseno_QuedaGuardado : string.Empty);
        return prompt.Choose(Textos.FormaDiseno_Titulo, message,
                [string.Format(Textos.FormaDiseno_Opcion_Pantalla, shape), Textos.FormaDiseno_Opcion_169]) switch
            {
                0 => true,
                1 => false,
                _ => null,
            };
    }
}
