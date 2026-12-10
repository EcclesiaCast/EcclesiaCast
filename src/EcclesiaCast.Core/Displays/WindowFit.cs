using System.Globalization;

namespace EcclesiaCast.Core.Displays;

/// <summary>
/// How a window of a wanted size opens on a screen. One that does not fit opens
/// maximized: centered at its size, the bar with minimize, maximize and close
/// was left outside a 1366×768 screen. All sizes in WPF units, so Windows'
/// scaling (125 %, 150 %) is already counted.
/// </summary>
public sealed record WindowFit(double Width, double Height, double MinWidth, double MinHeight, bool Maximize)
{
    public static WindowFit For(
        double width, double height, double minWidth, double minHeight, double areaWidth, double areaHeight)
    {
        // The smallest size gives way too, or the maximized window would still stick out.
        minWidth = Math.Min(minWidth, areaWidth);
        minHeight = Math.Min(minHeight, areaHeight);
        return new WindowFit(
            Math.Clamp(width, minWidth, areaWidth),
            Math.Clamp(height, minHeight, areaHeight),
            minWidth,
            minHeight,
            width > areaWidth || height > areaHeight);
    }
}

/// <summary>A rectangle in WPF units: a screen's working area, or where a window was.</summary>
public readonly record struct WindowArea(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;
    public double Bottom => Top + Height;

    /// <summary>
    /// Whether <paramref name="other"/> is inside, give or take <paramref name="slack"/>:
    /// a window snapped to an edge sits a few units out, where its invisible border is.
    /// </summary>
    public bool Contains(WindowArea other, double slack = 0) =>
        other.Left >= Left - slack && other.Top >= Top - slack
        && other.Right <= Right + slack && other.Bottom <= Bottom + slack;
}

/// <summary>
/// How the main window opens. Maximized, unless the operator left it not
/// maximized the last time: then with the size and the place it had, as long
/// as it still fits (a monitor may have been unplugged since). Saved as
/// "width;height;state;left;top"; copies saved before 1.6.1 have no place.
/// </summary>
public sealed record WindowStart(WindowFit Fit, double? Left, double? Top)
{
    /// <summary>Windows 10 and 11 leave about 7 pixels of invisible border around a window.</summary>
    public const double BorderSlack = 12;

    public static WindowStart For(
        string? saved, double defaultWidth, double defaultHeight, double minWidth, double minHeight,
        WindowArea workArea, IReadOnlyList<WindowArea> screens)
    {
        var last = Parse(saved);
        var width = Math.Max(minWidth, last?.Width ?? defaultWidth);
        var height = Math.Max(minHeight, last?.Height ?? defaultHeight);
        var fit = WindowFit.For(width, height, minWidth, minHeight, workArea.Width, workArea.Height);

        // The size it keeps is the one it gets back when the operator un-maximizes it.
        if (last is null or { Maximized: true })
            return new WindowStart(fit with { Maximize = true }, null, null);
        if (fit.Maximize || last.Left is not double left || last.Top is not double top)
            return new WindowStart(fit, null, null);

        // The whole window on one screen, or it opens centered on the main one.
        var place = new WindowArea(left, top, fit.Width, fit.Height);
        return screens.Any(screen => screen.Contains(place, BorderSlack))
            ? new WindowStart(fit, left, top)
            : new WindowStart(fit, null, null);
    }

    /// <summary>What <see cref="For"/> reads back.</summary>
    public static string Format(double width, double height, bool maximized, double left, double top) =>
        string.Join(';',
            width.ToString("0", CultureInfo.InvariantCulture),
            height.ToString("0", CultureInfo.InvariantCulture),
            maximized ? "max" : "normal",
            left.ToString("0", CultureInfo.InvariantCulture),
            top.ToString("0", CultureInfo.InvariantCulture));

    private sealed record Saved(double Width, double Height, bool Maximized, double? Left, double? Top);

    private static Saved? Parse(string? saved)
    {
        var parts = saved?.Split(';');
        if (parts is not { Length: >= 3 }
            || !TryRead(parts[0], out var width) || !TryRead(parts[1], out var height)
            || width <= 0 || height <= 0)
            return null;

        double? left = null, top = null;
        if (parts.Length >= 5 && TryRead(parts[3], out var l) && TryRead(parts[4], out var t))
            (left, top) = (l, t);
        return new Saved(width, height, parts[2] == "max", left, top);
    }

    // Older copies were written with the computer's culture; the numbers are whole, so both read the same.
    private static bool TryRead(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        || double.TryParse(text, out value);
}
