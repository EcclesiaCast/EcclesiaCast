using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Rendering;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The entrance, the change and the exit of the words (batch 28j), drawn at
/// their start, their middle and their end with a clock of the test's own:
/// each one follows the theme's own transition, as WPF's SlideView does, and
/// the end is exactly the still slide (the letter of §7.2 does not change).
/// The pictures go to artifacts/render/avalonia-tanda-28j.
/// </summary>
public sealed class TextTransitionDrawingTests
{
    private const double Length = 1000;

    public enum Phase
    {
        Entrance,
        Change,
        Exit,
    }

    [AvaloniaTheory]
    [InlineData(SlideTransition.Fade, Phase.Entrance)]
    [InlineData(SlideTransition.SlideLeft, Phase.Entrance)]
    [InlineData(SlideTransition.SlideUp, Phase.Entrance)]
    [InlineData(SlideTransition.Zoom, Phase.Entrance)]
    [InlineData(SlideTransition.Fade, Phase.Change)]
    [InlineData(SlideTransition.SlideLeft, Phase.Change)]
    [InlineData(SlideTransition.SlideUp, Phase.Change)]
    [InlineData(SlideTransition.Zoom, Phase.Change)]
    [InlineData(SlideTransition.Fade, Phase.Exit)]
    [InlineData(SlideTransition.SlideLeft, Phase.Exit)]
    [InlineData(SlideTransition.SlideUp, Phase.Exit)]
    [InlineData(SlideTransition.Zoom, Phase.Exit)]
    public void Each_movement_starts_where_the_screen_was_and_ends_on_the_still_slide(SlideTransition kind, Phase phase)
    {
        var (first, second) = Slides(kind, phase);
        // Before the entrance the screen has the theme and no words.
        var blank = first with { MainText = string.Empty, Caption = null, SecondaryText = null };
        var shownBefore = phase == Phase.Entrance ? blank : first;
        var before = Still(shownBefore, OutputState.Content);
        var after = phase switch
        {
            Phase.Exit => Still(first, OutputState.Clear),
            Phase.Change => Still(second!, OutputState.Content),
            _ => Still(first, OutputState.Content),
        };

        using var clock = new ManualTweenClock();
        // What was there before comes in without moving; then the movement.
        var view = new SlideView { AnimateTransitions = false };
        using var drawing = new SlideDrawing(view);
        view.Slide = shownBefore;
        drawing.Settle();
        Assert.Equal(0, Tweens.Count);
        view.AnimateTransitions = true;

        if (phase == Phase.Exit)
            view.State = OutputState.Clear;
        else
            view.Slide = phase == Phase.Entrance ? first : second;

        var name = $"letra-{phase}-{kind}".ToLowerInvariant();
        var folder = RenderCases.OutputFolder("avalonia-tanda-28j");

        // At the start the screen is what it was.
        var start = Pixels(drawing.Capture());
        Assert.True(Difference(before, start) < 0.004,
            $"Al empezar ({name}) la pantalla no es la de antes (diferencia {Difference(before, start):P2}).");
        drawing.Save(folder, name + "-0");

        // Halfway, each layer is where the shared numbers say.
        clock.Advance(Length / 2);
        drawing.Save(folder, name + "-50");
        if (phase != Phase.Exit)
            AssertPose(view.FindControl<Control>("TextLayer")!,
                TextTransitionSteps.Arrive(kind, 0.5, SlideTextFit.CanvasWidth, SlideTextFit.CanvasHeight));
        if (phase != Phase.Entrance)
            AssertPose(Copies(view).Single(),
                TextTransitionSteps.Leave(kind, 0.5, 1, SlideTextFit.CanvasWidth, SlideTextFit.CanvasHeight));

        // At the end, only the still picture.
        clock.Advance(Length / 2);
        var end = Pixels(drawing.Capture());
        drawing.Save(folder, name + "-100");
        Assert.Empty(Copies(view));
        Assert.Equal(0, Tweens.Count);
        Assert.True(Difference(after, end) < 0.0005,
            $"Al terminar ({name}) queda algo distinto de la diapositiva quieta (diferencia {Difference(after, end):P3}).");
    }

    [AvaloniaFact]
    public void Each_of_the_three_uses_its_own_transition_and_time()
    {
        var theme = SlideTheme.Fallback.Clone();
        theme.EnterTransition = SlideTransition.SlideUp;
        theme.EnterTransitionMs = 400;
        theme.Transition = SlideTransition.None;
        theme.ExitTransition = SlideTransition.Zoom;
        theme.ExitTransitionMs = 600;
        var first = new SlideContent("Cuán grande es Él", Theme: theme);
        var second = new SlideContent("Mi corazón entona la canción", Theme: theme);

        using var clock = new ManualTweenClock();
        var view = new SlideView { AnimateTransitions = false };
        using var drawing = new SlideDrawing(view);
        var words = view.FindControl<Control>("TextLayer")!;
        view.Slide = first with { MainText = string.Empty };
        drawing.Settle();
        view.AnimateTransitions = true;

        // The entrance rises from below and takes 400 ms.
        view.Slide = first;
        clock.Advance(200);
        AssertPose(words, TextTransitionSteps.Arrive(SlideTransition.SlideUp, 0.5, SlideTextFit.CanvasWidth, SlideTextFit.CanvasHeight));
        clock.Advance(200);
        AssertPose(words, LayerPose.Still);
        drawing.Settle();

        // The change cuts: nothing moves and no copy is left.
        view.Slide = second;
        Assert.Equal(0, Tweens.Count);
        Assert.Empty(Copies(view));
        AssertPose(words, LayerPose.Still);
        drawing.Settle();

        // The exit shrinks and takes 600 ms.
        view.State = OutputState.Clear;
        clock.Advance(300);
        AssertPose(Copies(view).Single(), TextTransitionSteps.Leave(SlideTransition.Zoom, 0.5, 1, SlideTextFit.CanvasWidth, SlideTextFit.CanvasHeight));
        clock.Advance(300);
        Assert.Empty(Copies(view));
    }

    [AvaloniaFact]
    public void Without_animations_nothing_moves()
    {
        var (first, second) = Slides(SlideTransition.SlideLeft, Phase.Change);
        using var clock = new ManualTweenClock();
        var view = new SlideView { AnimateTransitions = false };
        using var drawing = new SlideDrawing(view);

        view.Slide = first;
        view.Slide = second;
        view.State = OutputState.Clear;

        Assert.Equal(0, Tweens.Count);
        Assert.Empty(Copies(view));
    }

    /// <summary>
    /// Review of 28j: quick changes of slide, «Negro» and «Quitar letra» in
    /// the middle of a movement. Each one starts from where the screen is,
    /// the copies of the old words pile up only while they leave, and at the
    /// end the screen is the still slide with nothing left moving.
    /// </summary>
    [AvaloniaFact]
    public void A_movement_cut_short_by_another_ends_clean()
    {
        var (first, second) = Slides(SlideTransition.SlideLeft, Phase.Change);
        using var clock = new ManualTweenClock();
        var view = new SlideView { AnimateTransitions = false };
        using var drawing = new SlideDrawing(view);
        var words = view.FindControl<Control>("TextLayer")!;
        view.Slide = first;
        drawing.Settle();
        view.AnimateTransitions = true;

        // Three changes, each before the last one got halfway.
        view.Slide = second;
        clock.Advance(Length / 4);
        view.Slide = first;
        clock.Advance(Length / 4);
        view.Slide = second;
        drawing.Settle();
        Assert.Equal(3, Copies(view).Count);
        AssertPose(words, TextTransitionSteps.Arrive(SlideTransition.SlideLeft, 0, SlideTextFit.CanvasWidth, SlideTextFit.CanvasHeight));

        // «Negro» halfway through, then back, then «Quitar letra» halfway.
        clock.Advance(Length / 2);
        view.State = OutputState.Black;
        view.State = OutputState.Content;
        clock.Advance(Length / 2);
        view.State = OutputState.Clear;
        clock.Advance(Length / 2);

        clock.Advance(Length);
        drawing.Settle();
        Assert.Empty(Copies(view));
        Assert.Equal(0, Tweens.Count);
        Assert.False(words.IsVisible);
        AssertPose(words, LayerPose.Still);
    }

    /// <summary>
    /// Review of 28j: the window closes with the words still moving (the
    /// operator turns the output off in the middle of a fade). Nothing is
    /// left in the list of movements holding the window, and the copy of the
    /// old words goes, but only after Avalonia has taken the window apart.
    /// </summary>
    [AvaloniaFact]
    public void Closing_the_window_in_the_middle_leaves_nothing_moving()
    {
        var (first, second) = Slides(SlideTransition.Fade, Phase.Change);
        using var clock = new ManualTweenClock();
        var view = new SlideView { AnimateTransitions = false };
        var drawing = new SlideDrawing(view);
        view.Slide = first;
        drawing.Settle();
        view.AnimateTransitions = true;
        view.Slide = second;
        clock.Advance(Length / 2);
        Assert.Single(Copies(view));
        Assert.NotEqual(0, Tweens.Count);

        drawing.Dispose();
        Assert.Equal(0, Tweens.Count);

        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var canvas = view.FindControl<Panel>("RootCanvas")!;
        Assert.DoesNotContain(canvas.Children, child => child is Image { Source: RenderTargetBitmap });
        Assert.Equal(1, view.FindControl<Control>("TextLayer")!.Opacity);
    }

    // ── Ayudantes ────────────────────────────────────────────────

    /// <summary>Two slides of a theme whose three transitions are <paramref name="kind"/>, a second each.</summary>
    private static (SlideContent First, SlideContent? Second) Slides(SlideTransition kind, Phase phase)
    {
        var song = RenderCases.Load("cancion-4-renglones");
        var bible = RenderCases.Load("biblia-con-cita");
        var renderTheme = song.Themes.Single(t => t.Key == "cancion");
        var theme = renderTheme.Theme.Clone();
        theme.EnterTransition = theme.Transition = theme.ExitTransition = kind;
        theme.EnterTransitionMs = theme.TransitionMs = theme.ExitTransitionMs = Length;

        var first = song.BuildSlide(renderTheme)! with { Theme = theme };
        var second = bible.BuildSlide(renderTheme)! with { Theme = theme };
        return (first, phase == Phase.Change ? second : null);
    }

    /// <summary>The slide drawn still, as nothing moving would leave it.</summary>
    private static byte[] Still(SlideContent slide, OutputState state)
    {
        var view = new SlideView { AnimateTransitions = false };
        using var drawing = new SlideDrawing(view);
        view.Slide = slide;
        view.State = state;
        return Pixels(drawing.Capture());
    }

    /// <summary>The pictures of the old words that are still leaving.</summary>
    private static List<Image> Copies(SlideView view) =>
        view.GetVisualDescendants().OfType<Image>().Where(image => string.IsNullOrEmpty(image.Name) && image.Source is RenderTargetBitmap).ToList();

    private static void AssertPose(Control layer, LayerPose expected)
    {
        Assert.Equal(expected.Opacity, layer.Opacity, 3);
        var matrix = layer.RenderTransform?.Value ?? Matrix.Identity;
        Assert.Equal(expected.Scale, matrix.M11, 3);
        Assert.Equal(expected.Scale, matrix.M22, 3);
        Assert.Equal(expected.OffsetX, matrix.M31, 1);
        Assert.Equal(expected.OffsetY, matrix.M32, 1);
    }

    private static byte[] Pixels(WriteableBitmap frame) => Frames.Pixels(frame);

    private static double Difference(byte[] a, byte[] b) => Frames.Difference(a, b);
}
