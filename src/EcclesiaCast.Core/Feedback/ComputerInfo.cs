using System.Globalization;
using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.Core.Feedback;

/// <summary>
/// What the computer is made of, for the usage summary: enough to tell a slow
/// machine or an odd screen setup apart. No names of the computer or of anyone.
/// A part that could not be read comes empty or as zero.
/// </summary>
public sealed record ComputerInfo(
    string Processor,
    int Threads,
    long MemoryBytes,
    IReadOnlyList<string> VideoCards,
    IReadOnlyList<DisplayInfo> Screens)
{
    private const string Unknown = "no se pudo saber";

    public IEnumerable<string> Lines()
    {
        var processor = string.IsNullOrWhiteSpace(Processor) ? Unknown : Processor.Trim();
        yield return $"Procesador: {processor} ({Threads} hilos)";

        var memory = MemoryBytes <= 0
            ? Unknown
            : (MemoryBytes / (1024d * 1024 * 1024)).ToString("0.#", CultureInfo.InvariantCulture) + " GB";
        yield return $"Memoria: {memory}";

        yield return $"Placa de video: {(VideoCards.Count == 0 ? Unknown : string.Join(" + ", VideoCards))}";

        // The device names say nothing; the sizes and which one is the main one do.
        var screens = Screens.Select(s => $"{s.Width}×{s.Height}{(s.IsPrimary ? " (principal)" : "")}").ToList();
        yield return screens.Count == 0
            ? $"Pantallas: {Unknown}"
            : $"Pantallas ({screens.Count}): {string.Join(", ", screens)}";
    }
}
