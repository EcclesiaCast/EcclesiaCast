using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The plate coming and going with its movement, run for real on a headless
/// window: the same distances, times and curves as SlideView.NamePlate.cs of
/// WPF. The other plate tests draw it without movement, which is why a move
/// that never ran went unnoticed up to the prueba.4 package.
/// </summary>
public sealed class SlideViewNamePlateMotionTests
{
    private static readonly Easing In = new CubicEaseOut();

    private static NamePlateStyle Style(NamePlateAnimation enter, NamePlateExit exit,
        NamePlateAlign align = NamePlateAlign.Left) =>
        NamePlateStyle.Classic with { Enter = enter, Exit = exit, Align = align, EnterMs = 600, ExitMs = 400 };

    private static NamePlate Plate(NamePlateStyle style, string name = "Juan Pérez") =>
        new(name, "Pastor") { Style = style };

    private static SlideView View(out SlideDrawing drawing)
    {
        var view = new SlideView { AnimateTransitions = true };
        drawing = new SlideDrawing(view);
        return view;
    }

    private static Grid Layer(SlideView view) =>
        view.GetVisualDescendants().OfType<Grid>().Single(c => c.Name == "NamePlateLayer");

    private static TranslateTransform Shift(SlideView view) =>
        ((TransformGroup)Layer(view).RenderTransform!).Children.OfType<TranslateTransform>().Single();

    private static void At(TranslateTransform shift, double x, double y)
    {
        Assert.Equal(x, shift.X, 6);
        Assert.Equal(y, shift.Y, 6);
    }

    [AvaloniaTheory]
    [InlineData(NamePlateAnimation.Slide, NamePlateAlign.Left, -120, 0)]
    [InlineData(NamePlateAnimation.Slide, NamePlateAlign.Right, 120, 0)]
    [InlineData(NamePlateAnimation.Rise, NamePlateAlign.Left, 0, 90)]
    public void The_plate_comes_in_moving(NamePlateAnimation enter, NamePlateAlign align, double x, double y)
    {
        using var clock = new ManualTweenClock();
        var view = View(out var drawing);
        using var _ = drawing;

        view.NamePlate = Plate(Style(enter, NamePlateExit.Fade, align));
        var shift = Shift(view);
        At(shift, x, y);

        clock.Advance(300);
        var left = 1 - In.Ease(0.5);
        At(shift, x * left, y * left);

        clock.Advance(300);
        At(shift, 0, 0);
    }

    [AvaloniaTheory]
    [InlineData(NamePlateExit.Slide, NamePlateAlign.Left, -120, 0)]
    [InlineData(NamePlateExit.Slide, NamePlateAlign.Right, 120, 0)]
    [InlineData(NamePlateExit.Drop, NamePlateAlign.Left, 0, 90)]
    public void The_plate_goes_out_moving(NamePlateExit exit, NamePlateAlign align, double x, double y)
    {
        using var clock = new ManualTweenClock();
        var view = View(out var drawing);
        using var _ = drawing;
        view.NamePlate = Plate(Style(NamePlateAnimation.Fade, exit, align));
        clock.Advance(600);

        view.NamePlate = null;
        var shift = Shift(view);
        At(shift, 0, 0);

        clock.Advance(200);
        var gone = Fades.EaseIn.Ease(0.5);
        At(shift, x * gone, y * gone);
    }

    [AvaloniaFact]
    public void A_way_out_halfway_through_the_way_in_leaves_the_other_move_running()
    {
        using var clock = new ManualTweenClock();
        var view = View(out var drawing);
        using var _ = drawing;
        view.NamePlate = Plate(Style(NamePlateAnimation.Rise, NamePlateExit.Slide));
        clock.Advance(300);

        view.NamePlate = null;
        clock.Advance(200);

        At(Shift(view), -120 * Fades.EaseIn.Ease(0.5), 90 * (1 - In.Ease(500d / 600)));
    }

    [AvaloniaFact]
    public void Another_plate_halfway_through_the_way_in_takes_its_place_without_starting_over()
    {
        using var clock = new ManualTweenClock();
        var view = View(out var drawing);
        using var _ = drawing;
        var style = Style(NamePlateAnimation.Slide, NamePlateExit.Slide);
        view.NamePlate = Plate(style);
        clock.Advance(300);

        view.NamePlate = Plate(style, "Ana Ruiz");

        At(Shift(view), -120 * (1 - In.Ease(0.5)), 0);
        clock.Advance(300);
        At(Shift(view), 0, 0);
    }

    [AvaloniaFact]
    public async Task Another_plate_halfway_through_the_way_out_comes_in_and_stays()
    {
        using var clock = new ManualTweenClock();
        var view = View(out var drawing);
        using var _ = drawing;
        var style = Style(NamePlateAnimation.Slide, NamePlateExit.Drop);
        view.NamePlate = Plate(style);
        clock.Advance(600);
        view.NamePlate = null;
        clock.Advance(200);

        view.NamePlate = Plate(style, "Ana Ruiz");
        At(Shift(view), -120, 0);
        clock.Advance(600);
        await Run(drawing, TimeSpan.FromMilliseconds(900)); // the fade reads the real time

        At(Shift(view), 0, 0);
        Assert.True(Layer(view).IsVisible);
        Assert.Equal(1, Layer(view).Opacity);
    }

    [AvaloniaFact]
    public async Task The_whole_way_out_ends_with_the_plate_gone_and_in_its_place()
    {
        var view = View(out var drawing);
        using var _ = drawing;
        view.NamePlate = Plate(Style(NamePlateAnimation.Wipe, NamePlateExit.Slide) with { EnterMs = 60, ExitMs = 60 });
        await Run(drawing, TimeSpan.FromMilliseconds(200));

        view.NamePlate = null;
        await Run(drawing, TimeSpan.FromMilliseconds(300));

        Assert.False(Layer(view).IsVisible);
        At(Shift(view), 0, 0);
    }

    [AvaloniaFact]
    public async Task An_animation_that_fails_ends_where_it_was_going_and_is_logged()
    {
        var log = new Collected();
        var before = Log.Logger;
        Log.Logger = new LoggerConfiguration().WriteTo.Sink(log).CreateLogger();
        try
        {
            // What the plate used to do: Avalonia cannot animate a transform on its own.
            var shift = new TranslateTransform();

            await Fades.Animate(shift, TranslateTransform.XProperty, 0, 90, TimeSpan.FromMilliseconds(100));

            Assert.Equal(90, shift.X);
            Assert.Contains(log.Events, e => e.Level == LogEventLevel.Error && e.Exception is InvalidCastException);
        }
        finally
        {
            Log.Logger = before;
        }
    }

    /// <summary>Lets the real time pass, drawing frames (Avalonia's own animations read it).</summary>
    private static async Task Run(SlideDrawing drawing, TimeSpan time)
    {
        var until = System.Diagnostics.Stopwatch.StartNew();
        while (until.Elapsed < time)
        {
            drawing.Settle();
            await Task.Delay(15);
        }

        drawing.Settle();
    }

    private sealed class Collected : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent)
        {
            lock (Events)
                Events.Add(logEvent);
        }
    }
}
