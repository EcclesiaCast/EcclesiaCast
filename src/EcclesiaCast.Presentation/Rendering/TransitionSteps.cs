using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Presentation.Rendering;

/// <summary>
/// Where a layer is at one moment of a movement: how visible, how far moved
/// (in the units of the layer: the 1920×1080 canvas for the words, the
/// screen for a carrusel) and how big (1 = its own size, around its centre).
/// </summary>
public readonly record struct LayerPose(double Opacity, double OffsetX = 0, double OffsetY = 0, double Scale = 1)
{
    /// <summary>The layer as it is when nothing moves it.</summary>
    public static LayerPose Still { get; } = new(1);

    /// <summary>True when the layer is in its own place, at its own size.</summary>
    public bool IsInPlace => OffsetX == 0 && OffsetY == 0 && Scale == 1;
}

/// <summary>
/// The curves of WPF's animations, so a movement of the Avalonia screens goes
/// at the same pace at every point as its twin. <c>t</c> goes from 0 to 1.
/// </summary>
public static class Easings
{
    /// <summary>WPF's <c>QuadraticEase</c> in its default mode (ease out): fast, then settling.</summary>
    public static double QuadraticOut(double t)
    {
        t = Clamp(t);
        return 1 - (1 - t) * (1 - t);
    }

    /// <summary>WPF's <c>QuadraticEase</c> with <c>EaseIn</c>: slow, then leaving.</summary>
    public static double QuadraticIn(double t)
    {
        t = Clamp(t);
        return t * t;
    }

    /// <summary>WPF's <c>CubicEase</c> with <c>EaseInOut</c>: slow at both ends.</summary>
    public static double CubicInOut(double t)
    {
        t = Clamp(t);
        return t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
    }

    private static double Clamp(double t) => double.IsNaN(t) ? 1 : Math.Clamp(t, 0, 1);
}

/// <summary>
/// The movements of the words on the screen (<c>SlideView</c> of WPF:
/// <c>TransitionIn</c> and <c>TransitionOut</c>), as numbers: the new words
/// come in from 6 % of the canvas to the right or below, or from 106 % of
/// their size, while they fade in; the old ones fade out going 6 % the other
/// way, or shrinking to 94 %. Arriving eases out, leaving eases in.
/// </summary>
public static class TextTransitionSteps
{
    /// <summary>How far the words travel, as a share of the canvas.</summary>
    public const double Travel = 0.06;

    /// <summary>The size the words come from when they zoom in.</summary>
    public const double ZoomFrom = 1.06;

    /// <summary>The size the words go to when they zoom out.</summary>
    public const double ZoomTo = 0.94;

    /// <summary>Where the arriving words are at <paramref name="t"/> (0 = the start, 1 = in place).</summary>
    public static LayerPose Arrive(SlideTransition kind, double t, double canvasWidth, double canvasHeight)
    {
        if (kind == SlideTransition.None)
            return LayerPose.Still;

        var p = Easings.QuadraticOut(t);
        var rest = 1 - p;
        return kind switch
        {
            SlideTransition.SlideLeft => new LayerPose(p, OffsetX: canvasWidth * Travel * rest),
            SlideTransition.SlideUp => new LayerPose(p, OffsetY: canvasHeight * Travel * rest),
            SlideTransition.Zoom => new LayerPose(p, Scale: ZoomFrom + (1 - ZoomFrom) * p),
            _ => new LayerPose(p),
        };
    }

    /// <summary>
    /// Where the leaving words are at <paramref name="t"/>, starting from
    /// <paramref name="startOpacity"/> (they may have been caught halfway
    /// through their own entrance) and ending invisible.
    /// </summary>
    public static LayerPose Leave(SlideTransition kind, double t, double startOpacity, double canvasWidth, double canvasHeight)
    {
        var p = Easings.QuadraticIn(t);
        var opacity = startOpacity * (1 - p);
        return kind switch
        {
            SlideTransition.SlideLeft => new LayerPose(opacity, OffsetX: -canvasWidth * Travel * p),
            SlideTransition.SlideUp => new LayerPose(opacity, OffsetY: -canvasHeight * Travel * p),
            SlideTransition.Zoom => new LayerPose(opacity, Scale: 1 + (ZoomTo - 1) * p),
            _ => new LayerPose(opacity),
        };
    }
}

/// <summary>
/// One step of a carrusel (<c>OutputWindow.Carousel.cs</c> of WPF), as
/// numbers: a still copy of the screen as it was lies on top of the new
/// media and fades away, or slides out to the left while everything
/// underneath comes in from the right, or grows to 112 % as it fades. All of
/// it slow at both ends (cubic ease in and out).
/// </summary>
public static class CarouselSteps
{
    /// <summary>The size the copy grows to in «Acercar suave».</summary>
    public const double ZoomTo = 1.12;

    /// <summary>
    /// WPF draws the step at 30 frames a second: plenty for this, and half the
    /// work of 60 on the computer that also plays the video.
    /// </summary>
    public const int FramesPerSecond = 30;

    /// <summary>
    /// The copy of the old screen and the layers of the new one at
    /// <paramref name="t"/>, on a screen <paramref name="width"/> wide. The copy
    /// is <see cref="LayerPose"/> of its own; the new media only ever moves
    /// sideways (<paramref name="width"/> to 0 in «Deslizar»).
    /// </summary>
    public static (LayerPose Copy, double LayersOffsetX) At(MediaTransition kind, double t, double width)
    {
        var p = Easings.CubicInOut(t);
        return kind switch
        {
            MediaTransition.Slide => (new LayerPose(1, OffsetX: -width * p), width * (1 - p)),
            MediaTransition.Zoom => (new LayerPose(1 - p, Scale: 1 + (ZoomTo - 1) * p), 0),
            MediaTransition.None => (new LayerPose(0), 0),
            _ => (new LayerPose(1 - p), 0),
        };
    }

    /// <summary>
    /// True when the step is drawn at all: not a cut, not in «bajo
    /// rendimiento», on a screen that is showing, towards a picture or a video
    /// (what WPF's <c>OnMediaTransitionStarting</c> asks).
    /// </summary>
    public static bool Animates(MediaTransition kind, bool lowPerformance, bool visible, MediaType next) =>
        kind != MediaTransition.None
        && !lowPerformance
        && visible
        && next is MediaType.Image or MediaType.Video;
}
