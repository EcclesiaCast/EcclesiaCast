namespace EcclesiaCast.Core.Updates;

/// <summary>Whether the program on a Mac can be replaced by a newer one where it is.</summary>
public enum MacAppPlaceKind
{
    /// <summary>In a folder of its own that can be written (Aplicaciones, as it should be).</summary>
    Replaceable,

    /// <summary>
    /// Not inside an EcclesiaCast.app: started from the publish folder, as
    /// GitHub's tests and a developer do. Nothing to replace.
    /// </summary>
    NotABundle,

    /// <summary>
    /// Opened straight from the .dmg, or from Descargas without being moved:
    /// macOS runs it from a copy that can only be read (App Translocation).
    /// It has to be dragged to Aplicaciones first (the guide says how).
    /// </summary>
    ReadOnly,

    /// <summary>The folder is fine but this user may not write in it (another user installed it).</summary>
    NoPermission,
}

/// <param name="Bundle">The .app the program runs from, or null when it is not in one.</param>
public sealed record MacAppPlace(MacAppPlaceKind Kind, string? Bundle)
{
    private const string InsideBundle = ".app/Contents/MacOS/";

    /// <summary>The .app that holds the program at <paramref name="programPath"/>, or null.</summary>
    public static string? BundleOf(string? programPath)
    {
        if (string.IsNullOrEmpty(programPath))
            return null;

        var inside = programPath.LastIndexOf(InsideBundle, StringComparison.Ordinal);
        return inside < 0 ? null : programPath[..(inside + ".app".Length)];
    }

    /// <summary>
    /// Where the program at <paramref name="programPath"/> stands. Both the
    /// folder that holds the .app and the .app itself have to be writable:
    /// the helper puts the new one beside the old and then takes the old away.
    /// </summary>
    /// <param name="canWrite">Whether a folder can be written; <see cref="CanWrite"/> outside the tests.</param>
    public static MacAppPlace Of(string? programPath, Func<string, bool> canWrite)
    {
        if (BundleOf(programPath) is not { } bundle)
            return new MacAppPlace(MacAppPlaceKind.NotABundle, null);

        // macOS's read-only copy of a program opened from where it was
        // downloaded: /private/var/folders/…/AppTranslocation/…/EcclesiaCast.app.
        if (bundle.Contains("/AppTranslocation/", StringComparison.Ordinal))
            return new MacAppPlace(MacAppPlaceKind.ReadOnly, bundle);

        // Mac paths, cut by hand: Path would turn the slashes around on Windows (the tests).
        var slash = bundle.LastIndexOf('/');
        var parent = slash > 0 ? bundle[..slash] : null;
        if (parent is null || !canWrite(parent))
        {
            // A mounted .dmg is a disk under /Volumes that can not be written.
            return new MacAppPlace(
                bundle.StartsWith("/Volumes/", StringComparison.Ordinal) ? MacAppPlaceKind.ReadOnly : MacAppPlaceKind.NoPermission,
                bundle);
        }

        return canWrite(bundle)
            ? new MacAppPlace(MacAppPlaceKind.Replaceable, bundle)
            : new MacAppPlace(MacAppPlaceKind.NoPermission, bundle);
    }

    /// <summary>Tries to make and delete an empty file in <paramref name="folder"/>.</summary>
    public static bool CanWrite(string folder)
    {
        var probe = Path.Combine(folder, $".ecclesiacast-prueba-{Guid.NewGuid():N}");
        try
        {
            using (File.Create(probe, 1, FileOptions.DeleteOnClose))
            {
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
