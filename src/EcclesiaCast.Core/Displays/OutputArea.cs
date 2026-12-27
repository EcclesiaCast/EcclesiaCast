using EcclesiaCast.Core.Localization;
using System.Globalization;

namespace EcclesiaCast.Core.Displays;

/// <summary>
/// The part of an output where the picture really goes, for an LED screen
/// (pedido del 13/12/2026). Its controller takes 1920×1080 from the PC and
/// shows only a rectangle of it, usually from the top left corner: the
/// church's is 1152×768. The program draws the picture in that rectangle, at
/// its shape, and leaves the rest black. In pixels of the output, as Windows
/// gives them.
/// </summary>
public readonly record struct OutputArea(int X, int Y, int Width, int Height)
{
    /// <summary>The smallest side an area may have: smaller is a typo, not a screen.</summary>
    public const int MinSide = 64;

    /// <summary>One setting per output, by its Windows name (\\.\DISPLAY2).</summary>
    public static string SettingKey(string deviceName) => "output.area." + deviceName;

    /// <summary>Width over height of the area.</summary>
    public double Ratio => AspectFit.RatioOf(Width, Height);

    /// <summary>"1152x768+0+0": the size first, then where it starts.</summary>
    public string ToSetting() => string.Create(CultureInfo.InvariantCulture, $"{Width}x{Height}+{X}+{Y}");

    /// <summary>Null for nothing saved, or text that is not an area.</summary>
    public static OutputArea? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var parts = text.Trim().Split('+');
        if (parts.Length != 3)
            return null;

        var size = parts[0].Split('x');
        if (size.Length != 2
            || !int.TryParse(size[0], NumberStyles.None, CultureInfo.InvariantCulture, out var width)
            || !int.TryParse(size[1], NumberStyles.None, CultureInfo.InvariantCulture, out var height)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var x)
            || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var y))
            return null;

        return new OutputArea(x, y, width, height);
    }

    /// <summary>
    /// Kept inside an output of <paramref name="screenWidth"/>×<paramref name="screenHeight"/>:
    /// the size first (never bigger than the output, never under <see cref="MinSide"/>),
    /// then the place, so the whole area is always on it. A resolution changed
    /// in Windows after the area was set never leaves the picture half off.
    /// </summary>
    public OutputArea FitIn(int screenWidth, int screenHeight)
    {
        if (screenWidth <= 0 || screenHeight <= 0)
            return this;

        var width = Math.Clamp(Width, Math.Min(MinSide, screenWidth), screenWidth);
        var height = Math.Clamp(Height, Math.Min(MinSide, screenHeight), screenHeight);
        var x = Math.Clamp(X, 0, screenWidth - width);
        var y = Math.Clamp(Y, 0, screenHeight - height);
        return new OutputArea(x, y, width, height);
    }

    /// <summary>The area is the whole output: nothing to do, the picture fills it as always.</summary>
    public bool IsWhole(int screenWidth, int screenHeight) =>
        X == 0 && Y == 0 && Width == screenWidth && Height == screenHeight;

    /// <summary>"3:2", "16:9", "4:3"… or "1,50:1" when the numbers do not reduce to something short.</summary>
    public static string RatioText(int width, int height)
    {
        if (width <= 0 || height <= 0)
            return string.Empty;

        var divisor = Gcd(width, height);
        var (w, h) = (width / divisor, height / divisor);
        if (w <= 32 && h <= 32)
            return $"{w}:{h}";

        return ((double)width / height).ToString("0.00", Say.Formats ?? CultureInfo.GetCultureInfo("es-AR")) + ":1";
    }

    private static int Gcd(int a, int b)
    {
        while (b != 0)
            (a, b) = (b, a % b);
        return a;
    }
}
