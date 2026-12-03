using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The operator's window of the Mac in the screens bench, with the same names
/// as tests/EcclesiaCast.ScreenBench.Wpf/MainWindowScreens.cs: the whole
/// window, the top bar and the right panel (merged and split, with a video so
/// its controls show). The parts are drawn inside the window, so they keep
/// its styles.
/// </summary>
[Collection("Programa")]
public sealed class MainWindowScreenTests
{
    /// <summary>The window of WPF is 1280 × 800 with the system's title bar (39); Avalonia's size is without it.</summary>
    private const double Height = 800 - 39;

    [AvaloniaFact]
    public void The_whole_window_is_drawn()
    {
        using var open = new MainWindowTests.OpenWindow();
        open.Window.Width = 1280;
        open.Window.Height = Height;
        ScreenBenchTests.Settle();

        var size = ScreenBenchTests.Save(open.Window.CaptureRenderedFrame()!, "principal");
        Assert.Equal(1280, size.Width);
    }

    [AvaloniaFact]
    public void The_top_bar_is_drawn()
    {
        using var open = new MainWindowTests.OpenWindow();
        // At 1280 the end of the bar is cut, as in WPF: drawn wider to show it all.
        open.Window.Width = 1440;
        ScreenBenchTests.Settle();

        var bar = open.Named<Grid>("WindowContent").Children.OfType<Border>().Single(b => Grid.GetRow(b) == 1);
        var size = ScreenBenchTests.Save(ScreenBenchTests.CaptureOf(bar), "principal-barra");
        Assert.Equal(1440, size.Width);
    }

    [AvaloniaTheory]
    [InlineData("principal-salida-juntos", false)]
    [InlineData("principal-salida-separados", true)]
    public void The_live_and_the_preview_are_drawn(string name, bool split)
    {
        using var open = new MainWindowTests.OpenWindow(split, video: true);
        open.Window.Height = Height;

        // Without the text tools under them (batch 21 on the Mac), as in WPF.
        var panel = open.Named<Grid>("RightPanel");
        panel.Children.Remove(open.Named<Control>("ToolsPanel"));
        panel.RowDefinitions[4].MinHeight = 0;
        panel.RowDefinitions[4].Height = GridLength.Auto;
        panel.VerticalAlignment = VerticalAlignment.Top;
        ScreenBenchTests.Settle();

        var size = ScreenBenchTests.Save(ScreenBenchTests.CaptureOf(panel), name);
        Assert.Equal(320, size.Width);
    }
}
