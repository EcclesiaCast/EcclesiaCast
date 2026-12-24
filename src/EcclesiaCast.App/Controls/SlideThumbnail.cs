using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.App.Platform;
using EcclesiaCast.Presentation.Rendering;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// The card of a slide in the grid, drawn the way the screen shows it (asked
/// for on 9/12/2026): the words go on the same canvas as the screen's (1920×1080,
/// or the shape of the output with <see cref="FollowsOutput"/>), in the same
/// box, letter and size <see cref="SlideTextFit"/> picks for the projector, so
/// the lines break in the same places; and behind them the song's own
/// background, or the theme's picture or colour.
/// <para>
/// It is not a whole <see cref="SlideView"/>: that one carries the logo, the
/// countdown, the name plate and its video, and a chapter of 150 verses would
/// build all of that 150 times on a modest notebook. This draws only the
/// words, the extra boxes of a sermon and the caption, without the shadow and
/// the outline (blur effects the graphics card redoes for every card). Each
/// card is drawn when the computer is free, so a long song or chapter appears
/// at once and the cards fill in.
/// </para>
/// </summary>
public sealed class SlideThumbnail : Border
{
    public static readonly DependencyProperty SlideProperty =
        DependencyProperty.Register(nameof(Slide), typeof(SlideContent), typeof(SlideThumbnail),
            new PropertyMetadata(null, (d, _) => ((SlideThumbnail)d).QueueRender()));

    /// <summary>The song's (or the Bible's) own background, when it has one: it goes behind the words instead of the theme's.</summary>
    public static readonly DependencyProperty BackdropProperty =
        DependencyProperty.Register(nameof(Backdrop), typeof(ImageSource), typeof(SlideThumbnail),
            new PropertyMetadata(null, (d, _) => ((SlideThumbnail)d).QueueRender()));

    /// <summary>
    /// «Brillo» of the tab of <see cref="Backdrop"/>, −100 to +100: the same
    /// black or white veil the screen draws over it.
    /// </summary>
    public static readonly DependencyProperty BackdropBrightnessProperty =
        DependencyProperty.Register(nameof(BackdropBrightness), typeof(double), typeof(SlideThumbnail),
            new PropertyMetadata(0d, (d, _) => ((SlideThumbnail)d).QueueRender()));

    /// <summary>The tint of the picture behind, its opacity already in the brush; null for none.</summary>
    public static readonly DependencyProperty BackdropTintProperty =
        DependencyProperty.Register(nameof(BackdropTint), typeof(Brush), typeof(SlideThumbnail),
            new PropertyMetadata(null, (d, _) => ((SlideThumbnail)d).QueueRender()));

    public Brush? BackdropTint
    {
        get => (Brush?)GetValue(BackdropTintProperty);
        set => SetValue(BackdropTintProperty, value);
    }

    public double BackdropBrightness
    {
        get => (double)GetValue(BackdropBrightnessProperty);
        set => SetValue(BackdropBrightnessProperty, value);
    }

    public SlideContent? Slide
    {
        get => (SlideContent?)GetValue(SlideProperty);
        set => SetValue(SlideProperty, value);
    }

    public ImageSource? Backdrop
    {
        get => (ImageSource?)GetValue(BackdropProperty);
        set => SetValue(BackdropProperty, value);
    }

    public static readonly DependencyProperty CanvasShapeProperty =
        DependencyProperty.Register(nameof(CanvasShape), typeof(SlideCanvas), typeof(SlideThumbnail),
            new PropertyMetadata(SlideCanvas.Design, (d, e) => ((SlideThumbnail)d).UseShape((SlideCanvas)e.NewValue)));

    /// <summary>A shape given by a designer (tanda U), instead of following the output.</summary>
    public SlideCanvas CanvasShape
    {
        get => (SlideCanvas)GetValue(CanvasShapeProperty);
        set => SetValue(CanvasShapeProperty, value);
    }

    /// <summary>The canvas the card is drawn on: 1920×1080, or the shape of the output.</summary>
    private SlideCanvas _shape = SlideCanvas.Design;

    private double CanvasWidth => _shape.Width;
    private double CanvasHeight => _shape.Height;

    private bool _followsOutput;

    /// <summary>
    /// The card takes the shape of the output (an LED screen, the floating
    /// window, the monitor), as the grid of the main window does. The cards of
    /// the designers keep the 1920×1080 of the designs.
    /// </summary>
    public bool FollowsOutput
    {
        get => _followsOutput;
        set
        {
            if (_followsOutput == value)
                return;
            _followsOutput = value;
            if (!value)
                OutputCanvas.Main.Changed -= OnOutputCanvasChanged;
            else if (IsLoaded)
                OutputCanvas.Main.Changed += OnOutputCanvasChanged;
            UseShape(value ? OutputCanvas.Main.Current : SlideCanvas.Design);
        }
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

    private static readonly Brush DefaultBackground = Frozen(new SolidColorBrush(Color.FromRgb(0x10, 0x14, 0x1E)));

    /// <summary>
    /// The «CheckerBrush» of the Themes window («Probar sobre: Tablero»), with
    /// the squares as big for the slide as they look there: 24 across.
    /// </summary>
    private static readonly Brush NoBackground = Frozen(new DrawingBrush
    {
        TileMode = TileMode.Tile,
        Viewport = new Rect(0, 0, 80, 80),
        ViewportUnits = BrushMappingMode.Absolute,
        Stretch = Stretch.None,
        Drawing = new DrawingGroup
        {
            Children =
            {
                new GeometryDrawing(new SolidColorBrush(Color.FromRgb(0x19, 0x1C, 0x24)), null, new RectangleGeometry(new Rect(0, 0, 80, 80))),
                new GeometryDrawing(new SolidColorBrush(Color.FromRgb(0x20, 0x24, 0x2E)), null, new GeometryGroup
                {
                    Children = { new RectangleGeometry(new Rect(0, 0, 40, 40)), new RectangleGeometry(new Rect(40, 40, 40, 40)) },
                }),
            },
        },
    });

    private readonly Grid _canvas = new() { Width = SlideCanvas.DesignWidth, Height = SlideCanvas.DesignHeight, ClipToBounds = true };
    private bool _queued;

    public SlideThumbnail()
    {
        Child = new Viewbox { Stretch = Stretch.Uniform, Child = _canvas };
        Loaded += (_, _) =>
        {
            if (_followsOutput)
            {
                OutputCanvas.Main.Changed -= OnOutputCanvasChanged;
                OutputCanvas.Main.Changed += OnOutputCanvasChanged;
                UseShape(OutputCanvas.Main.Current);
            }
            DrawNowOrQueue();
        };
        Unloaded += (_, _) => OutputCanvas.Main.Changed -= OnOutputCanvasChanged;
        IsVisibleChanged += (_, _) => QueueRender();
    }

    // ── Sin pestañeo ─────────────────────────────────────────────

    /// <summary>What the cards drawn lately showed (bounded): a card made again with the same is drawn at once.</summary>
    private static readonly HashSet<string> Drawn = [];

    private static int _drawNowLeft;
    private static bool _drawNowReset;

    /// <summary>
    /// After moving, duplicating or deleting a slide the grid is made again
    /// and every card is new: drawn later, each one showed empty for an
    /// instant and the grid blinked (prueba 16, 10/12/2026). A card that shows
    /// exactly what a card drawn before showed is drawn right away, before the
    /// screen is painted; only a few each time, so a long chapter opened again
    /// does not hold the program up. The rest fill in as before.
    /// </summary>
    private void DrawNowOrQueue()
    {
        if (!IsVisible || KeyOf(Slide, Backdrop, _shape) is not { } key || !Drawn.Contains(key) || !TakeDrawNow())
        {
            QueueRender();
            return;
        }

        DrawSlide();
    }

    private bool TakeDrawNow()
    {
        if (!_drawNowReset)
        {
            _drawNowReset = true;
            _drawNowLeft = 48;
            Dispatcher.BeginInvoke(() => _drawNowReset = false, DispatcherPriority.Background);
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
    private static string? KeyOf(SlideContent? slide, ImageSource? backdrop, SlideCanvas shape)
    {
        if (slide is null)
            return null;
        try
        {
            return System.Text.Json.JsonSerializer.Serialize(slide) + "|" + backdrop + "|" + shape.Width + "x" + shape.Height;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// One drawing per change, when the computer has nothing more urgent. A
    /// hidden card (a page of a presentation shows its picture instead) is
    /// not drawn at all.
    /// </summary>
    private void QueueRender()
    {
        if (_queued || !IsLoaded || !IsVisible)
            return;

        _queued = true;
        Dispatcher.BeginInvoke(() =>
        {
            _queued = false;
            DrawSlide();
        }, DispatcherPriority.Background);
    }

    /// <summary>
    /// Draws the card now. Only the screens bench uses it: it never runs the
    /// dispatcher, so the drawing a card queues would never come.
    /// </summary>
    public void DrawNow() => DrawSlide();

    private void DrawSlide()
    {
        _canvas.Children.Clear();
        var slide = Slide;
        Remember(KeyOf(slide, Backdrop, _shape));
        var theme = slide?.Theme ?? SlideTheme.Fallback;
        var over = slide?.Override;

        // Behind the words: the song's own background (on the screen it covers
        // the theme's picture and colour), or the theme's picture, or its colour.
        // With nothing of its own (a song without a background, on a
        // transparent theme) the card shows the checkerboard of «sin fondo»
        // of the Themes window, not a plain black.
        var picture = Backdrop ?? ThemePicture(theme.BackgroundImagePath);
        _canvas.Background = Backdrop is null && !theme.TransparentBackground
            ? SlideDecor.Background(theme, DefaultBackground)
            : picture is null ? NoBackground : DefaultBackground;
        if (picture is not null)
            _canvas.Children.Add(new Image { Source = picture, Stretch = Stretch.UniformToFill });
        if (Backdrop is not null && EcclesiaCast.Core.Media.MediaTabRule.VeilOpacity(BackdropBrightness) > 0.001)
        {
            _canvas.Children.Add(new Rectangle
            {
                Width = CanvasWidth,
                Height = CanvasHeight,
                Fill = BackdropBrightness < 0 ? Brushes.Black : Brushes.White,
                Opacity = EcclesiaCast.Core.Media.MediaTabRule.VeilOpacity(BackdropBrightness),
            });
        }
        if (Backdrop is not null && BackdropTint is { } tint)
            _canvas.Children.Add(new Rectangle { Width = CanvasWidth, Height = CanvasHeight, Fill = tint });
        if (theme.BackgroundDim > 0)
            _canvas.Children.Add(new Rectangle { Fill = Brushes.Black, Opacity = Math.Clamp(theme.BackgroundDim, 0, 1) });

        if (slide is null)
            return;

        var textCase = over?.Case ?? theme.TextCase;
        var main = SlideTextFit.ApplyCase(slide.MainText, textCase);
        var secondary = SlideTextFit.ApplyCase(slide.SecondaryText, textCase);
        var fit = SlideTextFit.Fit(WpfTextMetrics.Instance, slide, main, secondary, VisualTreeHelper.GetDpi(this).PixelsPerDip, _shape);

        var alignH = over?.AlignH ?? theme.AlignH;
        var alignV = over?.AlignV ?? theme.AlignV;
        var textAlignment = alignH switch
        {
            HAlign.Left => TextAlignment.Left,
            HAlign.Right => TextAlignment.Right,
            _ => TextAlignment.Center,
        };
        var fontFamily = new FontFamily(over?.FontFamily ?? theme.FontFamily);
        var bold = over?.Bold ?? theme.Bold;
        var italic = over?.Italic ?? theme.Italic;
        var foreground = BrushFromHex(over?.TextColor ?? theme.TextColor, Brushes.White);
        var wrapping = (over?.FitToWidth ?? theme.FitToWidth) ? TextWrapping.NoWrap : TextWrapping.Wrap;

        // The words go in a card (a sermon design's box behind them and its
        // side bar), as on the screen: SlideView's MainCard.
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
        SlideDecor.Dress(card, over?.Fill, over?.Bar, place, fit.FontSize);

        var mainText = new TextBlock
        {
            Text = main ?? string.Empty,
            FontFamily = fontFamily,
            FontSize = fit.FontSize,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            FontStyle = italic ? FontStyles.Italic : FontStyles.Normal,
            Foreground = foreground,
            TextAlignment = textAlignment,
            TextWrapping = wrapping,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextDecorations = Decorations(over),
        };
        if (slide.Emphasis.Count > 0 && main is { } shown && shown.Length == slide.MainText.Length)
        {
            EmphasisRuns.Fill(mainText.Inlines, shown, slide.Emphasis, EmphasisLook.Of(theme, over), bold,
                over?.TextColor ?? theme.TextColor);
        }
        if (over?.LineSpacing is double spacing && spacing > 0)
        {
            mainText.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            mainText.LineHeight = fit.FontSize * spacing;
        }

        stack.Children.Add(WithBands(mainText, theme));

        if (place == BarPlace.Under && SlideDecor.Brush(over?.Bar) is { } rule)
            stack.Children.Add(SlideDecor.Rule(rule, fit.FontSize, alignH));

        if (!string.IsNullOrEmpty(secondary))
        {
            var matches = theme.SecondaryMatchesPrimary;
            var second = new TextBlock
            {
                Text = secondary,
                FontFamily = fontFamily,
                FontSize = Math.Max(20, fit.FontSize * (matches ? 1.0 : theme.SecondaryScale)),
                FontWeight = matches && bold ? FontWeights.SemiBold : FontWeights.Normal,
                FontStyle = (matches ? italic : theme.SecondaryItalic) ? FontStyles.Italic : FontStyles.Normal,
                Foreground = matches ? foreground : BrushFromHex(theme.SecondaryColor, Brushes.LightSteelBlue),
                TextAlignment = textAlignment,
                TextWrapping = wrapping,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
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
                var holder = SlideDecor.Box(placed, fontFamily, textCase);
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

    private void AddElements(SlideOverride? over, bool behind)
    {
        if (over is null || over.FreeElements.Count == 0)
            return;

        var layer = new Canvas();
        SlideDecor.AddElements(layer, over.FreeElements, behind, _shape);
        _canvas.Children.Add(layer);
    }

    /// <summary>
    /// A text with the theme's bands behind each line (Temas → «Franjas»),
    /// drawn once the text is laid out, as the screen draws them: the card of
    /// «Franjas blancas» used to show the black letters with no band at all.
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
        if (text.ActualWidth <= 0 || string.IsNullOrEmpty(text.Text))
            return;

        IReadOnlyList<BandBox> lines;
        try
        {
            lines = LineBandLayout.Lines(SlideView.LetterBoxes(text, canvas));
        }
        catch (InvalidOperationException)
        {
            return; // not laid out yet: SizeChanged comes back
        }

        // The edges of the screen, in the canvas's coordinates.
        var origin = canvas.TranslatePoint(new Point(0, 0), _canvas);
        var brush = BrushFromHex(theme.LineBandColor, Brushes.Black).Clone();
        brush.Opacity = Math.Clamp(theme.LineBandOpacity, 0, 1);
        brush.Freeze();
        foreach (var band in LineBandLayout.Bands(lines, theme.LineBand, text.FontSize, -origin.X, CanvasWidth - origin.X))
        {
            var rect = new Rectangle { Width = band.Width, Height = band.Height, Fill = brush };
            Canvas.SetLeft(rect, band.X);
            Canvas.SetTop(rect, band.Y);
            canvas.Children.Add(rect);
        }
    }

    /// <summary>The song's title (or the reference) in its corner, as on the screen.</summary>
    private static Grid Caption(SlideTheme theme, string caption) => new()
    {
        Margin = new Thickness(theme.MarginHorizontal, theme.MarginVertical * 0.5,
            theme.MarginHorizontal, theme.MarginVertical * 0.5),
        Children =
        {
            new TextBlock
            {
                Text = caption,
                FontFamily = new FontFamily(theme.CaptionFontFamily ?? theme.FontFamily),
                FontSize = theme.CaptionFontSize,
                Foreground = BrushFromHex(theme.CaptionColor, Brushes.LightSteelBlue),
                HorizontalAlignment = theme.CaptionPosition switch
                {
                    CaptionPosition.TopLeft or CaptionPosition.BottomLeft => HorizontalAlignment.Left,
                    CaptionPosition.TopCenter or CaptionPosition.BottomCenter => HorizontalAlignment.Center,
                    _ => HorizontalAlignment.Right,
                },
                VerticalAlignment = SlideTextFit.IsCaptionOnTop(theme.CaptionPosition)
                    ? VerticalAlignment.Top
                    : VerticalAlignment.Bottom,
            },
        },
    };

    private static TextDecorationCollection? Decorations(SlideOverride? over)
    {
        var underline = over?.Underline ?? false;
        var strikethrough = over?.Strikethrough ?? false;
        if (!underline && !strikethrough)
            return null;

        var decorations = new TextDecorationCollection();
        if (underline)
            decorations.Add(TextDecorations.Underline);
        if (strikethrough)
            decorations.Add(TextDecorations.Strikethrough);
        return decorations;
    }

    // ── La imagen del tema, leída una vez y chica ────────────────

    private static readonly Dictionary<string, ImageSource?> ThemePictures = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The theme's picture at the width of a big card, read once for every
    /// card that shows it: a chapter of 150 verses does not read the 4K file
    /// 150 times.
    /// </summary>
    private static ImageSource? ThemePicture(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;
        if (ThemePictures.TryGetValue(path, out var known))
            return known;

        ImageSource? picture = null;
        if (File.Exists(path))
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(path);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 480;
                bitmap.EndInit();
                if (bitmap.CanFreeze)
                    bitmap.Freeze();
                picture = bitmap;
            }
            catch
            {
                // An unreadable file: the theme's colour, as on the screen.
            }
        }

        ThemePictures[path] = picture;
        return picture;
    }

    private static Brush BrushFromHex(string? hex, Brush fallback)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return fallback;

        try
        {
            return Frozen(new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)));
        }
        catch (FormatException)
        {
            return fallback;
        }
    }

    private static Brush Frozen(Brush brush)
    {
        brush.Freeze();
        return brush;
    }
}
