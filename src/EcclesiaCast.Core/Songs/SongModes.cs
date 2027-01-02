namespace EcclesiaCast.Core.Songs;

public static class SongModes
{
    public const string Ionian = "Ionian";
    public const string Dorian = "Dorian";
    public const string Mixolydian = "Mixolydian";
    public const string Aeolian = "Aeolian";
    public const string Pentatonic = "Pentatonic";

    public static IReadOnlyList<string> All { get; } =
        [Ionian, Dorian, Mixolydian, Aeolian, Pentatonic];

    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return All.FirstOrDefault(mode =>
            mode.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
