using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

public sealed partial class ScreenBenchTests
{
    /// <summary>The width of the sample of the countdown: four screens with 2 around each (as in WPF).</summary>
    private const double CountdownScreensWidth = CountdownSamples.Columns * (CountdownSamples.CellWidth + 4);

    /// <summary>
    /// Batch 28l: the countdown of the main screen in each ready style, at a sixth of the
    /// screen, with the time frozen (as the WPF bench, CountdownSamples).
    /// </summary>
    [AvaloniaFact]
    public void The_countdown_is_drawn_on_the_screen_in_each_style()
    {
        var panel = new WrapPanel { Width = CountdownScreensWidth, Background = Brushes.Black };
        var views = new List<SlideView>();
        foreach (var (_, countdown) in CountdownSamples.Screens())
        {
            // The slide view of the output window, with nothing else on it.
            var view = new SlideView
            {
                Width = CountdownSamples.CellWidth,
                Height = CountdownSamples.CellHeight,
                Countdown = countdown,
            };
            views.Add(view);
            panel.Children.Add(new Border
            {
                Margin = new Avalonia.Thickness(2),
                Width = CountdownSamples.CellWidth,
                Height = CountdownSamples.CellHeight,
                Background = Brushes.Black,
                Child = view,
            });
        }

        try
        {
            var size = Draw(panel, "salida-cuenta-regresiva-estilos", CountdownScreensWidth);
            Assert.Equal(CountdownScreensWidth, size.Width);
        }
        finally
        {
            // The clocks of the views tick while they are up: they stop with the sample.
            foreach (var view in views)
                view.Countdown = null;
        }
    }
}
