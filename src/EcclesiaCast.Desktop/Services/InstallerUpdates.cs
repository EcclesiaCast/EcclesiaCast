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

    internal string Work { get; init; } = UpdateInstaller.DefaultWorkFolder;

    /// <summary>How the program closes once the installer is running.</summary>
    internal Action Close { get; init; } = () =>
        (Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();

    protected override string WorkFolder => Work;

    public Task<string> PrepareAsync(UpdateOffer offer, IProgress<UpdateProgress> progress, CancellationToken cancellation) =>
        Installer().PrepareAsync(offer, progress, cancellation);

    public void InstallAndClose(string installerPath)
    {
        Installer().Launch(installerPath);

        // The installer is running and needs the program's files: nothing may hold the closing up.
        feedback.Quiet = true;
        Close();
    }

    protected override UpdateWindow CreateWindow(UpdateOffer offer) => new(offer, AppInfo.Version, this);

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
            () => SignaturePolicy.OfInstalled(
                signatures,
                Environment.ProcessPath,
                Path.Combine(AppContext.BaseDirectory, "unins000.exe")),
            version => Log.Information("Copia de la biblioteca antes de actualizar: {Path}",
                DatabaseBackup.CreateBeforeUpdate(dbPath, Path.Combine(dataFolder, "respaldos"), version.ToString())),
            launcher,
            Work);
        return _installer;
    }
}
