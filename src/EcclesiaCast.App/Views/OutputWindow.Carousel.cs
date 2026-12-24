using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.ViewModels;
using MediaType = EcclesiaCast.Core.Media.MediaType;

namespace EcclesiaCast.App.Views;

/// <summary>
/// The animation between two media of a carrusel. Just before the change the
/// whole screen is copied into a still picture (<c>CarouselSnapshot</c>), the
/// new media goes on underneath without any fade of its own, and once it is
/// drawn (a video's first frame) the copy fades, slides or zooms away. The
/// copy is an ordinary WPF image, so the same animation works for pictures
/// and for LibVLC videos alike, and costs one copy of the screen every few
/// seconds plus a moving bitmap the graphics card composes.
/// </summary>
public partial class OutputWindow
{
    /// <summary>Counts the steps: a late callback of an older one does nothing.</summary>
    private int _carouselVersion;

    /// <summary>
    /// The media the step is going to. While it is set the layers underneath
    /// cut instead of fading (the copy on top is the transition).
    /// </summary>
    private MediaItem? _carouselNext;

    private DispatcherTimer? _carouselWait;

    private EventHandler? _carouselFirstFrame;

    private bool CarouselCuts => _carouselNext is not null;

    private void OnMediaTransitionStarting(object? sender, MediaTransitionEventArgs e)
    {
        var version = ++_carouselVersion;

        // The copy is taken first, with whatever the previous step still had
        // moving on top: that is what the screen shows.
        var animate = e.Transition != MediaTransition.None
                      && !PerformanceMode.IsLow
                      && IsVisible
                      && e.Next.Type is MediaType.Image or MediaType.Video;
        var snapshot = animate ? CaptureStage() : null;

        StopCarouselAnimation();
        _carouselNext = e.Next;

        // Underneath, the change is a cut: no fade of the image layer and none
        // of the video's held last frame.
        Projected.AnimateTransitions = false;
        Video.HoldFade = TimeSpan.Zero;

        if (snapshot is not null)
        {
            CarouselSnapshot.Source = snapshot;
            CarouselSnapshot.Opacity = 1;
            CarouselSnapshot.RenderTransform = Transform.Identity;
            CarouselSnapshot.Visibility = Visibility.Visible;
        }

        WhenNextIsDrawn(e.Next, version, () =>
        {
            if (snapshot is null)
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

        if (next.Type != MediaType.Video)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, Go);
            return;
        }

        _carouselFirstFrame = (_, _) => Go();
        Video.FirstFrame += _carouselFirstFrame;
        _carouselWait = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _carouselWait.Tick += (_, _) => Go();
        _carouselWait.Start();
    }

    private void ClearCarouselWait()
    {
        _carouselWait?.Stop();
        _carouselWait = null;
        if (_carouselFirstFrame is not null)
        {
            Video.FirstFrame -= _carouselFirstFrame;
            _carouselFirstFrame = null;
        }
    }

    private void AnimateCarouselStep(MediaTransition transition, TimeSpan length, int version)
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseInOut };
        DoubleAnimation Animation(double from, double to)
        {
            var animation = new DoubleAnimation(from, to, length) { EasingFunction = ease };
            // 30 frames a second is plenty for this and half the work of 60.
            Timeline.SetDesiredFrameRate(animation, 30);
            return animation;
        }

        // The copy's opacity runs for exactly the length of the step: when it
        // ends, the step is over (a slide keeps it at 1 and only moves it).
        var finished = transition == MediaTransition.Slide ? Animation(1, 1) : Animation(1, 0);
        finished.Completed += (_, _) => EndCarouselStep(version);

        switch (transition)
        {
            case MediaTransition.Slide:
            {
                var width = Stage.ActualWidth;
                var outgoing = new TranslateTransform();
                var incoming = new TranslateTransform(width, 0);
                CarouselSnapshot.RenderTransform = outgoing;
                MediaLayers.RenderTransform = incoming;
                outgoing.BeginAnimation(TranslateTransform.XProperty, Animation(0, -width));
                incoming.BeginAnimation(TranslateTransform.XProperty, Animation(width, 0));
                CarouselSnapshot.BeginAnimation(OpacityProperty, finished);
                return;
            }

            case MediaTransition.Zoom:
            {
                var scale = new ScaleTransform(1, 1);
                CarouselSnapshot.RenderTransform = scale;
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, Animation(1, 1.12));
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, Animation(1, 1.12));
                CarouselSnapshot.BeginAnimation(OpacityProperty, finished);
                return;
            }

            default:
                CarouselSnapshot.BeginAnimation(OpacityProperty, finished);
                return;
        }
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
        CarouselSnapshot.BeginAnimation(OpacityProperty, null);
        CarouselSnapshot.Visibility = Visibility.Collapsed;
        CarouselSnapshot.Source = null;
        CarouselSnapshot.RenderTransform = Transform.Identity;
        CarouselSnapshot.Opacity = 1;
        MediaLayers.RenderTransform = Transform.Identity;

        if (_carouselNext is null)
            return;

        _carouselNext = null;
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
    /// stream). Null when there is nothing to copy (no size yet) or it failed.
    /// </summary>
    internal BitmapSource? CaptureStage(int maxLongSide = 0)
    {
        var width = Stage.ActualWidth;
        var height = Stage.ActualHeight;
        if (width < 1 || height < 1)
            return null;

        try
        {
            var dpi = VisualTreeHelper.GetDpi(Stage);
            var pixelWidth = (int)Math.Ceiling(width * dpi.DpiScaleX);
            var pixelHeight = (int)Math.Ceiling(height * dpi.DpiScaleY);
            var dpiX = dpi.PixelsPerInchX;
            var dpiY = dpi.PixelsPerInchY;
            var longSide = Math.Max(pixelWidth, pixelHeight);
            if (maxLongSide > 0 && longSide > maxLongSide)
            {
                // Fewer pixels for the same drawing: the dpi goes down with them.
                var shrink = (double)maxLongSide / longSide;
                pixelWidth = Math.Max(1, (int)Math.Round(pixelWidth * shrink));
                pixelHeight = Math.Max(1, (int)Math.Round(pixelHeight * shrink));
                dpiX *= shrink;
                dpiY *= shrink;
            }

            // Drawn through a brush with the exact box of the stage: rendering
            // the element itself would carry its offset in the window.
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                var brush = new VisualBrush(Stage)
                {
                    Stretch = Stretch.Fill,
                    ViewboxUnits = BrushMappingMode.Absolute,
                    Viewbox = new Rect(0, 0, width, height),
                };
                // Black under it all: what nobody paints is black on the screen.
                context.DrawRectangle(Brushes.Black, null, new Rect(0, 0, width, height));
                context.DrawRectangle(brush, null, new Rect(0, 0, width, height));
            }

            var bitmap = new RenderTargetBitmap(pixelWidth, pixelHeight, dpiX, dpiY, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }
        catch (Exception ex)
        {
            // Without the copy a carrusel step is a plain cut, and the stream shows black.
            Serilog.Log.Debug(ex, "No se pudo copiar la pantalla");
            return null;
        }
    }
}
