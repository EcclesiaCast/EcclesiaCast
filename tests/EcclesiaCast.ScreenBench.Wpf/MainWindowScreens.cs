using System.Windows;
using System.Windows.Controls;
using EcclesiaCast.App;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.ScreenBench.Wpf;

/// <summary>
/// The operator's main window (batch 19) over the sample program
/// (MainWindowSamples): the whole window, the top bar and the right panel
/// (LIVE and PREVIEW merged and split, with a video on the output so its
/// controls show). Nothing here runs the dispatcher (see Program.Main): the
/// window starts its clocks, the welcome tour and the saved layout on Loaded
/// and ContentRendered, and a window that is never shown gets neither. The
/// layout saved in the sample (LIVE and PREVIEW split) is put on as
/// App.xaml.cs does, with AttachLayoutPersistence.
/// </summary>
internal static class MainWindowScreens
{
    /// <summary>What the system's title bar takes from the window.</summary>
    private const double TitleBar = 39;

    // The samples live as long as the bench: the pictures are drawn after Make returns.
    private static readonly List<MainWindowSamples> Samples = [];

    public static IEnumerable<(string Name, Func<FrameworkElement> Make, double Width)> All()
    {
        yield return ("principal", Whole, 1280);
        // At the window's first size (1280) the end of the bar is cut: drawn wider to show it all.
        yield return ("principal-barra", TopBar, 1440);
        yield return ("principal-salida-juntos", () => Output(split: false), 320);
        yield return ("principal-salida-separados", () => Output(split: true), 320);
    }

    /// <summary>After drawing: the temporary libraries of the samples go away.</summary>
    public static void CleanUp()
    {
        foreach (var sample in Samples)
            sample.Dispose();
        Samples.Clear();
    }

    private static MainWindow Window(bool split = false, bool video = false)
    {
        var sample = new MainWindowSamples();
        Samples.Add(sample);
        var vm = sample.Build(split);
        if (video)
            MainWindowSamples.PlayVideo(vm);

        var window = new MainWindow { DataContext = vm };
        window.AttachLayoutPersistence(sample.WindowSettings, _ => { });
        return window;
    }

    private static FrameworkElement Whole() => DialogScreens.Take(Window(), 800 - TitleBar);

    /// <summary>The bar under the menu: the second row of the window.</summary>
    private static FrameworkElement TopBar()
    {
        var window = Window();
        var content = (Grid)window.FindName("WindowContent");
        var bar = content.Children.OfType<Border>().Single(b => Grid.GetRow(b) == 1);
        return Detach(window, bar);
    }

    /// <summary>LIVE and PREVIEW, without the text tools under them (batch 21 on the Mac).</summary>
    private static FrameworkElement Output(bool split)
    {
        var window = Window(split, video: true);
        var panel = (Grid)window.FindName("RightPanel");
        panel.Children.Remove((UIElement)window.FindName("ToolsPanel"));
        panel.RowDefinitions[4].MinHeight = 0;
        panel.RowDefinitions[4].Height = GridLength.Auto;
        return Detach(window, panel);
    }

    /// <summary>A part of the window, drawn on its own with the window's data.</summary>
    private static FrameworkElement Detach(MainWindow window, FrameworkElement part)
    {
        ((Panel)part.Parent).Children.Remove(part);
        part.DataContext = window.DataContext;
        Grid.SetRow(part, 0);
        Grid.SetColumn(part, 0);
        Grid.SetRowSpan(part, 1);
        return part;
    }
}
