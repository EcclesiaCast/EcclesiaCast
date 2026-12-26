using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Rendering;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The card of a slide in the grid, drawn the way the screen shows it: the
/// WPF <c>SlideThumbnail</c>. The words go on the same 1920×1080 canvas, in
/// the same box, letter and size <see cref="SlideTextFit"/> picks for the
/// projector (or on the shape of the output, <see cref="FollowsOutput"/>), so the lines break in the same places; and behind them the
/// song's own background (with the veil of its tab's «Brillo»), or the theme's
/// picture or colour, and its dimmer.
/// <para>
/// It is not a whole <see cref="SlideView"/>: that one carries the logo, the
/// countdown, the name plate and its video, and a chapter of 150 verses would
/// build all of that 150 times. This draws only the words, the extra boxes of
/// a sermon and the caption, without the shadow and the outline.
/// </para>
/// </summary>
public sealed class SlideThumbnail : Border
{
    public static readonly StyledProperty<SlideContent?> SlideProperty =
        AvaloniaProperty.Register<SlideThumbnail, SlideContent?>(nameof(Slide));

    /// <summary>The song's (or the Bible's) own background, when it has one: it goes behind the words instead of the theme's.</summary>
    public static readonly StyledProperty<IImage?> BackdropProperty =
        AvaloniaProperty.Register<SlideThumbnail, IImage?>(nameof(Backdrop));

    /// <summary>«Brillo» of the tab of <see cref="Backdrop"/>, −100 to +100: the same black or white veil the screen draws over it.</summary>
    public static readonly StyledProperty<double> BackdropBrightnessProperty =
        AvaloniaProperty.Register<SlideThumbnail, double>(nameof(BackdropBrightness));

    public SlideContent? Slide { get => GetValue(SlideProperty); set => SetValue(SlideProperty, value); }

    public IImage? Backdrop { get => GetValue(BackdropProperty); set => SetValue(BackdropProperty, value); }

    public double BackdropBrightness { get => GetValue(BackdropBrightnessProperty); set => SetValue(BackdropBrightnessProperty, value); }

    /// <summary>The slide's own background, when it has one: it goes instead of <see cref="Backdrop"/>.</summary>
    public static readonly StyledProperty<IImage?> OwnBackdropProperty =
        AvaloniaProperty.Register<SlideThumbnail, IImage?>(nameof(OwnBackdrop));

    /// <summary>The tint of the picture behind, as «#AARRGGBB» with its opacity already in it; null for none.</summary>
    public static readonly StyledProperty<string?> BackdropTintProperty =
        AvaloniaProperty.Register<SlideThumbnail, string?>(nameof(BackdropTint));

    /// <summary>
    /// The card takes the shape of the output (an LED screen, the floating
    /// window, the monitor), as the grid of the main window does. The cards of
    /// the designers keep the 1920×1080 of the designs, or <see cref="CanvasShape"/>.
    /// </summary>
    public static readonly StyledProperty<bool> FollowsOutputProperty =
        AvaloniaProperty.Register<SlideThumbnail, bool>(nameof(FollowsOutput));

    /// <summary>A shape given by a designer (tanda U), instead of following the output.</summary>
    public static readonly StyledProperty<SlideCanvas> CanvasShapeProperty =
        AvaloniaProperty.Register<SlideThumbnail, SlideCanvas>(nameof(CanvasShape), SlideCanvas.Design);

    public SlideCanvas CanvasShape { get => GetValue(CanvasShapeProperty); set => SetValue(CanvasShapeProperty, value); }

    public IImage? OwnBackdrop { get => GetValue(OwnBackdropProperty); set => SetValue(OwnBackdropProperty, value); }

    public string? BackdropTint { get => GetValue(BackdropTintProperty); set => SetValue(BackdropTintProperty, value); }

    public bool FollowsOutput { get => GetValue(FollowsOutputProperty); set => SetValue(FollowsOutputProperty, value); }

    /// <summary>The picture behind the words: the slide's own, or the song's.</summary>
    private IImage? ShownBackdrop => OwnBackdrop ?? Backdrop;

    /// <summary>The canvas the card is drawn on: 1920×1080, or the shape of the output.</summary>
    private SlideCanvas _shape = SlideCanvas.Design;

    private double CanvasWidth => _shape.Width;
    private double CanvasHeight => _shape.Height;

    /// <summary>Listens only while on a screen: the output lives as long as the program.</summary>
    private void FollowOutput(bool listen)
    {
        OutputCanvas.Main.Changed -= OnOutputCanvasChanged;
        if (listen && FollowsOutput)
            OutputCanvas.Main.Changed += OnOutputCanvasChanged;
        UseShape(FollowsOutput ? OutputCanvas.Main.Current : CanvasShape);
    }

    private void OnOutputCanvasChanged(object? sender, EventArgs e) => UseShape(OutputCanvas.Main.Current);

    private void UseShape(SlideCanvas shape)
    {
        if (shape == _shape)
            return;

        _shape = shape;
        _canvas.Width = shape.Width;
        _canvas.Height = shape.Height;
        QueueRender();
    }

    private static readonly IBrush DefaultBackground = new SolidColorBrush(Color.FromRgb(0x10, 0x14, 0x1E));

    /// <summary>
    /// The «CheckerBrush» of the Themes window («Probar sobre: Tablero»), with
    /// the squares as big for the slide as they look there: 24 across.
    /// </summary>
    private static readonly IBrush NoBackground = CheckerBoard();

    private readonly Grid _canvas = new() { Width = SlideCanvas.DesignWidth, Height = SlideCanvas.DesignHeight, ClipToBounds = true };
    private bool _queued;

    public SlideThumbnail()
    {
        // The card (the button) takes the mouse: a click, a drag and a tooltip are its.
        IsHitTestVisible = false;
        Child = new Viewbox { Stretch = Stretch.Uniform, Child = _canvas };
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        FollowOutput(listen: true);
        DrawNowOrQueue();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        OutputCanvas.Main.Changed -= OnOutputCanvasChanged;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SlideProperty || change.Property == BackdropProperty
            || change.Property == BackdropBrightnessProperty || change.Property == IsVisibleProperty
            || change.Property == OwnBackdropProperty || change.Property == BackdropTintProperty)
            QueueRender();
        else if (change.Property == FollowsOutputProperty || change.Property == CanvasShapeProperty)
            FollowOutput(listen: IsAttachedToVisualTree());
    }

    // ── Sin pestañeo, y sin trabar una lista larga ───────────────

    /// <summary>What the cards drawn lately showed (bounded): a card made again with the same is drawn at once.</summary>
    private static readonly HashSet<string> Drawn = [];

    private static int _drawNowLeft;
    private static bool _drawNowReset;

    /// <summary>
    /// As WPF's: after moving, duplicating or deleting a slide the grid is
    /// made again and every card is new; one that shows exactly what a card
    /// drawn before showed is drawn right away, so the grid does not blink.
    /// Only a few each time (48), so a chapter of 150 verses opened again does
    /// not hold the window up; the rest, and every new card, are drawn when
    /// the computer is free, one after the other.
    /// </summary>
    private void DrawNowOrQueue()
    {
        if (!IsVisible || Key() is not { } key || !Drawn.Contains(key) || !TakeDrawNow())
        {
            QueueRender();
            return;
        }

        DrawSlide();
    }

    private static bool TakeDrawNow()
    {
        if (!_drawNowReset)
        {
            _drawNowReset = true;
            _drawNowLeft = 48;
            Dispatcher.UIThread.Post(() => _drawNowReset = false, DispatcherPriority.Background);
        }

        if (_drawNowLeft <= 0)
            return false;
        _drawNowLeft--;
        return true;
    }

    private static void Remember(string? key)
    {
        if (key is null)
            return;
        if (Drawn.Count > 3000)
            Drawn.Clear();
        Drawn.Add(key);
    }

    /// <summary>Everything that changes the drawing of a card, as text; null when it cannot be read.</summary>
    private string? Key()
    {
        var slide = Slide;
        var backdrop = ShownBackdrop;
        if (slide is null)
            return null;
        try
        {
            // The picture by its identity: the same object is the same picture.
            var picture = backdrop is null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(backdrop);
            return System.Text.Json.JsonSerializer.Serialize(slide) + "|" + picture + "|" + BackdropBrightness
                   + "|" + BackdropTint + "|" + _shape.Width + "x" + _shape.Height;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// One drawing per change, when the computer has nothing more urgent. A
    /// hidden card (a page of a presentation shows its picture instead; a
    /// card of the previous or next chapter, only its words) is not drawn at all.
    /// </summary>
    private void QueueRender()
    {
        if (_queued || !IsAttachedToVisualTree() || !IsVisible)
            return;

        _queued = true;
        Dispatcher.UIThread.Post(() =>
        {
            _queued = false;
            DrawSlide();
        }, DispatcherPriority.Background);
    }

    private bool IsAttachedToVisualTree() => VisualRoot is not null;

    /// <summary>The drawn canvas, for the tests and the benches.</summary>
    internal Panel Layers => _canvas;

    /// <summary>Draws the card again now (the tests and the benches do not wait for the computer to be free).</summary>
    internal void Redraw() => DrawSlide();

    private void DrawSlide()
    {
        _canvas.Children.Clear();
        var slide = Slide;
        Remember(Key());
        var theme = slide?.Theme ?? SlideTheme.Fallback;
        var over = slide?.Override;
        var style = new SlideStyle(slide);

        // Behind the words: the song's own background (on the screen it covers
        // the theme's picture and colour), or the theme's picture, or its colour.
        // With nothing of its own (a song without a background, on a
        // transparent theme) the card shows the checkerboard of «sin fondo»
        // of the Themes window, not a plain black.
        var backdrop = ShownBackdrop;
        IImage? picture = backdrop ?? ThemePicture(theme.BackgroundImagePath);
        _canvas.Background = backdrop is null && !theme.TransparentBackground
            ? BackgroundBrush.Of(theme, DefaultBackground, CanvasWidth / CanvasHeight)
            : picture is null ? NoBackground : DefaultBackground;
        if (picture is not null)
            _canvas.Children.Add(new Image { Source = picture, Stretch = Stretch.UniformToFill });
        if (ShownBackdrop is not null && MediaTabRule.VeilOpacity(BackdropBrightness) > 0.001)
        {
            var veil = new Rectangle { Width = CanvasWidth, Height = CanvasHeight };
            BrightnessVeil.Apply(veil, BackdropBrightness);
            _canvas.Children.Add(veil);
        }

        if (ShownBackdrop is not null && ThumbnailDecor.Brush(BackdropTint) is { } tint)
            _canvas.Children.Add(new Rectangle { Width = CanvasWidth, Height = CanvasHeight, Fill = tint });

        if (theme.BackgroundDim > 0)
            _canvas.Children.Add(new Rectangle { Fill = Brushes.Black, Opacity = Math.Clamp(theme.BackgroundDim, 0, 1) });

        if (slide is null)
            return;

        var main = SlideTextFit.ApplyCase(slide.MainText, style.Case);
        var secondary = SlideTextFit.ApplyCase(slide.SecondaryText, style.Case);
        var fit = SlideTextFit.Fit(AvaloniaTextMetrics.Current, slide, main, secondary, 1.0, _shape);

        var alignH = style.AlignH;
        var alignV = style.AlignV;
        var textAlignment = alignH switch
        {
            HAlign.Left => TextAlignment.Left,
            HAlign.Right => TextAlignment.Right,
            _ => TextAlignment.Center,
        };
        var foreground = ThumbnailDecor.Brush(style.TextColor) ?? Brushes.White;
        var wrapping = style.FitToWidth ? TextWrapping.NoWrap : TextWrapping.Wrap;
        var lineHeight = style.LineSpacing is double spacing && spacing > 0 ? fit.FontSize * spacing : double.NaN;

        // Right or centred, a wrapped line must not end in its space (WPF
        // leaves it out when aligning; Avalonia counts it).
        var matches = theme.SecondaryMatchesPrimary;
        var secondarySize = style.SecondarySize(fit.FontSize);
        if (wrapping == TextWrapping.Wrap && alignH != HAlign.Left)
        {
            var metrics = AvaloniaTextMetrics.Current;
            if (main is not null)
                main = metrics.BreakWhereWrapped(main, style.FontFamily, style.Weight, style.Italic,
                    fit.FontSize, fit.Width, double.IsNaN(lineHeight) ? null : lineHeight, EmphasisRuns.Of(slide, main));
            if (secondary is not null)
                secondary = metrics.BreakWhereWrapped(secondary, style.FontFamily,
                    matches ? style.Weight : SlideTextFit.NormalWeight,
                    matches ? style.Italic : theme.SecondaryItalic,
                    secondarySize, fit.Width, null);
        }

        // The words go in a card (a sermon design's box behind them and its
        // side bar), as on the screen.
        var stack = new StackPanel();
        var card = new Border
        {
            Child = stack,
            HorizontalAlignment = alignH switch
            {
                HAlign.Left => HorizontalAlignment.Left,
                HAlign.Right => HorizontalAlignment.Right,
                _ => HorizontalAlignment.Center,
            },
            VerticalAlignment = alignV switch
            {
                VAlign.Top => VerticalAlignment.Top,
                VAlign.Bottom => VerticalAlignment.Bottom,
                _ => VerticalAlignment.Center,
            },
        };
        var place = over?.BarPlace ?? BarPlace.None;
        ThumbnailDecor.Dress(card, over?.Fill, over?.Bar, place, fit.FontSize);

        var mainText = new TextBlock
        {
            Text = main ?? string.Empty,
            FontSize = fit.FontSize,
            Foreground = foreground,
            TextAlignment = textAlignment,
            TextWrapping = wrapping,
            HorizontalAlignment = HorizontalAlignment.Center,
            ClipToBounds = false,
            TextDecorations = Decorations(style),
        };
        var face = AvaloniaFontCatalog.Current.Face(style.FontFamily, style.Weight, style.Italic);
        face.ApplyTo(mainText);
        if (EmphasisRuns.Of(slide, main) is { } emphasis)
            EmphasisRuns.Fill(mainText, main!, emphasis, slide);
        if (!double.IsNaN(lineHeight))
        {
            mainText.LineHeight = lineHeight;
            var shift = face.WpfBaselineShift(fit.FontSize, lineHeight);
            if (shift != 0)
                mainText.RenderTransform = new TranslateTransform(0, shift);
        }

        stack.Children.Add(WithBands(mainText, theme));

        if (place == BarPlace.Under && ThumbnailDecor.Brush(over?.Bar) is { } rule)
            stack.Children.Add(ThumbnailDecor.Rule(rule, fit.FontSize, alignH));

        if (!string.IsNullOrEmpty(secondary))
        {
            var second = new TextBlock
            {
                Text = secondary,
                FontSize = secondarySize,
                Foreground = matches ? foreground : ThumbnailDecor.Brush(theme.SecondaryColor) ?? Brushes.LightSteelBlue,
                TextAlignment = textAlignment,
                TextWrapping = wrapping,
                HorizontalAlignment = HorizontalAlignment.Center,
                ClipToBounds = false,
            };
            AvaloniaFontCatalog.Current.Face(style.FontFamily, matches && style.Bold ? SlideTextFit.BoldWeight : SlideTextFit.NormalWeight,
                matches ? style.Italic : theme.SecondaryItalic).ApplyTo(second);
            var host = WithBands(second, theme);
            host.Margin = new Thickness(0, SlideTextFit.SecondarySpacing, 0, 0);
            stack.Children.Add(host);
        }

        AddElements(over, behind: true);
        _canvas.Children.Add(new Grid
        {
            Margin = new Thickness(fit.Margin.Left, fit.Margin.Top, fit.Margin.Right, fit.Margin.Bottom),
            Children = { card },
        });

        if (over?.TextBoxes is { Count: > 0 } boxes)
        {
            var layer = new Canvas();
            foreach (var box in boxes)
            {
                var placed = _shape.Place(box);
                var holder = ThumbnailDecor.Box(placed, style.FontFamily, style.Case);
                Canvas.SetLeft(holder, placed.X);
                Canvas.SetTop(holder, placed.Y);
                layer.Children.Add(holder);
            }

            _canvas.Children.Add(layer);
        }

        AddElements(over, behind: false);
        if (theme.ShowCaption && !string.IsNullOrEmpty(slide.Caption))
            _canvas.Children.Add(Caption(theme, slide.Caption));
    }

    /// <summary>The slide's pictures and shapes, behind the words or in front of them.</summary>
    private void AddElements(SlideOverride? over, bool behind)
    {
        if (over is null || over.FreeElements.Count == 0)
            return;

        var layer = new Canvas();
        ThumbnailDecor.AddElements(layer, over.FreeElements, behind, _shape);
        _canvas.Children.Add(layer);
    }

    /// <summary>
    /// A text with the theme's bands behind each line (Temas → «Franjas»),
    /// drawn once the text is laid out, as the screen draws them.
    /// </summary>
    private Grid WithBands(TextBlock text, SlideTheme theme)
    {
        var host = new Grid { HorizontalAlignment = HorizontalAlignment.Center };
        if (theme.LineBand == LineBand.None)
        {
            host.Children.Add(text);
            return host;
        }

        var bands = new Canvas { IsHitTestVisible = false };
        host.Children.Add(bands);
        host.Children.Add(text);
        text.SizeChanged += (_, _) => DrawBands(bands, text, theme);
        return host;
    }

    private void DrawBands(Canvas canvas, TextBlock text, SlideTheme theme)
    {
        canvas.Children.Clear();
        if (text.Bounds.Width <= 0 || (string.IsNullOrEmpty(text.Text) && text.Inlines is not { Count: > 0 }))
            return;

        var lines = LineBandLayout.Lines(LineBoxes(text, canvas));

        // The edges of the screen, in the canvas's coordinates.
        var origin = canvas.TranslatePoint(new Point(0, 0), _canvas) ?? default;
        var color = Color.TryParse(theme.LineBandColor, out var parsed) ? parsed : Colors.Black;
        var brush = new SolidColorBrush(color, Math.Clamp(theme.LineBandOpacity, 0, 1));
        foreach (var band in LineBandLayout.Bands(lines, theme.LineBand, text.FontSize, -origin.X, CanvasWidth - origin.X))
        {
            var rect = new Rectangle { Width = band.Width, Height = band.Height, Fill = brush };
            Canvas.SetLeft(rect, band.X);
            Canvas.SetTop(rect, band.Y);
            canvas.Children.Add(rect);
        }
    }

    /// <summary>The box of the words of every line of the text, in the canvas's coordinates.</summary>
    private static IEnumerable<BandBox> LineBoxes(TextBlock text, Visual canvas)
    {
        var top = text.Padding.Top;
        foreach (var line in text.TextLayout.TextLines)
        {
            var left = text.Padding.Left + line.Start;
            if (line.Width > 0 && text.TranslatePoint(new Point(left, top), canvas) is { } corner)
                yield return new BandBox(corner.X, corner.Y, line.Width, line.Height);
            top += line.Height;
        }
    }

    /// <summary>The song's title (or the reference) in its corner, as on the screen.</summary>
    private static Grid Caption(SlideTheme theme, string caption)
    {
        var text = new TextBlock
        {
            Text = caption,
            FontSize = theme.CaptionFontSize,
            Foreground = ThumbnailDecor.Brush(theme.CaptionColor) ?? Brushes.LightSteelBlue,
            ClipToBounds = false,
            HorizontalAlignment = theme.CaptionPosition switch
            {
                CaptionPosition.TopLeft or CaptionPosition.BottomLeft => HorizontalAlignment.Left,
                CaptionPosition.TopCenter or CaptionPosition.BottomCenter => HorizontalAlignment.Center,
                _ => HorizontalAlignment.Right,
            },
            VerticalAlignment = SlideTextFit.IsCaptionOnTop(theme.CaptionPosition)
                ? VerticalAlignment.Top
                : VerticalAlignment.Bottom,
        };
        AvaloniaFontCatalog.Current.Face(theme.CaptionFontFamily ?? theme.FontFamily, SlideTextFit.NormalWeight, false).ApplyTo(text);
        return new Grid
        {
            Margin = new Thickness(theme.MarginHorizontal, theme.MarginVertical * 0.5,
                theme.MarginHorizontal, theme.MarginVertical * 0.5),
            Children = { text },
        };
    }

    private static TextDecorationCollection? Decorations(SlideStyle style)
    {
        if (!style.Underline && !style.Strikethrough)
            return null;

        var decorations = new TextDecorationCollection();
        if (style.Underline)
            decorations.AddRange(TextDecorations.Underline);
        if (style.Strikethrough)
            decorations.AddRange(TextDecorations.Strikethrough);
        return decorations;
    }

    // ── La imagen del tema, leída una vez y chica ────────────────

    private static readonly Dictionary<string, IImage?> ThemePictures = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The theme's picture at the width of a big card, read once for every card
    /// that shows it: a chapter of 150 verses does not read the 4K file 150 times.
    /// </summary>
    private static IImage? ThemePicture(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;
        if (ThemePictures.TryGetValue(path, out var known) && (known is not null || !File.Exists(path)))
            return known;

        IImage? picture = null;
        if (File.Exists(path))
        {
            try
            {
                using var stream = File.OpenRead(path);
                picture = Bitmap.DecodeToWidth(stream, 480);
            }
            catch
            {
                // An unreadable file: the theme's colour, as on the screen.
            }
        }

        ThemePictures[path] = picture;
        return picture;
    }

    private static IBrush CheckerBoard()
    {
        var drawing = new DrawingGroup();
        drawing.Children.Add(new GeometryDrawing
        {
            Brush = new SolidColorBrush(Color.FromRgb(0x19, 0x1C, 0x24)),
            Geometry = new RectangleGeometry(new Rect(0, 0, 80, 80)),
        });
        drawing.Children.Add(new GeometryDrawing
        {
            Brush = new SolidColorBrush(Color.FromRgb(0x20, 0x24, 0x2E)),
            Geometry = new GeometryGroup
            {
                Children = { new RectangleGeometry(new Rect(0, 0, 40, 40)), new RectangleGeometry(new Rect(40, 40, 40, 40)) },
            },
        });
        return new DrawingBrush(drawing)
        {
            TileMode = TileMode.Tile,
            DestinationRect = new RelativeRect(0, 0, 80, 80, RelativeUnit.Absolute),
            SourceRect = new RelativeRect(0, 0, 80, 80, RelativeUnit.Absolute),
            Stretch = Stretch.None,
        };
    }
}
