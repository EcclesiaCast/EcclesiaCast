using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The tour drawn over the operator's window: everything is blurred and
/// darkened except one part, lit through a rounded hole, and a card beside it
/// says what that part is for. The steps, what the card says and where it goes
/// come from the common part (<see cref="WelcomeTour"/>, <see cref="TourCard"/>);
/// the window says which element each step lights and gets the chance to
/// prepare it.
/// </summary>
public sealed partial class WelcomeTourOverlay : UserControl
{
    private const double SpotPadding = 8;
    private const double CardGap = 16;
    private const double SpotRadius = 10;
    private static readonly TimeSpan Glide = TimeSpan.FromMilliseconds(320);

    private IReadOnlyList<TourStep> _steps = WelcomeTour.Steps;
    private bool _isWelcome = true;

    /// <summary>The welcome tour as this system reads it; null shows it as the file has it.</summary>
    internal IReadOnlyList<TourStep>? WelcomeSteps { get; set; }
    private Func<string, Control?> _find = _ => null;
    private Action<TourStep?>? _prepare;
    private TourRun _run = TourRun.ForTutorial([]);
    private Control? _content;
    private int _index = -1;

    // The lit rectangle as drawn now, and the glide from one part to the next.
    private Rect _spot;
    private Rect _glideFrom;
    private Rect _glideTo;
    private DateTime _glideStart;
    private readonly DispatcherTimer _frames = new() { Interval = TimeSpan.FromMilliseconds(16) };

    public WelcomeTourOverlay()
    {
        InitializeComponent();
        _frames.Tick += (_, _) => GlideOn();
        SizeChanged += (_, _) =>
        {
            if (!IsRunning)
                return;
            SizeBlur();
            Show(_index, animate: false);
        };
    }

    /// <summary>Raised once when the tour ends, finished or skipped.</summary>
    public event EventHandler? Finished;

    public bool IsRunning => _index >= 0;

    /// <summary>The step on show, for the tests.</summary>
    internal TourStep? Step => IsRunning ? _steps[_index] : null;

    /// <summary>The steps of the tour that is on, for the tests.</summary>
    internal IReadOnlyList<TourStep> Steps => _steps;

    /// <summary>Where the light is, or is going to; empty when nothing is lit.</summary>
    internal Rect Light => _frames.IsEnabled ? _glideTo : _spot;

    /// <summary>The light is still on its way to the part (for the pictures of the bench).</summary>
    internal bool IsGliding => _frames.IsEnabled;

    /// <summary>
    /// Something that opens next to the lit part (a menu's drop-down): the lit
    /// rectangle grows to hold it, in this overlay's coordinates.
    /// </summary>
    public Func<TourStep, Rect?>? ExtraSpot { get; set; }

    /// <summary>
    /// Where another window sits over this one (a window the step opened): the
    /// card stays out of it, in this overlay's coordinates.
    /// </summary>
    public Func<TourStep, Rect?>? KeepClear { get; set; }

    /// <summary>
    /// Starts at the greeting, or at the first step of <paramref name="steps"/>
    /// (a tutorial). <paramref name="content"/> is what gets blurred behind;
    /// <paramref name="find"/> gives the element a step lights;
    /// <paramref name="prepare"/> is told each step before it is measured, and
    /// null when the tour ends.
    /// </summary>
    public void Start(Control content, Func<string, Control?> find, Action<TourStep?>? prepare,
        IReadOnlyList<TourStep>? steps = null)
    {
        _isWelcome = steps is null;
        _steps = steps ?? WelcomeSteps ?? WelcomeTour.Steps;
        _content = content;
        _find = find;
        _prepare = prepare;
        IsVisible = true;
        UpdateLayout();
        SetUpBlur();
        _spot = default;
        _run = _isWelcome
            ? TourRun.ForWelcome(_steps, IsOnShow)
            : TourRun.ForTutorial(_steps);
        Show(Math.Max(0, _run.First), animate: false);
        Dispatcher.UIThread.Post(FocusNext, DispatcherPriority.Input);
    }

    /// <summary>Takes the tour away and gives the window back as it was.</summary>
    public void Stop()
    {
        if (!IsRunning)
            return;

        _index = -1;
        _frames.Stop();
        Blurred.Fill = null;
        Blurred.Effect = null;
        IsVisible = false;
        _prepare?.Invoke(null);
        Finished?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Keys while the tour is on (<see cref="TourKeys"/>). The window passes
    /// its keys here, before anything else sees them, while it runs.
    /// </summary>
    public void HandleKey(KeyEventArgs e)
    {
        if (!IsRunning || e.Handled)
            return;

        var key = e.Key switch
        {
            Key.Escape => TourKey.Escape,
            Key.Enter => TourKey.Enter,
            Key.Space => TourKey.Space,
            Key.Right => TourKey.Right,
            Key.Left => TourKey.Left,
            Key.Tab => TourKey.Tab,
            _ => TourKey.Other,
        };

        switch (TourKeys.For(key, FocusedCardButton() is not null))
        {
            case TourKeyAction.LeaveIt:
                return;
            case TourKeyAction.Stop:
                Stop();
                break;
            case TourKeyAction.Next:
                Move(1);
                break;
            case TourKeyAction.Back:
                Move(-1);
                break;
        }

        e.Handled = true;
    }

    /// <summary>Puts the keyboard back on the card, after a step opened something that took it.</summary>
    public void FocusNext()
    {
        if (IsRunning)
            NextButton.Focus();
    }

    private Button? FocusedCardButton() =>
        TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is Button button && Card.IsVisualAncestorOf(button)
            ? button
            : null;

    private void Next_Click(object? sender, RoutedEventArgs e) => Move(1);

    private void Back_Click(object? sender, RoutedEventArgs e) => Move(-1);

    private void Skip_Click(object? sender, RoutedEventArgs e) => Stop();

    private void Move(int direction)
    {
        var next = _run.Next(_index, direction);
        if (next >= 0)
            Show(next, animate: true);
        else if (direction > 0)
            Stop();
    }

    // The welcome tour opens nothing: a part shrunk to icons is left out.
    private bool IsOnShow(string target) =>
        _find(target) is { IsEffectivelyVisible: true } element && element.Bounds is { Width: > 24, Height: > 24 };

    // Small on purpose: a one-line box or a row of buttons is barely 24 tall.
    private bool IsMeasurable(string target) =>
        _find(target) is { IsEffectivelyVisible: true } element && element.Bounds is { Width: > 4, Height: > 4 };

    private void Show(int index, bool animate)
    {
        _index = index;
        var step = _steps[index];
        _prepare?.Invoke(step);
        Place(index, animate);

        // What the step has just opened may finish laying itself out after
        // this (a list filling up, a column changing width): look again.
        Dispatcher.UIThread.Post(() =>
        {
            if (_index != index)
                return;
            Place(index, animate: false, onlyIfMoved: true);
        }, DispatcherPriority.Loaded);
    }

    /// <summary>Measures the step's part, and puts the light and the card where they go.</summary>
    private void Place(int index, bool animate, bool onlyIfMoved = false)
    {
        var step = _steps[index];
        UpdateLayout();

        // A part inside a list with a scroll bar (the bottom of «Tiempos»)
        // is brought into view before it is measured.
        if (step.Target is { } inside && _find(inside) is { IsEffectivelyVisible: true } scrolled)
        {
            scrolled.BringIntoView();
            UpdateLayout();
        }

        var area = new TourBox(0, 0, Bounds.Width, Bounds.Height);
        var spot = default(TourBox);
        if (step.Target is { } part && IsMeasurable(part) && _find(part) is { } element
            && element.TransformToVisual(this) is { } toHere)
        {
            var bounds = new Rect(element.Bounds.Size).TransformToAABB(toHere);
            if (ExtraSpot?.Invoke(step) is { Width: > 0, Height: > 0 } extra)
                bounds = bounds.Union(extra);
            spot = WelcomeTour.Spot(new TourBox(bounds.X, bounds.Y, bounds.Width, bounds.Height), area, SpotPadding);
        }

        // The card keeps to the side of the window that another window left free.
        var cardArea = KeepClear?.Invoke(step) is { Width: > 0, Height: > 0 } busy
            ? WelcomeTour.CardArea(area, new TourBox(busy.X, busy.Y, busy.Width, busy.Height), Card.Width, CardGap)
            : area;

        var target = spot.IsEmpty ? default : new Rect(spot.X, spot.Y, spot.Width, spot.Height);
        if (onlyIfMoved && target == Light)
        {
            // The card may still have to move away from a window that has just opened.
            PlaceCard(spot, cardArea);
            return;
        }

        FillCard(index, step);
        PlaceCard(spot, cardArea);
        if (animate)
            _ = Fades.Watched(FadeIn().RunAsync(Card), nameof(Card));

        GlideTo(target, animate || (onlyIfMoved && _frames.IsEnabled));
    }

    private void PlaceCard(TourBox spot, TourBox area)
    {
        Card.Measure(new Size(Card.Width, double.PositiveInfinity));
        var (x, y) = WelcomeTour.PlaceCard(spot, area, Card.Width, Card.DesiredSize.Height, CardGap);
        Canvas.SetLeft(Card, Math.Round(x));
        Canvas.SetTop(Card, Math.Round(y));
    }

    private static Animation FadeIn() => new()
    {
        Duration = TimeSpan.FromMilliseconds(220),
        Children =
        {
            new KeyFrame { Cue = new Cue(0), Setters = { new Setter(OpacityProperty, 0.0) } },
            new KeyFrame { Cue = new Cue(1), Setters = { new Setter(OpacityProperty, 1.0) } },
        },
    };

    private void FillCard(int index, TourStep step)
    {
        var card = CoreTexts.TourCardOf(_run, _steps, index, _isWelcome);
        StepCount.Text = card.Count ?? string.Empty;
        StepCount.IsVisible = card.Count is not null;

        TitleText.Text = step.Title;
        BodyText.Text = step.Text;
        // Empty, it keeps its margin: the card is spaced as in Windows.
        PictureHost.Content = step.Picture is { } picture ? TutorialPicture.Create(picture) : null;
        NextButton.Content = card.Next;
        BackButton.IsVisible = card.ShowBack;
        SkipButton.Content = card.Skip;
        SkipButton.IsVisible = card.ShowSkip;
    }

    // ── El foco: se desliza de una parte a la otra ────────────────

    private void GlideTo(Rect target, bool animate)
    {
        if (!animate || target.Width <= 0)
        {
            _frames.Stop();
            ApplySpot(target);
            return;
        }

        // From nothing, the hole opens from the middle of the part.
        _glideFrom = _spot.Width <= 0 ? new Rect(target.Center, default(Size)) : _spot;
        _glideTo = target;
        _glideStart = DateTime.UtcNow;
        _frames.Start();
    }

    private void GlideOn()
    {
        var t = Math.Clamp((DateTime.UtcNow - _glideStart).TotalMilliseconds / Glide.TotalMilliseconds, 0, 1);
        var ease = 1 - Math.Pow(1 - t, 3);
        double Lerp(double a, double b) => a + (b - a) * ease;
        ApplySpot(new Rect(
            Lerp(_glideFrom.X, _glideTo.X), Lerp(_glideFrom.Y, _glideTo.Y),
            Lerp(_glideFrom.Width, _glideTo.Width), Lerp(_glideFrom.Height, _glideTo.Height)));
        if (t >= 1)
            _frames.Stop();
    }

    private void ApplySpot(Rect spot)
    {
        _spot = spot;
        Geometry whole = new RectangleGeometry(new Rect(Bounds.Size));
        var shape = spot.Width < 1 || spot.Height < 1
            ? whole
            : new CombinedGeometry(GeometryCombineMode.Exclude, whole,
                new RectangleGeometry(spot) { RadiusX = SpotRadius, RadiusY = SpotRadius });
        Shade.Data = shape;
        Blurred.Clip = shape;

        if (spot.Width < 1)
        {
            Ring.IsVisible = false;
            return;
        }

        Canvas.SetLeft(Ring, spot.X);
        Canvas.SetTop(Ring, spot.Y);
        Ring.Width = spot.Width;
        Ring.Height = spot.Height;
        Ring.IsVisible = true;
    }

    // ── Lo de atrás, borroso ──────────────────────────────────────

    /// <summary>
    /// A live, blurred copy of the window under the dark layer. In the mode
    /// for slow computers there is no blur, just a darker layer.
    /// </summary>
    private void SetUpBlur()
    {
        if (PerformanceMode.IsLow || _content is null)
        {
            Blurred.Fill = null;
            Blurred.Effect = null;
            Shade.Fill = new SolidColorBrush(Color.FromArgb(0xD8, 0x09, 0x0B, 0x10));
            return;
        }

        Shade.Fill = new SolidColorBrush(Color.FromArgb(0xB0, 0x09, 0x0B, 0x10));
        Blurred.Fill = new VisualBrush { Visual = _content, Stretch = Stretch.Fill };
        Blurred.Effect = new BlurEffect { Radius = 7 };
        SizeBlur();
    }

    private void SizeBlur()
    {
        if (_content is null)
            return;
        var origin = _content.TranslatePoint(default, this) ?? default;
        Canvas.SetLeft(Blurred, origin.X);
        Canvas.SetTop(Blurred, origin.Y);
        Blurred.Width = _content.Bounds.Width;
        Blurred.Height = _content.Bounds.Height;
    }
}
