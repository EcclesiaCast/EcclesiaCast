using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The blur of LIVE and PREVIEW is the one of the screen, made smaller with the picture.</summary>
[Collection("Programa")]
public sealed class PreviewBlurTests : IDisposable
{
    public void Dispose() => OutputCanvas.Main.SetRatio(16.0 / 9, 1920);

    private static double RadiusOf(ProjectedView view, double width)
    {
        var window = new Window { Width = width, Height = width * 2 / 3, Content = view, WindowDecorations = WindowDecorations.None };
        window.Show();
        view.BackgroundBlur = 40;
        ScreenBenchTests.Settle();
        var radius = view.BlurShown;
        window.Close();
        return radius;
    }

    [AvaloniaFact]
    public void A_small_copy_is_as_blurred_as_the_led_it_copies()
    {
        OutputCanvas.Main.SetRatio(1.5, 1152);

        Assert.Equal(24, RadiusOf(new ProjectedView { IsLiveOutput = true }, 1152), 3);
        Assert.Equal(24 * 288 / 1152.0, RadiusOf(new ProjectedView(), 288), 3);
    }

    [AvaloniaFact]
    public void It_follows_the_size_of_the_output()
    {
        OutputCanvas.Main.SetRatio(1.5, 1920);
        var view = new ProjectedView();
        var window = new Window { Width = 480, Height = 320, Content = view, WindowDecorations = WindowDecorations.None };
        window.Show();
        view.BackgroundBlur = 40;
        ScreenBenchTests.Settle();
        Assert.Equal(6, view.BlurShown, 3);

        OutputCanvas.Main.SetRatio(1.5, 960);
        Assert.Equal(12, view.BlurShown, 3);
        window.Close();
    }
}
