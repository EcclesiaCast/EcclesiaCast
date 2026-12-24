using System.Net.Http;
using Avalonia.Controls.ApplicationLifetimes;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Updates;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using Serilog;

namespace EcclesiaCast.Desktop.Services;

/// <summary>What the window of an update with an installer asks for, behind an interface for its tests.</summary>
public interface IInstallerUpdateSteps
{
    /// <summary>The output is on.</summary>
    bool IsProjecting { get; }

    /// <summary>Downloads and checks the installer and copies the library.</summary>
    /// <exception cref="UpdateException">A step failed; nothing was installed.</exception>
    Task<string> PrepareAsync(UpdateOffer offer, IProgress<UpdateProgress> progress, CancellationToken cancellation);

    /// <summary>Starts the installer and closes the program, which the installer opens again.</summary>
    /// <exception cref="UpdateException">The installer did not start; the program stays open.</exception>
    void InstallAndClose(string installerPath);
}

/// <summary>
/// The update where the program is installed with a setup.exe (Windows), as
/// WPF's UpdateChecker: the same checks of <see cref="UpdateInstaller"/> over
/// what is downloaded (size, SHA-256, signature when the installed program has
/// one), a copy of the library, and only then the installer.
/// </summary>
public sealed class InstallerUpdates(
    ISettingsStore settings,
    Func<bool> isProjecting,
    FeedbackSession feedback,
    IInstallerLauncher launcher,
    ISignatureReader signatures,
    string dataFolder,
    string dbPath) : ProgramUpdates(settings, isProjecting, UpdatePackage.WindowsInstaller), IInstallerUpdateSteps
{
    private HttpClient? _downloadClient;
    private UpdateInstaller? _installer;

    /// <summary>The checked installer, open so that it can not be changed before it runs.</summary>
    private FileStream? _held;

    internal string Work { get; init; } = UpdateInstaller.DefaultWorkFolder;

    /// <summary>How the program closes once the installer is running.</summary>
    internal Action Close { get; init; } = () =>
        (Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();

    protected override string WorkFolder => Work;

    public async Task<string> PrepareAsync(UpdateOffer offer, IProgress<UpdateProgress> progress, CancellationToken cancellation)
    {
        // The one of an earlier try, or the new download could not take its place.
        Release();

        var path = await Installer().PrepareAsync(offer, progress, cancellation);
        try
        {
            await HoldAsync(path, offer, cancellation);
        }
        catch
        {
            Release();
            // As after the first check: what did not pass must not stay around to be run by mistake.
            try { File.Delete(path); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            throw;
        }

        return path;
    }

    /// <summary>
    /// Keeps the installer open so that nobody can write, delete or rename it
    /// until it runs, and only then checks it again: between the first check
    /// and this moment (the copy of the library may take a while) another
    /// program could have put a different file in its place. Reading it and
    /// running it are still allowed.
    /// </summary>
    private async Task HoldAsync(string path, UpdateOffer offer, CancellationToken cancellation)
    {
        string? problem;
        try
        {
            _held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            problem = await UpdateVerifier.CheckAsync(path, offer.Installer, cancellation);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw UpdateException.NotValid("No se pudo volver a leer el instalador: " + ex.Message);
        }

        if (problem is null && !await Task.Run(
                () => SignaturePolicy.Accepts(InstalledSignature(), signatures.Read(path)), cancellation))
        {
            problem = "La firma del instalador cambió después de comprobarla";
        }

        if (problem is not null)
            throw UpdateException.NotValid(problem);
    }

    private void Release()
    {
        _held?.Dispose();
        _held = null;
    }

    public void InstallAndClose(string installerPath)
    {
        try
        {
            Installer().Launch(installerPath);
        }
        catch
        {
            Release();
            throw;
        }

        // The file stays held until the program ends: by then it is Windows who keeps it, as a running program.

        // The installer is running and needs the program's files: nothing may hold the closing up.
        feedback.Quiet = true;
        Close();
    }

    protected override UpdateWindow CreateWindow(UpdateOffer offer) => new(offer, AppInfo.Version, this);

    private SignatureInfo InstalledSignature() => SignaturePolicy.OfInstalled(
        signatures,
        Environment.ProcessPath,
        Path.Combine(AppContext.BaseDirectory, "unins000.exe"));

    private UpdateInstaller Installer()
    {
        if (_installer is not null)
            return _installer;

        // A download takes as long as it takes: the downloader gives up on a
        // connection that goes silent, not on a slow one.
        _downloadClient ??= new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        _downloadClient.DefaultRequestHeaders.UserAgent.ParseAdd($"EcclesiaCast/{AppInfo.Version}");

        _installer = new UpdateInstaller(
            new UpdateDownloader(_downloadClient),
            signatures,
            InstalledSignature,
            version => Log.Information("Copia de la biblioteca antes de actualizar: {Path}",
                DatabaseBackup.CreateBeforeUpdate(dbPath, Path.Combine(dataFolder, "respaldos"), version.ToString())),
            launcher,
            Work);
        return _installer;
    }
}
