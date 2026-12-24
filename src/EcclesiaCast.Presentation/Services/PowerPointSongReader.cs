using System.IO;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.Services;

/// <summary>What came out of one presentation: its song, or why there is none.</summary>
public sealed record PowerPointSong(string Path, Song? Song, string? Problem);

/// <summary>
/// Reads the songs of several presentations (<see cref="PowerPointSongImporter"/>),
/// turning the old ones into .pptx with PowerPoint first (where there is
/// one: <see cref="PlatformServices.Decks"/>). It blocks, and PowerPoint takes
/// its time: call it off the UI thread.
/// </summary>
public static class PowerPointSongReader
{
    public static IReadOnlyList<PowerPointSong> Read(
        IReadOnlyList<string> paths, CancellationToken cancel = default)
    {
        var old = paths.Where(IsOld).ToList();
        IReadOnlyList<string?>? converted = [];
        string? busy = null;
        try
        {
            if (old.Count > 0)
                converted = PlatformServices.Decks?.ToPptx(old, cancel);
        }
        catch (DeckException ex)
        {
            // PowerPoint did not get to the old ones; the new ones are read all the same.
            busy = ex.Message;
        }

        if (cancel.IsCancellationRequested)
        {
            foreach (var copy in converted ?? [])
            {
                if (copy is not null)
                    TryDelete(copy);
            }

            throw new OperationCanceledException(cancel);
        }

        var songs = new List<PowerPointSong>(paths.Count);
        foreach (var path in paths)
        {
            if (!IsOld(path))
            {
                songs.Add(ReadOne(path, path));
            }
            else if (busy is not null)
            {
                songs.Add(new PowerPointSong(path, null, busy));
            }
            else if (converted is null)
            {
                // Null where nothing converts at all (the Mac) reads differently from no PowerPoint.
                songs.Add(new PowerPointSong(path, null, PlatformServices.Decks is null
                    ? Textos.Canciones_PowerPoint_FormatoViejo
                    : Textos.Canciones_PowerPoint_SinPowerPoint));
            }
            else if (converted[old.IndexOf(path)] is { } copy)
            {
                songs.Add(ReadOne(path, copy));
                TryDelete(copy);
            }
            else
            {
                songs.Add(new PowerPointSong(path, null, Textos.Canciones_PowerPoint_NoLaAbrio));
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
            return new PowerPointSong(path, null, Textos.Canciones_PowerPoint_Danada);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Log.Warning(ex, "No se pudo abrir la presentación {Path}", path);
            return new PowerPointSong(path, null, Textos.Canciones_PowerPoint_NoSeAbrio);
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
