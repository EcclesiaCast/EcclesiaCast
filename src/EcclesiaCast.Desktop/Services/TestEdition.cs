using System.Reflection;
using System.Text.RegularExpressions;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The test edition of the Windows package: a copy of the program that keeps
/// everything in a folder of its own, so it can be tried next to the program
/// the church uses without ever touching that library. A marker file next to
/// the executable makes it one (only the package of
/// installer/armar-prueba-windows.ps1 has it), and the build can say it too
/// (-p:TestEdition=true). When it is one and its folder cannot be used, the
/// program says so and does not open: there is no falling back to the real one.
/// </summary>
public static partial class TestEdition
{
    /// <summary>
    /// The marker, next to the executable. Its only line may name the data
    /// folder (inside %APPDATA%); empty means <see cref="DefaultName"/>.
    /// </summary>
    public const string MarkerFile = "EcclesiaCast-edicion-de-prueba.txt";

    public const string DefaultName = "EcclesiaCast-Prueba";

    private const string DataVariable = "ECCLESIACAST_DATA_DIR";

    private static bool _started;

    /// <summary>The data folder of this test edition; null in the program people install.</summary>
    public static string? DataFolder { get; private set; }

    /// <summary>Why this test edition cannot open; null when it can.</summary>
    public static string? Refusal { get; private set; }

    public static bool IsTest => DataFolder is not null || Refusal is not null;

    /// <summary>
    /// Once, before anything asks for a folder or writes: in a test edition it
    /// points ECCLESIACAST_DATA_DIR, which everything that follows the library
    /// obeys (and the anonymous count of use reads as a test), at its folder.
    /// </summary>
    public static void Start()
    {
        if (_started)
            return;

        _started = true;
        var builtAsTest = Assembly.GetEntryAssembly()?.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Any(a => a.Key == "TestEdition" && a.Value == "true") == true;
        (DataFolder, Refusal) = Decide(AppContext.BaseDirectory,
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), builtAsTest);

        if (DataFolder is not null)
            Environment.SetEnvironmentVariable(DataVariable, DataFolder);
    }

    /// <summary>
    /// The folder of a test edition, or why it cannot open; both null when
    /// <paramref name="programFolder"/> is the program people install. It never
    /// looks at ECCLESIACAST_DATA_DIR: the package decides.
    /// </summary>
    internal static (string? Folder, string? Refusal) Decide(string programFolder, string appData, bool builtAsTest)
    {
        var marker = Path.Combine(programFolder, MarkerFile);
        try
        {
            var marked = File.Exists(marker) || Directory.Exists(marker);
            if (!marked && !builtAsTest)
                return (null, null);

            var name = marked ? File.ReadAllText(marker).Trim() : string.Empty;
            if (name.Length == 0)
                name = DefaultName;

            // Only «EcclesiaCast-Something»: never the real folder, a path, or a
            // name Windows would shorten into it («EcclesiaCast.», trailing spaces).
            if (!FolderName().IsMatch(name) || string.IsNullOrEmpty(appData))
                return (null, string.Format(Textos.Prueba_NombreNoSirve, name));

            var folder = Path.Combine(appData, name);
            var info = new DirectoryInfo(folder);
            // A link could lead into the real library.
            if (info.Exists && info.Attributes.HasFlag(FileAttributes.ReparsePoint))
                return (null, string.Format(Textos.Prueba_CarpetaEsAcceso, folder));

            Directory.CreateDirectory(folder);
            // So could one of its own folders (the clean-up of the thumbnails
            // would empty the church's) or the file of the library.
            if (info.EnumerateFileSystemInfos().FirstOrDefault(e => e.Attributes.HasFlag(FileAttributes.ReparsePoint)) is { } link)
                return (null, string.Format(Textos.Prueba_CarpetaEsAcceso, link.FullName));

            var probe = Path.Combine(folder, $"prueba-de-escritura-{Guid.NewGuid():N}");
            File.WriteAllText(probe, string.Empty);
            File.Delete(probe);
            return (folder, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return (null, string.Format(Textos.Prueba_NoSePuedeUsar, ex.Message));
        }
    }

    [GeneratedRegex(@"\AEcclesiaCast-[A-Za-z0-9_-]+\z")]
    private static partial Regex FolderName();
}

/// <summary>
/// The folders of a test edition: those of the system, but with what a
/// download would leave in the person's Videos and Music, the cache of sounds
/// and the helper programs (yt-dlp updates itself in place) inside the test
/// folder. Of the church's program it only reads the speech model, if it is there.
/// </summary>
internal sealed class TestEditionPaths(IPlatformPaths system, string dataFolder) : IPlatformPaths
{
    /// <summary>The file of <c>SpeechEar.ModelPath</c>, which this project does not see (a test compares them).</summary>
    internal const string SpeechModel = "ggml-large-v3-turbo-q5_0.bin";

    private string OwnModels => Path.Combine(dataFolder, "modelos");

    public string DataFolder => dataFolder;
    public string DownloadsFolder => Path.Combine(dataFolder, "descargas");
    public string MusicFolder => Path.Combine(dataFolder, "musica");
    public string AudioCacheFolder => Path.Combine(dataFolder, "audio-youtube");
    public string ToolsFolder => Path.Combine(dataFolder, "tools");

    /// <summary>
    /// The church's, only while its model is whole there (half a gigabyte not
    /// brought twice): nothing is downloaded over it. Otherwise its own, and
    /// for good once it exists, so a download never ends in the other one.
    /// </summary>
    public string ModelsFolder =>
        !Directory.Exists(OwnModels) && File.Exists(Path.Combine(system.ModelsFolder, SpeechModel))
            ? system.ModelsFolder
            : OwnModels;

    public string LightCopiesFolder => Path.Combine(dataFolder, "copias-livianas");
    public string BundledFolder => system.BundledFolder;
    public string SoftouchFolder => system.SoftouchFolder;
    public IReadOnlyList<string> DocumentFolders => system.DocumentFolders;
}
