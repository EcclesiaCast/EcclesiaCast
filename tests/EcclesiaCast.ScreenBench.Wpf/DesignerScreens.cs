using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using EcclesiaCast.App.Views;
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

        yield return ("disenador-escenario", Stage, 1400);

        yield return ("disenador-placas", Plates, 1180);
    }

    private static IFontCatalog Fonts() =>
        Sample.Of<IFontCatalog>(("InstalledFamilies", (IReadOnlyList<string>)["Arial", "Segoe UI"]));

    /// <param name="box">What the picker edits: 0 the words, 1 the first extra box.</param>
    private static FrameworkElement Song(int box, bool boxSection)
    {
        var viewModel = new SongDesignerViewModel(
            DesignerSamples.Song(), DesignerSamples.SongTheme(), Sample.Of<IColorPicker>(), Fonts());
        var window = new SongDesignerWindow(viewModel, selectIndex: 1);
        if (box > 0)
            ((ComboBox)window.FindName("BoxPicker")).SelectedIndex = box;
        if (boxSection)
            ((ToggleButton)window.FindName("BoxSectionPill")).IsChecked = true;
        return LibraryScreens.Take(window, 780 - TitleBar);
    }

    private static FrameworkElement Stage()
    {
        var viewModel = new StageDesignerViewModel(
            DesignerSamples.StageLayouts(), "Cantantes", (_, _, _) => null, Sample.Of<IColorPicker>(), Fonts());
        return LibraryScreens.Take(new StageDesignerWindow(viewModel), 820 - TitleBar);
    }

    private static FrameworkElement Plates() =>
        LibraryScreens.Take(new NamePlateDesignerWindow(DesignerSamples.PlateDesigner(Fonts())), 780 - TitleBar);
}
