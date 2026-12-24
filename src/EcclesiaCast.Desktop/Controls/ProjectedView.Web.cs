using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Threading;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Rendering;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// A web page or a captured window as a background: its moving picture
/// (<see cref="WebLiveFeed"/>, <see cref="WindowCaptureFeed"/>) in the layer
/// of the live video, and the operator's mouse arrow over a page.
/// </summary>
public sealed partial class ProjectedView
{
    /// <summary>The arrow, as WPF draws it: 19.5 units tall.</summary>
    private readonly Polygon _webPointer = new()
    {
        Points =
        [
            new Point(0, 0), new Point(0, 17), new Point(4.2, 13.2), new Point(7, 19.5),
            new Point(9.6, 18.4), new Point(6.9, 12.3), new Point(12.5, 12.3),
        ],
        Fill = Brushes.White,
        Stroke = Brushes.Black,
        StrokeThickness = 1.4,
        StrokeJoin = PenLineJoin.Round,
        RenderTransformOrigin = RelativePoint.TopLeft,
    };

    private readonly Canvas _webPointerLayer = new() { IsVisible = false, IsHitTestVisible = false, ClipToBounds = true };

    private bool _onScreen;
    private bool _webHooked;
    private DispatcherTimer? _webSnapshotTimer;
    private IImage? _webSnapshot;
    private bool _webSnapshotIsWindow;

    internal Canvas WebPointerLayer => _webPointerLayer;
    internal Polygon WebPointer => _webPointer;

    /// <summary>
    /// A page or a window is what this view shows. On the real output, with
    /// the logo or black up, it is not listened to nor redrawn: nobody can see it.
    /// </summary>
    private bool ShowsFeed =>
        BackgroundMedia?.Type is MediaType.Web or MediaType.Window
        && !(IsLiveOutput && State is OutputState.Logo or OutputState.Black);

    private bool IsWindowBackground => BackgroundMedia?.Type == MediaType.Window;

    /// <summary>
    /// The output always gets the page moving. In «bajo rendimiento» the
    /// operator's views get a still copy, renewed every two seconds.
    /// </summary>
    private IImage? WebFrame()
    {
        var window = IsWindowBackground;
        // The still copy is of one feed: not of the other one if the background changed.
        if (window != _webSnapshotIsWindow)
        {
            _webSnapshot = null;
            _webSnapshotIsWindow = window;
        }

        if (!IsLiveOutput && PerformanceMode.IsLow)
            return _webSnapshot ??= window ? WindowCaptureFeed.Snapshot() : WebLiveFeed.Snapshot();

        if (IsLiveOutput)
            return window ? WindowCaptureFeed.Source : WebLiveFeed.Source;

        var pixels = ActualWidth * (TopLevel.GetTopLevel(this)?.RenderScaling ?? 1);
        return window ? WindowCaptureFeed.SourceFor(pixels) : WebLiveFeed.SourceFor(pixels);
    }

    /// <summary>
    /// Listens only while a page is the background of a view that is on
    /// screen: the events are static, and a view that is gone must not stay
    /// hooked to them.
    /// </summary>
    private void HookWeb(bool wanted)
    {
        wanted &= _onScreen;
        if (wanted != _webHooked)
        {
            _webHooked = wanted;
            _webSnapshot = null;
            if (wanted)
            {
                WebLiveFeed.SourceChanged += OnWebSourceChanged;
                WebLiveFeed.FrameWritten += OnWebFrameWritten;
                WebLiveFeed.PointerChanged += OnWebPointerChanged;
                WindowCaptureFeed.SourceChanged += OnWindowSourceChanged;
                WindowCaptureFeed.FrameWritten += OnWindowFrameWritten;
            }
            else
            {
                WindowCaptureFeed.SourceChanged -= OnWindowSourceChanged;
                WindowCaptureFeed.FrameWritten -= OnWindowFrameWritten;
                WebLiveFeed.SourceChanged -= OnWebSourceChanged;
                WebLiveFeed.FrameWritten -= OnWebFrameWritten;
                WebLiveFeed.PointerChanged -= OnWebPointerChanged;
            }
        }

        var still = wanted && !IsLiveOutput && PerformanceMode.IsLow;
        if (still && _webSnapshotTimer is null)
        {
            _webSnapshotTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _webSnapshotTimer.Tick += (_, _) => RenewWebSnapshot();
            _webSnapshotTimer.Start();
        }
        else if (!still && _webSnapshotTimer is not null)
        {
            _webSnapshotTimer.Stop();
            _webSnapshotTimer = null;
            _webSnapshot = null;
        }
    }

    internal void RenewWebSnapshot()
    {
        var before = _webSnapshot;
        _webSnapshot = null;
        ApplyLiveVideo();
        // Two megabytes every two seconds, and the collector does not see
        // them: on the very computers that have little memory.
        (before as IDisposable)?.Dispose();
    }

    private void OnWebSourceChanged(object? sender, EventArgs e)
    {
        if (!IsWindowBackground)
            RenewWebSnapshot();
    }

    private void OnWindowSourceChanged(object? sender, EventArgs e)
    {
        if (IsWindowBackground)
            RenewWebSnapshot();
    }

    private void OnWebFrameWritten(object? sender, EventArgs e)
    {
        if (!IsWindowBackground)
            RedrawFeed();
    }

    private void OnWindowFrameWritten(object? sender, EventArgs e)
    {
        if (IsWindowBackground)
            RedrawFeed();
    }

    /// <summary>The same bitmaps were written again. The still copy is not written over.</summary>
    private void RedrawFeed()
    {
        if (_webSnapshot is null)
            _liveVideo.InvalidateVisual();
    }

    private void OnWebPointerChanged(object? sender, EventArgs e) => ApplyWebPointer();

    /// <summary>
    /// Draws the operator's mouse arrow where it is pointing: the page is
    /// fitted whole in this view, so the fraction of the page maps straight
    /// onto the rectangle it takes here.
    /// </summary>
    private void ApplyWebPointer()
    {
        if (!_webHooked
            || IsWindowBackground
            || WebLiveFeed.Pointer is not { } at
            || _liveVideo.Source is not { Size: { Width: > 0, Height: > 0 } picture }
            || ActualWidth <= 0 || ActualHeight <= 0)
        {
            _webPointerLayer.IsVisible = false;
            return;
        }

        var scale = Math.Min(ActualWidth / picture.Width, ActualHeight / picture.Height);
        var width = picture.Width * scale;
        var height = picture.Height * scale;

        // On the output it is about 4.5 % of the screen's height.
        var size = Math.Max(0.7, ActualHeight * 0.045 / 19.5);
        _webPointer.RenderTransform = new ScaleTransform(size, size);
        Canvas.SetLeft(_webPointer, (ActualWidth - width) / 2 + at.X * width);
        Canvas.SetTop(_webPointer, (ActualHeight - height) / 2 + at.Y * height);
        _webPointerLayer.IsVisible = true;
    }
}
