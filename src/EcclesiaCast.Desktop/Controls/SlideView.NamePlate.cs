using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Services;
using MediaType = EcclesiaCast.Core.Media.MediaType;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The name plate («lower third»), as <c>SlideView.NamePlate.cs</c> of WPF: a
/// card with who is speaking and, if it has one, a picture beside it. How it
/// looks, where it sits and how it comes and goes all come from its style
/// (<see cref="NamePlateStyle"/>). With the «aviso al pie» on, it sits above it.
/// The picture may be a short video, played over and over without sound (WPF
/// plays it with a <c>MediaElement</c>; here a <see cref="VlcVideoSurface"/>).
/// </summary>
public partial class SlideView
{
    public static readonly StyledProperty<NamePlate?> NamePlateProperty =
        AvaloniaProperty.Register<SlideView, NamePlate?>(nameof(NamePlate));

    /// <summary>
    /// How much of the card the blind uncovers, from its left edge (-1: no blind).
    /// A number so <see cref="Fades"/> can move it; WPF animates the clip itself.
    /// </summary>
    private static readonly StyledProperty<double> PlateBlindProperty =
        AvaloniaProperty.Register<SlideView, double>("PlateBlind", -1);

    public NamePlate? NamePlate
    {
        get => GetValue(NamePlateProperty);
        set => SetValue(NamePlateProperty, value);
    }

    private double PlateBlind
    {
        get => GetValue(PlateBlindProperty);
        set => SetValue(PlateBlindProperty, value);
    }

    // The plate's own moves (WPF names them in its XAML; here they are made once in code).
    private readonly ScaleTransform NamePlateScale = new();
    private readonly TranslateTransform NamePlateShift = new();

    /// <summary>
    /// The size of the whole plate (the style's «Tamaño», in percent). WPF scales
    /// the layout so the plate grows from the corner it sits in; here the scale
    /// is drawn from that corner (<see cref="ShowPlateArt"/>).
    /// </summary>
    private readonly ScaleTransform NamePlateSize = new();

    private const double MediaHeight = 148;
    private int _plateVersion;
    private string? _plateMediaPath;

    /// <summary>The style the card on the screen was drawn with: it also leaves the way that style says.</summary>
    private NamePlateStyle _plateStyle = NamePlateStyle.Classic;

    private async void OnNamePlateChanged()
    {
        var plate = NamePlate;
        var version = ++_plateVersion;

        NamePlateLayer.RenderTransform ??= new TransformGroup { Children = { NamePlateSize, NamePlateScale, NamePlateShift } };

        if (plate is { IsEmpty: false })
        {
            var style = plate.Look.Clamped();
            var restyled = style != _plateStyle;
            _plateStyle = style;
            ApplyPlateStyle(plate, style);
            var art = style.Design != NamePlateDesign.Classic;
            ShowPlateArt(plate, style, art);
            if (!art)
                ShowPlateMedia(plate, style);
            PlaceNamePlate();
            CoverWords(true, Math.Min(200, style.EnterMs));

            var wasHidden = !NamePlateLayer.IsVisible;
            NamePlateLayer.IsVisible = true;
            if (AnimateTransitions && wasHidden && style.EnterMs > 0)
                AnimatePlateIn(style);
            else if (wasHidden || restyled)
                ResetPlateMotion();
            return;
        }

        if (AnimateTransitions && NamePlateLayer.IsVisible && _plateStyle.ExitMs > 0)
            await AnimatePlateOut(_plateStyle);

        if (version != _plateVersion)
            return;

        ResetPlateMotion();
        NamePlateLayer.IsVisible = false;
        StopPlateMedia();
        NamePlateArtHost.Child = null;
        CoverWords(false, (int)MessageFade.TotalMilliseconds);
    }

    private bool _wordsCovered;

    /// <summary>Takes the slide's words off while a plate is up, and gives them back after it.</summary>
    private void CoverWords(bool cover, int milliseconds)
    {
        if (cover == _wordsCovered)
            return;

        _wordsCovered = cover;
        var to = cover ? 0d : 1d;
        // Halfway through a fade, it goes on from where it is.
        if (AnimateTransitions && milliseconds > 0)
            _ = Fades.Fade(WordsLayer, WordsLayer.Opacity, to, TimeSpan.FromMilliseconds(milliseconds));
        else
        {
            Fades.Stop(WordsLayer, OpacityProperty);
            WordsLayer.Opacity = to;
        }
    }

    /// <summary>
    /// A ready design takes the place of the classic pieces; and the whole
    /// plate, of either kind, takes the style's size.
    /// </summary>
    private void ShowPlateArt(NamePlate plate, NamePlateStyle style, bool art)
    {
        var scale = style.Scale / 100d;
        NamePlateSize.ScaleX = NamePlateSize.ScaleY = scale;
        NamePlateLayer.RenderTransformOrigin = new RelativePoint(
            style.Align switch { NamePlateAlign.Center => 0.5, NamePlateAlign.Right => 1, _ => 0 }, 1, RelativeUnit.Relative);
        // WPF's layout scale lays the plate out in the room the screen has left
        // divided by the size, so a big plate wraps its words instead of running
        // off the screen; a drawn scale does not, so the room is given here.
        var side = style.Align == NamePlateAlign.Center ? 0 : style.MarginSide;
        NamePlateLayer.MaxWidth = Math.Min(art ? 1920 : 1800, Math.Max(1, CanvasWidth - side) / scale);
        NamePlateArtHost.IsVisible = art;
        NamePlateArtHost.Child = art ? NamePlateArt.Build(plate, style) : null;
        NamePlateCard.IsVisible = !art;
        if (!art)
            return;

        StopPlateMedia();
        NamePlateMediaBox.IsVisible = false;
        NamePlateBar.IsVisible = false;
    }

    // ── El aspecto ───────────────────────────────────────────────

    private static Color ColorOf(string hex, Color fallback) =>
        Color.TryParse((hex ?? string.Empty).Trim(), out var color) ? color : fallback;

    private void ApplyPlateStyle(NamePlate plate, NamePlateStyle style)
    {
        var box = ColorOf(style.BackgroundColor, Color.FromRgb(0x10, 0x14, 0x20));
        box = new Color((byte)Math.Round(style.BackgroundOpacity * 2.55), box.R, box.G, box.B);
        var boxBrush = new SolidColorBrush(box);
        var accent = new SolidColorBrush(ColorOf(style.AccentColor, Color.FromRgb(0x2F, 0x63, 0xC9)));

        // The card.
        NamePlateCard.Background = boxBrush;
        NamePlateCard.CornerRadius = new CornerRadius(style.CornerRadius);
        NamePlateCard.Width = style.Width > 0 ? style.Width : double.NaN;
        NamePlateCard.Height = style.Height > 0 ? style.Height : double.NaN;
        NamePlateMediaBox.Background = boxBrush;
        NamePlateMediaBox.CornerRadius = new CornerRadius(style.CornerRadius);

        // The coloured band: a bar on the left, or a line along the top or the bottom.
        NamePlateBar.Fill = accent;
        NamePlateBar.Width = style.AccentThickness;
        NamePlateBar.IsVisible = style.Accent == NamePlateAccent.Left && style.AccentThickness > 0;
        NamePlateCard.BorderBrush = accent;
        NamePlateCard.BorderThickness = style.Accent switch
        {
            NamePlateAccent.Top => new Thickness(0, style.AccentThickness, 0, 0),
            NamePlateAccent.Bottom => new Thickness(0, 0, 0, style.AccentThickness),
            _ => new Thickness(0),
        };

        // The words.
        var family = string.IsNullOrWhiteSpace(style.FontFamily) ? "Segoe UI" : style.FontFamily;
        var name = plate.Name.Trim();
        var role = plate.Role.Trim();
        NamePlateName.Text = style.Uppercase ? name.ToUpperInvariant() : name;
        NamePlateRole.Text = style.Uppercase ? role.ToUpperInvariant() : role;
        NamePlateNameBox.IsVisible = name.Length > 0;
        NamePlateRole.IsVisible = role.Length > 0;
        Face(NamePlateName, family, style.NameBold ? FontWeight.SemiBold : FontWeight.Normal);
        Face(NamePlateRole, family, FontWeight.Normal);
        NamePlateName.ClipToBounds = NamePlateRole.ClipToBounds = false;
        NamePlateName.FontSize = style.NameSize;
        NamePlateRole.FontSize = style.RoleSize;
        NamePlateName.Foreground = new SolidColorBrush(ColorOf(style.NameColor, Colors.White));
        NamePlateRole.Foreground = new SolidColorBrush(ColorOf(style.RoleColor, Color.FromRgb(0xC9, 0xD3, 0xE6)));
        NamePlateText.Effect = style.TextShadow
            ? new DropShadowDirectionEffect
            {
                BlurRadius = 22, ShadowDepth = 2, Direction = 315, Opacity = 0.85, Color = Colors.Black,
            }
            : null;

        // «Noticias»: the name on a block of the band's colour, the role on the box below.
        if (style.NameOnAccent)
        {
            NamePlateCard.Padding = new Thickness(0);
            NamePlateNameBox.Background = accent;
            NamePlateNameBox.Padding = new Thickness(38, 12, 46, 14);
            NamePlateRole.Margin = new Thickness(38, 12, 46, 18);
        }
        else
        {
            NamePlateCard.Padding = new Thickness(38, 22, 52, 24);
            NamePlateNameBox.Background = null;
            NamePlateNameBox.Padding = new Thickness(0);
            NamePlateRole.Margin = new Thickness(2, 4, 0, 0);
        }

        NamePlateLayer.HorizontalAlignment = style.Align switch
        {
            NamePlateAlign.Center => HorizontalAlignment.Center,
            NamePlateAlign.Right => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Left,
        };
        NamePlateText.HorizontalAlignment = style.Align == NamePlateAlign.Center
            ? HorizontalAlignment.Center : HorizontalAlignment.Left;
    }

    // ── El movimiento ────────────────────────────────────────────

    /// <summary>Which way «the side» is: towards the edge the card sits on.</summary>
    private double SideSign => _plateStyle.Align == NamePlateAlign.Right ? 1 : -1;

    /// <summary>WPF's <c>CubicEase</c> in ease-out mode, the way every plate comes in.</summary>
    private static readonly Avalonia.Animation.Easings.Easing CubicOut = new Avalonia.Animation.Easings.CubicEaseOut();

    private void AnimatePlateIn(NamePlateStyle style)
    {
        ResetPlateMotion();
        var time = TimeSpan.FromMilliseconds(style.EnterMs);

        // Every way in fades in too; the blind opens faster than it fades.
        var fadeTime = style.Enter == NamePlateAnimation.Wipe ? TimeSpan.FromMilliseconds(Math.Min(160, style.EnterMs)) : time;
        _ = Fades.Fade(NamePlateLayer, 0, 1, fadeTime, CubicOut);

        switch (style.Enter)
        {
            case NamePlateAnimation.Rise:
                _ = Fades.Animate(NamePlateShift, TranslateTransform.YProperty, 90, 0, time, CubicOut);
                break;
            case NamePlateAnimation.Wipe:
                _ = OpenBlind(time);
                break;
            case NamePlateAnimation.Fade:
                break;
            default:
                _ = Fades.Animate(NamePlateShift, TranslateTransform.XProperty, 120 * SideSign, 0, time, CubicOut);
                break;
        }
    }

    /// <summary>The blind widens from the left edge and goes once it has uncovered the card.</summary>
    private async Task OpenBlind(TimeSpan time)
    {
        if (await Fades.Animate(this, PlateBlindProperty, 0, 2000, time, Fades.EaseIn))
            PlateBlind = -1;
    }

    /// <summary>The way out of the style; true when it got to the end.</summary>
    private Task<bool> AnimatePlateOut(NamePlateStyle style)
    {
        var time = TimeSpan.FromMilliseconds(style.ExitMs);

        if (style.Exit == NamePlateExit.Wipe)
        {
            // Closes from its right edge; it is gone when the window is.
            var width = Math.Max(NamePlateLayer.Bounds.Width, 1);
            return Fades.Animate(this, PlateBlindProperty, width, 0, time, Fades.EaseOut);
        }

        if (style.Exit == NamePlateExit.Slide)
            _ = Fades.Animate(NamePlateShift, TranslateTransform.XProperty, 0, 120 * SideSign, time, Fades.EaseIn);
        else if (style.Exit == NamePlateExit.Drop)
            _ = Fades.Animate(NamePlateShift, TranslateTransform.YProperty, 0, 90, time, Fades.EaseIn);

        return Fades.Fade(NamePlateLayer, NamePlateLayer.Opacity, 0, time, Fades.EaseIn);
    }

    private void ResetPlateMotion()
    {
        Fades.Stop(NamePlateLayer, OpacityProperty);
        Fades.Stop(NamePlateShift, TranslateTransform.XProperty);
        Fades.Stop(NamePlateShift, TranslateTransform.YProperty);
        Fades.Stop(NamePlateScale, ScaleTransform.ScaleXProperty);
        Fades.Stop(this, PlateBlindProperty);
        PlateBlind = -1;
        NamePlateLayer.Opacity = 1;
        NamePlateShift.X = 0;
        NamePlateShift.Y = 0;
        NamePlateScale.ScaleX = 1;
    }

    // ── La imagen de la placa ────────────────────────────────────

    private void ShowPlateMedia(NamePlate plate, NamePlateStyle style)
    {
        // Without a video engine a video plate is the card alone.
        var path = plate.HasImage && File.Exists(plate.ImagePath)
                   && (!NamePlateMedia.IsVideo(plate.ImagePath) || PlatformServices.Video?.Instance is not null)
            ? plate.ImagePath
            : null;

        // On the outer side of the band, or after the words on the right.
        Grid.SetColumn(NamePlateMediaBox, plate.ImageRight ? 3 : 0);
        NamePlateCard.MinHeight = path is null ? 0 : MediaHeight + 28; // the picture and its frame
        NamePlateMediaBox.IsVisible = path is not null;
        NamePlateMediaBox.Margin = path is null || style.BackgroundOpacity > 0
            ? new Thickness(0)
            : plate.ImageRight ? new Thickness(18, 0, 0, 0) : new Thickness(0, 0, 18, 0);

        if (path == _plateMediaPath)
            return;

        StopPlateMedia();
        _plateMediaPath = path;
        if (path is null)
            return;

        if (NamePlateMedia.IsVideo(path))
        {
            ShowPlateVideo(plate, path);
        }
        else if (LoadPlateBitmap(path) is { } bitmap)
        {
            NamePlateImage.Source = bitmap;
        }
        else
        {
            NamePlateMediaBox.IsVisible = false;
            NamePlateCard.MinHeight = 0;
        }
    }

    /// <summary>The picture at the height WPF decodes it (300), without keeping the file open.</summary>
    private static Bitmap? LoadPlateBitmap(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            return Bitmap.DecodeToHeight(stream, 300);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private void StopPlateMedia()
    {
        _plateVideoItem = null;
        _plateVideo?.Stop();
        NamePlateImage.Source = null;
        _plateMediaPath = null;
    }

    // ── El video corto al lado ───────────────────────────────────

    /// <summary>
    /// The plate's own player, apart from the background's: made with the
    /// first video plate this view shows and kept, stopped, between plates. It
    /// lets its player go when the view leaves the screen.
    /// </summary>
    private VlcVideoSurface? _plateVideo;

    private MediaItem? _plateVideoItem;
    private bool _plateVideoPaused;

    /// <summary>For the tests.</summary>
    internal VlcVideoSurface? PlateVideo => _plateVideo;

    /// <summary>Silent, over and over, as WPF's <c>MediaElement</c>.</summary>
    private void ShowPlateVideo(NamePlate plate, string path)
    {
        if (_plateVideo is null)
        {
            // Never seen: it only decodes, and its frames are drawn in the
            // plate's image, which keeps the shape of the video.
            var video = new VlcVideoSurface { IsVisible = false, HoldFade = TimeSpan.Zero };
            video.FrameSourceChanged += (_, frame) =>
            {
                if (_plateVideoItem is not null)
                    NamePlateImage.Source = frame;
            };
            video.FrameWritten += (_, _) => NamePlateImage.InvalidateVisual();
            // Back on the screen after leaving it: it starts again.
            video.AttachedToVisualTree += (_, _) => video.Show(_plateVideoItem);
            NamePlateMediaGrid.Children.Add(video);
            video.SetCovered(_plateVideoPaused);
            _plateVideo = video;
        }

        _plateVideoItem = new MediaItem
        {
            Id = 1,
            Name = plate.Name.Trim(),
            Type = MediaType.Video,
            Path = path,
            EndBehavior = VideoEndBehavior.Loop,
            Muted = true,
        };
        _plateVideo.Show(_plateVideoItem);
    }

    /// <summary>The output switched off: the plate's video waits with the others.</summary>
    internal void PausePlateVideo(bool paused)
    {
        _plateVideoPaused = paused;
        _plateVideo?.SetCovered(paused);
    }

    /// <summary>The window is closing: nothing is left decoding.</summary>
    internal void StopPlateVideo()
    {
        if (_plateVideoItem is not null)
            StopPlateMedia();
    }

    private bool _plateFollowsOverlay;

    /// <summary>
    /// Where the style puts it, and above the «aviso al pie» when that is on, so
    /// neither covers the other. The notice may not have its size yet when it
    /// appears, so the plate also moves whenever the notice changes size.
    /// </summary>
    private void PlaceNamePlate()
    {
        if (!_plateFollowsOverlay)
        {
            _plateFollowsOverlay = true;
            OverlayLayer.SizeChanged += (_, _) =>
            {
                if (NamePlateLayer.IsVisible)
                    PlaceNamePlate();
            };
        }

        var bottom = (double)_plateStyle.MarginBottom;
        if (OverlayLayer.IsVisible && OverlayLayer.Bounds.Height > 0)
            bottom = Math.Max(bottom, OverlayLayer.Bounds.Height + 40);

        var side = _plateStyle.MarginSide;
        NamePlateLayer.Margin = _plateStyle.Align switch
        {
            NamePlateAlign.Right => new Thickness(0, 0, side, bottom),
            NamePlateAlign.Center => new Thickness(0, 0, 0, bottom),
            _ => new Thickness(side, 0, 0, bottom),
        };
    }
}
