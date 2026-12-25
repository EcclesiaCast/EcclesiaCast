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

    /// <summary>Batch 28ab: the «Elemento» section for a frame, a line and the card of a box (their places in the picker).</summary>
    [AvaloniaTheory]
    [InlineData("disenador-elemento-figura", 2)]
    [InlineData("disenador-elemento-linea", 4)]
    [InlineData("disenador-elemento-tarjeta", 1)]
    public void The_song_designer_is_drawn_on_an_element(string name, int box)
    {
        var viewModel = new SongDesignerViewModel(
            DesignerSamples.SongWithElements(), DesignerSamples.SongTheme(), Sample.Of<IColorPicker>(), SampleFonts.Two());
        var window = new SongDesignerWindow(viewModel, selectIndex: 1);
        window.FindControl<ComboBox>("BoxPicker")!.SelectedIndex = box;
        window.FindControl<RadioButton>("ElementSectionPill")!.IsChecked = true;

        Assert.Equal(1320, DrawWindow(window, name, 780 - 39).Width);
    }

    /// <summary>Tanda 28n: the designer on the sample sermon, on its slide of points.</summary>
    [AvaloniaFact]
    public void The_song_designer_is_drawn_on_a_sermon()
    {
        var viewModel = new SongDesignerViewModel(
            DesignerSamples.Sermon(), DesignerSamples.SermonTheme(), Sample.Of<IColorPicker>(), SampleFonts.Two());
        Assert.Equal(1320, DrawWindow(new SongDesignerWindow(viewModel, selectIndex: 1), "disenador-sermon", 780 - 39).Width);
    }

    /// <summary>Tanda 28n-bis: the designer on the sample sermon with verses of the Bible, on its «Versículos» tab.</summary>
    [AvaloniaFact]
    public void The_song_designer_is_drawn_on_a_sermon_with_verses()
    {
        var viewModel = new SongDesignerViewModel(
            DesignerSamples.SermonWithVerses(), DesignerSamples.SermonTheme(), Sample.Of<IColorPicker>(), SampleFonts.Two(),
            DesignerSamples.BibleLook());
        var window = new SongDesignerWindow(viewModel, selectIndex: 3);
        window.FindControl<RadioButton>("VersesSectionPill")!.IsChecked = true;

        Assert.Equal(1320, DrawWindow(window, "disenador-sermon-versiculos", 780 - 39).Width);
    }

    /// <summary>The width of the sample of the formats: three screens with 2 around each (as in WPF).</summary>
    private const double SermonFormatsWidth = SermonSamples.Columns * (SermonSamples.CellWidth + 4);

    /// <summary>Tanda 28n: one slide of each sermon format, in the sample sermon's design (as the WPF bench).</summary>
    [AvaloniaFact]
    public void One_slide_of_each_sermon_format_is_drawn()
    {
        var panel = new WrapPanel { Width = SermonFormatsWidth, Background = Avalonia.Media.Brushes.Black };
        foreach (var (_, slide) in SermonSamples.Formats())
        {
            panel.Children.Add(new Border
            {
                Margin = new Avalonia.Thickness(2),
                Width = SermonSamples.CellWidth,
                Height = SermonSamples.CellHeight,
                Background = Avalonia.Media.Brushes.Black,
                Child = new EcclesiaCast.Desktop.Controls.SlideView
                {
                    Width = SermonSamples.CellWidth,
                    Height = SermonSamples.CellHeight,
                    AnimateTransitions = false,
                    Slide = slide,
                },
            });
        }

        Assert.Equal(SermonFormatsWidth, Draw(panel, "salida-sermon-formatos", SermonFormatsWidth).Width);
    }

    /// <summary>Tanda 28n: the sermon design editor over the sample sermon, on its title (as the WPF bench).</summary>
    [AvaloniaFact]
    public void The_sermon_design_editor_is_drawn()
    {
        var window = new SermonDesignWindow(
            new SermonDesignEditor(DesignerSamples.DesignRequest(), SermonDesignWindow.ColorOf),
            ["Arial", "Segoe UI"], Sample.Of<IColorPicker>());
        Assert.Equal(1260, DrawWindow(window, "diseno-sermon", 800 - 39).Width);
    }

    /// <summary>Tanda 28n: the gallery of designs over the sample sermon (as the WPF bench).</summary>
    [AvaloniaFact]
    public void The_gallery_of_looks_is_drawn() =>
        Assert.Equal(1220, DrawWindow(new LookGalleryWindow(DesignerSamples.GalleryRequest()), "galeria-disenos", 780 - 39).Width);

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
