using System.IO;
using EcclesiaCast.Core.Songs;
using Serilog;

namespace EcclesiaCast.App.Services;

/// <summary>What came out of one presentation: its song, or why there is none.</summary>
public sealed record PowerPointSong(string Path, Song? Song, string? Problem);

/// <summary>
/// Reads the songs of several presentations (<see cref="PowerPointSongImporter"/>),
/// turning the old ones into .pptx with PowerPoint first. It blocks, and
/// PowerPoint takes its time: call it off the UI thread.
/// </summary>
public static class PowerPointSongReader
{
    public static IReadOnlyList<PowerPointSong> Read(IReadOnlyList<string> paths)
    {
        var old = paths.Where(IsOld).ToList();
        var converted = old.Count > 0 ? PowerPointConverter.ToPptx(old) : [];

        var songs = new List<PowerPointSong>(paths.Count);
        foreach (var path in paths)
        {
            if (!IsOld(path))
            {
                songs.Add(ReadOne(path, path));
            }
            else if (converted is null)
            {
                songs.Add(new PowerPointSong(path, null,
                    "Es del formato viejo y en esta computadora no hay PowerPoint: guardala como .pptx"));
            }
            else if (converted[old.IndexOf(path)] is { } copy)
            {
                songs.Add(ReadOne(path, copy));
                TryDelete(copy);
            }
            else
            {
                songs.Add(new PowerPointSong(path, null, "PowerPoint no la pudo abrir"));
            }
        }

        return songs;
    }

    private static bool IsOld(string path) =>
        PowerPointSongImporter.OldExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());

    /// <summary><paramref name="file"/> is what is read; the title comes from <paramref name="path"/>.</summary>
    private static PowerPointSong ReadOne(string path, string file)
    {
        try
        {
            // A deck still open in PowerPoint has to be readable too.
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return new PowerPointSong(path, PowerPointSongImporter.FromStream(Path.GetFileName(path), stream), null);
        }
        catch (InvalidDataException ex)
        {
            Log.Warning(ex, "No se pudo leer la presentación {Path}", path);
            return new PowerPointSong(path, null, "No se pudo leer: está dañada o tiene contraseña");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Log.Warning(ex, "No se pudo abrir la presentación {Path}", path);
            return new PowerPointSong(path, null, "No se pudo abrir el archivo");
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Debug(ex, "No se pudo borrar la copia temporal {Path}", path);
        }
    }
}
