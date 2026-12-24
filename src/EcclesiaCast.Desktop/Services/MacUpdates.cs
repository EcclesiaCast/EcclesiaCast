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

/// <summary>What the window of the update of the Mac asks for, behind an interface for its tests.</summary>
public interface IMacUpdateSteps
{
    /// <summary>Where the program is, and whether it can be replaced there.</summary>
    MacAppPlace Place();

    /// <summary>The new version of <paramref name="offer"/> is already downloaded, checked and waiting.</summary>
    bool IsReady(UpdateOffer offer);

    /// <summary>Downloads, checks and opens the new version, ready to go in when the program closes.</summary>
    /// <exception cref="UpdateException">A step failed; nothing was changed.</exception>
    Task PrepareAsync(UpdateOffer offer, IProgress<UpdateProgress> progress, CancellationToken cancellation);

    /// <summary>The output is on.</summary>
    bool IsProjecting { get; }

    /// <summary>Copies the library, starts the helper and closes the program; the new version opens by itself.</summary>
    /// <exception cref="UpdateException">The copy or the helper failed; the program stays open.</exception>
    void CloseAndUpdate(UpdateOffer offer);

    void OpenUrl(string url);
}

/// <summary>
/// The new versions on a Mac (batch 25). The searching is
/// <see cref="ProgramUpdates"/>; what changes is the end: GitHub's .zip of the
/// Mac instead of the installer, and the <see cref="MacUpdateInstaller"/>
/// instead of running a setup.exe. A version downloaded and not yet put in
/// goes in when the program closes (<see cref="HandOverOnExit"/>).
/// </summary>
public sealed class MacUpdates(
    ISettingsStore settings,
    IProjectionWindowService projection,
    IShell shell,
    FeedbackSession feedback,
    string dataFolder,
    string dbPath) : ProgramUpdates(settings, () => projection.IsOutputVisible, UpdatePackage.MacAppleChipZip), IMacUpdateSteps
{
    private HttpClient? _downloadClient;
    private MacUpdateInstaller? _installer;
    private (AppVersion Version, string App)? _ready;
    private bool _handedOver;

    protected override string WorkFolder => MacUpdateInstaller.WorkFolderIn(dataFolder);

    protected override UpdateWindow CreateWindow(UpdateOffer offer) => new(offer, AppInfo.Version, this);

    protected override void Skipped(UpdateOffer offer)
    {
        // A version skipped is not put in when the program closes either.
        if (_ready is { } ready && ready.Version == offer.Version)
            _ready = null;
    }

    // ── Los pasos de la ventana ──────────────────────────────────

    public MacAppPlace Place() => MacAppPlace.Of(Environment.ProcessPath, MacAppPlace.CanWrite);

    public bool IsReady(UpdateOffer offer) =>
        _ready is { } ready && ready.Version == offer.Version && Directory.Exists(ready.App);

    public async Task PrepareAsync(UpdateOffer offer, IProgress<UpdateProgress> progress, CancellationToken cancellation)
    {
        _ready = null;
        var app = await Installer().PrepareAsync(offer, progress, cancellation);
        _ready = (offer.Version, app);
        Log.Information("La versión {Version} está lista en {App}; se pone al cerrar el programa", offer.Version, app);
    }

    public void CloseAndUpdate(UpdateOffer offer)
    {
        HandOver(reopen: true);

        // The helper waits for this process to end: nothing may hold it up.
        feedback.Quiet = true;
        (Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
    }

    public void OpenUrl(string url) => shell.OpenUrl(url);

    /// <summary>
    /// The program is closing: a version downloaded and waiting goes in now,
    /// without opening the program again (the operator just closed it).
    /// </summary>
    public void HandOverOnExit()
    {
        if (_ready is null || _handedOver)
            return;

        try
        {
            HandOver(reopen: false);
        }
        catch (UpdateException ex)
        {
            Log.Warning(ex, "No se pudo dejar la actualización lista al cerrar ({Step})", ex.Failure);
        }
    }

    private void HandOver(bool reopen)
    {
        // The messages only go to the log: the window says it with UpdateWindow.MessageOf.
        if (_ready is not { } ready)
            throw new UpdateException(UpdateFailure.Unpack, "There is no new version ready.");

        var place = Place();
        if (place is not { Kind: MacAppPlaceKind.Replaceable, Bundle: { } bundle })
            throw new UpdateException(UpdateFailure.Unpack, $"The program can not be replaced where it is ({place.Kind}).");

        Installer().HandOver(ready.App, bundle, ready.Version, Environment.ProcessId, reopen);
        _handedOver = true;
        Log.Information("Ayudante en marcha: {App} reemplaza a {Bundle} al cerrar (se vuelve a abrir: {Reopen})",
            ready.App, bundle, reopen);
    }

    private MacUpdateInstaller Installer()
    {
        if (_installer is not null)
            return _installer;

        // A download takes as long as it takes: the downloader gives up on a
        // connection that goes silent, not on a slow one.
        _downloadClient ??= new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        _downloadClient.DefaultRequestHeaders.UserAgent.ParseAdd($"EcclesiaCast/{AppInfo.Version}");

        _installer = new MacUpdateInstaller(
            new UpdateDownloader(_downloadClient),
            new ProcessCommandRunner(),
            version => Log.Information("Copia de la biblioteca antes de actualizar: {Path}",
                DatabaseBackup.CreateBeforeUpdate(dbPath, Path.Combine(dataFolder, "respaldos"), version.ToString())),
            WorkFolder,
            Path.Combine(dataFolder, "logs", "actualizacion-mac.log"));
        return _installer;
    }
}
