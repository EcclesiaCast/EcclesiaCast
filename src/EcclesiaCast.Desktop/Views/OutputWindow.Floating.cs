using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Platform.Mac;
using EcclesiaCast.Platform.Windows;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// «⧉ En una ventana», as the WPF <c>OutputWindow.Floating.cs</c>: the same
/// output in an ordinary window, with a border and a taskbar (or Dock) button.
/// It moves, minimizes and closes (closing switches the output off), and keeps
/// the shape chosen on its right-click menu while it is resized. The sizes and
/// the place are remembered in <see cref="FloatingOutputSettings"/>, in pixels
/// of the screen, the same setting the WPF window writes.
/// </summary>
public sealed partial class OutputWindow
{
    /// <summary>This is the floating window, not a full screen on a display.</summary>
    public bool IsFloating { get; }

    private readonly IScreenList? _screenList;
    private DispatcherTimer? _saveLater;
    private bool _placed;
    private bool _closingForGood;

    /// <summary>The floating window and the full screen swap: this one goes for real.</summary>
    public void CloseForGood()
    {
        _closingForGood = true;
        Close();
    }

    private static double Ratio => FloatingOutput.RatioOf(FloatingOutputSettings.Current.Shape);

    private void MakeFloating(Control layers)
    {
        var layout = FloatingOutputSettings.Current;
        WindowDecorations = WindowDecorations.Full;
        CanResize = true;
        CanMaximize = true;
        CanMinimize = true;
        ShowInTaskbar = true;
        // Opens without taking the keyboard from the operator panel.
        ShowActivated = false;
        Topmost = layout.AlwaysOnTop;
        // WPF's 260×180 count the border and the title bar; here they are only
        // the inside. With 260×180 the small size of the menu (640×360) lost
        // its shape on a screen at 225 % or more.
        MinWidth = 244;
        MinHeight = 141;
        // The pointer stays: it is a window to grab, move and right-click.
        ClearValue(CursorProperty);

        _stage.HorizontalAlignment = HorizontalAlignment.Center;
        _stage.VerticalAlignment = VerticalAlignment.Center;
        layers.SizeChanged += (_, e) => FitStage(e.NewSize);

        ContextMenu = new ContextMenu();
        ContextMenu.Opening += (_, _) => FillMenu();

        // Dragged, resized: kept a moment after it stops.
        _saveLater = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _saveLater.Tick += (_, _) => SaveLayout();
        PositionChanged += (_, _) => SaveSoon();
        Resized += (_, _) => SaveSoon();
        // macOS may tell the scale of its screen a moment after it opened.
        ScalingChanged += (_, _) => FitOpeningSize();

        Closing += OnFloatingClosing;
        Closed += (_, _) => _saveLater.Stop();

        if (OperatingSystem.IsWindows())
            Win32Properties.AddWndProcHookCallback(this, FloatingHook);
    }

    private nint FloatingHook(nint hwnd, uint message, nint wParam, nint lParam, ref bool handled)
    {
        if (!WindowsOutputWindowNative.KeepShapeWhileSizing(hwnd, message, wParam, lParam, Ratio))
            return 0;

        handled = true;
        return 1;
    }

    // ── Tamaño y lugar ───────────────────────────────────────────

    private void ShowFloating(bool wasHidden)
    {
        var opening = !_placed;
        if (opening)
        {
            _placed = true;
            Place();
        }

        // Stays where the operator left it; back from «off» it comes up again
        // even if it had been minimized.
        Show();
        if (wasHidden && WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;

        if (opening)
        {
            _openingSize = FloatingOutputSettings.Current.Picture;
            FitOpeningSize();
        }

        KeepShapeOnAMac();
    }

    /// <summary>The size it opens with, until it is kept again (<see cref="SaveLayout"/>).</summary>
    private PictureSize? _openingSize;

    /// <summary>
    /// The size remembered is in pixels, and the scale to turn it into points is
    /// only sure once the window is on its screen: on a Mac Avalonia lists every
    /// screen with a scale of 1, Retina or not, while the window's own is 2. With
    /// the list's alone the window opened twice as big every time.
    /// </summary>
    private void FitOpeningSize()
    {
        if (_openingSize is { } size)
            SizeTo(size);
    }

    private double PixelsPerPoint => RenderScaling > 0 ? RenderScaling : 1;

    private void SizeTo(PictureSize size)
    {
        var scale = PixelsPerPoint;
        Width = size.Width / scale;
        Height = size.Height / scale;
    }

    /// <summary>Where and how big it was left, rescued if that screen is gone.</summary>
    private void Place()
    {
        var layout = FloatingOutputSettings.Current;
        var picture = layout.Picture;
        var screens = _screenList?.GetDisplays() ?? [];
        var main = screens.FirstOrDefault(s => s.IsPrimary) ?? screens.FirstOrDefault();

        var never = double.IsNaN(layout.Left) || double.IsNaN(layout.Top);
        var on = never
            ? main
            : screens.FirstOrDefault(s => layout.Left >= s.X && layout.Left < s.X + s.Width
                                          && layout.Top >= s.Y && layout.Top < s.Y + s.Height) ?? main;
        // On a Mac the list says 1 for every screen (see FitOpeningSize).
        var scale = OperatingSystem.IsMacOS() ? PixelsPerPoint : on is { Scale: > 0 } ? on.Scale : 1;
        Width = picture.Width / scale;
        Height = picture.Height / scale;

        if (main is null)
            return;

        // A window's place is told in pixels on Windows and in points on a Mac.
        var unit = OperatingSystem.IsMacOS() ? 1 : scale;
        var width = (int)Math.Round(Width * unit);
        var height = (int)Math.Round(Height * unit);
        var wanted = never
            ? new ScreenRect(int.MinValue / 2, int.MinValue / 2, int.MinValue / 2 + width, int.MinValue / 2 + height)
            : new ScreenRect((int)layout.Left, (int)layout.Top, (int)layout.Left + width, (int)layout.Top + height);
        var (left, top) = FloatingOutput.Rescue(wanted, screens.Select(RectOf).ToList(), RectOf(main));
        Position = new PixelPoint(left, top);
    }

    private static ScreenRect RectOf(DisplayInfo screen) =>
        new(screen.X, screen.Y, screen.X + screen.Width, screen.Y + screen.Height);

    /// <summary>The picture centred at its shape inside whatever the window measures (maximized, say).</summary>
    private void FitStage(Size room)
    {
        if (!IsFloating)
            return;

        var fit = FloatingOutput.Fit(room.Width, room.Height, Ratio);
        _stage.Width = fit.Width;
        _stage.Height = fit.Height;
    }

    private void KeepShapeOnAMac()
    {
        if (OperatingSystem.IsMacOS() && TryGetPlatformHandle() is { } handle)
            MacOutputWindowNative.KeepContentShape(new(handle.Handle, handle.HandleDescriptor), Ratio);
    }

    /// <summary>Makes the inside of the window — the picture — exactly that size, in pixels of the screen.</summary>
    internal void SetPictureSize(PictureSize size)
    {
        if (!IsFloating)
            return;

        if (WindowState != WindowState.Normal)
            WindowState = WindowState.Normal;

        _openingSize = null;
        SizeTo(size);
        SaveSoon();
    }

    /// <summary>The other shape keeps the height the picture has, so the window only widens or narrows.</summary>
    internal void ChangeShape(OutputShape shape)
    {
        if (!IsFloating || shape == FloatingOutputSettings.Current.Shape)
            return;

        var picture = double.IsNaN(_stage.Height) ? ClientSize.Height : _stage.Height;
        var height = Math.Max(1, (int)Math.Round(picture * PixelsPerPoint));
        FloatingOutputSettings.Set(FloatingOutputSettings.Current with { Shape = shape });
        KeepShapeOnAMac();
        FitStage(ClientSize);
        SetPictureSize(FloatingOutput.WithWidth(shape, (int)Math.Round(height * FloatingOutput.RatioOf(shape))));
    }

    private void SaveSoon()
    {
        _saveLater?.Stop();
        _saveLater?.Start();
    }

    /// <summary>Keeps size, place and «siempre visible» for the next time.</summary>
    internal void SaveLayout()
    {
        _saveLater?.Stop();
        _openingSize = null;
        if (!IsFloating || !IsVisible || WindowState != WindowState.Normal)
            return;

        var width = (int)Math.Round(ClientSize.Width * PixelsPerPoint);
        if (width <= 0)
            return;

        FloatingOutputSettings.Set(FloatingOutputSettings.Current with
        {
            PictureWidth = width,
            Left = Position.X,
            Top = Position.Y,
            AlwaysOnTop = Topmost,
        });
    }

    /// <summary>Closing the window is switching the output off; it is kept to open again.</summary>
    private void OnFloatingClosing(object? sender, WindowClosingEventArgs e)
    {
        SaveLayout();

        // The program itself is closing (or the system): it goes.
        if (_closingForGood || e.CloseReason != WindowCloseReason.WindowClosing)
            return;

        e.Cancel = true;
        TurnOffRequested?.Invoke(this, EventArgs.Empty);
    }

    // ── Menú del clic derecho ────────────────────────────────────

    internal void FillMenu()
    {
        var menu = ContextMenu!;
        var shape = FloatingOutputSettings.Current.Shape;
        var items = new List<Control>
        {
            ShapeItem(Textos.Salida_Ventana_Forma169, OutputShape.Wide, shape),
            ShapeItem(Textos.Salida_Ventana_Forma43, OutputShape.Classic, shape),
            ShapeItem(Textos.Salida_Ventana_Forma916, OutputShape.Vertical, shape),
            new Separator(),
        };

        foreach (var size in FloatingOutput.QuickSizes(shape))
        {
            var item = new MenuItem { Header = string.Format(Textos.Salida_Ventana_Tamano, size) };
            item.Click += (_, _) => SetPictureSize(size);
            items.Add(item);
        }

        var onTop = new MenuItem
        {
            Header = Textos.Salida_Ventana_SiempreVisible,
            ToggleType = MenuItemToggleType.CheckBox,
            IsChecked = Topmost,
        };
        ToolTip.SetTip(onTop, Textos.Salida_Ventana_SiempreVisible_Ayuda);
        onTop.Click += (_, _) => SetAlwaysOnTop(onTop.IsChecked);

        var off = new MenuItem { Header = Textos.Salida_Ventana_Apagar };
        off.Click += (_, _) => TurnOffRequested?.Invoke(this, EventArgs.Empty);

        items.AddRange([new Separator(), onTop, new Separator(), off]);
        menu.ItemsSource = items;
    }

    internal void SetAlwaysOnTop(bool onTop)
    {
        Topmost = onTop;
        FloatingOutputSettings.Set(FloatingOutputSettings.Current with { AlwaysOnTop = onTop });
        SaveLayout();
    }

    private MenuItem ShapeItem(string header, OutputShape value, OutputShape current)
    {
        var item = new MenuItem
        {
            Header = header,
            ToggleType = MenuItemToggleType.CheckBox,
            IsChecked = value == current,
        };
        item.Click += (_, _) => ChangeShape(value);
        return item;
    }
}
