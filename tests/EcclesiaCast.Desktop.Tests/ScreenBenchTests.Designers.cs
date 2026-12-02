using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;
using Sample = EcclesiaCast.ScreenSamples.LibrarySamples.Sample;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The designers (batch 17b), with the sample data the two benches share
/// (DesignerSamples). The names are those of DesignerScreens in the WPF bench.
/// </summary>
public sealed partial class ScreenBenchTests
{
    [AvaloniaTheory]
    [InlineData("disenador-cancion", 0, false)]
    [InlineData("disenador-cancion-cuadro", 1, false)]
    [InlineData("disenador-cancion-caja", 0, true)]
    public void The_song_designer_is_drawn(string name, int box, bool boxSection)
    {
        var (window, _) = SongDesignerSample.Make();
        if (box > 0)
            window.FindControl<ComboBox>("BoxPicker")!.SelectedIndex = box;
        if (boxSection)
            window.FindControl<RadioButton>("BoxSectionPill")!.IsChecked = true;

        Assert.Equal(1320, DrawWindow(window, name, 780 - 39).Width);
    }

    [AvaloniaFact]
    public void The_stage_designer_is_drawn() =>
        Assert.Equal(1400, DrawWindow(StageDesignerSample.Make().Window, "disenador-escenario", 820 - 39).Width);

    [AvaloniaFact]
    public void The_name_plate_designer_is_drawn() =>
        Assert.Equal(1180, DrawWindow(new NamePlateDesignerWindow(DesignerSamples.PlateDesigner(SampleFonts.Two())),
            "disenador-placas", 780 - 39).Width);
}

/// <summary>Fonts of a computer that only has two.</summary>
internal static class SampleFonts
{
    public static IFontCatalog Two() =>
        Sample.Of<IFontCatalog>(("InstalledFamilies", (IReadOnlyList<string>)["Arial", "Segoe UI"]));
}

/// <summary>The stage designer over the arrangements of a first start, as the WPF bench builds it.</summary>
internal static class StageDesignerSample
{
    public static (StageDesignerWindow Window, StageDesignerViewModel ViewModel) Make(
        IColorPicker? colorPicker = null, Func<string, string, string, string?>? ask = null)
    {
        var viewModel = new StageDesignerViewModel(
            DesignerSamples.StageLayouts(), "Cantantes", ask ?? ((_, _, _) => null),
            colorPicker ?? Sample.Of<IColorPicker>(), SampleFonts.Two());
        return (new StageDesignerWindow(viewModel), viewModel);
    }
}

/// <summary>The song designer over the sample song, opened on its chorus.</summary>
internal static class SongDesignerSample
{
    public static (SongDesignerWindow Window, SongDesignerViewModel ViewModel) Make(IColorPicker? colorPicker = null)
    {
        var viewModel = new SongDesignerViewModel(
            DesignerSamples.Song(), DesignerSamples.SongTheme(), colorPicker ?? Sample.Of<IColorPicker>(),
            SampleFonts.Two());
        return (new SongDesignerWindow(viewModel, selectIndex: 1), viewModel);
    }
}
