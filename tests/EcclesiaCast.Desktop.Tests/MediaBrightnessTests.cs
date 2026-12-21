using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Timing;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using MediaType = EcclesiaCast.Core.Media.MediaType;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// «Brillo» of a media tab (batch 28j): the black or white veil of WPF's
/// <c>BrightnessVeil</c>, over the media and under the words, on the output and
/// in every view that copies it.
/// </summary>
public sealed class MediaBrightnessTests
{
    /// <summary>
    /// A grey picture (128) under the veil: black at <c>o</c> gives
    /// 128·(1−o), white gives 128 + 127·o, where o = |brightness| / 100 × 0.9,
    /// the opacity of WPF (MediaTabRule.VeilOpacity).
    /// </summary>
    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(-50)]
    [InlineData(-100)]
    [InlineData(40)]
    [InlineData(100)]
    public void The_veil_darkens_or_lightens_the_picture_as_in_windows(int brightness)
    {
        var view = new ProjectedView();
        using var drawing = new SlideDrawing(view);
        view.BackgroundMedia = new MediaItem { Id = 9, Type = MediaType.Image, Path = GreyPicture() };
        WaitFor(() => view.BackgroundImage.IsVisible, drawing);
        view.BackgroundBrightness = brightness;

        var (b, g, r) = Pixel(drawing.Capture(), 960, 540);

        var opacity = MediaTabRule.VeilOpacity(brightness);
        var expected = brightness < 0 ? 128 * (1 - opacity) : 128 + 127 * opacity;
        Assert.InRange(r, expected - 3, expected + 3);
        Assert.InRange(g, expected - 3, expected + 3);
        Assert.InRange(b, expected - 3, expected + 3);
        Assert.Equal(brightness != 0, view.MediaVeil.IsVisible);
    }

    [AvaloniaFact]
    public void The_veil_goes_over_the_media_and_under_the_words()
    {
        var view = new ProjectedView();
        var layers = (Panel)view.MediaVeil.Parent!;

        Assert.True(layers.Children.IndexOf(view.MediaVeil) > layers.Children.IndexOf(view.LiveVideo));
        Assert.True(layers.Children.IndexOf(view.MediaVeil) > layers.Children.IndexOf(view.BackgroundImage));
        Assert.True(layers.Children.IndexOf(view.MediaVeil) < layers.Children.IndexOf(view.SlideView));

        // On the output the players go under everything, so it covers the video too.
        view.IsLiveOutput = true;
        Assert.True(layers.Children.IndexOf(view.MediaVeil) > layers.Children.IndexOf(view.Video!));
    }

    [AvaloniaFact]
    public void The_output_follows_the_brightness_of_the_projection()
    {
        var projection = new ProjectionViewModel(new PresentationService(), new MeetingClocks());
        var output = new OutputWindow(projection, new NoNative(), new NoOperatorScreen());
        try
        {
            projection.BackgroundBrightness = -30;
            Assert.Equal(-30, output.Projected.BackgroundBrightness);

            projection.BackgroundBrightness = 0;
            Assert.Equal(0, output.Projected.BackgroundBrightness);
        }
        finally
        {
            output.Close();
        }
    }

    // ── Ayudantes ────────────────────────────────────────────────

    /// <summary>
    /// A picture is read on another thread: waits for it (it is not a matter of
    /// the clock of the animations, which nothing here uses).
    /// </summary>
    internal static void WaitFor(Func<bool> condition, SlideDrawing drawing)
    {
        var limit = System.Diagnostics.Stopwatch.StartNew();
        while (!condition() && limit.Elapsed < TimeSpan.FromSeconds(10))
        {
            drawing.Settle();
            Thread.Sleep(5);
        }

        Assert.True(condition(), "No llegó a tiempo.");
        drawing.Settle();
    }

    internal static string GreyPicture()
    {
        var path = Path.Combine(Path.GetTempPath(), "ecclesiacast-prueba-gris-160x90.png");
        if (File.Exists(path))
            return path;

        using var bitmap = new WriteableBitmap(new PixelSize(160, 90), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using (var pixels = bitmap.Lock())
        {
            unsafe
            {
                for (var y = 0; y < 90; y++)
                {
                    var row = (uint*)((byte*)pixels.Address + (long)y * pixels.RowBytes);
                    for (var x = 0; x < 160; x++)
                        row[x] = 0xFF808080;
                }
            }
        }

        bitmap.Save(path, PngBitmapEncoderOptions.Default);
        return path;
    }

    /// <summary>Blue, green and red of one pixel of a capture.</summary>
    internal static (int B, int G, int R) Pixel(WriteableBitmap frame, int x, int y)
    {
        using (frame)
        using (var pixels = frame.Lock())
        {
            unsafe
            {
                var at = (byte*)pixels.Address + (long)y * pixels.RowBytes + x * 4;
                return pixels.Format == PixelFormat.Rgba8888 ? (at[2], at[1], at[0]) : (at[0], at[1], at[2]);
            }
        }
    }

    internal sealed class NoNative : IOutputWindowNative
    {
        public void Prepare(NativeWindowHandle window)
        {
        }

        public void Place(NativeWindowHandle window, DisplayInfo display)
        {
        }
    }

    internal sealed class NoOperatorScreen : IOperatorScreen
    {
        public bool Holds(DisplayInfo display) => false;
    }
}
