using System.Globalization;

namespace EcclesiaCast.Core.Stage;

/// <summary>
/// Checks that the letters of a stage box can be read over its fill. The fill
/// can be translucent, so what counts is the colour it makes over the stage's
/// own black background. Rules only; the designer shows the warning.
/// </summary>
public static class StageContrast
{
    /// <summary>The stage screen is black behind everything.</summary>
    private static readonly (double R, double G, double B) Stage = (0, 0, 0);

    /// <summary>WCAG's minimum for normal text.</summary>
    public const double NormalText = 4.5;

    /// <summary>WCAG's minimum for large text; stage text is big, so most boxes use this one.</summary>
    public const double LargeText = 3;

    /// <summary>The ratio a box has to reach, by the size of its letters over the 1080-pixel canvas.</summary>
    public static double Required(StageBox box) => box.FontSize >= 48 ? LargeText : NormalText;

    /// <summary>
    /// The worst contrast between the letters and the fill (a gradient is
    /// judged by its worse end). Null when there is no fill to compare with,
    /// or when the box is a mirror (it has no letters of its own).
    /// </summary>
    public static double? Ratio(StageBox box)
    {
        if (box.Kind == StageBoxKind.Mirror)
            return null;

        var fills = box.FillColors;
        if (fills.Count == 0 || box.FillOpacity <= 0 || !TryParse(box.Color, out var text))
            return null;

        double? worst = null;
        foreach (var hex in fills)
        {
            if (!TryParse(hex, out var fill))
                continue;

            var ratio = Contrast(text, OverStage(fill, box.FillOpacity));
            worst = worst is { } w ? Math.Min(w, ratio) : ratio;
        }

        return worst;
    }

    /// <summary>True when the letters are too hard to read over the fill.</summary>
    public static bool IsHardToRead(StageBox box) => Ratio(box) is { } ratio && ratio < Required(box);

    /// <summary>
    /// A letter colour that reads over the fill: white or black, whichever
    /// contrasts more with the worst end of it. Null when there is nothing to
    /// fix (no fill, or already readable).
    /// </summary>
    public static string? SuggestedText(StageBox box)
    {
        if (!IsHardToRead(box))
            return null;

        var fills = box.FillColors
            .Select(f => TryParse(f, out var c) ? OverStage(c, box.FillOpacity) : Stage)
            .ToList();

        double Worst((double R, double G, double B) text) => fills.Min(f => Contrast(text, f));

        return Worst((1, 1, 1)) >= Worst((0, 0, 0)) ? "#FFFFFF" : "#000000";
    }

    // ── Math ─────────────────────────────────────────────────────

    private static (double R, double G, double B) OverStage((double R, double G, double B) fill, double opacity) =>
        (fill.R * opacity + Stage.R * (1 - opacity),
         fill.G * opacity + Stage.G * (1 - opacity),
         fill.B * opacity + Stage.B * (1 - opacity));

    public static double Contrast((double R, double G, double B) a, (double R, double G, double B) b)
    {
        var la = Luminance(a);
        var lb = Luminance(b);
        var (hi, lo) = la >= lb ? (la, lb) : (lb, la);
        return (hi + 0.05) / (lo + 0.05);
    }

    private static double Luminance((double R, double G, double B) c)
    {
        static double Lin(double v) => v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }

    /// <summary>Reads #RRGGBB (or #AARRGGBB, ignoring the alpha) as red, green and blue from 0 to 1.</summary>
    private static bool TryParse(string? hex, out (double R, double G, double B) color)
    {
        color = default;
        var text = (hex ?? string.Empty).Trim().TrimStart('#');
        if (text.Length == 8)
            text = text[2..];
        if (text.Length != 6
            || !int.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
            return false;

        color = (((value >> 16) & 0xFF) / 255d, ((value >> 8) & 0xFF) / 255d, (value & 0xFF) / 255d);
        return true;
    }
}
