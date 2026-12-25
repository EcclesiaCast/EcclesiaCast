using Avalonia.Controls;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// Keeps a window inside the screen it opens on, before it opens: it is placed
/// in the middle of its owner with the size it has at that moment, and one
/// taller than a notebook's screen would leave its title bar or its bottom
/// buttons outside.
/// </summary>
internal static class ScreenFit
{
    /// <summary>Room for the borders of the window.</summary>
    private const double Margin = 16;

    /// <summary>For a window of fixed size that scrolls: the most it may measure.</summary>
    public static void Limit(Window window)
    {
        if (RoomFor(window) is not { } room)
            return;
        window.MaxWidth = Math.Min(window.MaxWidth, room.Width);
        window.MaxHeight = Math.Min(window.MaxHeight, room.Height);
    }

    /// <summary>For a window the operator can resize: the size it opens with, never under its minimum.</summary>
    public static void Open(Window window)
    {
        if (RoomFor(window) is not { } room)
            return;
        window.Width = Math.Max(window.MinWidth, Math.Min(window.Width, room.Width));
        window.Height = Math.Max(window.MinHeight, Math.Min(window.Height, room.Height));
    }

    /// <summary>What a window can measure on a screen whose working area is given in pixels.</summary>
    internal static (double Width, double Height) Room(int workingWidth, int workingHeight, double scaling) =>
        (workingWidth / scaling - Margin,
            BibleFormatHelpWindow.HeightLimit(double.PositiveInfinity, workingHeight, scaling));

    private static (double Width, double Height)? RoomFor(Window window)
    {
        var screen = (Modal.Owner is { } owner && !ReferenceEquals(owner, window)
            ? window.Screens.ScreenFromWindow(owner)
            : null) ?? window.Screens.Primary;
        return screen is { Scaling: > 0, WorkingArea: { Width: > 0, Height: > 0 } area }
            ? Room(area.Width, area.Height, screen.Scaling)
            : null;
    }
}
