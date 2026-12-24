namespace EcclesiaCast.Core.Media;

/// <summary>
/// The colour a single media adds over itself: its own «Brillo», which adds up
/// with the one of its tab (<see cref="MediaTabRule.Brightness"/>), and its
/// «Tinte», a flat colour over it. Both are drawn as flat veils, so they cost
/// nothing and cover a video the same as a picture.
/// </summary>
public static class MediaColour
{
    /// <summary>How opaque the tint is at 100 %: the media never disappears under it.</summary>
    public const double MaxTintOpacity = 0.85;

    /// <summary>What the veil shows: the tab's brightness plus the media's own, −100 to +100.</summary>
    public static double Brightness(double tabBrightness, MediaItem? media) =>
        Math.Clamp(tabBrightness + (media?.Brightness ?? 0), MediaTabRule.MinBrightness, MediaTabRule.MaxBrightness);

    /// <summary>The opacity of the tint layer; 0 when the media has no tint.</summary>
    public static double TintOpacity(MediaItem? media) =>
        media is null || string.IsNullOrWhiteSpace(media.Tint)
            ? 0
            : Math.Clamp(media.TintStrength, 0, 100) / 100 * MaxTintOpacity;

    /// <summary>
    /// The tint and its opacity in one colour («#AARRGGBB»), for what is drawn
    /// once and not faded; null without one or when it cannot be read.
    /// </summary>
    public static string? TintHex(MediaItem? media)
    {
        var alpha = (int)Math.Round(TintOpacity(media) * 255);
        var digits = media?.Tint?.Trim().TrimStart('#');
        if (alpha <= 0 || digits is not { Length: 6 or 8 } || !digits.All(char.IsAsciiHexDigit))
            return null;

        return $"#{alpha:X2}{digits[^6..].ToUpperInvariant()}";
    }
}
