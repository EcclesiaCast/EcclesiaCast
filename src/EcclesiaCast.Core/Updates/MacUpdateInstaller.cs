using System.Diagnostics;
using System.Xml.Linq;

namespace EcclesiaCast.Core.Updates;

/// <summary>What a program run by <see cref="ICommandRunner"/> answered.</summary>
public sealed record CommandResult(int ExitCode, string Output);

/// <summary>
/// Runs the Mac's own tools (ditto, codesign) and starts the helper. Behind an
/// interface so the tests on Windows never run anything: they get a fake.
/// </summary>
public interface ICommandRunner
{
    /// <summary>Runs <paramref name="program"/> to its end and gives back its exit code and what it wrote.</summary>
    Task<CommandResult> RunAsync(string program, IReadOnlyList<string> arguments, CancellationToken cancellation);

    /// <summary>Starts <paramref name="program"/> and does not wait for it: it outlives the program.</summary>
    void StartDetached(string program, IReadOnlyList<string> arguments);
}

/// <summary>The real one: a process for each command.</summary>
public sealed class ProcessCommandRunner : ICommandRunner
{
    public async Task<CommandResult> RunAsync(string program, IReadOnlyList<string> arguments, CancellationToken cancellation)
    {
        var start = new ProcessStartInfo(program)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"No arrancó {program}");
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        try
        {
            await process.WaitForExitAsync(cancellation);
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            throw;
        }

        return new CommandResult(process.ExitCode, (await output + await errors).Trim());
    }

    public void StartDetached(string program, IReadOnlyList<string> arguments)
    {
        var start = new ProcessStartInfo(program) { UseShellExecute = false };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"No arrancó {program}");
    }
}

/// <summary>
/// The update of the Mac (docs/plan-mac.md, section 10; batch 25). Windows
/// runs an installer (<see cref="UpdateInstaller"/>); a Mac has none, so:
/// <list type="number">
/// <item><see cref="PrepareAsync"/>, while the program is in use: downloads
/// the .zip to the data folder, checks its SHA-256 against the one GitHub
/// publishes, opens it beside itself with ditto (which keeps the permissions
/// and the signature) and checks the signature and the version of the .app
/// that came out.</item>
/// <item><see cref="HandOver"/>, when the program closes: a copy of the
/// library, then the helper (mac-cambiar-app.sh) is started. It waits for
/// the program to end, copies the new .app whole beside the old one, swaps
/// them and opens the new one. The old one is not deleted until the new one
/// is complete.</item>
/// </list>
/// </summary>
public sealed class MacUpdateInstaller(
    UpdateDownloader downloader,
    ICommandRunner commands,
    Action<AppVersion> backUpLibrary,
    string workFolder,
    string helperLog)
{
    /// <summary>The name of the helper in the update folder, and of its resource.</summary>
    public const string HelperName = "mac-cambiar-app.sh";

    /// <summary>Where the .zip goes: inside the program's data folder (not the temporary one, which macOS empties).</summary>
    public static string WorkFolderIn(string dataFolder) => Path.Combine(dataFolder, "actualizacion");

    /// <summary>The folder the .zip is opened into.</summary>
    public string UnpackFolder => Path.Combine(workFolder, "nueva");

    /// <summary>
    /// Downloads, checks and opens the .zip of <paramref name="offer"/>.
    /// Returns the path of the new .app, ready for <see cref="HandOver"/>.
    /// </summary>
    /// <exception cref="UpdateException">A step failed; nothing was changed.</exception>
    public async Task<string> PrepareAsync(
        UpdateOffer offer, IProgress<UpdateProgress>? progress, CancellationToken cancellation)
    {
        var zip = await downloader.DownloadAsync(
            offer.Installer, workFolder,
            progress is null ? null : new DownloadProgress(progress),
            cancellation);

        try
        {
            progress?.Report(new UpdateProgress(UpdateStep.Verifying, -1));

            // The Mac program carries no signature of Apple to compare with,
            // as Windows does: the SHA-256 is the proof, so without one the
            // file is not used.
            if (offer.Installer.Sha256 is null)
                throw UpdateException.NotValid("GitHub no dio la huella SHA-256 del archivo");

            var problem = await UpdateVerifier.CheckAsync(zip, offer.Installer, cancellation);
            if (problem is not null)
                throw UpdateException.NotValid(problem);

            progress?.Report(new UpdateProgress(UpdateStep.Unpacking, -1));
            return await UnpackAsync(zip, offer.Version, cancellation);
        }
        finally
        {
            // Opened or rejected, the .zip is no longer needed.
            TryDelete(zip);
        }
    }

    private async Task<string> UnpackAsync(string zip, AppVersion version, CancellationToken cancellation)
    {
        var folder = UnpackFolder;
        TryDeleteFolder(folder);
        Directory.CreateDirectory(folder);

        // ditto, not .NET's ZipFile: it keeps the execute permissions, the
        // links inside the frameworks and the signatures, as bundle.sh packed them.
        var unpacked = await commands.RunAsync("/usr/bin/ditto", ["-x", "-k", zip, folder], cancellation);
        if (unpacked.ExitCode != 0)
        {
            TryDeleteFolder(folder);
            throw new UpdateException(UpdateFailure.Unpack,
                "No se pudo abrir la actualización descargada; no se cambió nada.",
                new IOException($"ditto terminó con {unpacked.ExitCode}: {unpacked.Output}"));
        }

        var apps = Directory.GetDirectories(folder, "*.app");
        if (apps.Length != 1)
        {
            TryDeleteFolder(folder);
            throw UpdateException.NotValid($"El .zip trae {apps.Length} programas .app y tendría que traer uno");
        }

        var app = apps[0];
        var signature = await commands.RunAsync("/usr/bin/codesign", ["--verify", "--deep", "--strict", app], cancellation);
        if (signature.ExitCode != 0)
        {
            TryDeleteFolder(folder);
            throw UpdateException.NotValid($"La firma del programa descargado no es válida: {signature.Output}");
        }

        var inside = BundleVersion(app);
        var expected = PlainVersion(version);
        if (inside != expected)
        {
            TryDeleteFolder(folder);
            throw UpdateException.NotValid($"El programa descargado dice ser la versión «{inside}» y tendría que ser la {expected}");
        }

        // «Cancelar» pressed while codesign was ending: it finished, but the
        // operator said no, and a version left here would go in when the
        // program closes.
        if (cancellation.IsCancellationRequested)
        {
            TryDeleteFolder(folder);
            cancellation.ThrowIfCancellationRequested();
        }

        return app;
    }

    /// <summary>
    /// Copies the library and starts the helper that puts <paramref name="newApp"/>
    /// in place of <paramref name="targetApp"/> once process <paramref name="processId"/>
    /// has ended. The program has to close right after this returns.
    /// </summary>
    /// <param name="reopen">Whether the helper opens the new version when it is done.</param>
    /// <exception cref="UpdateException">The copy or the helper failed; nothing will be changed.</exception>
    public void HandOver(string newApp, string targetApp, AppVersion version, int processId, bool reopen)
    {
        if (!Directory.Exists(newApp))
            throw new UpdateException(UpdateFailure.Unpack, "La versión nueva ya no está; buscá la actualización de nuevo.",
                new DirectoryNotFoundException(newApp));

        try
        {
            backUpLibrary(version);
        }
        catch (Exception ex)
        {
            // As on Windows: without a copy there is no way back from a
            // migration that goes wrong, so the update does not go ahead.
            throw new UpdateException(UpdateFailure.Backup,
                "No se pudo hacer la copia de seguridad de la biblioteca; no se instaló nada.", ex);
        }

        try
        {
            var script = Path.Combine(workFolder, HelperName);
            Directory.CreateDirectory(workFolder);
            File.WriteAllText(script, HelperScript());
            var log = Path.GetDirectoryName(helperLog);
            if (!string.IsNullOrEmpty(log))
                Directory.CreateDirectory(log);

            commands.StartDetached("/bin/sh", HelperArguments(script, processId, newApp, targetApp, reopen, helperLog));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException
                                       or System.ComponentModel.Win32Exception)
        {
            throw new UpdateException(UpdateFailure.Unpack,
                "No se pudo empezar a cambiar el programa; queda la versión que tenés.", ex);
        }
    }

    /// <summary>What /bin/sh gets: the script and its five arguments (see mac-cambiar-app.sh).</summary>
    public static IReadOnlyList<string> HelperArguments(
        string script, int processId, string newApp, string targetApp, bool reopen, string log) =>
        [script, processId.ToString(System.Globalization.CultureInfo.InvariantCulture), newApp, targetApp, reopen ? "1" : "0", log];

    /// <summary>The helper's text, with Unix line ends whatever the checkout of the source had.</summary>
    public static string HelperScript()
    {
        using var stream = typeof(MacUpdateInstaller).Assembly.GetManifestResourceStream("Updates/" + HelperName)
            ?? throw new InvalidOperationException("Falta el ayudante de la actualización de Mac en el programa");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
    }

    /// <summary>
    /// CFBundleShortVersionString of the .app's Info.plist (the XML one
    /// bundle.sh writes), or null when it can not be read.
    /// </summary>
    public static string? BundleVersion(string app)
    {
        try
        {
            var plist = XDocument.Load(Path.Combine(app, "Contents", "Info.plist"));
            var key = plist.Descendants("key").FirstOrDefault(k => k.Value == "CFBundleShortVersionString");
            return key?.ElementsAfterSelf().FirstOrDefault() is { Name.LocalName: "string" } value ? value.Value.Trim() : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            return null;
        }
    }

    /// <summary>The version as bundle.sh writes it in Info.plist: only numbers and dots («1.4.0-beta.2» is «1.4.0»).</summary>
    public static string PlainVersion(AppVersion version) => version.ToString().Split('-')[0];

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static void TryDeleteFolder(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>
    /// Passes the percentage on at once: <see cref="Progress{T}"/> leaves it for
    /// later, and «Descargando» could come back after «Verificando».
    /// </summary>
    private sealed class DownloadProgress(IProgress<UpdateProgress> steps) : IProgress<double>
    {
        public void Report(double value) => steps.Report(new UpdateProgress(UpdateStep.Downloading, value));
    }
}
