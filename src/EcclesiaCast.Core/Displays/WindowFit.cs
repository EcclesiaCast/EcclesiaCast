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
