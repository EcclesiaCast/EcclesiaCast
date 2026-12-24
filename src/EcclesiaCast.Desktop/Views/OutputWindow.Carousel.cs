using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Rendering;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using MediaType = EcclesiaCast.Core.Media.MediaType;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The animation between two media of a carrusel (batch 28j), as WPF's
/// <c>OutputWindow.Carousel.cs</c>. Just before the change the whole screen
/// is copied into a still picture, the new media goes on underneath without
/// any fade of its own, and once it is drawn (a video's first frame) the copy
/// fades, slides or zooms away. The copy is an ordinary picture, so the same
/// animation works for pictures and for videos alike: it costs one copy of
/// the screen every few seconds plus a moving picture, and no player of its
/// own. The numbers of each moment are in <see cref="CarouselSteps"/>.
/// </summary>
public sealed partial class OutputWindow
{
    /// <summary>Everything projected and, over it, the copy of a step.</summary>
    private readonly Grid _stage;

    private readonly Image _carouselCopy;

    /// <summary>Counts the steps: a late callback of an older one does nothing.</summary>
    private int _carouselVersion;

    /// <summary>
    /// The media the step is going to. While it is set the layers underneath
    /// cut instead of fading (the copy on top is the transition).
    /// </summary>
    private MediaItem? _carouselNext;

    private DispatcherTimer? _carouselWait;

    private EventHandler? _carouselFirstFrame;

    private Tween? _carouselTween;

    /// <summary>The copy of the screen on its way out, if a step is moving (for the tests).</summary>
    internal Image CarouselCopy => _carouselCopy;

    /// <summary>True while a step of a carrusel waits or moves.</summary>
    internal bool IsCarouselStepping => _carouselNext is not null;

    private void OnMediaTransitionStarting(object? sender, MediaTransitionEventArgs e)
    {
        var version = ++_carouselVersion;

        // The copy is taken first, with whatever the previous step still had
        // moving on top: that is what the screen shows.
        var animate = CarouselSteps.Animates(e.Transition, PerformanceMode.IsLow, IsVisible, e.Next.Type);
        var copy = animate ? CaptureStage() : null;

        StopCarouselAnimation();
        _carouselNext = e.Next;

        // Underneath, the change is a cut: no fade of the picture and none of
        // the video's held last frame.
        Projected.AnimateTransitions = false;
        Projected.CarouselCuts = true;

        if (copy is not null)
        {
            _carouselCopy.Source = copy;
            _carouselCopy.Opacity = 1;
            _carouselCopy.RenderTransform = null;
            _carouselCopy.IsVisible = true;
        }

        WhenNextIsDrawn(e.Next, version, () =>
        {
            if (copy is null)
                EndCarouselStep(version);
            else
                AnimateCarouselStep(e.Transition, e.Length, version);
        });
    }

    /// <summary>
    /// Runs <paramref name="then"/> once the new media is on screen: a video
    /// when it draws its first picture (two seconds at most, in case it never
    /// does), anything else as soon as the change has been laid out.
    /// </summary>
    private void WhenNextIsDrawn(MediaItem next, int version, Action then)
    {
        var done = false;
        void Go()
        {
            if (done || version != _carouselVersion)
                return;

            done = true;
            ClearCarouselWait();
            then();
        }

        if (next.Type != MediaType.Video || Projected.Video is not { } video)
        {
            Dispatcher.UIThread.Post(Go, DispatcherPriority.Loaded);
            return;
        }

        _carouselFirstFrame = (_, _) => Go();
        video.FirstFrame += _carouselFirstFrame;
        _carouselWait = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _carouselWait.Tick += (_, _) => Go();
        _carouselWait.Start();
    }

    private void ClearCarouselWait()
    {
        _carouselWait?.Stop();
        _carouselWait = null;
        if (_carouselFirstFrame is not null && Projected.Video is { } video)
            video.FirstFrame -= _carouselFirstFrame;
        _carouselFirstFrame = null;
    }

    private void AnimateCarouselStep(MediaTransition transition, TimeSpan length, int version)
    {
        var width = _stage.Bounds.Width;
        _carouselTween = Tweens.Run(
            _stage,
            length,
            t => PoseCarousel(transition, t, width),
            () => EndCarouselStep(version),
            CarouselSteps.FramesPerSecond);
    }

    /// <summary>Puts the copy and the layers under it where the step is at <paramref name="t"/>.</summary>
    private void PoseCarousel(MediaTransition transition, double t, double width)
    {
        var (copy, layersX) = CarouselSteps.At(transition, t, width);
        _carouselCopy.Opacity = copy.Opacity;
        _carouselCopy.RenderTransform = copy.IsInPlace
            ? null
            : new MatrixTransform(Matrix.CreateScale(copy.Scale, copy.Scale) * Matrix.CreateTranslation(copy.OffsetX, copy.OffsetY));
        Projected.RenderTransform = layersX == 0 ? null : new TranslateTransform(layersX, 0);
    }

    private void EndCarouselStep(int version)
    {
        if (version != _carouselVersion)
            return;

        StopCarouselAnimation();
    }

    /// <summary>Takes the copy off, puts the layers back in place and gives them back their own fades.</summary>
    private void StopCarouselAnimation()
    {
        ClearCarouselWait();
        _carouselTween?.Stop();
        _carouselTween = null;

        var picture = _carouselCopy.Source as IDisposable;
        _carouselCopy.IsVisible = false;
        _carouselCopy.Source = null;
        _carouselCopy.RenderTransform = null;
        _carouselCopy.Opacity = 1;
        Projected.RenderTransform = null;
        // A whole screen of pixels (33 MB at 4K): given back at once.
        picture?.Dispose();

        if (_carouselNext is null)
            return;

        _carouselNext = null;
        Projected.CarouselCuts = false;
        ApplyPerformance();
    }

    /// <summary>
    /// Something else took the screen while a step was waiting or moving
    /// (the operator chose another media): the copy goes at once.
    /// </summary>
    private void AbortCarouselStepIfOther(MediaItem? background)
    {
        if (_carouselNext is not null && !ReferenceEquals(background, _carouselNext))
        {
            _carouselVersion++;
            StopCarouselAnimation();
        }
    }

    /// <summary>
    /// A still copy of everything the screen shows now, at the screen's own
    /// pixels, or smaller when <paramref name="maxLongSide"/> asks for it (the
    /// stream). Null when there is nothing to copy (no size yet) or it failed:
    /// then the step is a plain cut.
    /// </summary>
    internal RenderTargetBitmap? CaptureStage(int maxLongSide = 0)
    {
        var width = _stage.Bounds.Width;
        var height = _stage.Bounds.Height;
        if (width < 1 || height < 1)
            return null;

        try
        {
            var scale = RenderScaling;
            var longSide = Math.Max(width, height) * scale;
            if (maxLongSide > 0 && longSide > maxLongSide)
                scale *= maxLongSide / longSide;
            var size = new PixelSize((int)Math.Ceiling(width * scale), (int)Math.Ceiling(height * scale));
            var picture = new RenderTargetBitmap(size, new Vector(96 * scale, 96 * scale));
            picture.Render(_stage);
            return picture;
        }
        catch (Exception ex)
        {
            Serilog.Log.Debug(ex, "No se pudo copiar la pantalla para la animación del carrusel");
            return null;
        }
    }
}
