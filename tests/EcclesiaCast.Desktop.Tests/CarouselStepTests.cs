using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Timing;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Rendering;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using MediaType = EcclesiaCast.Core.Media.MediaType;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The steps of a carrusel on the output window (batch 28j, WPF's
/// OutputWindow.Carousel.cs): a copy of the screen as it was leaves over the
/// new media, fading, sliding or zooming, drawn at its start, middle and end
/// with a clock of the test's own. Pictures in artifacts/render/avalonia-tanda-28j.
/// </summary>
public sealed class CarouselStepTests
{
    private static readonly DisplayInfo Projector = new("Proyector", 0, 0, 1920, 1080, IsPrimary: false);

    private const double Length = 800;

    /// <summary>The colours of the two pictures (blue, green, red).</summary>
    private static readonly (int B, int G, int R) Grey = (128, 128, 128);

    private static readonly (int B, int G, int R) Orange = (0x20, 0x80, 0xE0);

    [AvaloniaTheory]
    [InlineData(MediaTransition.Fade)]
    [InlineData(MediaTransition.Slide)]
    [InlineData(MediaTransition.Zoom)]
    public void A_step_leaves_the_old_screen_over_the_new_media_and_ends_on_it(MediaTransition kind)
    {
        using var world = new World();
        using var clock = new ManualTweenClock();
        world.Show(Picture("gris", Grey));

        world.Step(kind, Picture("naranja", Orange));
        var name = $"carrusel-{kind}".ToLowerInvariant();
        var folder = RenderCases.OutputFolder("avalonia-tanda-28j");

        // The new picture is underneath, and the copy of the old screen on top.
        Assert.True(world.Output.IsCarouselStepping);
        Assert.True(world.Output.CarouselCopy.IsVisible);
        AssertColour(world.Capture(folder, name + "-0"), 960, 540, Grey);

        // Halfway: what the shared numbers say.
        clock.Advance(Length / 2);
        var middle = world.Capture(folder, name + "-50");
        var (copy, layersX) = CarouselSteps.At(kind, 0.5, 1920);
        Assert.Equal(copy.Opacity, world.Output.CarouselCopy.Opacity, 2);
        if (kind == MediaTransition.Slide)
        {
            // The old one has gone halfway out to the left; the new one came in from the right.
            Assert.Equal(960, layersX, 1);
            AssertColour(middle, 480, 540, Grey);
            AssertColour(middle, 1440, 540, Orange);
        }
        else
        {
            AssertColour(middle, 960, 540, Mix(Grey, Orange, copy.Opacity));
        }

        // At the end only the new picture, and the layers back in their place.
        clock.Advance(Length / 2);
        var end = world.Capture(folder, name + "-100");
        Assert.False(world.Output.IsCarouselStepping);
        Assert.False(world.Output.CarouselCopy.IsVisible);
        Assert.Null(world.Output.CarouselCopy.Source);
        Assert.Null(world.Output.Projected.RenderTransform);
        AssertColour(end, 480, 540, Orange);
        AssertColour(end, 1440, 540, Orange);
        Assert.True(world.Output.Projected.AnimateTransitions, "Después del paso la salida no recuperó sus fundidos.");
    }

    [AvaloniaFact]
    public void A_cut_and_the_low_performance_mode_take_no_copy()
    {
        using var world = new World();
        using var clock = new ManualTweenClock();
        world.Show(Picture("gris", Grey));

        world.Step(MediaTransition.None, Picture("naranja", Orange));
        Assert.False(world.Output.CarouselCopy.IsVisible);

        PerformanceMode.Set(true);
        try
        {
            world.Step(MediaTransition.Fade, Picture("gris", Grey));
            Assert.False(world.Output.CarouselCopy.IsVisible);
            // In «bajo rendimiento» the words cut on the projector too, as in WPF.
            Assert.False(world.Output.Projected.AnimateTransitions);
        }
        finally
        {
            PerformanceMode.Set(false);
        }

        Assert.True(world.Output.Projected.AnimateTransitions);
    }

    [AvaloniaFact]
    public void Another_media_chosen_in_the_middle_takes_the_copy_off_at_once()
    {
        using var world = new World();
        using var clock = new ManualTweenClock();
        world.Show(Picture("gris", Grey));
        world.Step(MediaTransition.Fade, Picture("naranja", Orange));
        clock.Advance(Length / 4);
        Assert.True(world.Output.CarouselCopy.IsVisible);

        // The operator puts another picture by hand: no step, the copy goes.
        world.Presentation.SetBackground(new MediaItem { Id = 77, Type = MediaType.Image, Path = Picture("gris", Grey) });
        Dispatcher.UIThread.RunJobs();

        Assert.False(world.Output.IsCarouselStepping);
        Assert.False(world.Output.CarouselCopy.IsVisible);
        Assert.Null(world.Output.Projected.RenderTransform);
    }

    // ── Ayudantes ────────────────────────────────────────────────

    /// <summary>The output window on a projector of 1920×1080, with its media fade off so pictures come in at once.</summary>
    private sealed class World : IDisposable
    {
        private readonly OutputTransitions _transitionsBefore = TransitionSettings.Current;
        private int _nextId = 100;

        public World()
        {
            TransitionSettings.Set(TransitionSettings.Current with { MediaSeconds = 0 }, new ScreenSamples.DesignSamples.Settings());
            Projection = new ProjectionViewModel(Presentation, new MeetingClocks());
            Output = new OutputWindow(Projection, new MediaBrightnessTests.NoNative(), new MediaBrightnessTests.NoOperatorScreen());
            Output.ShowOn(Projector);
            Settle();
        }

        public PresentationService Presentation { get; } = new();

        public ProjectionViewModel Projection { get; }

        public OutputWindow Output { get; }

        /// <summary>A picture on the screen, as it is when the step starts.</summary>
        public void Show(string path)
        {
            Presentation.SetBackground(Media(path));
            WaitForPicture(path);
        }

        /// <summary>A step of a carrusel, as MainViewModel.Media does it.</summary>
        public void Step(MediaTransition kind, string path)
        {
            Projection.PrepareMediaTransition(kind, TimeSpan.FromMilliseconds(Length));
            try
            {
                Presentation.SetBackground(Media(path));
            }
            finally
            {
                Projection.PrepareMediaTransition(MediaTransition.None, TimeSpan.Zero);
            }

            WaitForPicture(path);
        }

        public byte[] Capture(string folder, string name)
        {
            Settle();
            var frame = Output.CaptureRenderedFrame() ?? throw new InvalidOperationException("No frame was drawn.");
            frame.Save(Path.Combine(folder, name + ".png"), PngBitmapEncoderOptions.Default);
            return Frames.Pixels(frame);
        }

        private MediaItem Media(string path) => new() { Id = _nextId++, Type = MediaType.Image, Path = path };

        /// <summary>Pictures are read on another thread: waits for this one (not for any clock of the movements).</summary>
        private void WaitForPicture(string path)
        {
            var limit = System.Diagnostics.Stopwatch.StartNew();
            while (limit.Elapsed < TimeSpan.FromSeconds(10)
                   && !(Output.Projected.BackgroundImage.IsVisible
                        && Output.Projected.ShownImagePath == path))
            {
                Settle();
                Thread.Sleep(5);
            }

            Settle();
        }

        private static void Settle()
        {
            for (var i = 0; i < 3; i++)
            {
                Dispatcher.UIThread.RunJobs();
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }
        }

        public void Dispose()
        {
            Output.Close();
            TransitionSettings.Set(_transitionsBefore, new ScreenSamples.DesignSamples.Settings());
        }
    }

    private static string Picture(string name, (int B, int G, int R) colour)
    {
        var path = Path.Combine(Path.GetTempPath(), $"ecclesiacast-prueba-{name}-160x90.png");
        if (File.Exists(path))
            return path;

        using var bitmap = new WriteableBitmap(new PixelSize(160, 90), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using (var pixels = bitmap.Lock())
        {
            unsafe
            {
                var value = 0xFF000000u | (uint)colour.R << 16 | (uint)colour.G << 8 | (uint)colour.B;
                for (var y = 0; y < 90; y++)
                {
                    var row = (uint*)((byte*)pixels.Address + (long)y * pixels.RowBytes);
                    for (var x = 0; x < 160; x++)
                        row[x] = value;
                }
            }
        }

        bitmap.Save(path, PngBitmapEncoderOptions.Default);
        return path;
    }

    private static (int B, int G, int R) Mix((int B, int G, int R) top, (int B, int G, int R) under, double opacity) =>
        ((int)Math.Round(top.B * opacity + under.B * (1 - opacity)),
         (int)Math.Round(top.G * opacity + under.G * (1 - opacity)),
         (int)Math.Round(top.R * opacity + under.R * (1 - opacity)));

    private static void AssertColour(byte[] frame, int x, int y, (int B, int G, int R) expected)
    {
        var at = (y * 1920 + x) * 4;
        var (b, g, r) = (frame[at], frame[at + 1], frame[at + 2]);
        Assert.True(Math.Abs(b - expected.B) <= 4 && Math.Abs(g - expected.G) <= 4 && Math.Abs(r - expected.R) <= 4,
            $"En ({x}, {y}) se ve ({r}, {g}, {b}) y tendría que verse ({expected.R}, {expected.G}, {expected.B}).");
    }
}
