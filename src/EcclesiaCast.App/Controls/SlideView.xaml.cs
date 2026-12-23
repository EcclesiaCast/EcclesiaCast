using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Logos;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// Renders a slide (text + optional caption and secondary version) styled by
/// its theme and per-slide overrides, with the current output state. Used at
/// full size by the output window and scaled down by the previews.
/// </summary>
public partial class SlideView : UserControl
{
    public static readonly DependencyProperty SlideProperty =
        DependencyProperty.Register(nameof(Slide), typeof(SlideContent), typeof(SlideView),
            new PropertyMetadata(null, (d, _) => ((SlideView)d).OnSlideChanged()));

    public static readonly DependencyProperty StateProperty =
        DependencyProperty.Register(nameof(State), typeof(OutputState), typeof(SlideView),
            new PropertyMetadata(OutputState.Content, (d, e) => ((SlideView)d).OnStateChanged((OutputState)e.OldValue)));

    public static readonly DependencyProperty AnimateTransitionsProperty =
        DependencyProperty.Register(nameof(AnimateTransitions), typeof(bool), typeof(SlideView),
            new PropertyMetadata(false));

    public static readonly DependencyProperty OverlayProperty =
        DependencyProperty.Register(nameof(Overlay), typeof(string), typeof(SlideView),
            new PropertyMetadata(null, (d, _) => ((SlideView)d).OnOverlayChanged()));

    /// <summary>Typeface of the lower-third announcement; null or empty is Segoe UI.</summary>
    public static readonly DependencyProperty OverlayFontFamilyProperty =
        DependencyProperty.Register(nameof(OverlayFontFamily), typeof(string), typeof(SlideView),
            new PropertyMetadata(null, (d, _) => ((SlideView)d).ApplyOverlayFont()));

    /// <summary>Size of the lower-third announcement, in canvas units; held between 20 and 160.</summary>
    public static readonly DependencyProperty OverlayFontSizeProperty =
        DependencyProperty.Register(nameof(OverlayFontSize), typeof(double), typeof(SlideView),
            new PropertyMetadata(OverlayStyle.DefaultSize, (d, _) => ((SlideView)d).ApplyOverlayFont()));

    public string? OverlayFontFamily
    {
        get => (string?)GetValue(OverlayFontFamilyProperty);
        set => SetValue(OverlayFontFamilyProperty, value);
    }

    public double OverlayFontSize
    {
        get => (double)GetValue(OverlayFontSizeProperty);
        set => SetValue(OverlayFontSizeProperty, value);
    }

    private void ApplyOverlayFont()
    {
        OverlayText.FontFamily = new FontFamily(OverlayStyle.FontOrDefault(OverlayFontFamily));
        OverlayText.FontSize = OverlayStyle.ClampSize(OverlayFontSize);
    }

    /// <summary>The logo shown in the Logo state; null uses the built-in wordmark.</summary>
    public static readonly DependencyProperty LogoProperty =
        DependencyProperty.Register(nameof(Logo), typeof(Logo), typeof(SlideView),
            new PropertyMetadata(null, (d, _) => ((SlideView)d).RenderLogo()));

    /// <summary>
    /// True in the output window, where a video logo plays on its own surface
    /// behind this control — the logo layer then stays transparent so it
    /// shows through, exactly like a video background.
    /// </summary>
    public static readonly DependencyProperty IsLiveOutputProperty =
        DependencyProperty.Register(nameof(IsLiveOutput), typeof(bool), typeof(SlideView),
            new PropertyMetadata(false, (d, _) => ((SlideView)d).RenderLogo()));

    /// <summary>
    /// On the real output, the bitmap a video logo is being played into. It
    /// is drawn in the logo layer like an image logo, so it sits over whatever
    /// background is up (15/11: played behind this view, a theme colour or an
    /// image background covered it and the logo showed black).
    /// </summary>
    public static readonly DependencyProperty LogoVideoFrameProperty =
        DependencyProperty.Register(nameof(LogoVideoFrame), typeof(ImageSource), typeof(SlideView),
            new PropertyMetadata(null, (d, _) => ((SlideView)d).RenderLogo()));

    public ImageSource? LogoVideoFrame
    {
        get => (ImageSource?)GetValue(LogoVideoFrameProperty);
        set => SetValue(LogoVideoFrameProperty, value);
    }

    /// <summary>
    /// The "we start in 5:00" screen. Null while there is no countdown, which
    /// is most of the time.
    /// </summary>
    public static readonly DependencyProperty CountdownProperty =
        DependencyProperty.Register(nameof(Countdown), typeof(Countdown), typeof(SlideView),
            new PropertyMetadata(null, (d, _) => ((SlideView)d).OnCountdownChanged()));

    public Countdown? Countdown
    {
        get => (Countdown?)GetValue(CountdownProperty);
        set => SetValue(CountdownProperty, value);
    }

    public static readonly DependencyProperty HighlightProperty =
        DependencyProperty.Register(nameof(Highlight), typeof(HighlightSet), typeof(SlideView),
            new PropertyMetadata(null, (d, _) => ((SlideView)d).RenderText()));

    private static readonly Brush HighlightBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xC3, 0x4A));

    /// <summary>The blue of a text selection, for the words being dragged over on the Live preview.</summary>
    private static readonly Brush SelectionBrush = new SolidColorBrush(Color.FromArgb(0xB0, 0x2F, 0x63, 0xC9));

    private (int Start, int End)? _selection;

    private const double SecondarySpacing = SlideTextFit.SecondarySpacing;

    private string? _lastBackgroundImagePath;
    private DispatcherTimer? _countdownTicker;

    /// <summary>The canvas the slide is laid out on: 1920×1080, or the shape of the output.</summary>
    private SlideCanvas _canvas = SlideCanvas.Design;

    private double CanvasWidth => _canvas.Width;
    private double CanvasHeight => _canvas.Height;

    /// <summary>The output whose shape the slide follows; null keeps the 1920×1080 of the designs.</summary>
    private OutputCanvas? _canvasSource;

    public SlideView()
    {
        InitializeComponent();
        OnStateChanged(State);
        Loaded += (_, _) =>
        {
            if (_canvasSource is not { } source)
                return;
            source.Changed -= OnOutputCanvasChanged;
            source.Changed += OnOutputCanvasChanged;
            UseCanvas(source.Current);
        };
        Unloaded += (_, _) =>
        {
            if (_canvasSource is { } source)
                source.Changed -= OnOutputCanvasChanged;
        };
    }

    /// <summary>
    /// Lays the slide out on the shape of the projector's output (an LED
    /// area, the floating window, the monitor) instead of 1920×1080: what the
    /// screen, LIVE and PREVIEW do. The designers leave it off, so their boxes
    /// are drawn over the 1920×1080 of the designs.
    /// </summary>
    public bool FollowsOutput
    {
        get => _canvasSource is not null;
        set => CanvasSource = value ? OutputCanvas.Main : null;
    }

    /// <summary>
    /// The output whose shape the slide takes: the projector's
    /// (<see cref="OutputCanvas.Main"/>), or another one, like a box of the
    /// stage screen with its own shape. Null: the 1920×1080 of the designs.
    /// </summary>
    public OutputCanvas? CanvasSource
    {
        get => _canvasSource;
        set
        {
            if (ReferenceEquals(_canvasSource, value))
                return;
            if (_canvasSource is { } old)
                old.Changed -= OnOutputCanvasChanged;
            _canvasSource = value;
            if (value is not null && IsLoaded)
                value.Changed += OnOutputCanvasChanged;
            UseCanvas(value?.Current ?? SlideCanvas.Design);
        }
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
        if (NamePlate is { IsEmpty: false } plate && NamePlateLayer.Visibility == Visibility.Visible)
            ShowPlateArt(plate, _plateStyle, _plateStyle.Design != NamePlateDesign.Classic);
    }

    public SlideContent? Slide
    {
        get => (SlideContent?)GetValue(SlideProperty);
        set => SetValue(SlideProperty, value);
    }

    public OutputState State
    {
        get => (OutputState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public bool AnimateTransitions
    {
        get => (bool)GetValue(AnimateTransitionsProperty);
        set => SetValue(AnimateTransitionsProperty, value);
    }

    public string? Overlay
    {
        get => (string?)GetValue(OverlayProperty);
        set => SetValue(OverlayProperty, value);
    }

    /// <summary>What to paint over the projected text, marker-pen style: typed terms and pointed-at appearances.</summary>
    public HighlightSet? Highlight
    {
        get => (HighlightSet?)GetValue(HighlightProperty);
        set => SetValue(HighlightProperty, value);
    }

    public Logo? Logo
    {
        get => (Logo?)GetValue(LogoProperty);
        set => SetValue(LogoProperty, value);
    }

    public bool IsLiveOutput
    {
        get => (bool)GetValue(IsLiveOutputProperty);
        set => SetValue(IsLiveOutputProperty, value);
    }

    private bool _lowDetail;

    /// <summary>
    /// Draws the text without its shadow and outline. Both are blur effects
    /// the graphics card has to redo for every preview; on a computer without
    /// one that is what makes the operator's panels slow. The projector never
    /// sets this, so the congregation still sees the full design.
    /// </summary>
    public bool LowDetail
    {
        get => _lowDetail;
        set
        {
            if (_lowDetail == value)
                return;
            _lowDetail = value;
            Refresh();
        }
    }

    /// <summary>Re-reads the slide's theme and re-renders. Call after editing themes.</summary>
    public void Refresh() => OnSlideChanged();

    private bool _overMedia;

    /// <summary>
    /// True while a media background (image or video) is showing behind this
    /// view. The theme's own background colour then has to stay transparent or
    /// it paints straight over the media: that is what hid a background applied
    /// while no slide was live, since the fallback theme is opaque.
    /// </summary>
    public bool IsOverMedia
    {
        get => _overMedia;
        set
        {
            if (_overMedia == value)
                return;
            _overMedia = value;
            ApplyTheme();
        }
    }

    private SlideTheme CurrentTheme => Slide?.Theme ?? SlideTheme.Fallback;

    // ── Estilo efectivo: tema + overrides del slide ──────────────

    private string EffectiveFontFamily => Slide?.Override?.FontFamily ?? CurrentTheme.FontFamily;
    private bool EffectiveBold => Slide?.Override?.Bold ?? CurrentTheme.Bold;
    private bool EffectiveItalic => Slide?.Override?.Italic ?? CurrentTheme.Italic;
    private bool EffectiveUnderline => Slide?.Override?.Underline ?? false;
    private bool EffectiveStrikethrough => Slide?.Override?.Strikethrough ?? false;
    private bool EffectiveShadow => Slide?.Override?.Shadow ?? CurrentTheme.Shadow;
    private double EffectiveShadowOpacity => Slide?.Override?.ShadowOpacity ?? CurrentTheme.ShadowOpacity;
    private double EffectiveOutlineWidth => Slide?.Override?.OutlineWidth ?? CurrentTheme.OutlineWidth;
    private string EffectiveOutlineColor => Slide?.Override?.OutlineColor ?? CurrentTheme.OutlineColor;
    private string EffectiveTextColor => Slide?.Override?.TextColor ?? CurrentTheme.TextColor;
    private HAlign EffectiveAlignH => Slide?.Override?.AlignH ?? CurrentTheme.AlignH;
    private VAlign EffectiveAlignV => Slide?.Override?.AlignV ?? CurrentTheme.AlignV;
    private double? EffectiveLineSpacing => Slide?.Override?.LineSpacing;
    private bool EffectiveFitToWidth => Slide?.Override?.FitToWidth ?? CurrentTheme.FitToWidth;

    private TextCase EffectiveCase =>
        Slide?.Override?.Case ?? CurrentTheme.TextCase;

    /// <summary>
    /// Draws the slide's extra text boxes. They are part of the slide's own
    /// design rather than the theme, so they are rebuilt whenever the slide
    /// changes; most slides have none and this does nothing.
    /// </summary>
    private void RenderExtraBoxes()
    {
        ExtraBoxLayer.Children.Clear();
        RenderElements();

        var mainFont = new FontFamily(EffectiveFontFamily);
        foreach (var box in Slide?.Override?.TextBoxes ?? [])
        {
            // The box is a frame the text sits inside, exactly like the main
            // one: the vertical alignment decides where within it. Its card
            // and accent stroke are drawn as the cards draw them (SlideDecor).
            // Drawn over 1920×1080: stretched to the canvas, its letters as they are.
            var placed = _canvas.Place(box);
            var holder = SlideDecor.Box(placed, mainFont, EffectiveCase);
            Canvas.SetLeft(holder, placed.X);
            Canvas.SetTop(holder, placed.Y);
            ExtraBoxLayer.Children.Add(holder);
        }
    }

    private void RenderElements()
    {
        BehindLayer.Children.Clear();
        FrontLayer.Children.Clear();
        var elements = Slide?.Override?.FreeElements ?? [];
        SlideDecor.AddElements(BehindLayer, elements, behind: true, _canvas);
        SlideDecor.AddElements(FrontLayer, elements, behind: false, _canvas);
    }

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

    private IReadOnlyList<SlideElement> _shownElements = [];

    private static Brush BrushFrom(string? hex, Brush fallback)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return fallback;

        try
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
        catch (FormatException)
        {
            return fallback;
        }
    }

    private void OnSlideChanged()
    {
        _selection = null;

        // Which of the theme's three transitions this is depends on what was
        // written before. The copy of those words is taken before the new
        // slide overwrites them.
        var change = TextTransitions.Between(_renderedSlide, Slide);
        _renderedSlide = Slide;
        var leaveWith = change.Leave ?? default;
        var leaving = AnimateTransitions && State == OutputState.Content ? CopyOfText(leaveWith) : null;

        ApplyTheme();
        CoverWordsForSlide();
        RenderText();
        RenderExtraBoxes();

        if (AnimateTransitions && State == OutputState.Content)
        {
            var arriveWith = change.Arrive ?? default;
            TransitionIn(TextLayer, arriveWith);
            TransitionIn(ExtraBoxLayer, arriveWith);
            TransitionElements(arriveWith);
            if (leaving is not null)
                TransitionOut(leaving, leaveWith);
        }
    }

    /// <summary>The slide whose words were drawn last: what the next change starts from.</summary>
    private SlideContent? _renderedSlide;

    // ── Tema ─────────────────────────────────────────────────────

    private void ApplyTheme()
    {
        var theme = CurrentTheme;

        RootCanvas.Background = theme.TransparentBackground || _overMedia
            ? Brushes.Transparent
            : SlideDecor.Background(theme, BrushFromHex(theme.BackgroundColor, "#10141E"));
        ApplyBackgroundImage(theme.BackgroundImagePath);
        ApplyThemeBackdrop();

        MainCard.HorizontalAlignment = EffectiveAlignH switch
        {
            HAlign.Left => HorizontalAlignment.Left,
            HAlign.Right => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Center,
        };
        MainCard.VerticalAlignment = EffectiveAlignV switch
        {
            VAlign.Top => VerticalAlignment.Top,
            VAlign.Bottom => VerticalAlignment.Bottom,
            _ => VerticalAlignment.Center,
        };

        var fontFamily = new FontFamily(EffectiveFontFamily);
        var alignment = EffectiveAlignH switch
        {
            HAlign.Left => TextAlignment.Left,
            HAlign.Right => TextAlignment.Right,
            _ => TextAlignment.Center,
        };
        var foreground = BrushFromHex(EffectiveTextColor, "#FFFFFF");
        var shadow = BuildShadow();
        var outline = BuildOutline();
        var decorations = BuildDecorations();

        MainText.FontFamily = fontFamily;
        MainText.FontWeight = EffectiveBold ? FontWeights.SemiBold : FontWeights.Normal;
        MainText.FontStyle = EffectiveItalic ? FontStyles.Italic : FontStyles.Normal;
        MainText.Foreground = foreground;
        MainText.TextAlignment = alignment;
        MainText.TextDecorations = decorations;
        MainText.Effect = outline;
        MainTextShadow.Effect = shadow;

        // La 2ª versión bíblica: mismo estilo que la principal, o el suyo.
        var matches = theme.SecondaryMatchesPrimary;
        SecondaryText.FontFamily = fontFamily;
        SecondaryText.FontWeight = matches && EffectiveBold ? FontWeights.SemiBold : FontWeights.Normal;
        SecondaryText.FontStyle = (matches ? EffectiveItalic : theme.SecondaryItalic)
            ? FontStyles.Italic : FontStyles.Normal;
        SecondaryText.Foreground = matches ? foreground : BrushFromHex(theme.SecondaryColor, "#C9D4E8");
        SecondaryText.TextAlignment = alignment;
        SecondaryText.Effect = BuildOutline();
        SecondaryTextShadow.Effect = BuildShadow();
        SecondaryTextShadow.Margin = new Thickness(0, SecondarySpacing, 0, 0);

        CaptionLayer.Margin = new Thickness(theme.MarginHorizontal, theme.MarginVertical * 0.5,
            theme.MarginHorizontal, theme.MarginVertical * 0.5);
        CaptionText.FontFamily = new FontFamily(theme.CaptionFontFamily ?? theme.FontFamily);
        CaptionText.Foreground = BrushFromHex(theme.CaptionColor, "#B9C6DE");
        CaptionText.FontSize = theme.CaptionFontSize;
        CaptionText.HorizontalAlignment = theme.CaptionPosition switch
        {
            CaptionPosition.TopLeft or CaptionPosition.BottomLeft => HorizontalAlignment.Left,
            CaptionPosition.TopCenter or CaptionPosition.BottomCenter => HorizontalAlignment.Center,
            _ => HorizontalAlignment.Right,
        };
        CaptionText.VerticalAlignment = SlideTextFit.IsCaptionOnTop(theme.CaptionPosition)
            ? VerticalAlignment.Top
            : VerticalAlignment.Bottom;
        UpdateBands();
    }

    /// <summary>The drop shadow behind the text, at the configured strength.</summary>
    private DropShadowEffect? BuildShadow()
    {
        var opacity = Math.Clamp(EffectiveShadowOpacity, 0, 1);
        if (LowDetail || !EffectiveShadow || opacity <= 0)
            return null;

        return new DropShadowEffect
        {
            BlurRadius = Math.Clamp(CurrentTheme.ShadowBlur, 0, 80),
            ShadowDepth = 3,
            Opacity = opacity,
        };
    }

    /// <summary>
    /// The outline: a tight, fully opaque halo of the outline colour hugging
    /// every letter. Rendered as a zero-depth shadow because WPF text has no
    /// stroke of its own — and unlike stroking the glyphs, this keeps the
    /// highlighted runs intact.
    /// </summary>
    private DropShadowEffect? BuildOutline()
    {
        var width = Math.Clamp(EffectiveOutlineWidth, 0, 40);
        if (LowDetail || width <= 0)
            return null;

        return new DropShadowEffect
        {
            Color = ColorFromHex(EffectiveOutlineColor, "#000000"),
            BlurRadius = width,
            ShadowDepth = 0,
            Opacity = 1,
            RenderingBias = RenderingBias.Quality,
        };
    }

    private TextDecorationCollection? BuildDecorations()
    {
        if (!EffectiveUnderline && !EffectiveStrikethrough)
            return null;

        var decorations = new TextDecorationCollection();
        if (EffectiveUnderline)
            decorations.Add(TextDecorations.Underline);
        if (EffectiveStrikethrough)
            decorations.Add(TextDecorations.Strikethrough);
        return decorations;
    }

    private void ApplyBackgroundImage(string? path)
    {
        if (path == _lastBackgroundImagePath)
            return;
        _lastBackgroundImagePath = path;

        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(path);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 1920;
                bitmap.EndInit();
                // Remote posters (YouTube) are still downloading and can't be frozen.
                if (bitmap.CanFreeze)
                    bitmap.Freeze();
                BackgroundImage.Source = bitmap;
                return;
            }
            catch
            {
                // Archivo ilegible: se cae al color de fondo.
            }
        }

        BackgroundImage.Source = null;
    }

    /// <summary>
    /// Shows the theme's image and dimmer behind the words, unless a media is
    /// on screen: then the media wins and the image steps aside. The dimmer
    /// only stays up while the words are shown, so it can't darken the media
    /// alone.
    /// </summary>
    private void ApplyThemeBackdrop()
    {
        BackgroundImage.Visibility = !_overMedia && BackgroundImage.Source != null
            ? Visibility.Visible
            : Visibility.Collapsed;
        DimLayer.Opacity = _overMedia && State != OutputState.Content
            ? 0
            : Math.Clamp(CurrentTheme.BackgroundDim, 0, 1);
    }

    private static Brush BrushFromHex(string hex, string fallback) =>
        new SolidColorBrush(ColorFromHex(hex, fallback));

    private static Color ColorFromHex(string? hex, string fallback)
    {
        try
        {
            return (Color)ColorConverter.ConvertFromString(hex ?? fallback);
        }
        catch
        {
            return (Color)ColorConverter.ConvertFromString(fallback);
        }
    }

    // ── Texto ────────────────────────────────────────────────────

    private void RenderText()
    {
        var theme = CurrentTheme;
        var main = Transform(Slide?.MainText);
        var secondary = Transform(Slide?.SecondaryText);

        // "Fit to width" keeps each written line unbroken; otherwise wrap.
        var wrapping = EffectiveFitToWidth ? TextWrapping.NoWrap : TextWrapping.Wrap;
        MainText.TextWrapping = wrapping;
        SecondaryText.TextWrapping = wrapping;

        // The quick text with a name plate up keeps to the space above it.
        var fitted = Slide is { BesideNamePlate: true } quick ? QuickTextBesidePlate.Room(quick, PlateTop) : Slide;
        var fit = SlideTextFit.Fit(fitted, main, secondary, VisualTreeHelper.GetDpi(this).PixelsPerDip, _canvas);
        TextLayer.Margin = fit.Margin;
        MainText.FontSize = fit.FontSize;
        var secondaryScale = theme.SecondaryMatchesPrimary ? 1.0 : theme.SecondaryScale;
        SecondaryText.FontSize = Math.Max(20, fit.FontSize * secondaryScale);
        DressMainCard(fit.FontSize);

        if (EffectiveLineSpacing is double spacing && spacing > 0)
        {
            MainText.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            MainText.LineHeight = fit.FontSize * spacing;
        }
        else
        {
            MainText.LineHeight = double.NaN;
        }

        RenderWithHighlight(MainText, main);
        RenderWithHighlight(SecondaryText, secondary);

        // The holder goes too, not just the text: its top margin left a gap
        // under every single-version verse that pushed it off centre and,
        // on a long one, out of its box.
        var hasSecondary = !string.IsNullOrEmpty(secondary);
        SecondaryText.Visibility = hasSecondary ? Visibility.Visible : Visibility.Collapsed;
        SecondaryTextShadow.Visibility = SecondaryText.Visibility;

        var hasCaption = !string.IsNullOrEmpty(Slide?.Caption);
        CaptionText.Text = Slide?.Caption ?? string.Empty;
        CaptionText.Visibility = theme.ShowCaption && hasCaption
            ? Visibility.Visible
            : Visibility.Collapsed;

        // The bands need the lines where they finally fall.
        if (theme.LineBand != LineBand.None)
            MainText.UpdateLayout();
        UpdateBands();
    }

    /// <summary>
    /// The card behind the main words and their accent stroke (a bar down
    /// their side or a rule under them), from the slide's own design: what a
    /// sermon design puts on its titles. Sized by the letter, as on the cards.
    /// </summary>
    private void DressMainCard(double fontSize)
    {
        var over = Slide?.Override;
        var place = over?.BarPlace ?? BarPlace.None;
        SlideDecor.Dress(MainCard, over?.Fill, over?.Bar, place, fontSize);

        if (place == BarPlace.Under && SlideDecor.Brush(over?.Bar) is { } rule)
        {
            var model = SlideDecor.Rule(rule, fontSize, EffectiveAlignH);
            MainRule.Fill = rule;
            MainRule.Width = model.Width;
            MainRule.Height = model.Height;
            MainRule.Margin = model.Margin;
            MainRule.HorizontalAlignment = model.HorizontalAlignment;
            MainRule.Visibility = Visibility.Visible;
        }
        else
        {
            MainRule.Visibility = Visibility.Collapsed;
        }
    }

    private string? Transform(string? text) => SlideTextFit.ApplyCase(text, EffectiveCase);

    /// <summary>
    /// Where in the main text the words between two points (in this control's
    /// coordinates) are, widened to whole words: a click gives the word under
    /// it, a drag the phrase it swept. Null when neither point is on the text,
    /// or what is under them has no letters. Used to highlight by pointing at
    /// the Live preview: only that appearance is marked, not every one of the
    /// same word.
    /// </summary>
    public TextSpan? PhraseBetween(Point from, Point to)
    {
        if (SpanBetween(from, to) is not var (start, end))
            return null;

        var phrase = MainTextShown[start..end];
        if (!phrase.Any(char.IsLetterOrDigit))
            return null;

        // The edges are trimmed so a drag that took a space marks the words only.
        var lead = phrase.Length - phrase.TrimStart().Length;
        var length = phrase.Trim().Length;
        return new TextSpan(start + lead, length);
    }

    /// <summary>
    /// Paints the words between two points as selected, the way a text box
    /// shows a selection while the mouse drags. Only this view shows it: the
    /// Live preview uses it so the operator sees what will be highlighted
    /// before letting go, and the screen only changes on release.
    /// </summary>
    public void ShowSelection(Point from, Point to)
    {
        var span = SpanBetween(from, to);
        if (span == _selection)
            return;

        _selection = span;
        RenderWithHighlight(MainText, Transform(Slide?.MainText));
    }

    public void ClearSelection()
    {
        if (_selection is null)
            return;

        _selection = null;
        RenderWithHighlight(MainText, Transform(Slide?.MainText));
    }

    /// <summary>The main text as it is on screen right now (casing applied).</summary>
    private string MainTextShown => string.Concat(MainText.Inlines.OfType<Run>().Select(r => r.Text));

    /// <summary>
    /// Where in the main text the words between two points start and end,
    /// widened to whole words. Null when neither point is on the text.
    /// </summary>
    private (int Start, int End)? SpanBetween(Point from, Point to)
    {
        var text = MainTextShown;
        if (text.Length == 0 || _wordsCovered)
            return null;

        // Painting a selection rebuilds the text, and finding the letter
        // under the mouse refuses to work until it has been laid out again.
        MainText.UpdateLayout();

        var a = OffsetAt(from);
        var b = OffsetAt(to);
        if (a is null && b is null)
            return null;

        var start = Math.Min(a ?? b!.Value, b ?? a!.Value);
        var end = Math.Max(a ?? b!.Value, b ?? a!.Value);
        start = Math.Clamp(start, 0, text.Length);
        end = Math.Clamp(end, 0, text.Length);

        // A click lands between two letters, or just after the last one.
        if (start == end && start > 0 && (start == text.Length || !IsWordChar(text[start])))
            start = end = start - 1;

        while (start > 0 && IsWordChar(text[start - 1]))
            start--;
        while (end < text.Length && IsWordChar(text[end]))
            end++;

        return start < end ? (start, end) : null;

        static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c is '\'' or '’' or '-';
    }

    /// <summary>Character offset in the main text under a point, or null off the text.</summary>
    private int? OffsetAt(Point point)
    {
        var local = TranslatePoint(point, MainText);
        if (local.X < 0 || local.Y < 0 || local.X > MainText.ActualWidth || local.Y > MainText.ActualHeight)
            return null;

        var pointer = MainText.GetPositionFromPoint(local, snapToText: true);
        if (pointer?.Parent is not Run run)
            return null;

        var offset = 0;
        foreach (var inline in MainText.Inlines)
        {
            if (ReferenceEquals(inline, run))
                return offset + run.ContentStart.GetOffsetToPosition(pointer);
            if (inline is Run other)
                offset += other.Text.Length;
        }
        return null;
    }

    private void RenderWithHighlight(TextBlock target, string? text)
    {
        target.Inlines.Clear();
        if (string.IsNullOrEmpty(text))
            return;

        // Pointed-at appearances belong to the main text only: their
        // position means nothing in the second version below it.
        var isMain = ReferenceEquals(target, MainText);
        var marked = (Highlight ?? HighlightSet.None).Resolve(text, includeSpans: isMain);

        // A selection being dragged on the Live preview wins over the marks
        // under it: it shows exactly the words under the mouse.
        TextSpan? selection = isMain && _selection is var (from, to) && to <= text.Length
            ? new TextSpan(from, to - from)
            : null;

        // The words written between asterisks, in the second letter. Their
        // places are in the slide's text: a text of another length (a verse
        // cut in two) has none.
        var emphasis = isMain && Slide is { } slide && slide.MainText.Length == text.Length
            ? slide.Emphasis
            : [];

        if (marked.Count == 0 && selection is null && emphasis.Count == 0)
        {
            target.Inlines.Add(new Run(text));
            return;
        }

        // The text is cut wherever a mark, an emphasis or the selection starts
        // or stops; each piece is painted by what covers it.
        var cuts = new SortedSet<int> { 0, text.Length };
        foreach (var mark in marked.Concat(emphasis))
        {
            cuts.Add(Math.Min(mark.Start, text.Length));
            cuts.Add(Math.Min(mark.End, text.Length));
        }
        var look = emphasis.Count > 0 ? EmphasisLook.Of(CurrentTheme, Slide?.Override) : default;
        if (selection is { } picked)
        {
            cuts.Add(picked.Start);
            cuts.Add(picked.End);
        }

        var edges = cuts.ToList();
        for (var i = 0; i + 1 < edges.Count; i++)
        {
            var piece = new TextSpan(edges[i], edges[i + 1] - edges[i]);
            if (piece.Length == 0)
                continue;
            var run = new Run(text.Substring(piece.Start, piece.Length));
            if (emphasis.Any(e => e.Contains(piece)))
                DressEmphasis(run, look);
            if (selection is { } chosen && chosen.Contains(piece))
            {
                run.Background = SelectionBrush;
            }
            else if (marked.Any(m => m.Contains(piece)))
            {
                run.Background = HighlightBrush;
                run.Foreground = Brushes.Black;
            }

            target.Inlines.Add(run);
        }
    }

    /// <summary>A piece of the main words in the second letter.</summary>
    private void DressEmphasis(Run run, EmphasisLook look) =>
        EmphasisRuns.Dress(run, look, EffectiveBold, EffectiveTextColor);

    // ── Logo ─────────────────────────────────────────────────────

    private string? _lastLogoImagePath;

    /// <summary>
    /// Paints the Logo state: a colour, plus an image (or the poster of a video
    /// logo in the previews) or free text. In the live output a video logo
    /// shows its moving picture here (<see cref="LogoVideoFrame"/>), and its
    /// poster until the first frame arrives.
    /// </summary>
    private void RenderLogo()
    {
        var logo = Logo;

        if (logo is null)
        {
            LogoLayer.Background = BrushFromHex("#10141E", "#10141E");
            LogoImage.Visibility = Visibility.Collapsed;
            LogoImage.Source = null;
            _lastLogoImagePath = null;
            MediaFraming.Apply(LogoImage, null, RootCanvas.Width, RootCanvas.Height);
            RenderLogoFill(null);
            LogoText.Text = "EcclesiaCast";
            LogoText.FontFamily = new FontFamily("Segoe UI");
            LogoText.FontSize = 120;
            LogoText.FontWeight = FontWeights.SemiBold;
            LogoText.Foreground = Brushes.White;
            LogoText.Visibility = Visibility.Visible;
            return;
        }

        LogoLayer.Background = BrushFromHex(logo.BackgroundColor, "#10141E");

        LogoText.Visibility = logo.Kind == LogoKind.Text ? Visibility.Visible : Visibility.Collapsed;
        if (logo.Kind == LogoKind.Text)
        {
            LogoText.Text = logo.Text;
            LogoText.FontFamily = new FontFamily(
                string.IsNullOrWhiteSpace(logo.FontFamily) ? "Segoe UI" : logo.FontFamily);
            LogoText.FontSize = Math.Clamp(logo.FontSize, 10, 400);
            LogoText.FontWeight = logo.Bold ? FontWeights.SemiBold : FontWeights.Normal;
            LogoText.Foreground = BrushFromHex(logo.TextColor, "#FFFFFF");
        }

        // An image logo shows its file; a video logo shows its poster, and on
        // the real output the video itself once it has a frame.
        var path = logo.Kind switch
        {
            LogoKind.Image => logo.Path,
            LogoKind.Video => logo.PosterPath,
            _ => null,
        };

        if (logo.Kind == LogoKind.Video && LogoVideoFrame is { } frame)
        {
            if (!ReferenceEquals(LogoImage.Source, frame))
            {
                // A path that never matches: the poster is loaded again when the video goes.
                _lastLogoImagePath = "\u0001video";
                LogoImage.Source = frame;
                LogoImage.Visibility = Visibility.Visible;
            }
        }
        else if (path != _lastLogoImagePath)
        {
            _lastLogoImagePath = path;
            LogoImage.Source = LoadLogoBitmap(path);
            LogoImage.Visibility = LogoImage.Source is null ? Visibility.Collapsed : Visibility.Visible;
        }

        // Framed exactly like a background: zoom, shift, fixed size and fill.
        var framing = LogoImage.Source is null ? null : logo.AsFramedMedia();
        MediaFraming.Apply(LogoImage, framing, RootCanvas.Width, RootCanvas.Height);
        RenderLogoFill(framing);
    }

    private string? _lastLogoFillKey;

    /// <summary>
    /// What fills the screen around a logo that does not cover it: the colour
    /// of the layer, or on top of it a blurred copy of the logo or an image of
    /// the media library. A video logo live has its own fill in the output.
    /// </summary>
    private void RenderLogoFill(MediaItem? framing)
    {
        // A video logo fills with a blurred still of itself: its poster.
        var ownStill = framing is { Type: MediaType.Video, FillMediaId: MediaItem.FillWithSelfId }
                       && !string.IsNullOrWhiteSpace(framing.ThumbnailPath);
        var fill = framing is null || !MediaFraming.NeedsFill(framing) ? null
            : framing.FillsWithSelf || ownStill ? framing
            : framing.FillMediaId is int id and > 0 ? MediaLookup.Find(id) : null;

        // Only a still can be drawn here; a video fill shows its thumbnail.
        var fillPath = fill is null ? null
            : ReferenceEquals(fill, framing) ? (ownStill ? framing.ThumbnailPath : framing.Path)
            : fill.Type == MediaType.Image ? fill.Path : fill.ThumbnailPath;
        var key = fillPath is null ? null : $"{(ReferenceEquals(fill, framing) ? "self" : "lib")}|{fillPath}";
        if (key == _lastLogoFillKey)
            return;
        _lastLogoFillKey = key;

        if (fillPath is null)
        {
            LogoFillImage.Source = null;
            LogoFillImage.Visibility = Visibility.Collapsed;
            return;
        }

        // The video's poster is loaded on its own: the logo image may be the moving picture.
        var own = !ReferenceEquals(fill, framing) ? null
            : ownStill ? LoadLogoBitmap(fillPath) : LogoImage.Source as BitmapSource;
        LogoFillImage.Source = ReferenceEquals(fill, framing)
            ? MediaFraming.BlurredFill(own) ?? own
            : LoadLogoBitmap(fillPath);
        LogoFillImage.Visibility = LogoFillImage.Source is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private static BitmapImage? LoadLogoBitmap(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return null;

        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(path);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 1920;
            bitmap.EndInit();
            if (bitmap.CanFreeze)
                bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            // Ilegible: queda el color de fondo del logo.
            return null;
        }
    }

    // ── Estados ──────────────────────────────────────────────────

    private void OnStateChanged(OutputState previous)
    {
        // Clearing the words (or covering them with the logo) takes them off
        // with the theme's exit. Black has its own fade.
        var exit = TextTransitions.Exit(CurrentTheme);
        var leaving = AnimateTransitions
            && previous == OutputState.Content
            && State is OutputState.Clear or OutputState.Logo
                ? CopyOfText(exit)
                : null;

        var contentVisible = State == OutputState.Content ? Visibility.Visible : Visibility.Hidden;
        TextLayer.Visibility = contentVisible;
        CaptionLayer.Visibility = contentVisible;
        ExtraBoxLayer.Visibility = contentVisible;
        BehindLayer.Visibility = contentVisible;
        FrontLayer.Visibility = contentVisible;
        ApplyThemeBackdrop();

        var blackTarget = State == OutputState.Black ? 1d : 0d;
        if (AnimateTransitions)
        {
            FadeLogoLayer(State == OutputState.Logo);

            var blackFade = TransitionSettings.Current.Black;
            if (blackFade > TimeSpan.Zero)
                BlackLayer.BeginAnimation(OpacityProperty, new DoubleAnimation(blackTarget, blackFade));
            else
            {
                BlackLayer.BeginAnimation(OpacityProperty, null);
                BlackLayer.Opacity = blackTarget;
            }

            if (State == OutputState.Content)
            {
                // Back from Clear, Black or Logo: no words were in sight.
                var entrance = TextTransitions.Entrance(CurrentTheme);
                TransitionIn(TextLayer, entrance);
                TransitionIn(ExtraBoxLayer, entrance);
                TransitionIn(BehindLayer, entrance);
                TransitionIn(FrontLayer, entrance);
            }
            if (leaving is not null)
                TransitionOut(leaving, exit);
        }
        else
        {
            _logoFadeVersion++;
            LogoLayer.BeginAnimation(OpacityProperty, null);
            LogoLayer.Opacity = 1;
            LogoLayer.Visibility = State == OutputState.Logo ? Visibility.Visible : Visibility.Collapsed;
            BlackLayer.Opacity = blackTarget;
        }
    }

    private int _logoFadeVersion;

    /// <summary>
    /// The logo comes in and goes out fading over the time set in «Transiciones».
    /// On the way out the layer is only taken off once it is invisible, and only
    /// if the logo has not been asked for again meanwhile.
    /// </summary>
    private void FadeLogoLayer(bool show)
    {
        var duration = TransitionSettings.Current.Logo;
        var version = ++_logoFadeVersion;
        var from = LogoLayer.Visibility == Visibility.Visible ? LogoLayer.Opacity : 0;

        if (show)
        {
            LogoLayer.Visibility = Visibility.Visible;
            if (duration <= TimeSpan.Zero)
            {
                LogoLayer.BeginAnimation(OpacityProperty, null);
                LogoLayer.Opacity = 1;
            }
            else
            {
                LogoLayer.BeginAnimation(OpacityProperty, new DoubleAnimation(from, 1, duration));
            }
            return;
        }

        if (LogoLayer.Visibility != Visibility.Visible)
            return;

        void Remove()
        {
            if (version != _logoFadeVersion || State == OutputState.Logo)
                return;

            LogoLayer.BeginAnimation(OpacityProperty, null);
            LogoLayer.Opacity = 1;
            LogoLayer.Visibility = Visibility.Collapsed;
        }

        if (duration <= TimeSpan.Zero)
        {
            Remove();
            return;
        }

        var fade = new DoubleAnimation(from, 0, duration);
        fade.Completed += (_, _) => Remove();
        LogoLayer.BeginAnimation(OpacityProperty, fade);
    }

    /// <summary>
    /// The countdown redraws once a second while it is up, and the timer is
    /// only alive during that time — every preview box on the operator's
    /// screen is one of these controls, and none of them should be waking up
    /// every second for a screen nobody asked for. One that goes only to the
    /// stream («Sólo OBS») is drawn here as if there were none.
    /// </summary>
    private void OnCountdownChanged()
    {
        _countdownTicker ??= new DispatcherTimer(
            TimeSpan.FromMilliseconds(250), DispatcherPriority.Normal, (_, _) => RenderCountdown(), Dispatcher);

        var version = ++_countdownVersion;

        if (Countdown is not { OnScreen: true })
        {
            _countdownTicker.Stop();

            void Remove()
            {
                if (version != _countdownVersion)
                    return;

                CountdownLayer.BeginAnimation(OpacityProperty, null);
                CountdownLayer.Opacity = 1;
                CountdownLayer.Visibility = Visibility.Collapsed;
            }

            // Stopped, it fades away with the last time it showed.
            if (AnimateTransitions && CountdownLayer.Visibility == Visibility.Visible)
                FadeOut(CountdownLayer, Remove);
            else
                Remove();
            return;
        }

        // Paused, extended or restyled while it is up: it changes in place,
        // without fading in again.
        var wasUp = CountdownLayer.Visibility == Visibility.Visible && CountdownLayer.Opacity > 0.99;

        // Quarter-second ticks rather than one-second ones: on a full second
        // the displayed number and the clock drift apart just enough to make
        // the last seconds stutter.
        _countdownTicker.Start();
        ApplyCountdownStyle(Countdown.Style);
        RenderCountdown();

        if (AnimateTransitions && !wasUp)
        {
            FadeIn(CountdownLayer);
        }
        else
        {
            CountdownLayer.BeginAnimation(OpacityProperty, null);
            CountdownLayer.Opacity = 1;
        }
    }

    private int _countdownVersion;

    /// <summary>Typefaces, colours, glow and box of the countdown's style.</summary>
    private void ApplyCountdownStyle(CountdownStyle style)
    {
        style = style.Normalized();
        CountdownHeading.FontFamily = new FontFamily(style.HeadingFont);
        CountdownHeading.Foreground = Brush(style.HeadingColor, Brushes.White);
        CountdownClock.FontFamily = new FontFamily(style.ClockFont);
        CountdownClock.Foreground = Brush(style.ClockColor, Brushes.White);
        CountdownClock.FontWeight = style.ClockBold ? FontWeights.SemiBold : FontWeights.Light;

        var glow = ColorOf(style.GlowColor, Colors.Black);
        if (CountdownHeading.Effect is DropShadowEffect headingGlow)
            headingGlow.Color = glow;
        if (CountdownClock.Effect is DropShadowEffect clockGlow)
            clockGlow.Color = glow;

        CountdownPanel.Background = style.Panel
            ? new SolidColorBrush(Color.FromArgb(0xB8, 0x0C, 0x10, 0x18))
            : Brushes.Transparent;
        CountdownPanel.Padding = style.Panel ? new Thickness(90, 50, 90, 60) : new Thickness(0);
        _countdownScale = style.ClockScale;
        _countdownUppercase = style.Uppercase;

        static Color ColorOf(string hex, Color fallback)
        {
            try { return (Color)ColorConverter.ConvertFromString(hex); }
            catch (FormatException) { return fallback; }
        }

        static Brush Brush(string hex, Brush fallback)
        {
            try { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); }
            catch (FormatException) { return fallback; }
        }
    }

    private double _countdownScale = 1;
    private bool _countdownUppercase;

    private void RenderCountdown()
    {
        if (Countdown is not { OnScreen: true } countdown)
            return;

        CountdownLayer.Visibility = Visibility.Visible;

        var finished = countdown.HasFinished(DateTimeOffset.Now);

        // Once it hits zero the heading has nothing left to introduce, and
        // leaving it up reads as one sentence: "Empezamos en ¡Bienvenidos!".
        var heading = countdown.Heading ?? string.Empty;
        CountdownHeading.Text = _countdownUppercase ? heading.ToUpper(CultureInfo.CurrentCulture) : heading;
        CountdownHeading.Visibility = finished || string.IsNullOrWhiteSpace(countdown.Heading)
            ? Visibility.Collapsed
            : Visibility.Visible;

        var text = countdown.Format(DateTimeOffset.Now);
        if (CountdownClock.Text != text)
            CountdownClock.Text = text;

        // A closing message ("¡Bienvenidos!") is words, not digits: at the
        // clock's size it would run off both sides of the screen.
        CountdownClock.FontSize = finished ? 150 : 260 * _countdownScale;
        CountdownClock.TextWrapping = finished ? TextWrapping.Wrap : TextWrapping.NoWrap;
        CountdownClock.MaxWidth = finished ? CanvasWidth - 220 : double.PositiveInfinity;
    }

    private int _overlayVersion;

    private void OnOverlayChanged()
    {
        var hasMessage = !string.IsNullOrWhiteSpace(Overlay);
        var version = ++_overlayVersion;

        if (hasMessage)
        {
            OverlayText.Text = Overlay!;
            OverlayLayer.Visibility = Visibility.Visible;
            if (NamePlateLayer.Visibility == Visibility.Visible)
                PlaceNamePlate();
            if (AnimateTransitions)
            {
                FadeIn(OverlayLayer);
            }
            else
            {
                OverlayLayer.BeginAnimation(OpacityProperty, null);
                OverlayLayer.Opacity = 1;
            }
            return;
        }

        // The message leaves the way it came: fading, with its words still on
        // it until it is gone.
        void Remove()
        {
            if (version != _overlayVersion)
                return;

            OverlayLayer.BeginAnimation(OpacityProperty, null);
            OverlayLayer.Opacity = 1;
            OverlayLayer.Visibility = Visibility.Collapsed;
            OverlayText.Text = string.Empty;
            if (NamePlateLayer.Visibility == Visibility.Visible)
                PlaceNamePlate();
        }

        if (AnimateTransitions && OverlayLayer.Visibility == Visibility.Visible)
            FadeOut(OverlayLayer, Remove);
        else
            Remove();
    }

    private static readonly TimeSpan MessageFade = TimeSpan.FromMilliseconds(280);

    private static void FadeIn(UIElement element) =>
        element.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, MessageFade)
            {
                EasingFunction = new QuadraticEase()
            });

    /// <summary>Fades an element out and calls <paramref name="done"/> when it is gone.</summary>
    private static void FadeOut(UIElement element, Action done)
    {
        var fade = new DoubleAnimation(element.Opacity, 0, MessageFade)
        {
            EasingFunction = new QuadraticEase()
        };
        fade.Completed += (_, _) => done();
        element.BeginAnimation(OpacityProperty, fade);
    }

    // ── Transiciones del texto ───────────────────────────────────

    /// <summary>
    /// Brings the words in the way the theme asks. Each theme carries its own,
    /// so a church can have the songs fade and the Bible cut — reading a verse
    /// is a different act from following a lyric.
    /// </summary>
    private void TransitionIn(FrameworkElement element, TextMove how)
    {
        var duration = TimeSpan.FromMilliseconds(how.Milliseconds);
        var transition = how.Kind;

        // Whatever an earlier transition left behind has to go, or a theme
        // switched mid-service would keep sliding a slide that should cut.
        element.BeginAnimation(OpacityProperty, null);
        element.RenderTransform = System.Windows.Media.Transform.Identity;
        element.Opacity = 1;

        if (how.IsCut)
            return;

        var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
        element.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, duration) { EasingFunction = ease });

        if (transition == SlideTransition.Fade)
            return;

        element.RenderTransformOrigin = new Point(0.5, 0.5);

        switch (transition)
        {
            case SlideTransition.SlideLeft:
            {
                var move = new TranslateTransform();
                element.RenderTransform = move;
                move.BeginAnimation(TranslateTransform.XProperty,
                    new DoubleAnimation(CanvasWidth * 0.06, 0, duration) { EasingFunction = ease });
                break;
            }

            case SlideTransition.SlideUp:
            {
                var move = new TranslateTransform();
                element.RenderTransform = move;
                move.BeginAnimation(TranslateTransform.YProperty,
                    new DoubleAnimation(CanvasHeight * 0.06, 0, duration) { EasingFunction = ease });
                break;
            }

            case SlideTransition.Zoom:
            {
                var scale = new ScaleTransform(1.06, 1.06);
                element.RenderTransform = scale;
                var settle = new DoubleAnimation(1.06, 1, duration) { EasingFunction = ease };
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, settle);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, settle);
                break;
            }
        }
    }

    /// <summary>
    /// A still copy of the words on screen, to take them off with
    /// <paramref name="how"/>. Null when there is nothing to see leave, or
    /// when it is a cut.
    /// </summary>
    private FrameworkElement? CopyOfText(TextMove how)
    {
        if (TextLayer.Visibility != Visibility.Visible
            || _wordsCovered // nobody sees them leave from under a name plate
            || MainText.Inlines.Count == 0
            || how.IsCut)
            return null;

        try
        {
            var copy = (FrameworkElement)XamlReader.Parse(XamlWriter.Save(TextLayer));
            copy.IsHitTestVisible = false;

            // Caught halfway through its own entrance, it leaves from there.
            copy.Opacity = TextLayer.Opacity;
            copy.RenderTransform = System.Windows.Media.Transform.Identity;
            return copy;
        }
        catch (Exception)
        {
            // Without the copy the old words simply vanish, as they used to.
            return null;
        }
    }

    /// <summary>
    /// Takes the copy of the old words off the screen: it fades and moves the
    /// opposite way to the arrival (out to the left, up, or shrinking a
    /// little), then goes away.
    /// </summary>
    private void TransitionOut(FrameworkElement copy, TextMove how)
    {
        var duration = TimeSpan.FromMilliseconds(how.Milliseconds);
        var ease = new QuadraticEase { EasingMode = EasingMode.EaseIn };

        WordsLayer.Children.Insert(WordsLayer.Children.IndexOf(TextLayer) + 1, copy);

        var fade = new DoubleAnimation(copy.Opacity, 0, duration) { EasingFunction = ease };
        fade.Completed += (_, _) => WordsLayer.Children.Remove(copy);

        copy.RenderTransformOrigin = new Point(0.5, 0.5);
        switch (how.Kind)
        {
            case SlideTransition.SlideLeft:
            {
                var move = new TranslateTransform();
                copy.RenderTransform = move;
                move.BeginAnimation(TranslateTransform.XProperty,
                    new DoubleAnimation(0, -CanvasWidth * 0.06, duration) { EasingFunction = ease });
                break;
            }

            case SlideTransition.SlideUp:
            {
                var move = new TranslateTransform();
                copy.RenderTransform = move;
                move.BeginAnimation(TranslateTransform.YProperty,
                    new DoubleAnimation(0, -CanvasHeight * 0.06, duration) { EasingFunction = ease });
                break;
            }

            case SlideTransition.Zoom:
            {
                var scale = new ScaleTransform(1, 1);
                copy.RenderTransform = scale;
                var shrink = new DoubleAnimation(1, 0.94, duration) { EasingFunction = ease };
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, shrink);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, shrink);
                break;
            }
        }

        copy.BeginAnimation(OpacityProperty, fade);
    }
}
