using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Platform.Mac;
using EcclesiaCast.Presentation.Services;
using Serilog;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// What the output and the stage windows share: no border, the exact size
/// of their screen, shown without taking the keyboard from the operator,
/// cursor hidden. <see cref="IOutputWindowNative"/> does what Avalonia does
/// not: on Windows it never takes the keyboard and covers the screen in
/// pixels; on a Mac it goes above the menu bar and the Dock and stays on
/// every Space. macOS's own full screen is never used.
/// </summary>
public abstract class FullScreenWindow : Window
{
    private readonly IOutputWindowNative _native;
    private bool _prepared;

    protected FullScreenWindow(IOutputWindowNative native)
    {
        _native = native;

        WindowDecorations = WindowDecorations.None;
        ShowActivated = false;
        ShowInTaskbar = false;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Background = Brushes.Black;
        Cursor = new Cursor(StandardCursorType.None);
        FontFamily = AvaloniaFontCatalog.Current.Resolve("Segoe UI"); // no se traduce: font name

        // The area of an LED screen is in pixels: laid out again when it changes
        // in «Ajustes», or when the window lands on a screen of another scale.
        OutputAreaSettings.Changed += OnOutputAreaChanged;
        ScalingChanged += OnOutputAreaChanged;
        ScalingChanged += (_, _) => CoverDisplayAgain();
        Closed += (_, _) => OutputAreaSettings.Changed -= OnOutputAreaChanged;

        // On Windows the plain «always on top» is enough. On a Mac Avalonia's
        // Topmost sets its own (lower) level, which would undo the native one.
        Topmost = !OperatingSystem.IsMacOS();
    }

    /// <summary>The screen it was last shown on.</summary>
    public DisplayInfo? Display { get; private set; }

    /// <summary>
    /// Shows the window over the whole of <paramref name="display"/>: first
    /// where and how big (Avalonia counts in points, so a Retina screen is
    /// its pixels over its scale), then shown, then the native call.
    /// </summary>
    protected void ShowOnDisplay(DisplayInfo display)
    {
        Display = display;
        ApplyOutputArea();
        var scale = display.Scale > 0 ? display.Scale : 1;
        Position = new PixelPoint(display.X, display.Y);
        Width = display.Width / scale;
        Height = display.Height / scale;

        if (!_prepared && NativeHandle() is { IsEmpty: false } early)
        {
            _native.Prepare(early);
            _prepared = true;
        }

        Show();

        if (NativeHandle() is { IsEmpty: false } handle)
        {
            if (!_prepared)
            {
                _native.Prepare(handle);
                _prepared = true;
            }

            _native.Place(handle, display);
            Log.Information("{Window} en {Display}: {W}×{H} pixeles, escala {Scale}",
                Title, display.DeviceName, display.Width, display.Height, display.Scale);

            // Again a moment later: shows in the log whether anything put the
            // window back below the menu bar after it opened.
            if (OperatingSystem.IsMacOS())
                DispatcherTimer.RunOnce(
                    () => MacOutputWindowNative.Describe(NativeHandle(), "un segundo después"), // no se traduce: log only
                    TimeSpan.FromSeconds(1));
        }
    }

    /// <summary>
    /// Windows gives the window the scale of its screen once it is already
    /// there, and Avalonia then resizes it by the difference: with the
    /// operator's screen at 125 % and the projector at 100 %, the first time
    /// it was left at 1536×864 with the desktop showing around it. That resize
    /// comes right after this event, so the screen is covered again after it.
    /// </summary>
    private void CoverDisplayAgain()
    {
        if (!OperatingSystem.IsWindows())
            return;

        Dispatcher.UIThread.Post(() =>
        {
            if (!IsVisible || Display is not { } display)
                return;

            TimesCoveredAgain++;
            if (NativeHandle() is { IsEmpty: false } handle)
                _native.Place(handle, display);
        });
    }

    /// <summary>For the tests, where there is no window of the system to look at.</summary>
    internal int TimesCoveredAgain { get; private set; }

    // ── Pantalla LED: el área de la salida donde va la imagen ────

    /// <summary>What goes only in the area of the screen, when it has one; null leaves it alone (the floating window).</summary>
    protected virtual Layoutable? AreaContent => null;

    private OutputTestPattern? _pattern;

    /// <summary>
    /// The test pattern above everything in <paramref name="layers"/>, words
    /// and shutter included, when «Ajustes» puts it on this screen.
    /// </summary>
    protected void AddTestPattern(Panel layers)
    {
        _pattern = new OutputTestPattern { IsVisible = false, IsHitTestVisible = false };
        layers.Children.Add(_pattern);
    }

    /// <summary>For the tests.</summary>
    internal OutputTestPattern? TestPattern => _pattern;

    private void OnOutputAreaChanged(object? sender, EventArgs e) => ApplyOutputArea();

    /// <summary>
    /// An LED controller shows only a rectangle of what it gets (Ajustes →
    /// Pantallas → «Pantalla LED»): the picture goes in that rectangle, at its
    /// shape, and the rest stays black. Without an area it fills the screen, as
    /// always. The output and the stage each have their own.
    /// </summary>
    private void ApplyOutputArea()
    {
        if (AreaContent is not { } content || Display is not { } display)
            return;

        var area = OutputAreaSettings.For(display);
        PlaceInArea(content, area, display);
        if (_pattern is not { } pattern)
            return;

        PlaceInArea(pattern, area, display);
        pattern.PixelWidth = area?.Width ?? display.Width;
        pattern.PixelHeight = area?.Height ?? display.Height;
        pattern.IsVisible = OutputAreaSettings.ShowsTestPatternOn(display);
    }

    private void PlaceInArea(Layoutable content, OutputArea? saved, DisplayInfo display)
    {
        if (saved is not { } area)
        {
            content.ClearValue(HorizontalAlignmentProperty);
            content.ClearValue(VerticalAlignmentProperty);
            content.ClearValue(MarginProperty);
            content.ClearValue(WidthProperty);
            content.ClearValue(HeightProperty);
            return;
        }

        // The area is in pixels of the output; Avalonia lays out in its own
        // units. The screen's own scale until the window is on it.
        var scale = IsVisible && RenderScaling > 0 ? RenderScaling : display.Scale > 0 ? display.Scale : 1;
        content.HorizontalAlignment = HorizontalAlignment.Left;
        content.VerticalAlignment = VerticalAlignment.Top;
        content.Margin = new Thickness(area.X / scale, area.Y / scale, 0, 0);
        content.Width = area.Width / scale;
        content.Height = area.Height / scale;
    }

    private NativeWindowHandle NativeHandle() =>
        TryGetPlatformHandle() is { } handle ? new NativeWindowHandle(handle.Handle, handle.HandleDescriptor) : default;

    /// <summary>
    /// The way out, flashed for a few seconds: the window takes no keyboard
    /// by design, and with a single screen it covers the operator's panel.
    /// </summary>
    protected static Border Hint(string text) => new()
    {
        IsVisible = false,
        IsHitTestVisible = false,
        VerticalAlignment = VerticalAlignment.Top,
        HorizontalAlignment = HorizontalAlignment.Center,
        Background = new SolidColorBrush(Color.Parse("#CC2F63C9")),
        CornerRadius = new CornerRadius(0, 0, 10, 10),
        Padding = new Thickness(26, 12),
        Child = new TextBlock { Text = text, FontSize = 20, Foreground = Brushes.White },
    };

    private int _hintVersion;

    protected void Flash(Border hint)
    {
        var version = ++_hintVersion;
        Fades.Stop(hint, OpacityProperty);
        hint.Opacity = 1;
        hint.IsVisible = true;

        DispatcherTimer.RunOnce(async () =>
        {
            if (version != _hintVersion)
                return;
            if (await Fades.Fade(hint, 1, 0, TimeSpan.FromMilliseconds(700)) && version == _hintVersion)
                hint.IsVisible = false;
        }, TimeSpan.FromSeconds(6));
    }
}
