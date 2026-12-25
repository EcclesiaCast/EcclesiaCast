using System.Windows;
using System.Windows.Controls;
using EcclesiaCast.App.Controls;
using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.ScreenBench.Wpf;

/// <summary>
/// Designing in the shape of the screen (batch 28ac): the five editors on
/// screens that are not 16:9. The names are those of ScreenBenchTests.Shapes.
/// Nothing here runs the dispatcher (see Program.Main).
/// </summary>
internal static class ShapeScreens
{
    private const double TitleBar = 39;

    public static IEnumerable<(string Name, Func<FrameworkElement> Make, double Width)> All()
    {
        foreach (var (shape, ratio) in new[] { ("3x2", 1.5), ("9x16", 9d / 16), ("2y5x1", 2.5) })
        {
            yield return ($"forma-{shape}-cancion", () => On(ratio, 1320, canvas => Song(canvas)), 1320);
            yield return ($"forma-{shape}-sermon", () => On(ratio, 1260, Sermon), 1260);
            yield return ($"forma-{shape}-temas", () => On(ratio, 1240, canvas => DesignScreens.Themes(0, canvas: canvas)), 1240);
            yield return ($"forma-{shape}-placas", () => On(ratio, 1180, canvas => LibraryScreens.Take(
                new NamePlateDesignerWindow(DesignerSamples.PlateDesigner(DesignerScreens.Fonts()), canvas), 780 - TitleBar)), 1180);
            yield return ($"forma-{shape}-galeria", () => On(ratio, 1220, Gallery), 1220);
        }

        // Designing in 16:9 with that screen.
        yield return ("forma-3x2-cancion-en-169", () => On(1.5, 1320, _ => Song(SlideCanvas.Design)), 1320);
        yield return ("forma-pregunta", () => DialogScreens.Take(new ChoiceWindow("Forma del diseño",
            "Tu pantalla no es 16:9 (es 3:2). ¿En qué forma querés diseñar esta canción?\n\nQueda guardado; en el editor se puede cambiar cuando quieras.",
            ["En la forma de tu pantalla (3:2)", "En 16:9, como siempre"])), 440);
    }

    /// <summary>The window made with a main output of that shape, which the bar reads as it is made.</summary>
    private static FrameworkElement On(double ratio, double width, Func<SlideCanvas, FrameworkElement> make)
    {
        OutputCanvas.Main.SetRatio(ratio);
        try
        {
            return Loaded(make(OutputCanvas.Main.Current), width);
        }
        finally
        {
            OutputCanvas.Main.SetRatio(16d / 9);
        }
    }

    /// <summary>
    /// The slides take their shape as they load, and a window never shown does
    /// not load: they are told by hand, once the templates are made.
    /// </summary>
    private static FrameworkElement Loaded(FrameworkElement content, double width)
    {
        content.Measure(new Size(width, 780 - TitleBar));
        content.Arrange(new Rect(0, 0, width, 780 - TitleBar));
        // The lists of the themes are bound, and make their cards in the layout after the first.
        var told = new HashSet<SlideView>();
        for (var pass = 0; pass < 3; pass++)
        {
            content.UpdateLayout();
            foreach (var view in DesignerScreens.Descendants<SlideView>(content).Where(told.Add).ToList())
                view.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
        }

        content.UpdateLayout();
        return content;
    }

    private static FrameworkElement Song(SlideCanvas canvas)
    {
        var window = new SongDesignerWindow(DesignerSamples.SongWithElements(), DesignerSamples.SongTheme(), selectIndex: 1,
            canvas, _ => { }) { PictureInUse = _ => true };
        ((ComboBox)window.FindName("BoxPicker")).SelectedIndex = 2;
        return LibraryScreens.Take(window, 780 - TitleBar);
    }

    private static FrameworkElement Sermon(SlideCanvas canvas) =>
        Drawn(LibraryScreens.Take(new SermonDesignWindow(DesignerSamples.DesignRequest(), canvas, _ => { }), 800 - TitleBar), 1260, 800);

    private static FrameworkElement Gallery(SlideCanvas canvas) =>
        Drawn(LibraryScreens.Take(new LookGalleryWindow(DesignerSamples.GalleryRequest(canvas)), 780 - TitleBar), 1220, 780);

    /// <summary>The cards drawn now: the bench never runs the dispatcher they wait for.</summary>
    private static FrameworkElement Drawn(FrameworkElement content, double width, double height)
    {
        content.Measure(new Size(width, height - TitleBar));
        content.Arrange(new Rect(0, 0, width, height - TitleBar));
        foreach (var thumb in DesignerScreens.Descendants<SlideThumbnail>(content))
            thumb.DrawNow();
        content.UpdateLayout();
        return content;
    }
}
