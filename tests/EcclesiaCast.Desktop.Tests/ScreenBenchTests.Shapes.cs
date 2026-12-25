using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Designing in the shape of the screen (batch 28ac): the five editors on
/// screens that are not 16:9, with the names of ShapeScreens in the WPF bench.
/// </summary>
public sealed partial class ScreenBenchTests
{
    [AvaloniaTheory]
    [InlineData("3x2", 1.5)]
    [InlineData("9x16", 9d / 16)]
    [InlineData("2y5x1", 2.5)]
    public void The_five_editors_are_drawn_in_the_shape_of_the_screen(string shape, double ratio)
    {
        using var _ = new DesignShapeWindowTests.Screen(ratio);
        var canvas = DesignShapes.Screen;

        Assert.Equal(1320, DrawWindow(SongOnShape(canvas), $"forma-{shape}-cancion", 780 - 39).Width);
        Assert.Equal(1260, DrawWindow(DesignShapeWindowTests.SermonEditor(canvas), $"forma-{shape}-sermon", 800 - 39).Width);
        Assert.Equal(1240, DrawWindow(DesignShapeWindowTests.Themes(canvas).Window, $"forma-{shape}-temas", 790 - 39).Width);
        Assert.Equal(1180, DrawWindow(DesignShapeWindowTests.Plates(canvas), $"forma-{shape}-placas", 780 - 39).Width);
        Assert.Equal(1220, DrawWindow(DesignShapeWindowTests.Gallery(canvas), $"forma-{shape}-galeria", 780 - 39).Width);
    }

    [AvaloniaFact]
    public void The_designer_in_16_9_on_another_screen_and_the_question_are_drawn()
    {
        using var _ = new DesignShapeWindowTests.Screen(1.5);
        DrawWindow(SongOnShape(SlideCanvas.Design), "forma-3x2-cancion-en-169", 780 - 39);
        DrawWindow(new ChoiceWindow("Forma del diseño",
            "Tu pantalla no es 16:9 (es 3:2). ¿En qué forma querés diseñar esta canción?\n\nQueda guardado; en el editor se puede cambiar cuando quieras.",
            ["En la forma de tu pantalla (3:2)", "En 16:9, como siempre"]), "forma-pregunta");
    }

    private static SongDesignerWindow SongOnShape(SlideCanvas canvas)
    {
        var window = DesignShapeWindowTests.SongEditor(DesignerSamples.SongWithElements(), canvas);
        window.FindControl<ComboBox>("BoxPicker")!.SelectedIndex = 2;
        return window;
    }
}
