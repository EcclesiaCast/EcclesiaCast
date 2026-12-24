using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Stage;

namespace EcclesiaCast.App.Views;

/// <summary>
/// The stage display, full screen on its own monitor. What it shows is the
/// <see cref="Controls.StageView"/>; this window only places it, keeps it out
/// of the way of the keyboard and offers the way out.
/// </summary>
public partial class StageWindow : Window
{
    private DisplayInfo? _display;

    public StageWindow()
    {
        InitializeComponent();
        OutputAreaSettings.Changed += OnOutputAreaChanged;
    }

    protected override void OnClosed(EventArgs e)
    {
        OutputAreaSettings.Changed -= OnOutputAreaChanged;
        base.OnClosed(e);
    }

    private void OnOutputAreaChanged(object? sender, EventArgs e) => ApplyOutputArea();

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        ApplyOutputArea();
    }

    /// <summary>
    /// The stage screen's own area (tanda T): when it is an LED too, the view
    /// goes only in the rectangle its controller shows. Same as the output
    /// window, with its own numbers.
    /// </summary>
    private void ApplyOutputArea()
    {
        var area = _display is null ? null : OutputAreaSettings.For(_display);
        foreach (var element in new FrameworkElement[] { View, TestPattern })
        {
            if (area is { } a)
            {
                var toDip = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice
                            ?? System.Windows.Media.Matrix.Identity;
                element.HorizontalAlignment = HorizontalAlignment.Left;
                element.VerticalAlignment = VerticalAlignment.Top;
                element.Margin = new Thickness(a.X * toDip.M11, a.Y * toDip.M22, 0, 0);
                element.Width = a.Width * toDip.M11;
                element.Height = a.Height * toDip.M22;
            }
            else
            {
                element.ClearValue(HorizontalAlignmentProperty);
                element.ClearValue(VerticalAlignmentProperty);
                element.ClearValue(MarginProperty);
                element.ClearValue(WidthProperty);
                element.ClearValue(HeightProperty);
            }
        }

        var pattern = OutputAreaSettings.ShowsTestPatternOn(_display);
        TestPattern.Visibility = pattern ? Visibility.Visible : Visibility.Collapsed;
        if (pattern)
        {
            TestPattern.PixelWidth = area?.Width ?? _display!.Width;
            TestPattern.PixelHeight = area?.Height ?? _display!.Height;
        }
    }

    /// <summary>Which arrangement is drawn; the operator picks it under ▾ Escenario.</summary>
    public void ApplyLayout(StageLayout layout) => View.Layout = layout;

    /// <summary>Raised when the operator double-clicks the stage screen to close it.</summary>
    public event EventHandler? CloseRequested;

    public void ShowOn(DisplayInfo display)
    {
        _display = display;
        Show();
        MoveToDisplay();
        ShowHelpHint();
    }

    /// <summary>
    /// Flashes the way out for a few seconds. The window takes no keyboard
    /// focus by design, so Esc from the operator panel can't reach it; a
    /// double click can, and it works even when this window covers the panel.
    /// </summary>
    private void ShowHelpHint()
    {
        HelpHint.Visibility = Visibility.Visible;
        HelpHint.Opacity = 1;

        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(700))
        {
            BeginTime = TimeSpan.FromSeconds(6),
        };
        fade.Completed += (_, _) => HelpHint.Visibility = Visibility.Collapsed;
        HelpHint.BeginAnimation(OpacityProperty, fade);
    }

    private void Stage_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e) =>
        CloseRequested?.Invoke(this, EventArgs.Empty);

    // ── Posición en el monitor de escenario ──────────────────────

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        var hwnd = new WindowInteropHelper(this).Handle;
        _native.Prepare(new NativeWindowHandle(hwnd));
        MoveToDisplay();
    }

    private void MoveToDisplay()
    {
        if (_display is null)
            return;

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
            return;

        _native.Place(new NativeWindowHandle(hwnd), _display);
        ApplyOutputArea();
    }

    /// <summary>Full screen, on top and never taking the keyboard (Platform.Windows).</summary>
    private readonly IOutputWindowNative _native = new WindowsOutputWindowNative();
}
