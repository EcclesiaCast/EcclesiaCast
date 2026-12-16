using System.Net.Http;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Updates;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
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
/// The program looking for its new versions on a Mac (batch 25), as WPF's
/// UpdateChecker on Windows: a few seconds after opening and at most once a
/// day, quietly; a search asked from Ayuda answers in a notice. What changes
/// is the end: GitHub's .zip of the Mac instead of the installer, and the
/// <see cref="MacUpdateInstaller"/> instead of running a setup.exe.
///
/// Nothing opens by itself while the output is on; the «⬆ Versión nueva»
/// button waits for the operator. A version downloaded and not yet put in
/// goes in when the program closes (<see cref="HandOverOnExit"/>).
/// </summary>
public sealed class MacUpdates(
    ISettingsStore settings,
    IProjectionWindowService projection,
    IShell shell,
    FeedbackSession feedback,
    string dataFolder,
    string dbPath) : IUpdates, IMacUpdateSteps
{
    private HttpClient? _downloadClient;
    private MacUpdateInstaller? _installer;
    private UpdateWindow? _window;
    private bool _searching;
    private (AppVersion Version, string App)? _ready;
    private bool _handedOver;

    public UpdateOffer? Pending { get; private set; }

    public event EventHandler? PendingChanged;

    public bool CheckOnStartup
    {
        get => UpdateSchedule.IsEnabled(settings);
        set => UpdateSchedule.SetEnabled(settings, value);
    }

    private string WorkFolder => MacUpdateInstaller.WorkFolderIn(dataFolder);

    /// <summary>Starts the quiet search of every start-up. Call once, when the operator's window is up.</summary>
    public void StartAutomaticCheck()
    {
        // What an earlier update left (the new .app it copied from), off the screen's thread.
        _ = Task.Run(() => UpdateInstaller.CleanUp(WorkFolder));
        _ = RunAutomaticCheckAsync();
    }

    private async Task RunAutomaticCheckAsync()
    {
        try
        {
            await Task.Delay(UpdateSchedule.StartDelay);

            if (!UpdateSchedule.ShouldCheck(settings, DateTimeOffset.Now, AppInfo.IsDevelopmentBuild)
                || AppInfo.InstalledVersion is not { } installed)
                return;

            var offer = await SearchAsync(installed, UpdateSchedule.Skipped(settings));
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                SetPending(offer);
                if (offer is null)
                    return;

                Log.Information("Hay una versión nueva: {Version}", offer.Version);
                if (CanInterrupt())
                    ShowWindow(offer);
            });
        }
        catch (UpdateCheckException ex)
        {
            Log.Information(ex, "No se pudo buscar una versión nueva ({Reason})", ex.Message);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Falló la búsqueda automática de una versión nueva");
        }
    }

    /// <summary>
    /// Never in the middle of a song: not while the output is on, and only
    /// with the operator's window in front (not over a dialog being typed in).
    /// </summary>
    private bool CanInterrupt() =>
        !projection.IsOutputVisible
        && MainWindow is { IsActive: true, WindowState: not WindowState.Minimized };

    private static Window? MainWindow =>
        (Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

    public async Task CheckNowAsync()
    {
        if (_searching)
            return;

        _searching = true;
        try
        {
            if (AppInfo.InstalledVersion is not { } installed)
            {
                Message(Textos.Actualizar_Aviso_SinVersion);
                return;
            }

            UpdateOffer? offer;
            try
            {
                // Asked by hand: every newer version, the skipped one included.
                offer = await SearchAsync(installed, skipped: null);
            }
            catch (UpdateCheckException ex)
            {
                Log.Information(ex, "No se pudo buscar actualizaciones ({Reason})", ex.Message);
                Message(ex.Failure == UpdateCheckFailure.NoConnection
                    ? Textos.Actualizar_Aviso_SinConexion
                    : Textos.Actualizar_Aviso_GitHub);
                return;
            }

            SetPending(offer);
            if (offer is null)
                Message(string.Format(Textos.Actualizar_Aviso_AlDia, installed));
            else
                ShowWindow(offer);
        }
        finally
        {
            _searching = false;
        }
    }

    public void ShowPending()
    {
        if (Pending is { } offer)
            ShowWindow(offer);
    }

    private async Task<UpdateOffer?> SearchAsync(AppVersion installed, AppVersion? skipped)
    {
        using var client = ReleaseFeed.CreateClient(AppInfo.Version);
        var releases = await new ReleaseFeed(client).FetchAsync();

        // Only now: a day without internet does not use up the day's search.
        UpdateSchedule.MarkChecked(settings, DateTimeOffset.Now);
        return UpdatePicker.Choose(installed, releases, skipped, UpdatePackage.MacAppleChipZip);
    }

    private void SetPending(UpdateOffer? offer)
    {
        if (Equals(Pending?.Version, offer?.Version))
        {
            Pending = offer;
            return;
        }

        Pending = offer;
        PendingChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ShowWindow(UpdateOffer offer)
    {
        if (_window is not null)
        {
            _window.Activate();
            return;
        }

        var window = new UpdateWindow(offer, AppInfo.Version, this);
        window.SkipRequested += (_, _) =>
        {
            UpdateSchedule.Skip(settings, offer.Version);
            Log.Information("Se salteó la versión {Version}", offer.Version);
            // A version skipped is not put in when the program closes either.
            if (_ready is { } ready && ready.Version == offer.Version)
                _ready = null;
            SetPending(null);
        };
        window.Closed += (_, _) => _window = null;
        _window = window;

        var owner = MainWindow is { IsVisible: true } main ? main : null;
        window.WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        if (owner is null)
            window.Show();
        else
            window.Show(owner);
    }

    // ── Los pasos de la ventana ──────────────────────────────────

    public MacAppPlace Place() => MacAppPlace.Of(Environment.ProcessPath, MacAppPlace.CanWrite);

    public bool IsReady(UpdateOffer offer) =>
        _ready is { } ready && ready.Version == offer.Version && Directory.Exists(ready.App);

    public bool IsProjecting => projection.IsOutputVisible;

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

    private static void Message(string text) => Notice.Show(text, Textos.Actualizar_Aviso_Titulo);
}
