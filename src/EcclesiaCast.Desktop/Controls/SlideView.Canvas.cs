using Avalonia;
using Avalonia.Controls;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The canvas the slide is laid out on, and the pictures and shapes on it:
/// 1920×1080, or the shape of the output it copies (an LED area, the floating
/// window, the monitor), as WPF's <c>SlideView</c>.
/// </summary>
public partial class SlideView
{
    private SlideCanvas _canvas = SlideCanvas.Design;

    private double CanvasWidth => _canvas.Width;
    private double CanvasHeight => _canvas.Height;

    private OutputCanvas? _canvasSource;
    private bool _followingCanvas;

    /// <summary>
    /// The output whose shape the slide takes: the projector's
    /// (<see cref="OutputCanvas.Main"/>), or another one, like a box of the
    /// stage screen with its own shape. Null: the 1920×1080 of the designs,
    /// which is what the designers draw on.
    /// </summary>
    public OutputCanvas? CanvasSource
    {
        get => _canvasSource;
        set
        {
            if (ReferenceEquals(_canvasSource, value))
                return;

            var following = _followingCanvas;
            FollowCanvas(false);
            _canvasSource = value;
            FollowCanvas(following || VisualRoot is not null);
            UseCanvas(value?.Current ?? SlideCanvas.Design);
        }
    }

    /// <summary>
    /// Lays the slide out on the shape of the projector's output, what the
    /// screen, LIVE and PREVIEW do.
    /// </summary>
    public bool FollowsOutput
    {
        get => _canvasSource is not null;
        set => CanvasSource = value ? OutputCanvas.Main : null;
    }

    /// <summary>The canvas in use, for the tests.</summary>
    internal SlideCanvas CanvasInUse => _canvas;

    /// <summary>Listens only while on a screen: the outputs live as long as the program.</summary>
    private void FollowCanvas(bool follow)
    {
        if (_canvasSource is { } source)
        {
            source.Changed -= OnOutputCanvasChanged;
            if (follow)
                source.Changed += OnOutputCanvasChanged;
        }

        _followingCanvas = follow;
        if (follow)
            UseCanvas(_canvasSource?.Current ?? SlideCanvas.Design);
    }

    private void OnOutputCanvasChanged(object? sender, EventArgs e) =>
        UseCanvas(_canvasSource?.Current ?? SlideCanvas.Design);

    /// <summary>Takes another canvas and draws everything on it again.</summary>
    private void UseCanvas(SlideCanvas canvas)
    {
        if (canvas == _canvas)
            return;

        _canvas = canvas;
        RootCanvas.Width = canvas.Width;
        RootCanvas.Height = canvas.Height;

        ApplyTheme();
        RenderText();
        RenderExtraBoxes();
        RenderLogo();
        if (Countdown is { OnScreen: true })
            RenderCountdown();
        if (NamePlate is { IsEmpty: false } plate && NamePlateLayer.IsVisible)
            ShowPlateArt(plate, _plateStyle, _plateStyle.Design != NamePlateDesign.Classic);
    }

    // ── Imágenes y figuras ───────────────────────────────────────

    private void RenderElements()
    {
        BehindLayer.Children.Clear();
        FrontLayer.Children.Clear();
        var elements = Slide?.Override?.FreeElements ?? [];
        ThumbnailDecor.AddElements(BehindLayer, elements, behind: true, _canvas);
        ThumbnailDecor.AddElements(FrontLayer, elements, behind: false, _canvas);
    }

    private IReadOnlyList<SlideElement> _shownElements = [];

    /// <summary>The pictures and shapes that come with a change of slide; the same ones stay still.</summary>
    private void TransitionElements(TextMove arrive)
    {
        var now = Slide?.Override?.FreeElements ?? [];
        if (now.SequenceEqual(_shownElements))
            return;
        _shownElements = now;
        TransitionIn(BehindLayer, arrive);
        TransitionIn(FrontLayer, arrive);
    }
}
