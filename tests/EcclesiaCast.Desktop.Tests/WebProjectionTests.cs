using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The page of the web panel in the output and the operator's views, over a browser of pretend.</summary>
[Collection("Programa")]
public sealed class WebProjectionTests : IDisposable
{
    private const uint Red = 0xFFFF0000;
    private const uint Blue = 0xFF0000FF;

    private readonly FakeWebBrowser _browser = new(1920, 1080);

    public WebProjectionTests()
    {
        WebLiveFeed.Attach(_browser);
    }

    public void Dispose()
    {
        WebLiveFeed.Detach();
        WebLiveFeed.ShowPointer = true;
        PerformanceMode.Set(false);
    }

    private static MediaItem Page => new()
    {
        Id = -900,
        Name = "Página",
        Path = "https://ecclesiacast.org/",
        Type = MediaType.Web,
        Scaling = MediaScaling.Fit,
        Behavior = MediaBehavior.Foreground,
        EndBehavior = VideoEndBehavior.Stop,
    };

    private void Draw(uint colour, SlideDrawing drawing)
    {
        _browser.Draw(colour);
        drawing.Settle();
    }

    /// <summary>The colour in a point of the picture, 0xRRGGBB.</summary>
    private static int Pixel(SlideDrawing drawing, int x, int y)
    {
        var pixels = Frames.Pixels(drawing.Capture());
        var i = (y * SlideDrawing.Width + x) * 4;
        return (pixels[i + 2] << 16) | (pixels[i + 1] << 8) | pixels[i];
    }

    [AvaloniaFact]
    public void The_page_fills_the_output_and_goes_on_moving()
    {
        var view = new ProjectedView { IsLiveOutput = true };
        using var drawing = new SlideDrawing(view);
        var before = Pixel(drawing, 960, 540);
        view.BackgroundMedia = Page;
        Draw(Red, drawing);

        Assert.Equal(0xFF0000, Pixel(drawing, 960, 540));
        Assert.Equal(0xFF0000, Pixel(drawing, 3, 3));

        Draw(Blue, drawing);
        Assert.Equal(0x0000FF, Pixel(drawing, 960, 540));

        // Taken off, what there is without a background comes back.
        view.BackgroundMedia = null;
        drawing.Settle();
        Assert.Equal(before, Pixel(drawing, 960, 540));
    }

    [AvaloniaFact]
    public void A_page_that_starts_after_the_view_appears_by_itself()
    {
        var view = new ProjectedView();
        using var drawing = new SlideDrawing(view);
        view.BackgroundMedia = Page;
        drawing.Settle();
        Assert.Equal(0, Pixel(drawing, 960, 540));

        Draw(Red, drawing);

        Assert.Equal(0xFF0000, Pixel(drawing, 960, 540));
    }

    [AvaloniaFact]
    public void A_screen_of_another_shape_shows_the_whole_page_with_black_beside_it()
    {
        var view = new ProjectedView { IsLiveOutput = true, Width = 1152, Height = 768 };
        using var drawing = new SlideDrawing(view);
        view.BackgroundMedia = Page;
        Draw(Red, drawing);

        // 1152 wide leaves 648 of the 768 tall: 60 black above and below.
        var top = (1080 - 768) / 2;
        Assert.Equal(0, Pixel(drawing, 960, top + 30));
        Assert.Equal(0xFF0000, Pixel(drawing, 960, top + 90));
        Assert.Equal(0, Pixel(drawing, 960, top + 738));
    }

    [AvaloniaFact]
    public void The_logo_and_black_cover_the_page()
    {
        var view = new ProjectedView { IsLiveOutput = true };
        using var drawing = new SlideDrawing(view);
        view.BackgroundMedia = Page;
        Draw(Red, drawing);

        view.State = OutputState.Black;
        drawing.Settle();
        Assert.Equal(0, Pixel(drawing, 960, 540));

        view.State = OutputState.Content;
        drawing.Settle();
        Draw(Blue, drawing);
        Assert.Equal(0x0000FF, Pixel(drawing, 960, 540));
    }

    [AvaloniaFact]
    public void The_arrow_shows_where_the_mouse_is_unless_the_box_is_off()
    {
        var view = new ProjectedView { IsLiveOutput = true };
        using var drawing = new SlideDrawing(view);
        view.BackgroundMedia = Page;
        Draw(Red, drawing);
        Assert.False(view.WebPointerLayer.IsVisible);

        WebLiveFeed.SetPointer(new Point(0.25, 0.5));
        drawing.Settle();
        Assert.True(view.WebPointerLayer.IsVisible);
        Assert.Equal(480, Canvas.GetLeft(view.WebPointer), 1);
        Assert.Equal(540, Canvas.GetTop(view.WebPointer), 1);
        Assert.Equal(0xFFFFFF, Pixel(drawing, 486, 560));

        WebLiveFeed.ShowPointer = false;
        drawing.Settle();
        Assert.False(view.WebPointerLayer.IsVisible);
    }

    [AvaloniaFact]
    public void On_a_slow_computer_only_the_output_moves()
    {
        PerformanceMode.Set(true);
        var output = new ProjectedView { IsLiveOutput = true };
        var small = new ProjectedView();
        using var outputDrawing = new SlideDrawing(output);
        using var smallDrawing = new SlideDrawing(small);
        output.BackgroundMedia = Page;
        small.BackgroundMedia = Page;
        Draw(Red, outputDrawing);
        smallDrawing.Settle();
        Assert.Equal(0xFF0000, Pixel(smallDrawing, 960, 540));

        Draw(Blue, outputDrawing);
        smallDrawing.Settle();
        Assert.Equal(0x0000FF, Pixel(outputDrawing, 960, 540));
        Assert.Equal(0xFF0000, Pixel(smallDrawing, 960, 540));

        // Every two seconds the still copy is taken again.
        var before = (WriteableBitmap)small.LiveVideo.Source!;
        small.RenewWebSnapshot();
        smallDrawing.Settle();
        Assert.Equal(0x0000FF, Pixel(smallDrawing, 960, 540));
        // And the one before does not wait for the collector.
        Assert.ThrowsAny<Exception>(() => before.Lock());
    }

    [AvaloniaFact]
    public void A_view_that_is_gone_lets_go_of_the_page()
    {
        var view = new ProjectedView();
        using (var drawing = new SlideDrawing(view))
        {
            view.BackgroundMedia = Page;
            Draw(Red, drawing);
        }

        WebLiveFeed.SetPointer(new Point(0.5, 0.5));

        Assert.False(view.WebPointerLayer.IsVisible);
    }

    [AvaloniaFact]
    public void Small_views_get_the_half_size_picture()
    {
        _browser.Draw(Red);
        ScreenBenchTests.Settle();

        Assert.Equal(960, WebLiveFeed.SourceFor(400)!.Size.Width);
        Assert.Equal(960, WebLiveFeed.SourceFor(960)!.Size.Width);
        Assert.Equal(1920, WebLiveFeed.SourceFor(961)!.Size.Width);
        Assert.Equal(1920, WebLiveFeed.Source!.Size.Width);
    }
}
