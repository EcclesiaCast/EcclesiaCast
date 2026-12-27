namespace EcclesiaCast.Core.Songs;

public static class ChordTransposer
{
    private static readonly string[] Sharps =
        ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];

    private static readonly string[] Flats =
        ["C", "Db", "D", "Eb", "E", "F", "Gb", "G", "Ab", "A", "Bb", "B"];

    public static string Transpose(string? chord, int semitones)
    {
        if (semitones == 0 || string.IsNullOrWhiteSpace(chord))
            return chord ?? string.Empty;

        var parts = chord.Trim().Split('/', 2);
        var root = TransposeRoot(parts[0], semitones);
        if (parts.Length == 1)
            return root;

        return root + "/" + TransposeRoot(parts[1], semitones);
    }

    private static string TransposeRoot(string value, int semitones)
    {
        var normalized = value.Trim().Replace('♯', '#').Replace('♭', 'b');
        var rootLength = normalized.Length > 1 && normalized[1] is '#' or 'b' ? 2 : 1;
        var root = normalized[..rootLength];
        var suffix = normalized[rootLength..];

        var useFlats = root.EndsWith('b');
        var scale = useFlats ? Flats : Sharps;
        var index = Array.FindIndex(scale, n => n.Equals(root, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
            return value;

        var shifted = (index + semitones) % 12;
        if (shifted < 0)
            shifted += 12;

        return scale[shifted] + suffix;
    }
}
