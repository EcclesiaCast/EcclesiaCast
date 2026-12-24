using Avalonia;
using Avalonia.Controls;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// How the operator's window opens and what of it is remembered, as WPF's
/// MainWindow does (<see cref="WindowStart"/>): maximized the first time and
/// on a screen it does not fit, and otherwise with the size and the place it
/// had, when they are still on a screen.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>Call after <see cref="AttachLayoutPersistence"/> and before the window shows.</summary>
    internal void FitToScreen(MainWindowSettings settings)
    {
        var screens = Screens.All
            .Select(s => (s.WorkingArea, s.Scaling, s.IsPrimary))
            .ToList();
        FitToScreen(settings.ReadWindowText(), screens);
    }

    /// <summary>The screens come in pixels; the window's numbers are in the main screen's units, as in WPF.</summary>
    internal void FitToScreen(string? saved, IReadOnlyList<(PixelRect Area, double Scaling, bool Primary)> screens)
    {
        if (screens.Count == 0)
            return;

        var primary = screens.FirstOrDefault(s => s.Primary);
        if (primary.Area.Width <= 0)
            primary = screens[0];
        var scale = primary.Scaling > 0 ? primary.Scaling : 1;
        WindowArea Units(PixelRect area) =>
            new(area.X / scale, area.Y / scale, area.Width / scale, area.Height / scale);

        var start = WindowStart.For(
            saved, 1280, 800, MinWidth, MinHeight, Units(primary.Area), screens.Select(s => Units(s.Area)).ToList());
        var fit = start.Fit;
        WindowState = WindowState.Normal;
        MinWidth = fit.MinWidth;
        MinHeight = fit.MinHeight;
        Width = fit.Width;
        Height = fit.Height;
        _normalSize = new Size(fit.Width, fit.Height);
        if (start is { Left: double left, Top: double top })
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Position = new PixelPoint((int)Math.Round(left * scale), (int)Math.Round(top * scale));
        }
        if (fit.Maximize)
            WindowState = WindowState.Maximized;
    }

    /// <summary>
    /// Size, place and whether it was maximized. A window that is not Normal
    /// keeps the size and place saved before: Avalonia does not say the ones
    /// it would go back to.
    /// </summary>
    private void SaveWindowPlace(MainWindowSettings settings)
    {
        if (WindowState == WindowState.Normal)
        {
            var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
            var scale = screen is { Scaling: > 0 } ? screen.Scaling : 1;
            settings.WriteWindowText(WindowStart.Format(
                Width, Height, maximized: false, Position.X / scale, Position.Y / scale));
            return;
        }

        var state = WindowState == WindowState.Minimized ? _stateBeforeMinimized : WindowState;
        var maximized = state is WindowState.Maximized or WindowState.FullScreen;
        if (settings.ReadWindowText()?.Split(';') is { Length: >= 3 } parts)
        {
            parts[2] = maximized ? "max" : "normal";
            settings.WriteWindowText(string.Join(';', parts));
        }
        else
        {
            // Never opened before: the size it would go back to, not the maximized one.
            var size = maximized && _normalSize is { } normal ? normal : new Size(Width, Height);
            settings.WriteWindow(new WindowBounds(size.Width, size.Height, maximized));
        }
    }

    /// <summary>The size given at start, which a window that opens maximized goes back to.</summary>
    private Size? _normalSize;
}
