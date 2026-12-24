using Serilog;

namespace EcclesiaCast.Presentation.Services;

/// <summary>Taking away the poster pictures that the library keeps, the same in both programs.</summary>
public static class ThumbnailFiles
{
    /// <summary>Deletes a generated poster of <paramref name="directory"/>; ignores the media's own file.</summary>
    public static void Delete(string directory, string? thumbnailPath)
    {
        if (string.IsNullOrWhiteSpace(thumbnailPath))
            return;

        try
        {
            // Only ever remove PNGs we generated into our own folder.
            if (Path.GetDirectoryName(thumbnailPath)?.Equals(directory, StringComparison.OrdinalIgnoreCase) == true
                && File.Exists(thumbnailPath))
                File.Delete(thumbnailPath);
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo borrar la miniatura {Path}", thumbnailPath);
        }
    }

    /// <summary>
    /// Removes generated PNGs no longer referenced by any media item. Files
    /// still open (a poster currently on screen) simply fail to delete and get
    /// picked up on a later run.
    /// </summary>
    public static void DeleteOrphans(string directory, IEnumerable<string?> referenced)
    {
        try
        {
            if (!Directory.Exists(directory))
                return;

            var inUse = new HashSet<string>(
                referenced.Where(p => !string.IsNullOrWhiteSpace(p))!,
                StringComparer.OrdinalIgnoreCase);

            foreach (var file in Directory.EnumerateFiles(directory, "*.png"))
            {
                if (inUse.Contains(file))
                    continue;

                // A poster is written to disk a moment before its item is saved
                // to the library; sweeping in between would delete the poster
                // of an image that is just being imported.
                if (DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < TimeSpan.FromMinutes(2))
                    continue;

                try { File.Delete(file); }
                catch (IOException) { /* still open in the UI; next run gets it */ }
            }
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudieron limpiar las miniaturas huérfanas");
        }
    }
}
