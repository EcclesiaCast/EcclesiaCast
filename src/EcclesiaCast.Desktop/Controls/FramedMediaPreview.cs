using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Services;
using Path = Avalonia.Controls.Shapes.Path;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// A media item drawn the way it will come out on the screen: scaled, zoomed,
/// shifted and at its fixed size, over its fill colour or fill picture, with
/// its blur. The Avalonia side of the WPF <c>FramedMediaPreview</c>, with the
/// same <see cref="MediaFraming"/> as <see cref="ProjectedView"/>, so what the
/// cards and the logos show is what projects.
///
/// Videos show their poster; there is no moving picture here. It is built to
/// be cheap in the hundreds: the fill layers only exist once a media needs
/// them, and the pictures come from the shared <see cref="Pictures"/> cache.
/// </summary>
public sealed class FramedMediaPreview : Grid
{
    public static readonly StyledProperty<MediaItem?> MediaProperty =
        AvaloniaProperty.Register<FramedMediaPreview, MediaItem?>(nameof(Media));

    /// <summary>What sits behind the picture where it does not reach, when the media asks for another item.</summary>
    public static readonly StyledProperty<MediaItem?> FillMediaProperty =
        AvaloniaProperty.Register<FramedMediaPreview, MediaItem?>(nameof(FillMedia));

    /// <summary>
    /// Draw an image from its own file rather than from the small poster the
    /// library keeps for it (the properties window; the cards never do).
    /// </summary>
    public static readonly StyledProperty<bool> UseOriginalProperty =
        AvaloniaProperty.Register<FramedMediaPreview, bool>(nameof(UseOriginal));

    /// <summary>Width to read an original image at (0 = as big as the file). Posters are small and never re-scaled.</summary>
    public static readonly StyledProperty<int> DecodeWidthProperty =
        AvaloniaProperty.Register<FramedMediaPreview, int>(nameof(DecodeWidth));

    /// <summary>Blur of the picture, 0–100, as the output applies it (the cards leave it at 0).</summary>
    public static readonly StyledProperty<double> BlurProperty =
        AvaloniaProperty.Register<FramedMediaPreview, double>(nameof(Blur));

    /// <summary>
    /// Also draw what lies off the screen: the whole picture, with the part
    /// outside the screen darkened and the screen's outline marked, like a
    /// photo cropper. The properties window asks for it; the cards do not.
    /// The control then needs room around the screen rectangle, and makes it
    /// itself.
    /// </summary>
    public static readonly StyledProperty<bool> ShowOutsideProperty =
        AvaloniaProperty.Register<FramedMediaPreview, bool>(nameof(ShowOutside));

    /// <summary>The canvas the framing numbers are expressed over.</summary>
    private const double CanvasWidth = 1920;
    private const double CanvasHeight = 1080;

    private readonly Image _picture = new()
    {
        Stretch = Stretch.UniformToFill,
        IsVisible = false,
        IsHitTestVisible = false,
    };

    // Only with ShowOutside: the screen rectangle holds every layer, and the
    // scrim and the outline sit above it in this control.
    private Panel? _stage;
    private Path? _scrim;
    private Rectangle? _outline;
    private Rectangle? _outlineShadow;
    private Rect _screen;

    private Rectangle? _fillColour;
    private Image? _fillImage;
    private Size _arranged;

    public FramedMediaPreview()
    {
        ClipToBounds = true;
        Children.Add(_picture);
    }

    public MediaItem? Media { get => GetValue(MediaProperty); set => SetValue(MediaProperty, value); }
    public MediaItem? FillMedia { get => GetValue(FillMediaProperty); set => SetValue(FillMediaProperty, value); }
    public bool UseOriginal { get => GetValue(UseOriginalProperty); set => SetValue(UseOriginalProperty, value); }
    public int DecodeWidth { get => GetValue(DecodeWidthProperty); set => SetValue(DecodeWidthProperty, value); }
    public double Blur { get => GetValue(BlurProperty); set => SetValue(BlurProperty, value); }

    public bool ShowOutside { get => GetValue(ShowOutsideProperty); set => SetValue(ShowOutsideProperty, value); }

    /// <summary>Width of the screen rectangle inside this control (the whole control when it shows nothing off screen).</summary>
    public double ScreenWidth => _stage is not null && _screen.Width > 0 ? _screen.Width : _arranged.Width;

    /// <summary>Height of the screen rectangle inside this control.</summary>
    public double ScreenHeight => _stage is not null && _screen.Height > 0 ? _screen.Height : _arranged.Height;

    /// <summary>The picture (for the tests).</summary>
    internal Image Picture => _picture;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == MediaProperty || change.Property == UseOriginalProperty || change.Property == DecodeWidthProperty)
            Refresh();
        else if (change.Property == FillMediaProperty || change.Property == BlurProperty)
            Reframe();
        else if (change.Property == ShowOutsideProperty)
            ShowOutsideChanged();
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var arranged = base.ArrangeOverride(finalSize);

        // The framing is expressed over a 1920×1080 canvas, so it is redone
        // for whatever size the preview ends up with.
        if (finalSize != _arranged)
        {
            _arranged = finalSize;
            Reframe();
        }

        return arranged;
    }

    /// <summary>Loads the picture again (the media changed) and lays it out.</summary>
    private void Refresh()
    {
        var media = Media;
        var path = PathFor(media, UseOriginal);
        _picture.Source = Pictures.Load(path, WidthFor(media, path, DecodeWidth));
        _picture.IsVisible = _picture.Source is not null;
        Reframe();
        if (_picture.Source is null && path is not null && Pictures.IsRemote(path))
            _ = BringPosterAsync(path);
    }

    /// <summary>The poster of a YouTube video is on the internet: drawn when it arrives.</summary>
    private async Task BringPosterAsync(string url)
    {
        if (await Pictures.FetchAsync(url) is { } poster && PathFor(Media, UseOriginal) == url)
        {
            Refresh();
            // Held until the view has it: it is only remembered while in use.
            GC.KeepAlive(poster);
        }
    }

    /// <summary>Everything that depends on the size or on the framing numbers, not on which file it is.</summary>
    private void Reframe()
    {
        var media = Media;
        Relayout();
        MediaFraming.Apply(_picture, media, ScreenWidth, ScreenHeight);

        // Same rule as the projector: the fill is painted only where the
        // picture leaves the screen uncovered.
        var needsFill = _picture.Source is not null && MediaFraming.NeedsFill(media);
        var fillPath = needsFill && FillMedia is { } fill ? PathFor(fill, UseOriginal) : null;
        var fillSource = fillPath is null ? null
            : Pictures.Load(fillPath, WidthFor(FillMedia, fillPath, UseOriginal ? DecodeWidth : 0));

        if (needsFill && fillSource is null)
        {
            var colour = _fillColour ??= AddFillLayer(new Rectangle());
            colour.Fill = MediaFraming.FillBrush(media);
            colour.IsVisible = true;
        }
        else if (_fillColour is not null)
        {
            _fillColour.IsVisible = false;
        }

        if (fillSource is not null)
        {
            var image = _fillImage ??= AddFillLayer(new Image { Stretch = Stretch.UniformToFill });
            image.Source = media is { FillsWithSelf: true } or { FillsWithOwnVideo: true }
                ? MediaFraming.BlurredFill(fillSource) ?? fillSource
                : fillSource;
            image.IsVisible = true;
        }
        else if (_fillImage is not null)
        {
            _fillImage.IsVisible = false;
        }

        // The output's radius is in pixels of a 1920-wide screen; the same
        // proportion is kept at whatever size this preview has.
        var radius = Math.Clamp(Blur, 0, 100) * 0.6 * (ScreenWidth / 1920);
        MediaFraming.SetBlur(_picture, radius < 0.3 ? 0 : radius);
    }

    /// <summary>The fill layers go under the picture, made the first time they are needed.</summary>
    private T AddFillLayer<T>(T layer) where T : Control
    {
        layer.IsHitTestVisible = false;
        (_stage ?? (Panel)this).Children.Insert(0, layer);
        return layer;
    }

    // ── What is off the screen ───────────────────────────────────

    private void ShowOutsideChanged()
    {
        if (ShowOutside == (_stage is not null))
            return;

        if (ShowOutside)
        {
            // Every layer moves into the screen rectangle; this control keeps
            // only that, the darkening around it and its outline.
            var layers = Children.ToList();
            Children.Clear();
            _stage = new Panel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            _stage.Children.AddRange(layers);

            _scrim = new Path { Fill = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), IsHitTestVisible = false };
            _outlineShadow = NewOutline(new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), 3.5);
            _outline = NewOutline(Brushes.White, 1.5);

            // In this order they are painted: the scrim over the picture, the
            // outline over everything.
            Children.AddRange([_stage, _scrim, _outlineShadow, _outline]);
        }
        else
        {
            var layers = _stage!.Children.ToList();
            _stage.Children.Clear();
            Children.Clear();
            Children.AddRange(layers);
            _stage = null;
            _scrim = null;
            _outline = null;
            _outlineShadow = null;
            _screen = default;
        }

        Reframe();
    }

    private static Rectangle NewOutline(IBrush stroke, double thickness) => new()
    {
        Stroke = stroke,
        StrokeThickness = thickness,
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top,
        IsHitTestVisible = false,
    };

    /// <summary>
    /// Works out where the screen rectangle goes, as in WPF: at the scale at
    /// which the picture, as «Rellenar» leaves it with no zoom and no shift,
    /// fits whole in the control with some room around — so the view does not
    /// jump while zoom and shift are being edited.
    /// </summary>
    private void Relayout()
    {
        if (_stage is null || _scrim is null || _outline is null || _outlineShadow is null)
            return;

        double width = _arranged.Width, height = _arranged.Height;
        if (width <= 0 || height <= 0)
            return;

        Size? shape = _picture.Source is { Size: { Width: > 0, Height: > 0 } size } ? size : null;
        var natural = MediaFraming.NaturalBounds(Media, shape, CanvasWidth, CanvasHeight);

        // A hopelessly long strip must not shrink the screen to a speck.
        var world = new Rect(0, 0, CanvasWidth, CanvasHeight)
            .Union(natural)
            .Intersect(new Rect(-1.5 * CanvasWidth, -1.5 * CanvasHeight, 4 * CanvasWidth, 4 * CanvasHeight))
            .Inflate(CanvasWidth * 0.06);

        var scale = Math.Min(width / world.Width, height / world.Height);
        _screen = new Rect(
            (width - world.Width * scale) / 2 - world.X * scale,
            (height - world.Height * scale) / 2 - world.Y * scale,
            CanvasWidth * scale,
            CanvasHeight * scale);

        _stage.Margin = new Thickness(_screen.X, _screen.Y, 0, 0);
        _stage.Width = _screen.Width;
        _stage.Height = _screen.Height;

        _scrim.Data = new CombinedGeometry(
            GeometryCombineMode.Exclude,
            new RectangleGeometry(new Rect(0, 0, width, height)),
            new RectangleGeometry(_screen));

        foreach (var line in new[] { _outline, _outlineShadow })
        {
            line.Margin = new Thickness(_screen.X, _screen.Y, 0, 0);
            line.Width = _screen.Width;
            line.Height = _screen.Height;
        }
    }

    /// <summary>
    /// The still to draw: the poster for anything that moves, the file itself
    /// for an image when it is asked for, and the poster otherwise.
    /// </summary>
    private static string? PathFor(MediaItem? media, bool original)
    {
        if (media is null)
            return null;

        if (original && media.Type == MediaType.Image)
            return media.Path;

        if (!string.IsNullOrWhiteSpace(media.ThumbnailPath))
            return media.ThumbnailPath;

        return media.Type == MediaType.Image ? media.Path : null;
    }

    /// <summary>
    /// The file of the media at the width asked for; a poster as it is (it
    /// is small already, and is never scaled up), as in WPF.
    /// </summary>
    private static int WidthFor(MediaItem? media, string? path, int decodeWidth) =>
        media is not null && path == media.Path ? decodeWidth : 0;
}
