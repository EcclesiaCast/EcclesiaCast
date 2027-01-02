using System.Globalization;
using System.Text.RegularExpressions;

namespace EcclesiaCast.Core.Songs;

public static partial class SongMetadata
{
    [GeneratedRegex(@"^[A-G](?:#|b)?(?:(?:maj|min|m))?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Key();

    [GeneratedRegex(@"^(?<beats>[1-9]|1[0-6])/(?<unit>[1248]|16)$")]
    private static partial Regex TimeSignature();

    public static string? NormalizeKey(string? key)
    {
        var value = key?.Trim();
        if (string.IsNullOrEmpty(value) || !Key().IsMatch(value))
            return null;

        var normalized = value.Replace("♯", "#").Replace("♭", "b");
        var rootLength = normalized.Length > 1 && normalized[1] is '#' or 'b' ? 2 : 1;
        var root = normalized[..1].ToUpperInvariant();
        if (rootLength == 2)
            root += normalized[1];
        var suffix = normalized[rootLength..];
        return root + suffix.ToLowerInvariant();
    }

    public static string? NormalizeTimeSignature(string? value)
    {
        var match = TimeSignature().Match(value?.Trim() ?? string.Empty);
        return match.Success ? match.Groups["beats"].Value + "/" + match.Groups["unit"].Value : null;
    }

    public static int? NormalizeBpm(string? value)
    {
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var bpm))
            return null;
        return bpm is >= 20 and <= 300 ? bpm : null;
    }

    public static int? NormalizeBeatsPerChord(string? value)
    {
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var beats))
            return null;
        return beats is >= 1 and <= 16 ? beats : null;
    }
}
