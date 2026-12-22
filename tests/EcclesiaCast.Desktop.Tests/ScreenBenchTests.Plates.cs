using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

public sealed partial class ScreenBenchTests
{
    /// <summary>The width of the sample of the plates: three screens with 2 around each (as in WPF).</summary>
    private const double PlateScreensWidth = PlateSamples.Columns * (PlateSamples.CellWidth + 4);

    /// <summary>
    /// Batch 28m: the eight ready designs of the name plates, then the photo
    /// card with its label and the «Redes con QR» one with its link, over a lyric
    /// at a fifth of the screen (as the WPF bench, PlateSamples).
    /// </summary>
    [AvaloniaFact]
    public void The_name_plates_are_drawn_on_the_screen_in_each_design()
    {
        var panel = new WrapPanel { Width = PlateScreensWidth, Background = Brushes.Black };
        foreach (var (_, plate) in PlateSamples.Screens())
        {
            // The slide view of the output window, with a lyric and the plate on it.
            var view = new SlideView
            {
                Width = PlateSamples.CellWidth,
                Height = PlateSamples.CellHeight,
                AnimateTransitions = false,
                Slide = new SlideContent(PlateSamples.Lyric),
                NamePlate = plate,
            };
            panel.Children.Add(new Border
            {
                Margin = new Avalonia.Thickness(2),
                Width = PlateSamples.CellWidth,
                Height = PlateSamples.CellHeight,
                Background = Brushes.Black,
                Child = view,
            });
        }

        Assert.Equal(PlateScreensWidth, Draw(panel, "salida-placas-disenos", PlateScreensWidth).Width);
    }
}
