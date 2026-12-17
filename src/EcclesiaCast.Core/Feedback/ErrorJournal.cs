using System.Globalization;
using System.Text.Json;

namespace EcclesiaCast.Core.Feedback;

/// <summary>
/// One failure as it can leave the computer. <see cref="Message"/> is the
/// program's own sentence, with its gaps unfilled, and <see cref="Origin"/>
/// comes from <see cref="ErrorOrigin"/>, so neither carries anything of the
/// person's.
/// </summary>
public sealed record ErrorEntry(
    DateTime At, bool Fatal, string Version, string Message, IReadOnlyList<string> Origin, int Times = 1);

/// <summary>
/// The latest errors, kept apart from the log for the usage summary. The log
/// stays on the computer and names files and songs; this one never does. The
/// same failure over and over takes one place and counts how many times.
/// </summary>
public sealed class ErrorJournal(string filePath)
{
    private const int Kept = 20;

    private readonly object _gate = new();

    public void Add(ErrorEntry entry)
    {
        lock (_gate)
        {
            var entries = Load();
            var same = entries.FindIndex(e => IsSame(e, entry));
            if (same >= 0)
            {
                entry = entry with { Times = entries[same].Times + entry.Times };
                entries.RemoveAt(same);
            }

            entries.Add(entry);
            if (entries.Count > Kept)
                entries.RemoveRange(0, entries.Count - Kept);

            try
            {
                if (Path.GetDirectoryName(filePath) is { Length: > 0 } folder)
                    Directory.CreateDirectory(folder);
                File.WriteAllLines(filePath, entries.Select(e => JsonSerializer.Serialize(e)));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>
    /// Newest first. The latest fatal one is always there, even when newer
    /// errors would have pushed it out: it is the one that closed the program.
    /// </summary>
    public IReadOnlyList<ErrorEntry> Latest(int max = 5)
    {
        List<ErrorEntry> entries;
        lock (_gate)
            entries = Load();
        entries.Reverse();

        var latest = entries.Take(max).ToList();
        if (latest.Count > 0 && !latest.Any(e => e.Fatal) && entries.FirstOrDefault(e => e.Fatal) is { } fatal)
            latest[^1] = fatal;
        return latest;
    }

    /// <summary>The lines of one entry in the usage summary.</summary>
    public static IEnumerable<string> Format(ErrorEntry entry)
    {
        var header = $"{entry.At.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} "
            + $"[{(entry.Fatal ? "FTL" : "ERR")}] {entry.Message}";
        if (entry.Times > 1)
            header += $" (×{entry.Times})";
        yield return $"{header} · versión {entry.Version}";
        foreach (var line in entry.Origin)
            yield return $"  {line}";
    }

    private static bool IsSame(ErrorEntry a, ErrorEntry b) =>
        a.Fatal == b.Fatal && a.Version == b.Version && a.Message == b.Message && a.Origin.SequenceEqual(b.Origin);

    private List<ErrorEntry> Load()
    {
        var entries = new List<ErrorEntry>();
        try
        {
            if (!File.Exists(filePath))
                return entries;
            foreach (var line in File.ReadAllLines(filePath))
            {
                try
                {
                    if (JsonSerializer.Deserialize<ErrorEntry>(line) is { Message: not null, Origin: not null } entry)
                        entries.Add(entry);
                }
                catch (JsonException)
                {
                    // A line cut short by a crash: the others still count.
                }
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        return entries;
    }
}
