using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Core.Displays;
using Xunit;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The operator's window opens as WPF's: see WindowStart.</summary>
public sealed class MainWindowPlaceTests
{
    private static readonly (PixelRect, double, bool)[] Wide = [(new PixelRect(0, 0, 1920, 1040), 1, true)];

    [AvaloniaFact]
    public void The_first_time_it_opens_maximized_and_on_a_small_screen_too()
    {
        using var open = new MainWindowTests.OpenWindow();

        open.Window.FitToScreen(null, Wide);
        Assert.Equal(WindowState.Maximized, open.Window.WindowState);

        // 1366×768 at 125 %: neither the size nor the smallest one stick out.
        open.Window.FitToScreen("1280;800;normal;0;0", [(new PixelRect(0, 0, 1366, 720), 1.25, true)]);
        Assert.Equal(WindowState.Maximized, open.Window.WindowState);
        Assert.True(open.Window.MinHeight <= 576);
    }

    [AvaloniaFact]
    public void Closed_maximized_the_first_time_it_keeps_the_size_to_go_back_to()
    {
        using var open = new MainWindowTests.OpenWindow();
        open.Window.FitToScreen(null, Wide);
        // As the system leaves it: as big as the screen.
        (open.Window.Width, open.Window.Height) = (1920, 1040);

        open.Window.Close();

        Assert.Equal("1280;800;max", open.Settings.ReadWindowText());
    }

    [AvaloniaFact]
    public void Left_not_maximized_it_comes_back_with_its_size_and_place_in_pixels()
    {
        using var open = new MainWindowTests.OpenWindow();

        open.Window.FitToScreen("1100;700;normal;100;50", [(new PixelRect(0, 0, 2880, 1560), 1.5, true)]);

        Assert.Equal(WindowState.Normal, open.Window.WindowState);
        Assert.Equal(1100, open.Window.Width);
        Assert.Equal(700, open.Window.Height);
        Assert.Equal(new PixelPoint(150, 75), open.Window.Position);
    }

    [AvaloniaFact]
    public void A_place_on_a_screen_that_is_gone_is_not_used()
    {
        using var open = new MainWindowTests.OpenWindow();
        var before = open.Window.Position;

        open.Window.FitToScreen("1100;700;normal;3000;100", Wide);

        Assert.Equal(before, open.Window.Position);
        Assert.Equal(1100, open.Window.Width);
    }
}
