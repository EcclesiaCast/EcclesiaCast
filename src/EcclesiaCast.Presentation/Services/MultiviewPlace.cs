using System.Globalization;
using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// Where the Multivista window was left: its place and size, and whether it
/// was maximized. It is written as «left;top;width;height» and, when maximized,
/// «;max» at the end: the same text the WPF window keeps under
/// <see cref="Key"/>. The Avalonia window uses this class; WPF keeps its own
/// code, which does the same.
/// </summary>
public sealed record MultiviewPlace(double Left, double Top, double Width, double Height, bool Maximized)
{
    /// <summary>The name under which the place is kept in the settings.</summary>
    public const string Key = "multiview.bounds";

    /// <summary>The text that is saved.</summary>
    public string Format()
    {
        var numbers = new[] { Left, Top, Width, Height }
            .Select(v => v.ToString("0", CultureInfo.InvariantCulture));
        return string.Join(";", numbers) + (Maximized ? ";max" : string.Empty);
    }

    /// <summary>
    /// What was saved, or null when there is nothing usable: not four numbers,
    /// or a size under the window's minimum.
    /// </summary>
    public static MultiviewPlace? Parse(string? saved, double minWidth, double minHeight)
    {
        var parts = saved?.Split(';') ?? [];
        if (parts.Length < 4)
            return null;

        var numbers = parts.Take(4)
            .Select(p => double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : double.NaN)
            .ToArray();
        if (numbers.Any(double.IsNaN) || numbers[2] < minWidth || numbers[3] < minHeight)
            return null;

        return new MultiviewPlace(numbers[0], numbers[1], numbers[2], numbers[3], parts.Length > 4 && parts[4] == "max");
    }

    /// <summary>
    /// The window left there would be mostly on <paramref name="screen"/>: its
    /// centre falls on it. The place is in pixels and the size is not, so the
    /// screen's scale counts.
    /// </summary>
    public bool LiesOn(DisplayInfo screen)
    {
        var x = Left + Width * screen.Scale / 2;
        var y = Top + Height * screen.Scale / 2;
        return x >= screen.X && x < screen.X + screen.Width && y >= screen.Y && y < screen.Y + screen.Height;
    }

    /// <summary>
    /// The title strip of the window still falls on the desktop (a monitor may
    /// be gone): the same test WPF does, a 200 × 40 piece from the top left corner.
    /// </summary>
    public bool FallsOn(double desktopLeft, double desktopTop, double desktopWidth, double desktopHeight)
    {
        var stripRight = Left + Math.Min(Width, 200);
        var stripBottom = Top + 40;
        return stripRight > desktopLeft && Left < desktopLeft + desktopWidth
            && stripBottom > desktopTop && Top < desktopTop + desktopHeight;
    }
}
