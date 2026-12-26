using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Core.Timing;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// «Pantalla LED» on the output and on the stage (batch 28w): the picture goes
/// only in its area, in pixels whatever the scale of the screen, black around
/// it, and the test pattern over everything. Nothing opens on the screen.
/// </summary>
public sealed class OutputAreaTests : IDisposable
{
    private static readonly DisplayInfo Led = new("Led", 0, 0, 1920, 1080, IsPrimary: false);
    private static readonly OutputArea Area = new(100, 50, 1152, 768);

    private readonly PresentationService _presentation = new();
    private readonly ProjectionViewModel _projection;

    public OutputAreaTests()
    {
        OutputAreaSettings.Load(new MemorySettings());
        _projection = new ProjectionViewModel(_presentation, new MeetingClocks());
    }

    public void Dispose()
    {
        OutputAreaSettings.ShowTestPattern(null);
        OutputAreaSettings.Load(new MemorySettings());
    }

    private OutputWindow Output() =>
        new(_projection, new MediaBrightnessTests.NoNative(), new MediaBrightnessTests.NoOperatorScreen());

    private static Control Stage(OutputWindow window) => (Control)window.Projected.Parent!;

    [AvaloniaFact]
    public void The_picture_goes_only_in_the_area_and_comes_back_whole_without_it()
    {
        OutputAreaSettings.Set(Led, Area);
        var window = Output();
        window.ShowOn(Led);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new Rect(100, 50, 1152, 768), Stage(window).Bounds);

        OutputAreaSettings.Set(Led, null);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new Rect(0, 0, 1920, 1080), Stage(window).Bounds);

        window.Close();
    }

    /// <summary>
    /// The operator's screen at 125 %, the projector at 100 %: Windows changes
    /// the window's scale once it is there and it shrinks. It must be put over
    /// the whole screen again, and not once it is hidden.
    /// </summary>
    [AvaloniaFact]
    public void A_change_of_scale_covers_the_whole_screen_again()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var window = Output();
        window.ShowOn(Led);
        Dispatcher.UIThread.RunJobs();

        window.SetRenderScaling(1.25);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, window.TimesCoveredAgain);

        window.Hide();
        window.SetRenderScaling(1);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, window.TimesCoveredAgain);
        window.Close();
    }

    [AvaloniaFact]
    public void On_a_scaled_screen_the_area_is_still_in_pixels()
    {
        var retina = new DisplayInfo("Retina", 0, 0, 2880, 1800, IsPrimary: false, Scale: 2);
        OutputAreaSettings.Set(retina, new OutputArea(200, 100, 1200, 800));
        var window = new StageWindow(_projection, new MediaBrightnessTests.NoNative());
        // Before the window is on it, with the scale the system says.
        typeof(FullScreenWindow).GetProperty(nameof(FullScreenWindow.Display))!.SetValue(window, retina);
        OutputAreaSettings.Set(retina, new OutputArea(200, 100, 1200, 800));

        Assert.Equal(new Thickness(100, 50, 0, 0), window.View.Margin);
        Assert.Equal(600, window.View.Width);
        Assert.Equal(400, window.View.Height);
        window.Close();
    }

    [AvaloniaFact]
    public void The_copy_for_the_carrusel_and_the_stream_is_of_the_area_alone()
    {
        OutputAreaSettings.Set(Led, Area);
        var window = Output();
        ((Panel)Stage(window)).Background = Brushes.Red;
        window.Projected.IsVisible = false;
        window.ShowOn(Led);
        Dispatcher.UIThread.RunJobs();

        using var copy = window.CaptureStage()!;
        Assert.Equal(new PixelSize(1152, 768), copy.PixelSize);
        using var stream = new MemoryStream();
        copy.Save(stream, PngBitmapEncoderOptions.Default);
        stream.Position = 0;
        using var read = WriteableBitmap.Decode(stream);
        Assert.Equal((0, 0, 255), SlideCanvasTests.Peek(read, 2, 2));
        Assert.Equal((0, 0, 255), SlideCanvasTests.Peek(read, 1149, 765));
        window.Close();
    }

    [AvaloniaFact]
    public void The_test_pattern_covers_the_area_of_its_screen_only()
    {
        OutputAreaSettings.Set(Led, Area);
        var output = Output();
        output.ShowOn(Led);
        var stage = new StageWindow(_projection, new MediaBrightnessTests.NoNative());
        stage.ShowOn(new DisplayInfo("Escenario", 0, 0, 1280, 720, IsPrimary: false));

        OutputAreaSettings.ShowTestPattern(Led);
        Dispatcher.UIThread.RunJobs();

        var pattern = output.TestPattern!;
        Assert.True(pattern.IsVisible);
        Assert.Equal(new Rect(100, 50, 1152, 768), pattern.Bounds);
        Assert.Equal((1152, 768), (pattern.PixelWidth, pattern.PixelHeight));
        Assert.False(stage.TestPattern!.IsVisible);

        OutputAreaSettings.ShowTestPattern(null);
        Assert.False(pattern.IsVisible);
        output.Close();
        stage.Close();
    }

    [AvaloniaFact]
    public void The_pattern_is_drawn_with_its_whole_border()
    {
        var pattern = new EcclesiaCast.Desktop.Controls.OutputTestPattern { Width = 1920, Height = 1080 };
        using var drawing = new SlideDrawing(pattern);
        using var frame = drawing.Capture();

        // Red on the four sides, up to the last pixel.
        foreach (var (x, y) in new[] { (500, 1), (500, 1078), (1, 300), (1918, 300) })
        {
            var (b, g, r) = SlideCanvasTests.Peek(frame, x, y);
            Assert.InRange(r, 0xE2 - 3, 0xE2 + 3);
            Assert.InRange(g, 0x4B - 3, 0x4B + 3);
            Assert.InRange(b, 0x4A - 3, 0x4A + 3);
        }

        if (Environment.GetEnvironmentVariable("ECCLESIACAST_RENDER_DIR") is { Length: > 0 } folder)
            drawing.Save(folder, "patron");
    }

    [AvaloniaFact]
    public void The_floating_window_has_no_area()
    {
        var window = new OutputWindow(_projection, new MediaBrightnessTests.NoNative(), new MediaBrightnessTests.NoOperatorScreen(), floating: true);
        Assert.Null(window.TestPattern);
        window.Close();
    }
}
