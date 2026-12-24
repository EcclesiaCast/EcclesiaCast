using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Updates;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The program looking for its new versions, the same on both systems, as WPF's
/// UpdateChecker: a few seconds after opening and at most once a day, quietly;
/// a search asked from Ayuda answers in a notice. Nothing opens by itself while
/// the output is on; the «⬆ Versión nueva» button waits for the operator. What
/// each system downloads and how it puts it in is the subclass's.
/// </summary>
public abstract class ProgramUpdates(
    ISettingsStore settings,
    Func<bool> isProjecting,
    UpdatePackage package) : IUpdates
{
    private UpdateWindow? _window;
    private bool _searching;

    public UpdateOffer? Pending { get; private set; }

    public event EventHandler? PendingChanged;

    public bool CheckOnStartup
    {
        get => UpdateSchedule.IsEnabled(settings);
        set => UpdateSchedule.SetEnabled(settings, value);
    }

    /// <summary>The list of releases; the tests put a local server in its place.</summary>
    internal string FeedUrl { get; init; } = GitHubReleases.DefaultUrl;

    /// <summary>The version running; the tests say their own.</summary>
    internal AppVersion? Installed { get; init; } = AppInfo.InstalledVersion;

    /// <summary>The output is on.</summary>
    public bool IsProjecting => isProjecting();

    /// <summary>Where this system downloads: cleaned at every start.</summary>
    protected abstract string WorkFolder { get; }

    /// <summary>Starts the quiet search of every start-up. Call once, when the operator's window is up.</summary>
    public void StartAutomaticCheck()
    {
        // What an earlier update left, off the screen's thread.
        var work = WorkFolder;
        _ = Task.Run(() => UpdateInstaller.CleanUp(work));
        _ = RunAutomaticCheckAsync();
    }

    private async Task RunAutomaticCheckAsync()
    {
        try
        {
            await Task.Delay(UpdateSchedule.StartDelay);

            if (!UpdateSchedule.ShouldCheck(settings, DateTimeOffset.Now, AppInfo.IsDevelopmentBuild)
                || Installed is not { } installed)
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
        !IsProjecting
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
            if (Installed is not { } installed)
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

    internal async Task<UpdateOffer?> SearchAsync(AppVersion installed, AppVersion? skipped)
    {
        using var client = ReleaseFeed.CreateClient(AppInfo.Version);
        var releases = await new ReleaseFeed(client, FeedUrl).FetchAsync();

        // Only now: a day without internet does not use up the day's search.
        UpdateSchedule.MarkChecked(settings, DateTimeOffset.Now);
        return UpdatePicker.Choose(installed, releases, skipped, package);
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

    protected abstract UpdateWindow CreateWindow(UpdateOffer offer);

    /// <summary>The operator does not want this version: what was ready for it is forgotten.</summary>
    protected virtual void Skipped(UpdateOffer offer)
    {
    }

    private void ShowWindow(UpdateOffer offer)
    {
        if (_window is not null)
        {
            _window.Activate();
            return;
        }

        var window = CreateWindow(offer);
        window.SkipRequested += (_, _) =>
        {
            UpdateSchedule.Skip(settings, offer.Version);
            Log.Information("Se salteó la versión {Version}", offer.Version);
            Skipped(offer);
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

    private static void Message(string text) => Notice.Show(text, Textos.Actualizar_Aviso_Titulo);
}
