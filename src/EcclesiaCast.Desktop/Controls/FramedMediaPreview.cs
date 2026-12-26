using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using MediaType = EcclesiaCast.Core.Media.MediaType;
using Path = Avalonia.Controls.Shapes.Path;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// A media item drawn the way it will come out on the screen: scaled, zoomed,
/// shifted and at its fixed size, over its fill colour or fill picture, with
/// its blur, brightness and tint. The Avalonia side of the WPF <c>FramedMediaPreview</c>, with the
/// same <see cref="MediaFraming"/> as <see cref="ProjectedView"/>, so what the
/// cards and the logos show is what projects.
///
/// Videos show their poster; only the properties window plays one
/// (<see cref="PlayVideo"/>). It is built to be cheap in the hundreds: the fill
/// and colour layers only exist once a media needs them, and the pictures come
/// from the shared <see cref="Pictures"/> cache.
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

    /// <summary>
    /// Brightness added to the media's own: the one of its tab. The properties
    /// window passes it so the preview is what goes out; the cards leave it at 0.
    /// </summary>
    public static readonly StyledProperty<double> TabBrightnessProperty =
        AvaloniaProperty.Register<FramedMediaPreview, double>(nameof(TabBrightness));

    /// <summary>
    /// The screen the framing is drawn over. With <see cref="ShowOutside"/>
    /// (the properties window) it has the shape of the output — a 3:2 LED
    /// shows a 3:2 rectangle — so what is seen there is what comes out. The
    /// cards keep the 16:9 they always had.
    /// </summary>
    private double CanvasWidth => ShowOutside ? OutputCanvas.Main.Current.Width : 1920;

    /// <summary>How wide the picture really is on the output: what its blur is measured on.</summary>
    private double BlurWidth => ShowOutside ? OutputCanvas.Main.PictureWidth : 1920;

    private double CanvasHeight => ShowOutside ? OutputCanvas.Main.Current.Height : 1080;

    // Layers, bottom to top. The picture is always there; the rest are made
    // the first time they are needed.
    private const int FillLayer = 0;
    private const int PictureLayer = 1;
    private const int VideoLayer = 2;
    private const int VeilLayer = 3;
    private const int TintLayer = 4;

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
    private Rectangle? _veil;
    private Rectangle? _tint;
    private Size _arranged;

    // The guide lines of the magnet, over everything (only with ShowOutside).
    private Line? _guideX;
    private Line? _guideY;

    // The video playing with no sound, and which media it is.
    private VlcVideoSurface? _video;
    private int _videoMedia;

    public FramedMediaPreview()
    {
        ClipToBounds = true;
        _picture.ZIndex = PictureLayer;
        Children.Add(_picture);
    }

    public MediaItem? Media { get => GetValue(MediaProperty); set => SetValue(MediaProperty, value); }
    public MediaItem? FillMedia { get => GetValue(FillMediaProperty); set => SetValue(FillMediaProperty, value); }
    public bool UseOriginal { get => GetValue(UseOriginalProperty); set => SetValue(UseOriginalProperty, value); }
    public int DecodeWidth { get => GetValue(DecodeWidthProperty); set => SetValue(DecodeWidthProperty, value); }
    public double Blur { get => GetValue(BlurProperty); set => SetValue(BlurProperty, value); }

    public bool ShowOutside { get => GetValue(ShowOutsideProperty); set => SetValue(ShowOutsideProperty, value); }

    public double TabBrightness { get => GetValue(TabBrightnessProperty); set => SetValue(TabBrightnessProperty, value); }

    /// <summary>
    /// The shape of the picture drawn, null while there is none. A video with
    /// no poster has the one of its frames, once it plays.
    /// </summary>
    public Size? PictureShape =>
        (_picture.Source ?? _video?.Surface.Source) is { Size: { Width: > 0, Height: > 0 } size } ? size : null;

    /// <summary>The screen rectangle, inside this control (for the tests).</summary>
    internal Rect Screen => _screen;

    /// <summary>The veils of brightness and tint, once a media needed them (for the tests).</summary>
    internal (Rectangle? Brightness, Rectangle? Tint) Veils => (_veil, _tint);

    /// <summary>The guide lines of the magnet, once shown (for the tests).</summary>
    internal (Line? Across, Line? Down) Guides => (_guideX, _guideY);

    /// <summary>The player of the preview, only while it plays (for the tests).</summary>
    internal VlcVideoSurface? VideoSurface => _video;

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
        else if (change.Property == TabBrightnessProperty)
            ApplyColour();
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

    // The output can change shape while the window is open (an LED area set in
    // Ajustes, a floating window resized). Only while on a screen: the output
    // lives as long as the program.
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        OutputCanvas.Main.Changed -= OnCanvasChanged;
        if (!ShowOutside)
            return;

        OutputCanvas.Main.Changed += OnCanvasChanged;
        Reframe();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        // Closing its window, however it closes, takes it out of the tree: the
        // player, its file and the output are let go here and nowhere else.
        OutputCanvas.Main.Changed -= OnCanvasChanged;
        StopVideo();
    }

    private void OnCanvasChanged(object? sender, EventArgs e) => Reframe();

    // ── The video moving, with no sound ──────────────────────────

    /// <summary>True while a video plays in the preview.</summary>
    public bool IsPlayingVideo => _video is not null;

    /// <summary>
    /// Plays the video in the preview, looping and always without sound, with
    /// the framing being edited. The poster stays under it (and, off the screen,
    /// darkened). It is a player of its own: what is on the screen, even the
    /// same file, is not touched. Nothing for an image or a YouTube link.
    /// </summary>
    public void PlayVideo()
    {
        if (Media is not { Type: MediaType.Video } media || PlatformServices.Video?.Instance is null)
            return;

        if (_video is null)
        {
            // «El mismo video, desenfocado» moves in the bars, as on the output.
            var video = new VlcVideoSurface
            {
                HoldFade = TimeSpan.Zero, DrawsOwnBackdrop = true, LogName = "Video de la vista previa", // no se traduce
            };
            // With no poster, only now is it known what shape it has.
            video.FirstFrame += (_, _) =>
            {
                if (_video == video && _picture.Source is null)
                    Reframe();
            };
            _video = AddLayer(video, VideoLayer);
        }

        _videoMedia = media.Id;
        ShowVideo();
    }

    /// <summary>Stops the video and lets its player and its file go.</summary>
    public void StopVideo()
    {
        if (_video is not { } video)
            return;

        _video = null;
        video.Dispose();
        (_stage ?? (Panel)this).Children.Remove(video);
        if (_picture.Source is null)
            Reframe(); // its fill goes with it
    }

    /// <summary>Plays the video again from its beginning (a new cut).</summary>
    public void RestartVideo()
    {
        if (_video is null)
            return;

        _video.Stop();
        ShowVideo();
    }

    private void ShowVideo()
    {
        if (_video is null || Media is not { Type: MediaType.Video } media)
            return;

        var silent = media.Clone();
        silent.Muted = true;
        silent.EndBehavior = VideoEndBehavior.Loop;
        _video.Show(silent);

        // In proportion to this preview, like the blur of the poster.
        _video.SetBlur(PreviewBlur.Amount(Blur, ScreenWidth, BlurWidth));
    }

    /// <summary>Loads the picture again (the media changed) and lays it out.</summary>
    private void Refresh()
    {
        var media = Media;
        if (_video is not null && (media is not { Type: MediaType.Video } || media.Id != _videoMedia))
            StopVideo();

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
        var needsFill = PictureShape is not null && MediaFraming.NeedsFill(media);
        var fillPath = needsFill && FillMedia is { } fill ? PathFor(fill, UseOriginal) : null;
        var fillSource = fillPath is null ? null
            : Pictures.Load(fillPath, WidthFor(FillMedia, fillPath, UseOriginal ? DecodeWidth : 0));

        if (needsFill && fillSource is null)
        {
            var colour = _fillColour ??= AddLayer(new Rectangle(), FillLayer);
            colour.Fill = MediaFraming.FillBrush(media);
            colour.IsVisible = true;
        }
        else if (_fillColour is not null)
        {
            _fillColour.IsVisible = false;
        }

        if (fillSource is not null)
        {
            var image = _fillImage ??= AddLayer(new Image { Stretch = Stretch.UniformToFill }, FillLayer);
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
        var radius = PreviewBlur.Amount(Blur, ScreenWidth, BlurWidth) * 0.6;
        MediaFraming.SetBlur(_picture, radius < 0.3 ? 0 : radius);

        ApplyColour();
        ShowVideo();
    }

    /// <summary>The veils of brightness and tint, over the picture as the output puts them.</summary>
    private void ApplyColour()
    {
        // Made only when a media needs them: most cards never do.
        var media = Media;
        var brightness = MediaColour.Brightness(TabBrightness, media);
        if (_veil is not null || Math.Abs(brightness) > 0.001)
            BrightnessVeil.Apply(_veil ??= AddLayer(new Rectangle(), VeilLayer), brightness);
        if (_tint is not null || MediaColour.TintOpacity(media) > 0.001)
            BrightnessVeil.ApplyTint(_tint ??= AddLayer(new Rectangle(), TintLayer), media);
    }

    private T AddLayer<T>(T layer, int z) where T : Control
    {
        layer.IsHitTestVisible = false;
        layer.ZIndex = z;
        (_stage ?? (Panel)this).Children.Add(layer);
        return layer;
    }

    // ── The guides of the magnet ─────────────────────────────────

    /// <summary>
    /// The guide lines, at these fractions of the screen's width and height;
    /// null hides one.
    /// </summary>
    public void ShowGuides(double? x, double? y)
    {
        if (_stage is null || (_guideX is null && x is null && y is null))
            return;

        _guideX ??= NewGuide();
        _guideY ??= NewGuide();

        _guideX.IsVisible = x is not null;
        if (x is { } across)
        {
            var at = _screen.X + across * _screen.Width;
            _guideX.StartPoint = new Point(at, 0);
            _guideX.EndPoint = new Point(at, _arranged.Height);
        }

        _guideY.IsVisible = y is not null;
        if (y is { } down)
        {
            var at = _screen.Y + down * _screen.Height;
            _guideY.StartPoint = new Point(0, at);
            _guideY.EndPoint = new Point(_arranged.Width, at);
        }
    }

    private Line NewGuide()
    {
        var line = new Line
        {
            Stroke = new SolidColorBrush(Color.FromRgb(0xFF, 0x3D, 0xD8)),
            StrokeThickness = 1,
            StrokeDashArray = [6, 3],
            IsHitTestVisible = false,
            ZIndex = 4,
        };
        Children.Add(line);
        return line;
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
            _scrim.ZIndex = 1;
            _outlineShadow.ZIndex = 2;
            _outline.ZIndex = 3;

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
            _guideX = null;
            _guideY = null;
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

        var natural = MediaFraming.NaturalBounds(Media, PictureShape, CanvasWidth, CanvasHeight);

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
