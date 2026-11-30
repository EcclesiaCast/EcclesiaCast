using System.Globalization;

namespace EcclesiaCast.Core.Remote;

/// <summary>How the words of the stream come in.</summary>
public enum BroadcastTextEffect
{
    /// <summary>Only fades in.</summary>
    Fade,

    /// <summary>Fades in while it rises a little from below.</summary>
    Rise,

    /// <summary>Fades in while it slides from the left.</summary>
    Slide,
}

/// <summary>
/// The transitions of the stream, apart from the ones of the projector: how
/// the words come in and how long the words, the pictures and videos, and the
/// «aviso al pie» with the countdown take. In seconds; 0 cuts. Name plates keep
/// the movement of their own style.
/// </summary>
public sealed record BroadcastTransitions(
    BroadcastTextEffect TextEffect = BroadcastTextEffect.Fade,
    double TextSeconds = BroadcastTransitions.DefaultTextSeconds,
    double MediaSeconds = 0,
    double OverlaySeconds = 0)
{
    /// <summary>Setting that holds the values, e.g. <c>effect=fade;text=0.2;media=0;overlay=0</c>.</summary>
    public const string SettingKey = "broadcast.transitions";

    public const double MaxSeconds = 5;

    public const double DefaultTextSeconds = 0.2;

    /// <summary>
    /// What the stream did before this could be set. While nothing is changed
    /// the page is not told anything, so it keeps doing exactly that.
    /// </summary>
    public static BroadcastTransitions Default => new();

    public BroadcastTransitions Clamp() => new(
        Enum.IsDefined(TextEffect) ? TextEffect : BroadcastTextEffect.Fade,
        ClampSeconds(TextSeconds, DefaultTextSeconds),
        ClampSeconds(MediaSeconds, 0),
        ClampSeconds(OverlaySeconds, 0));

    /// <summary>What to store: always with a point for the decimals, whatever the language of Windows.</summary>
    public string ToSetting()
    {
        var c = Clamp();
        return $"effect={c.TextEffect.ToString().ToLowerInvariant()};text={Format(c.TextSeconds)};"
               + $"media={Format(c.MediaSeconds)};overlay={Format(c.OverlaySeconds)}";
    }

    /// <summary>Reads what <see cref="ToSetting"/> wrote; anything missing or unreadable keeps its default, alone.</summary>
    public static BroadcastTransitions Parse(string? setting)
    {
        var result = Default;

        foreach (var part in (setting ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = part.Split('=', 2);
            if (pair.Length != 2)
                continue;

            var name = pair[0].Trim().ToLowerInvariant();
            if (name == "effect")
            {
                if (Enum.TryParse<BroadcastTextEffect>(pair[1].Trim(), true, out var effect))
                    result = result with { TextEffect = effect };
                continue;
            }

            if (!double.TryParse(pair[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                continue;

            result = name switch
            {
                "text" => result with { TextSeconds = value },
                "media" => result with { MediaSeconds = value },
                "overlay" => result with { OverlaySeconds = value },
                _ => result,
            };
        }

        return result.Clamp();
    }

    private static double ClampSeconds(double value, double fallback) =>
        double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Clamp(value, 0, MaxSeconds);

    private static string Format(double value) =>
        Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);
}
