using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using EcclesiaCast.Core.Logos;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Rendering;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The slide on the projector, in Avalonia: the same control as the WPF
/// <c>SlideView</c> (text and its second version, caption, extra boxes, logo,
/// countdown, announcement, black), with the same properties. The size of the
/// letters comes from the shared <see cref="SlideTextFit"/>, measured with
/// Avalonia's own engine (<see cref="AvaloniaTextMetrics"/>).
///
/// The operator points at words over the Live preview with
/// <c>ShowSelection</c> and <c>PhraseBetween</c>
/// (SlideView.Pointing.cs). The logo is framed and filled like a background
/// (<see cref="MediaFraming"/>); a video logo's moving picture comes from the
/// output's hidden player (<see cref="ProjectedView"/>).
/// </summary>
public partial class SlideView : UserControl
{
    public static readonly StyledProperty<SlideContent?> SlideProperty =
        AvaloniaProperty.Register<SlideView, SlideContent?>(nameof(Slide));

    public static readonly StyledProperty<OutputState> StateProperty =
        AvaloniaProperty.Register<SlideView, OutputState>(nameof(State), OutputState.Content);

    public static readonly StyledProperty<bool> AnimateTransitionsProperty =
        AvaloniaProperty.Register<SlideView, bool>(nameof(AnimateTransitions));

    public static readonly StyledProperty<string?> OverlayProperty =
        AvaloniaProperty.Register<SlideView, string?>(nameof(Overlay));

    /// <summary>Typeface of the lower-third announcement; null or empty is Segoe UI.</summary>
    public static readonly StyledProperty<string?> OverlayFontFamilyProperty =
        AvaloniaProperty.Register<SlideView, string?>(nameof(OverlayFontFamily));

    /// <summary>Size of the lower-third announcement, in canvas units; held between 20 and 160.</summary>
    public static readonly StyledProperty<double> OverlayFontSizeProperty =
        AvaloniaProperty.Register<SlideView, double>(nameof(OverlayFontSize), OverlayStyle.DefaultSize);

    /// <summary>The logo shown in the Logo state; null uses the built-in wordmark.</summary>
    public static readonly StyledProperty<Logo?> LogoProperty =
        AvaloniaProperty.Register<SlideView, Logo?>(nameof(Logo));

    /// <summary>True in the output window (as in WPF; the video logo uses it from batch 10).</summary>
    public static readonly StyledProperty<bool> IsLiveOutputProperty =
        AvaloniaProperty.Register<SlideView, bool>(nameof(IsLiveOutput));

    /// <summary>On the real output, the picture a video logo is being played into.</summary>
    public static readonly StyledProperty<IImage?> LogoVideoFrameProperty =
        AvaloniaProperty.Register<SlideView, IImage?>(nameof(LogoVideoFrame));

    /// <summary>The "we start in 5:00" screen. Null while there is no countdown.</summary>
    public static readonly StyledProperty<Countdown?> CountdownProperty =
        AvaloniaProperty.Register<SlideView, Countdown?>(nameof(Countdown));

    public static readonly StyledProperty<HighlightSet?> HighlightProperty =
        AvaloniaProperty.Register<SlideView, HighlightSet?>(nameof(Highlight));

    private static readonly IBrush HighlightBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xC3, 0x4A));

    private const double SecondarySpacing = SlideTextFit.SecondarySpacing;

    /// <summary>How long the announcement and the countdown take to fade, as in WPF.</summary>
    private static readonly TimeSpan MessageFade = TimeSpan.FromMilliseconds(280);

    private static AvaloniaFontCatalog Fonts => AvaloniaFontCatalog.Current;

    /// <summary>Gives a text the face WPF would draw (<see cref="AvaloniaFontCatalog.Face"/>).</summary>
    private static void Face(TextBlock text, string? family, FontWeight weight, bool italic = false) =>
        Fonts.Face(family, (int)weight, italic).ApplyTo(text);

    private string? _lastBackgroundImagePath;
    private DispatcherTimer? _countdownTicker;
    private bool _lowDetail;
    private bool _overMedia;

    public SlideView()
    {
        InitializeComponent();

        // The XAML of WPF says «Segoe UI» on every text; here the font really
        // drawn for it (Selawik where it is missing), in the face WPF draws
        // for the weight the XAML asks (the notice's Medium is Semibold).
        // An Avalonia TextBlock cuts what goes past its frame; WPF's does not,
        // and with tight line spacing the last line's letters go past it.
        foreach (var text in new[] { MainText, SecondaryText, CaptionText, LogoText, CountdownHeading, CountdownClock, OverlayText })
        {
            Face(text, "Segoe UI", text.FontWeight, text.FontStyle != FontStyle.Normal);
            text.ClipToBounds = false;
        }

        MainText.SizeChanged += (_, _) => UpdateBands();
        SecondaryText.SizeChanged += (_, _) => UpdateBands();
        TextLayer.SizeChanged += (_, _) => UpdateBands();

        OnStateChanged(State);
    }

    public SlideContent? Slide
    {
        get => GetValue(SlideProperty);
        set => SetValue(SlideProperty, value);
    }

    public OutputState State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public bool AnimateTransitions
    {
        get => GetValue(AnimateTransitionsProperty);
        set => SetValue(AnimateTransitionsProperty, value);
    }

    public string? Overlay
    {
        get => GetValue(OverlayProperty);
        set => SetValue(OverlayProperty, value);
    }

    public string? OverlayFontFamily
    {
        get => GetValue(OverlayFontFamilyProperty);
        set => SetValue(OverlayFontFamilyProperty, value);
    }

    public double OverlayFontSize
    {
        get => GetValue(OverlayFontSizeProperty);
        set => SetValue(OverlayFontSizeProperty, value);
    }

    /// <summary>What to paint over the projected text, marker-pen style: typed terms and pointed-at appearances.</summary>
    public HighlightSet? Highlight
    {
        get => GetValue(HighlightProperty);
        set => SetValue(HighlightProperty, value);
    }

    public Logo? Logo
    {
        get => GetValue(LogoProperty);
        set => SetValue(LogoProperty, value);
    }

    public bool IsLiveOutput
    {
        get => GetValue(IsLiveOutputProperty);
        set => SetValue(IsLiveOutputProperty, value);
    }

    public IImage? LogoVideoFrame
    {
        get => GetValue(LogoVideoFrameProperty);
        set => SetValue(LogoVideoFrameProperty, value);
    }

    public Countdown? Countdown
    {
        get => GetValue(CountdownProperty);
        set => SetValue(CountdownProperty, value);
    }

    /// <summary>
    /// Draws the text without its shadow and outline, for the operator's
    /// small previews. The projector never sets this.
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

    /// <summary>
    /// True while a media background (image or video) is showing behind this
    /// view: the theme's own background colour then stays transparent.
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

    /// <summary>Re-reads the slide's theme and re-renders. Call after editing themes.</summary>
    public void Refresh() => OnSlideChanged();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SlideProperty)
            OnSlideChanged();
        else if (change.Property == StateProperty)
            OnStateChanged(change.GetOldValue<OutputState>());
        else if (change.Property == OverlayProperty)
            OnOverlayChanged();
        else if (change.Property == OverlayFontFamilyProperty || change.Property == OverlayFontSizeProperty)
            ApplyOverlayFont();
        else if (change.Property == LogoProperty || change.Property == IsLiveOutputProperty
                 || change.Property == LogoVideoFrameProperty)
            RenderLogo();
        else if (change.Property == CountdownProperty)
            OnCountdownChanged();
        else if (change.Property == HighlightProperty)
            RenderText();
        else if (change.Property == NamePlateProperty)
            OnNamePlateChanged();
        else if (change.Property == PlateBlindProperty)
            NamePlateLayer.Clip = PlateBlind < 0 ? null : new RectangleGeometry(new Rect(0, 0, PlateBlind, 2000));
    }

    private SlideStyle Style => new(Slide);

    private SlideTheme CurrentTheme => Slide?.Theme ?? SlideTheme.Fallback;

    private void ApplyOverlayFont()
    {
        Face(OverlayText, OverlayStyle.FontOrDefault(OverlayFontFamily), FontWeight.Medium);
        OverlayText.FontSize = OverlayStyle.ClampSize(OverlayFontSize);
    }

    // ── Cuadros de texto extra ───────────────────────────────────

    /// <summary>
    /// Draws the slide's extra text boxes. They are part of the slide's own
    /// design rather than the theme, so they are rebuilt whenever the slide
    /// changes; most slides have none and this does nothing.
    /// </summary>
    private void RenderExtraBoxes()
    {
        ExtraBoxLayer.Children.Clear();
        RenderElements();
        var style = Style;

        foreach (var box in Slide?.Override?.TextBoxes ?? [])
        {
            // The box is a frame the text sits inside, exactly like the main
            // one: the vertical alignment decides where within it. Its card
            // and accent stroke are drawn as the cards draw them, as WPF's
            // SlideDecor.Box (tanda 28n: a sermon's titles lost their stroke).
            // Drawn over 1920×1080: stretched to the canvas, its letters as they are.
            var placed = _canvas.Place(box);
            var holder = ThumbnailDecor.Box(placed, style.FontFamily, style.Case);
            Canvas.SetLeft(holder, placed.X);
            Canvas.SetTop(holder, placed.Y);
            ExtraBoxLayer.Children.Add(holder);
        }
    }

    private void OnSlideChanged()
    {
        _selection = null;

        // Which of the theme's three transitions this is depends on what was
        // written before (TextTransitions, as WPF). The copy of those words is
        // taken before the new slide overwrites them.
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
        var style = Style;

        RootCanvas.Background = theme.TransparentBackground || _overMedia
            ? Brushes.Transparent
            : BackgroundBrush.Of(theme, BrushFromHex(theme.BackgroundColor, "#10141E"));
        ApplyBackgroundImage(theme.BackgroundImagePath);
        ApplyThemeBackdrop();

        // The card holds the words: it takes their place on the screen (WPF's MainCard).
        MainCard.HorizontalAlignment = style.AlignH switch
        {
            HAlign.Left => HorizontalAlignment.Left,
            HAlign.Right => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Center,
        };
        MainCard.VerticalAlignment = style.AlignV switch
        {
            VAlign.Top => VerticalAlignment.Top,
            VAlign.Bottom => VerticalAlignment.Bottom,
            _ => VerticalAlignment.Center,
        };

        var alignment = Alignment(style.AlignH);
        var foreground = BrushFromHex(style.TextColor, "#FFFFFF");

        Face(MainText, style.FontFamily, style.Bold ? FontWeight.SemiBold : FontWeight.Normal, style.Italic);
        MainText.Foreground = foreground;
        MainText.TextAlignment = alignment;
        MainText.TextDecorations = BuildDecorations(style);
        MainText.Effect = BuildOutline(style);
        MainTextShadow.Effect = BuildShadow(style);

        // La 2ª versión bíblica: mismo estilo que la principal, o el suyo.
        var matches = theme.SecondaryMatchesPrimary;
        Face(SecondaryText, style.FontFamily, matches && style.Bold ? FontWeight.SemiBold : FontWeight.Normal,
            matches ? style.Italic : theme.SecondaryItalic);
        SecondaryText.Foreground = matches ? foreground : BrushFromHex(theme.SecondaryColor, "#C9D4E8");
        SecondaryText.TextAlignment = alignment;
        SecondaryText.Effect = BuildOutline(style);
        SecondaryTextShadow.Effect = BuildShadow(style);
        SecondaryTextShadow.Margin = new Thickness(0, SecondarySpacing, 0, 0);

        CaptionLayer.Margin = new Thickness(theme.MarginHorizontal, theme.MarginVertical * 0.5,
            theme.MarginHorizontal, theme.MarginVertical * 0.5);
        Face(CaptionText, theme.CaptionFontFamily ?? theme.FontFamily, FontWeight.Normal);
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

    /// <summary>
    /// The drop shadow behind the text, at the configured strength: as in WPF,
    /// 3 pixels down and to the right (315°), blurred as the theme says.
    /// </summary>
    private IEffect? BuildShadow(SlideStyle style)
    {
        var opacity = Math.Clamp(style.ShadowOpacity, 0, 1);
        if (LowDetail || !style.Shadow || opacity <= 0)
            return null;

        return new DropShadowDirectionEffect
        {
            BlurRadius = Math.Clamp(CurrentTheme.ShadowBlur, 0, 80),
            ShadowDepth = 3,
            Direction = 315,
            Color = Colors.Black,
            Opacity = opacity,
        };
    }

    /// <summary>
    /// The outline, built as BuildOutline in WPF: a tight, fully opaque halo
    /// of the outline colour hugging every letter, drawn as a shadow that does
    /// not move. (Plan B, a real stroke around the letters, is for batch 13.)
    /// </summary>
    private IEffect? BuildOutline(SlideStyle style)
    {
        var width = Math.Clamp(style.OutlineWidth, 0, 40);
        if (LowDetail || width <= 0)
            return null;

        return new DropShadowEffect
        {
            Color = ColorFromHex(style.OutlineColor, "#000000"),
            BlurRadius = width,
            OffsetX = 0,
            OffsetY = 0,
            Opacity = 1,
        };
    }

    private static TextDecorationCollection? BuildDecorations(SlideStyle style)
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

    private void ApplyBackgroundImage(string? path)
    {
        if (path == _lastBackgroundImagePath)
            return;
        _lastBackgroundImagePath = path;
        BackgroundImage.Source = LoadBitmap(path);
    }

    /// <summary>
    /// Shows the theme's image and dimmer behind the words, unless a media is
    /// on screen: then the media wins and the image steps aside. The dimmer
    /// only stays up while the words are shown, so it can't darken the media
    /// alone.
    /// </summary>
    private void ApplyThemeBackdrop()
    {
        BackgroundImage.IsVisible = !_overMedia && BackgroundImage.Source != null;
        DimLayer.Opacity = _overMedia && State != OutputState.Content
            ? 0
            : Math.Clamp(CurrentTheme.BackgroundDim, 0, 1);
    }

    // ── Texto ────────────────────────────────────────────────────

    private void RenderText()
    {
        var style = Style;
        var main = Transform(Slide?.MainText);
        var secondary = Transform(Slide?.SecondaryText);

        // "Fit to width" keeps each written line unbroken; otherwise wrap.
        var wrapping = style.FitToWidth ? TextWrapping.NoWrap : TextWrapping.Wrap;
        MainText.TextWrapping = wrapping;
        SecondaryText.TextWrapping = wrapping;

        // The words as written (with their casing): the marks are looked up
        // in these, even where a wrapped line is broken by hand below. Both
        // are the same length, so a position means the same letter in either.
        var writtenMain = main;
        var writtenSecondary = secondary;

        // The quick text with a name plate up keeps to the space above it.
        var fitted = Slide is { BesideNamePlate: true } quick ? QuickTextBesidePlate.Room(quick, PlateTop) : Slide;
        var fit = SlideTextFit.Fit(AvaloniaTextMetrics.Current, fitted, main, secondary, 1.0, _canvas);
        TextLayer.Margin = new Thickness(fit.Margin.Left, fit.Margin.Top, fit.Margin.Right, fit.Margin.Bottom);
        MainText.FontSize = fit.FontSize;
        SecondaryText.FontSize = style.SecondarySize(fit.FontSize);
        DressMainCard(fit.FontSize, style.AlignH);

        MainText.LineHeight = style.LineSpacing is double spacing && spacing > 0
            ? fit.FontSize * spacing
            : double.NaN;
        // With its own line spacing, the letters sit in each line where WPF puts them.
        var shift = Fonts.Face(style.FontFamily, style.Weight, style.Italic)
            .WpfBaselineShift(fit.FontSize, MainText.LineHeight);
        MainText.RenderTransform = shift == 0 ? null : new TranslateTransform(0, shift);

        // Right or centred, a wrapped line must not end in its space (WPF
        // leaves it out when aligning; Avalonia counts it).
        if (wrapping == TextWrapping.Wrap && style.AlignH != HAlign.Left)
        {
            var metrics = AvaloniaTextMetrics.Current;
            var matches = CurrentTheme.SecondaryMatchesPrimary;
            if (main is not null)
                main = metrics.BreakWhereWrapped(main, style.FontFamily, style.Weight, style.Italic,
                    fit.FontSize, fit.Width, double.IsNaN(MainText.LineHeight) ? null : MainText.LineHeight,
                    EmphasisRuns.Of(Slide, main));
            if (secondary is not null)
                secondary = metrics.BreakWhereWrapped(secondary, style.FontFamily,
                    matches ? style.Weight : SlideTextFit.NormalWeight,
                    matches ? style.Italic : CurrentTheme.SecondaryItalic,
                    SecondaryText.FontSize, fit.Width, null);
        }

        _mainText = (writtenMain, main);
        RenderWithHighlight(MainText, main, writtenMain, isMain: true);
        RenderWithHighlight(SecondaryText, secondary, writtenSecondary, isMain: false);

        // The holder goes too, not just the text: its top margin would leave
        // a gap under every single-version verse.
        var hasSecondary = !string.IsNullOrEmpty(secondary);
        SecondaryText.IsVisible = hasSecondary;
        SecondaryTextShadow.IsVisible = hasSecondary;

        var hasCaption = !string.IsNullOrEmpty(Slide?.Caption);
        CaptionText.Text = Slide?.Caption ?? string.Empty;
        CaptionText.IsVisible = CurrentTheme.ShowCaption && hasCaption;

        UpdateBands();
    }

    /// <summary>
    /// The card behind the main words and their accent stroke (a bar down
    /// their side or a rule under them), from the slide's own design: what a
    /// sermon design puts on its titles. Sized by the letter, as on the cards
    /// of the grid. WPF's SlideView.DressMainCard (review of 28k: the Mac
    /// screen drew neither, the cards did).
    /// </summary>
    private void DressMainCard(double fontSize, HAlign align)
    {
        var over = Slide?.Override;
        var place = over?.BarPlace ?? BarPlace.None;
        ThumbnailDecor.Dress(MainCard, over?.Fill, over?.Bar, place, fontSize);

        if (place == BarPlace.Under && ThumbnailDecor.Brush(over?.Bar) is { } rule)
        {
            var model = ThumbnailDecor.Rule(rule, fontSize, align);
            MainRule.Fill = rule;
            MainRule.Width = model.Width;
            MainRule.Height = model.Height;
            MainRule.Margin = model.Margin;
            MainRule.HorizontalAlignment = model.HorizontalAlignment;
            MainRule.IsVisible = true;
        }
        else
        {
            MainRule.IsVisible = false;
        }
    }

    private string? Transform(string? text) => SlideTextFit.ApplyCase(text, Style.Case);

    /// <summary>The text, with the words of the highlight painted as with a marker pen.</summary>
    private void RenderWithHighlight(TextBlock target, string? text, string? written, bool isMain)
    {
        target.Inlines?.Clear();
        target.Text = null;
        if (string.IsNullOrEmpty(text))
            return;

        // Pointed-at appearances belong to the main text only: their
        // position means nothing in the second version below it.
        var marked = (Highlight ?? HighlightSet.None).Resolve(written, includeSpans: isMain);

        // A selection being dragged on the Live preview wins over the marks
        // under it: it shows exactly the words under the mouse.
        TextSpan? selection = isMain && _selection is { } swept && swept.End <= text.Length
            ? swept
            : null;

        // The words written between asterisks, in the second letter.
        var emphasis = isMain ? EmphasisRuns.Of(Slide, text) : null;

        if (marked.Count == 0 && selection is null && emphasis is null)
        {
            target.Text = text;
            return;
        }

        var cuts = new SortedSet<int> { 0, text.Length };
        foreach (var mark in marked.Concat(emphasis?.Spans ?? []))
        {
            cuts.Add(Math.Min(mark.Start, text.Length));
            cuts.Add(Math.Min(mark.End, text.Length));
        }

        if (selection is { } picked)
        {
            cuts.Add(picked.Start);
            cuts.Add(picked.End);
        }

        var inlines = new InlineCollection();
        var edges = cuts.ToList();
        for (var i = 0; i + 1 < edges.Count; i++)
        {
            var piece = new TextSpan(edges[i], edges[i + 1] - edges[i]);
            if (piece.Length == 0)
                continue;
            var run = new Run(text.Substring(piece.Start, piece.Length));
            if (emphasis is not null && emphasis.Spans.Any(e => e.Contains(piece)))
                EmphasisRuns.Dress(run, emphasis, Slide);
            if (selection is { } chosen && chosen.Contains(piece))
            {
                run.Background = SelectionBrush;
            }
            else if (marked.Any(m => m.Contains(piece)))
            {
                run.Background = HighlightBrush;
                run.Foreground = Brushes.Black;
            }
            inlines.Add(run);
        }
        target.Inlines = inlines;
    }

    // ── Franjas ──────────────────────────────────────────────────

    /// <summary>
    /// The bands of colour behind each line (Temas → «Franjas»). Where each
    /// band goes is the shared <see cref="LineBandLayout"/>; here only the
    /// lines are read, and Avalonia says them straight away.
    /// </summary>
    private void UpdateBands()
    {
        var theme = CurrentTheme;
        DrawBands(MainBands, MainText, theme);
        DrawBands(SecondaryBands, SecondaryText, theme);
    }

    private void DrawBands(Canvas canvas, TextBlock text, SlideTheme theme)
    {
        canvas.Children.Clear();
        if (theme.LineBand == LineBand.None || !text.IsVisible || text.Bounds.Width <= 0
            || (string.IsNullOrEmpty(text.Text) && text.Inlines is not { Count: > 0 }))
            return;

        var lines = LineBandLayout.Lines(LineBoxes(text, canvas));

        // The edges of the screen, in the canvas's coordinates: the text layer
        // starts at its own margin from the left of the 1920 px canvas.
        var layerLeft = TextLayer.Margin.Left;
        var origin = canvas.TranslatePoint(new Point(0, 0), TextLayer) ?? default;
        var screenLeft = -(origin.X + layerLeft);
        var screenRight = CanvasWidth - (origin.X + layerLeft);

        var color = ColorFromHex(theme.LineBandColor, "#000000");
        var brush = new SolidColorBrush(color, Math.Clamp(theme.LineBandOpacity, 0, 1));

        foreach (var band in LineBandLayout.Bands(lines, theme.LineBand, text.FontSize, screenLeft, screenRight))
        {
            var rect = new Rectangle { Width = band.Width, Height = band.Height, Fill = brush };
            Canvas.SetLeft(rect, band.X);
            Canvas.SetTop(rect, band.Y);
            canvas.Children.Add(rect);
        }
    }

    /// <summary>
    /// The box of the words of every line of the text, in the canvas's
    /// coordinates: from its first letter to its last, without the space
    /// where it wraps.
    /// </summary>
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

    /// <summary>The lines of the main text as they were cut, for the benches and the tests.</summary>
    internal IReadOnlyList<string> MainLines() => LinesOf(MainText);

    internal static IReadOnlyList<string> LinesOf(TextBlock text)
    {
        var all = text.Inlines is { Count: > 0 } inlines
            ? string.Concat(inlines.OfType<Run>().Select(r => r.Text))
            : text.Text ?? string.Empty;
        return text.TextLayout.TextLines
            .Select(l => all.Substring(l.FirstTextSourceIndex, Math.Min(l.Length, all.Length - l.FirstTextSourceIndex)).Trim())
            .ToList();
    }

    // ── Logo ─────────────────────────────────────────────────────

    private string? _lastLogoImagePath;

    /// <summary>
    /// Paints the Logo state: a colour, plus an image (or the poster of a video
    /// logo) or free text. On the live output a video logo shows its moving
    /// picture (<see cref="LogoVideoFrame"/>).
    /// </summary>
    private void RenderLogo()
    {
        var logo = Logo;

        if (logo is null)
        {
            LogoLayer.Background = BrushFromHex("#10141E", "#10141E");
            LogoImage.IsVisible = false;
            LogoImage.Source = null;
            _lastLogoImagePath = null;
            MediaFraming.Apply(LogoImage, null, CanvasWidth, CanvasHeight);
            RenderLogoFill(null);
            LogoText.Text = "EcclesiaCast";
            Face(LogoText, "Segoe UI", FontWeight.SemiBold);
            LogoText.FontSize = 120;
            LogoText.Foreground = Brushes.White;
            LogoText.IsVisible = true;
            return;
        }

        LogoLayer.Background = BrushFromHex(logo.BackgroundColor, "#10141E");

        LogoText.IsVisible = logo.Kind == LogoKind.Text;
        if (logo.Kind == LogoKind.Text)
        {
            LogoText.Text = logo.Text;
            Face(LogoText, string.IsNullOrWhiteSpace(logo.FontFamily) ? "Segoe UI" : logo.FontFamily,
                logo.Bold ? FontWeight.SemiBold : FontWeight.Normal);
            LogoText.FontSize = Math.Clamp(logo.FontSize, 10, 400);
            LogoText.Foreground = BrushFromHex(logo.TextColor, "#FFFFFF");
        }

        var path = logo.Kind switch
        {
            LogoKind.Image => logo.Path,
            LogoKind.Video => logo.PosterPath,
            _ => null,
        };

        if (logo.Kind == LogoKind.Video && LogoVideoFrame is { } frame)
        {
            // A path that never matches: the poster is loaded again when the video goes.
            _lastLogoImagePath = "\u0001video";
            LogoImage.Source = frame;
            LogoImage.IsVisible = true;
        }
        else if (path != _lastLogoImagePath)
        {
            _lastLogoImagePath = path;
            LogoImage.Source = LoadBitmap(path);
            LogoImage.IsVisible = LogoImage.Source is not null;
        }

        // Framed exactly like a background: zoom, shift, fixed size and fill.
        var framing = LogoImage.Source is null ? null : logo.AsFramedMedia();
        MediaFraming.Apply(LogoImage, framing, CanvasWidth, CanvasHeight);
        RenderLogoFill(framing);
    }

    /// <summary>
    /// The frame of a video logo was written again: Avalonia does not see the
    /// pixels of a bitmap change by itself.
    /// </summary>
    public void RedrawLogoVideo()
    {
        if (LogoImage.IsVisible && ReferenceEquals(LogoImage.Source, LogoVideoFrame))
            LogoImage.InvalidateVisual();
    }

    private string? _lastLogoFillKey;

    /// <summary>
    /// What fills the screen around a logo that does not cover it: the colour
    /// of the layer, or on top of it a blurred copy of the logo or an image of
    /// the media library. A video logo fills with a blurred still of itself.
    /// </summary>
    private void RenderLogoFill(MediaItem? framing)
    {
        var ownStill = framing is { Type: MediaType.Video, FillMediaId: MediaItem.FillWithSelfId }
                       && !string.IsNullOrWhiteSpace(framing.ThumbnailPath);
        var fill = framing is null || !MediaFraming.NeedsFill(framing) ? null
            : framing.FillsWithSelf || ownStill ? framing
            : framing.FillMediaId is int id and > 0 ? MediaLookup.Find(id) : null;

        // Only a still can be drawn here; a video fill shows its poster.
        var fillPath = fill is null ? null
            : ReferenceEquals(fill, framing) ? (ownStill ? framing!.ThumbnailPath : framing!.Path)
            : fill.Type == MediaType.Image ? fill.Path : fill.ThumbnailPath;
        var key = fillPath is null ? null : $"{(ReferenceEquals(fill, framing) ? "self" : "lib")}|{fillPath}";
        if (key == _lastLogoFillKey)
            return;
        _lastLogoFillKey = key;

        if (fillPath is null)
        {
            LogoFillImage.Source = null;
            LogoFillImage.IsVisible = false;
            return;
        }

        // The video's poster is loaded on its own: the logo image may be the moving picture.
        IImage? own = !ReferenceEquals(fill, framing) ? null
            : ownStill ? LoadBitmap(fillPath) : LogoImage.Source;
        LogoFillImage.Source = ReferenceEquals(fill, framing)
            ? MediaFraming.BlurredFill(own) ?? own
            : LoadBitmap(fillPath);
        LogoFillImage.IsVisible = LogoFillImage.Source is not null;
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

        var contentVisible = State == OutputState.Content;
        TextLayer.IsVisible = contentVisible;
        CaptionLayer.IsVisible = contentVisible;
        ExtraBoxLayer.IsVisible = contentVisible;
        BehindLayer.IsVisible = contentVisible;
        FrontLayer.IsVisible = contentVisible;
        ApplyThemeBackdrop();

        var blackTarget = State == OutputState.Black ? 1d : 0d;
        if (AnimateTransitions)
        {
            FadeLogoLayer(State == OutputState.Logo);
            _ = Fades.Fade(BlackLayer, blackTarget, TransitionSettings.Current.Black);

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
            _ = Fades.Fade(LogoLayer, 1, TimeSpan.Zero);
            LogoLayer.IsVisible = State == OutputState.Logo;
            _ = Fades.Fade(BlackLayer, blackTarget, TimeSpan.Zero);
        }
    }

    /// <summary>
    /// The logo comes in and goes out fading over the time set in «Transiciones».
    /// On the way out the layer is only taken off once it is invisible, and only
    /// if the logo has not been asked for again meanwhile.
    /// </summary>
    private async void FadeLogoLayer(bool show)
    {
        var duration = TransitionSettings.Current.Logo;
        var from = LogoLayer.IsVisible ? LogoLayer.Opacity : 0;

        if (show)
        {
            LogoLayer.IsVisible = true;
            await Fades.Fade(LogoLayer, from, 1, duration);
            return;
        }

        if (!LogoLayer.IsVisible)
            return;

        if (await Fades.Fade(LogoLayer, from, 0, duration) && State != OutputState.Logo)
        {
            LogoLayer.IsVisible = false;
            LogoLayer.Opacity = 1;
        }
    }

    /// <summary>
    /// The countdown redraws four times a second while it is up, and the
    /// timer is only alive during that time: every preview is one of these
    /// controls, and none of them should wake up for a screen nobody asked for.
    /// </summary>
    private async void OnCountdownChanged()
    {
        _countdownTicker ??= new DispatcherTimer(TimeSpan.FromMilliseconds(250), DispatcherPriority.Normal,
            (_, _) => RenderCountdown());

        // «Sólo en la transmisión»: nothing of it on the screens.
        if (Countdown is not { OnScreen: true })
        {
            _countdownTicker.Stop();

            // Stopped, it fades away with the last time it showed.
            var gone = !(AnimateTransitions && CountdownLayer.IsVisible)
                       || await Fades.Fade(CountdownLayer, 0, MessageFade, Fades.EaseOut);
            if (gone && Countdown is not { OnScreen: true })
            {
                CountdownLayer.IsVisible = false;
                CountdownLayer.Opacity = 1;
            }
            return;
        }

        // Paused or given more time while it is up: it changes in place,
        // without fading in again (as WPF).
        var wasUp = CountdownLayer.IsVisible && CountdownLayer.Opacity > 0.99;

        _countdownTicker.Start();
        ApplyCountdownStyle(Countdown.Style);
        RenderCountdown();

        _ = AnimateTransitions && !wasUp
            ? Fades.Fade(CountdownLayer, 0, 1, MessageFade, Fades.EaseOut)
            : Fades.Fade(CountdownLayer, 1, TimeSpan.Zero);
    }

    /// <summary>The countdown's style: typefaces, colours, glow and box (WPF's ApplyCountdownStyle).</summary>
    private void ApplyCountdownStyle(CountdownStyle style)
    {
        style = style.Normalized();
        Face(CountdownHeading, style.HeadingFont, FontWeight.Light);
        CountdownHeading.Foreground = BrushFromHex(style.HeadingColor, "#FFFFFF");
        Face(CountdownClock, style.ClockFont, style.ClockBold ? FontWeight.SemiBold : FontWeight.Light);
        CountdownClock.Foreground = BrushFromHex(style.ClockColor, "#FFFFFF");

        var glow = ColorFromHex(style.GlowColor, "#000000");
        if (CountdownHeading.Effect is DropShadowEffect headingGlow)
            headingGlow.Color = glow;
        if (CountdownClock.Effect is DropShadowEffect clockGlow)
            clockGlow.Color = glow;

        CountdownPanel.Background = style.Panel ? BrushFromHex(CountdownLook.PanelColor, "#000000") : Brushes.Transparent;
        CountdownPanel.Padding = style.Panel
            ? new Thickness(CountdownLook.PanelPaddingSide, CountdownLook.PanelPaddingTop,
                CountdownLook.PanelPaddingSide, CountdownLook.PanelPaddingBottom)
            : new Thickness(0);
        _countdownStyle = style;
    }

    private CountdownStyle _countdownStyle = CountdownStyle.Classic;

    private void RenderCountdown()
    {
        if (Countdown is not { OnScreen: true } countdown)
            return;

        CountdownLayer.IsVisible = true;
        var now = DateTimeOffset.Now;
        var finished = countdown.HasFinished(now);

        // Once it hits zero the heading has nothing left to introduce.
        CountdownHeading.Text = CountdownLook.HeadingText(_countdownStyle, countdown.Heading, System.Globalization.CultureInfo.CurrentCulture);
        CountdownHeading.IsVisible = !finished && !string.IsNullOrWhiteSpace(countdown.Heading);

        var text = countdown.Format(now);
        if (CountdownClock.Text != text)
            CountdownClock.Text = text;

        // A closing message ("¡Bienvenidos!") is words, not digits: at the
        // clock's size it would run off both sides of the screen.
        CountdownClock.FontSize = CountdownLook.ClockFontSize(_countdownStyle, finished);
        CountdownClock.TextWrapping = finished ? TextWrapping.Wrap : TextWrapping.NoWrap;
        CountdownClock.MaxWidth = finished ? CanvasWidth - CountdownLook.FinishedSideRoom : double.PositiveInfinity;
    }

    private async void OnOverlayChanged()
    {
        if (!string.IsNullOrWhiteSpace(Overlay))
        {
            OverlayText.Text = Overlay;
            OverlayLayer.IsVisible = true;
            if (NamePlateLayer.IsVisible)
                PlaceNamePlate();
            _ = AnimateTransitions
                ? Fades.Fade(OverlayLayer, 0, 1, MessageFade, Fades.EaseOut)
                : Fades.Fade(OverlayLayer, 1, TimeSpan.Zero);
            return;
        }

        // The message leaves the way it came: fading, with its words still on
        // it until it is gone.
        var gone = !(AnimateTransitions && OverlayLayer.IsVisible)
                   || await Fades.Fade(OverlayLayer, 0, MessageFade, Fades.EaseOut);
        if (gone && string.IsNullOrWhiteSpace(Overlay))
        {
            OverlayLayer.IsVisible = false;
            OverlayLayer.Opacity = 1;
            OverlayText.Text = string.Empty;
            if (NamePlateLayer.IsVisible)
                PlaceNamePlate();
        }
    }

    // ── Transición entre diapositivas ────────────────────────────

    /// <summary>
    /// Brings the words in the way <paramref name="how"/> says (fade, slide
    /// left or up, zoom), in its time: each theme carries its own entrance,
    /// change and exit. Whatever an earlier transition left behind goes first.
    /// The movement is drawn by <see cref="Tweens"/> with the numbers of
    /// <see cref="TextTransitionSteps"/>; at its end the layer is exactly as
    /// it is when nothing moves it, so the still words never change.
    /// </summary>
    private void TransitionIn(Control element, TextMove how)
    {
        if (_moves.Remove(element, out var running))
            running.Stop();
        _ = Fades.Fade(element, 1, TimeSpan.Zero);
        Pose(element, LayerPose.Still);

        if (how.IsCut)
            return;

        var kind = how.Kind;
        _moves[element] = Tweens.Run(
            element,
            TimeSpan.FromMilliseconds(how.Milliseconds),
            t => Pose(element, TextTransitionSteps.Arrive(kind, t, CanvasWidth, CanvasHeight)),
            () => _moves.Remove(element));
    }

    /// <summary>The entrance under way of each layer of words.</summary>
    private readonly Dictionary<Control, Tween> _moves = [];

    /// <summary>Puts a layer where a movement says, around its centre.</summary>
    private static void Pose(Control element, LayerPose pose)
    {
        element.Opacity = pose.Opacity;
        if (pose.IsInPlace)
        {
            element.RenderTransform = null;
            return;
        }

        element.RenderTransformOrigin = RelativePoint.Center;
        var matrix = Matrix.CreateScale(pose.Scale, pose.Scale) * Matrix.CreateTranslation(pose.OffsetX, pose.OffsetY);
        if (element.RenderTransform is MatrixTransform transform)
            transform.Matrix = matrix;
        else
            element.RenderTransform = new MatrixTransform(matrix);
    }

    /// <summary>
    /// A still picture of the words on screen, to take them off with
    /// <paramref name="how"/>. Null when there is nothing to see leave, or
    /// when it is a cut. (WPF copies the controls; Avalonia cannot, so the
    /// copy is a picture of them.)
    /// </summary>
    private Image? CopyOfText(TextMove how)
    {
        if (!TextLayer.IsVisible
            || (string.IsNullOrEmpty(MainText.Text) && MainText.Inlines is not { Count: > 0 })
            || how.IsCut
            || TextLayer.Bounds.Width < 1 || TextLayer.Bounds.Height < 1)
            return null;

        try
        {
            var size = new PixelSize((int)Math.Ceiling(TextLayer.Bounds.Width), (int)Math.Ceiling(TextLayer.Bounds.Height));
            var picture = new RenderTargetBitmap(size);
            picture.Render(TextLayer);
            return new Image
            {
                Source = picture,
                Width = TextLayer.Bounds.Width,
                Height = TextLayer.Bounds.Height,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(TextLayer.Bounds.X, TextLayer.Bounds.Y, 0, 0),
                IsHitTestVisible = false,
                // Caught halfway through its own entrance, it leaves from there.
                Opacity = TextLayer.Opacity,
            };
        }
        catch (Exception)
        {
            // Without the copy the old words simply vanish.
            return null;
        }
    }

    /// <summary>
    /// Takes the copy of the old words off the screen: it fades and moves the
    /// opposite way to the arrival (out to the left, up, or shrinking a
    /// little), then goes away.
    /// </summary>
    private void TransitionOut(Image copy, TextMove how)
    {
        // Beside the words, as WPF: over the theme's picture, and hidden with them by a name plate.
        WordsLayer.Children.Insert(WordsLayer.Children.IndexOf(TextLayer) + 1, copy);

        var kind = how.Kind;
        var from = copy.Opacity;
        Tweens.Run(
            copy,
            TimeSpan.FromMilliseconds(how.Milliseconds),
            t => Pose(copy, TextTransitionSteps.Leave(kind, t, from, CanvasWidth, CanvasHeight)),
            () =>
            {
                WordsLayer.Children.Remove(copy);
                (copy.Source as IDisposable)?.Dispose();
            });
    }

    // ── Ayudantes ────────────────────────────────────────────────

    private static TextAlignment Alignment(HAlign align) => align switch
    {
        HAlign.Left => TextAlignment.Left,
        HAlign.Right => TextAlignment.Right,
        _ => TextAlignment.Center,
    };

    private static Bitmap? LoadBitmap(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return null;

        try
        {
            using var stream = File.OpenRead(path);
            return Bitmap.DecodeToWidth(stream, 1920);
        }
        catch
        {
            // Ilegible: queda el color de fondo.
            return null;
        }
    }

    private static IBrush BrushFrom(string? hex, IBrush fallback) =>
        !string.IsNullOrWhiteSpace(hex) && Color.TryParse(hex, out var color) ? new SolidColorBrush(color) : fallback;

    private static IBrush BrushFromHex(string? hex, string fallback) => new SolidColorBrush(ColorFromHex(hex, fallback));

    private static Color ColorFromHex(string? hex, string fallback) =>
        !string.IsNullOrWhiteSpace(hex) && Color.TryParse(hex, out var color) ? color : Color.Parse(fallback);
}
