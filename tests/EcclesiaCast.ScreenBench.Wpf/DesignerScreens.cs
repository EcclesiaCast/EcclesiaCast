using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;
using Sample = EcclesiaCast.ScreenSamples.LibrarySamples.Sample;

namespace EcclesiaCast.ScreenBench.Wpf;

/// <summary>
/// The designers (batch 17b): the song's, the stage's and the name plates',
/// with the sample data both benches share (DesignerSamples). Nothing here
/// runs the dispatcher (see Program.Main): the name plate designer's clock is
/// never started, and nothing waits for the window to load.
/// </summary>
internal static class DesignerScreens
{
    /// <summary>What the system's title bar takes from a window of fixed height.</summary>
    private const double TitleBar = 39;

    public static IEnumerable<(string Name, Func<FrameworkElement> Make, double Width)> All()
    {
        yield return ("disenador-cancion", () => Song(box: 0, boxSection: false), 1320);
        yield return ("disenador-cancion-cuadro", () => Song(box: 1, boxSection: false), 1320);
        yield return ("disenador-cancion-caja", () => Song(box: 0, boxSection: true), 1320);

        // Batch 28ab: the «Elemento» section for a frame, a line and the card of a box.
        yield return ("disenador-elemento-figura", () => Element(box: 2), 1320);
        yield return ("disenador-elemento-linea", () => Element(box: 4), 1320);
        yield return ("disenador-elemento-tarjeta", () => Element(box: 1), 1320);

        yield return ("disenador-escenario", Stage, 1400);

        yield return ("disenador-placas", Plates, 1180);

        // Tanda 28n: the designer on a sermon (its slide of points) and one slide of each format.
        yield return ("disenador-sermon", Sermon, 1320);
        yield return ("salida-sermon-formatos", SermonFormats, SermonFormatsWidth);
        yield return ("diseno-sermon", SermonDesign, 1260);
        yield return ("galeria-disenos", Gallery, 1220);

        // Tanda 28n-bis: the designer on a sermon with verses of the Bible, on its «Versículos» tab.
        yield return ("disenador-sermon-versiculos", SermonVerses, 1320);
    }

    private static FrameworkElement SermonVerses()
    {
        var window = new SongDesignerWindow(
            DesignerSamples.SermonWithVerses(), DesignerSamples.SermonTheme(), selectIndex: 3,
            SlideCanvas.Design, _ => { }, DesignerSamples.BibleLook()) { PictureInUse = _ => true };
        ((ToggleButton)window.FindName("VersesSectionPill")).IsChecked = true;
        return LibraryScreens.Take(window, 780 - TitleBar);
    }

    private static FrameworkElement Gallery()
    {
        var window = new LookGalleryWindow(DesignerSamples.GalleryRequest());
        var content = LibraryScreens.Take(window, 780 - TitleBar);

        // The cards and the slides drawn now: the bench never runs the dispatcher they wait for.
        content.Measure(new Size(1220, 780 - TitleBar));
        content.Arrange(new Rect(0, 0, 1220, 780 - TitleBar));
        foreach (var thumb in Descendants<EcclesiaCast.App.Controls.SlideThumbnail>(content))
            thumb.DrawNow();
        content.UpdateLayout();
        return content;
    }

    internal static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (child is T found)
                yield return found;
            foreach (var inner in Descendants<T>(child))
                yield return inner;
        }
    }

    private static FrameworkElement SermonDesign()
    {
        var window = new SermonDesignWindow(DesignerSamples.DesignRequest(), SlideCanvas.Design, _ => { });
        var thumbs = new[] { "TitleThumb", "PointsThumb", "VerseThumb" }
            .Select(name => (EcclesiaCast.App.Controls.SlideThumbnail)window.FindName(name))
            .ToList();
        var content = LibraryScreens.Take(window, 800 - TitleBar);

        // The three slides drawn now: the bench never runs the dispatcher they wait for.
        content.Measure(new Size(1260, 800 - TitleBar));
        content.Arrange(new Rect(0, 0, 1260, 800 - TitleBar));
        foreach (var thumb in thumbs)
            thumb.DrawNow();
        content.UpdateLayout();
        return content;
    }

    private static FrameworkElement Sermon()
    {
        var window = new SongDesignerWindow(DesignerSamples.Sermon(), DesignerSamples.SermonTheme(), selectIndex: 1,
            SlideCanvas.Design, _ => { }) { PictureInUse = _ => true };
        return LibraryScreens.Take(window, 780 - TitleBar);
    }

    /// <summary>The width of the sample of the formats: three screens with 2 around each.</summary>
    private const double SermonFormatsWidth = SermonSamples.Columns * (SermonSamples.CellWidth + 4);

    private static FrameworkElement SermonFormats()
    {
        var panel = new WrapPanel { Width = SermonFormatsWidth, Background = System.Windows.Media.Brushes.Black };
        foreach (var (_, slide) in SermonSamples.Formats())
        {
            panel.Children.Add(new Border
            {
                Margin = new Thickness(2),
                Width = SermonSamples.CellWidth,
                Height = SermonSamples.CellHeight,
                Background = System.Windows.Media.Brushes.Black,
                Child = new EcclesiaCast.App.Controls.SlideView
                {
                    Width = SermonSamples.CellWidth,
                    Height = SermonSamples.CellHeight,
                    AnimateTransitions = false,
                    Slide = slide,
                },
            });
        }

        return panel;
    }

    internal static IFontCatalog Fonts() =>
        Sample.Of<IFontCatalog>(("InstalledFamilies", (IReadOnlyList<string>)["Arial", "Segoe UI"]));

    /// <param name="box">What the picker edits: 0 the words, 1 the first extra box.</param>
    private static FrameworkElement Song(int box, bool boxSection)
    {
        // Since 1.6.1 the WPF designer keeps its own logic (sermons), as in main.
        var window = new SongDesignerWindow(DesignerSamples.Song(), DesignerSamples.SongTheme(), selectIndex: 1,
            SlideCanvas.Design, _ => { }) { PictureInUse = _ => true };
        if (box > 0)
            ((ComboBox)window.FindName("BoxPicker")).SelectedIndex = box;
        if (boxSection)
            ((ToggleButton)window.FindName("BoxSectionPill")).IsChecked = true;
        return LibraryScreens.Take(window, 780 - TitleBar);
    }

    /// <param name="box">What the picker edits: 1 the box, 2 the frame, 3 the circle, 4 the line.</param>
    private static FrameworkElement Element(int box)
    {
        var window = new SongDesignerWindow(DesignerSamples.SongWithElements(), DesignerSamples.SongTheme(), selectIndex: 1,
            SlideCanvas.Design, _ => { }) { PictureInUse = _ => true };
        ((ComboBox)window.FindName("BoxPicker")).SelectedIndex = box;
        ((ToggleButton)window.FindName("ElementSectionPill")).IsChecked = true;
        return LibraryScreens.Take(window, 780 - TitleBar);
    }

    private static FrameworkElement Stage()
    {
        var viewModel = new StageDesignerViewModel(
            DesignerSamples.StageLayouts(), "Cantantes", (_, _, _) => null, Sample.Of<IColorPicker>(), Fonts());
        return LibraryScreens.Take(new StageDesignerWindow(viewModel), 820 - TitleBar);
    }

    private static FrameworkElement Plates() =>
        LibraryScreens.Take(
            new NamePlateDesignerWindow(DesignerSamples.PlateDesigner(Fonts()), SlideCanvas.Design), 780 - TitleBar);
}
