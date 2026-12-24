using Avalonia.Controls;
using Avalonia.Interactivity;
using EcclesiaCast.Core.Updates;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The notice of a new version, as WPF's UpdateWindow: what it brings and
/// «Actualizar ahora», «Más tarde» or «Saltar esta versión». «Actualizar
/// ahora» does not close it: the same window shows the download and the error
/// if something fails. With an installer (Windows) it then starts it and the
/// program closes; on a Mac (batch 25) it says the new version is ready, with
/// the choice of closing now or when the program is closed.
///
/// Not modal: updating is not urgent and the main window keeps working
/// behind it. Downloading never touches the output; only closing does, and
/// whoever is projecting is asked first.
/// </summary>
public sealed partial class UpdateWindow : Window
{
    private enum Step { Offer, Working, Error, Blocked, Ready }

    private readonly UpdateOffer _offer;
    private readonly IMacUpdateSteps _steps;
    private readonly IInstallerUpdateSteps? _installer;
    private CancellationTokenSource? _cancellation;
    private bool _details;
    private Action? _main;
    private Action? _second;

    /// <summary>For the XAML previewer only.</summary>
    public UpdateWindow()
    {
        InitializeComponent();
        _offer = null!;
        _steps = null!;
    }

    public UpdateWindow(UpdateOffer offer, string installedVersion, IMacUpdateSteps steps)
    {
        InitializeComponent();
        _offer = offer;
        _steps = steps;

        VersionsText.Text = string.Format(Textos.Actualizar_Versiones, installedVersion, offer.Version);
        ShowNotes(details: false);

        if (steps.IsReady(offer))
            ShowReady();
        else
            ShowOffer();
    }

    public UpdateWindow(UpdateOffer offer, string installedVersion, IInstallerUpdateSteps installer)
    {
        InitializeComponent();
        _offer = offer;
        _steps = null!;
        _installer = installer;

        VersionsText.Text = string.Format(Textos.Actualizar_Versiones, installedVersion, offer.Version);
        ShowNotes(details: false);
        ShowOffer();
    }

    /// <summary>Raised when the operator chooses «Saltar esta versión».</summary>
    public event EventHandler? SkipRequested;

    private Step Current { get; set; }

    /// <summary>
    /// The short list (one line per change) or every change explained, as in
    /// WPF: the short one comes first.
    /// </summary>
    private void ShowNotes(bool details)
    {
        var hasBrief = !string.IsNullOrWhiteSpace(_offer.Brief);
        _details = details || !hasBrief;
        var text = _details ? _offer.Notes : _offer.Brief;
        NotesText.Text = string.IsNullOrWhiteSpace(text) ? Textos.Actualizar_SinLista : text;
        NotesScroll.Offset = default;

        DetailsToggle.IsVisible = hasBrief && !string.IsNullOrWhiteSpace(_offer.Notes) && _offer.Notes != _offer.Brief;
        DetailsToggle.Content = _details ? Textos.Actualizar_VerListaCorta : Textos.Actualizar_VerDetalles;
    }

    private void DetailsToggle_Click(object? sender, RoutedEventArgs e) => ShowNotes(!_details);

    // ── Los estados de la ventana ────────────────────────────────

    /// <summary>The notice as it first appears: the notes and the three buttons.</summary>
    public void ShowOffer()
    {
        Current = Step.Offer;
        TitleText.Text = Textos.Actualizar_Titulo;
        Arrange(notes: true, message: null, work: false, error: null);
        Buttons(skip: true,
            Textos.Actualizar_Ahora, () => _ = UpdateAsync(),
            Textos.Actualizar_MasTarde, Close);
    }

    /// <summary>The bar and the sentence under the notes. -1 for a bar with no end.</summary>
    public void ShowProgress(string message, double percent)
    {
        Current = Step.Working;
        Arrange(notes: true, message: null, work: true, error: null);
        StatusText.Text = message;
        Progress.IsIndeterminate = percent < 0;
        Progress.Value = Math.Max(percent, 0);
        Buttons(skip: false, null, null, Textos.Actualizar_Cancelar, () => _cancellation?.Cancel());
    }

    /// <summary>What went wrong, in words, and the button to try again.</summary>
    public void ShowError(string message)
    {
        Current = Step.Error;
        Arrange(notes: true, message: null, work: false, error: message);
        Buttons(skip: false,
            Textos.Actualizar_Reintentar, () => _ = UpdateAsync(),
            Textos.Actualizar_Cerrar, Close);
    }

    /// <summary>
    /// The program can not be replaced where it is: why, and where to go
    /// (the guide, or the page to download it by hand).
    /// </summary>
    public void ShowBlocked(MacAppPlace place)
    {
        Current = Step.Blocked;
        TitleText.Text = Textos.Actualizar_Titulo;
        var (message, button, url) = place.Kind switch
        {
            MacAppPlaceKind.ReadOnly => (Textos.Actualizar_Lugar_SoloLectura, Textos.Actualizar_VerGuia, AppInfo.MacGuideUrl),
            MacAppPlaceKind.NoPermission => (
                string.Format(Textos.Actualizar_Lugar_SinPermiso, FolderOf(place.Bundle)),
                Textos.Actualizar_AbrirPagina, AppInfo.DownloadPageUrl),
            _ => (Textos.Actualizar_Lugar_SinPaquete, Textos.Actualizar_AbrirPagina, AppInfo.DownloadPageUrl),
        };
        Arrange(notes: false, message, work: false, error: null);
        Buttons(skip: false,
            button, () => _steps.OpenUrl(url),
            Textos.Actualizar_Cerrar, Close);
    }

    /// <summary>Downloaded and checked: close now, or let it go in when the program closes.</summary>
    public void ShowReady()
    {
        Current = Step.Ready;
        TitleText.Text = Textos.Actualizar_Lista_Titulo;
        Arrange(notes: false, Textos.Actualizar_Lista_Texto, work: false, error: null);
        Buttons(skip: false,
            Textos.Actualizar_CerrarYActualizar, CloseAndUpdate,
            Textos.Actualizar_AlCerrar, Close);
    }

    private void Arrange(bool notes, string? message, bool work, string? error)
    {
        NotesPanel.IsVisible = notes;
        MessageText.Text = message;
        MessageText.IsVisible = message is not null;
        WorkPanel.IsVisible = work;
        ErrorText.Text = error;
        ErrorText.IsVisible = error is not null;
    }

    private void Buttons(bool skip, string? main, Action? onMain, string second, Action onSecond)
    {
        SkipButton.IsVisible = skip;
        MainButton.IsVisible = main is not null;
        MainButton.Content = main;
        SecondButton.Content = second;
        _main = onMain;
        _second = onSecond;
    }

    private static string FolderOf(string? bundle)
    {
        if (bundle is null)
            return string.Empty;

        var slash = bundle.LastIndexOf('/');
        return slash > 0 ? bundle[..slash] : bundle;
    }

    // ── Los botones ──────────────────────────────────────────────

    private void Main_Click(object? sender, RoutedEventArgs e) => _main?.Invoke();

    private void Second_Click(object? sender, RoutedEventArgs e) => _second?.Invoke();

    private void Skip_Click(object? sender, RoutedEventArgs e)
    {
        SkipRequested?.Invoke(this, EventArgs.Empty);
        Close();
    }

    private async Task UpdateAsync()
    {
        if (_installer is not null)
        {
            await InstallAsync(_installer);
            return;
        }

        // Where the program is decides first: from the .dmg or Descargas
        // there is nothing to download, the Mac would not let it in.
        var place = _steps.Place();
        if (place.Kind != MacAppPlaceKind.Replaceable)
        {
            Log.Information("La actualización no se puede poner donde está el programa ({Kind}: {Bundle})", place.Kind, place.Bundle);
            ShowBlocked(place);
            return;
        }

        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        var cancellation = _cancellation.Token;

        ShowProgress(Textos.Actualizar_Preparando, -1);
        try
        {
            await _steps.PrepareAsync(_offer, new Progress<UpdateProgress>(OnProgress), cancellation);
            cancellation.ThrowIfCancellationRequested();
            ShowReady();
        }
        catch (OperationCanceledException)
        {
            Log.Information("Se canceló la actualización a {Version}", _offer.Version);
            if (IsVisible)
                ShowOffer();
        }
        catch (UpdateException ex)
        {
            Log.Warning(ex, "No se pudo preparar la actualización a {Version} ({Step})", _offer.Version, ex.Failure);
            ShowError(MessageOf(ex));
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Falló la actualización a {Version}", _offer.Version);
            ShowError(Textos.Actualizar_Error_Inesperado);
        }
    }

    /// <summary>
    /// The update of Windows, as WPF's: asked before anything when the output
    /// is on, and asked again if it went on while downloading; then the
    /// installer starts and the program closes.
    /// </summary>
    private async Task InstallAsync(IInstallerUpdateSteps installer)
    {
        if (!ConfirmClosing(installer.IsProjecting))
            return;

        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        var cancellation = _cancellation.Token;

        ShowProgress(Textos.Actualizar_Preparando, -1);
        try
        {
            var path = await installer.PrepareAsync(_offer, new Progress<UpdateProgress>(OnProgress), cancellation);
            cancellation.ThrowIfCancellationRequested();

            // The download can take minutes: the output may have gone on
            // meanwhile, and it must not be closed without asking.
            if (installer.IsProjecting && !ConfirmClosing(true))
            {
                ShowOffer();
                return;
            }

            ShowProgress(Textos.Actualizar_Instalando, -1);
            Log.Information("Instalando la versión {Version} desde {Path}", _offer.Version, path);
            installer.InstallAndClose(path);
        }
        catch (OperationCanceledException)
        {
            Log.Information("Se canceló la actualización a {Version}", _offer.Version);
            if (IsVisible)
                ShowOffer();
        }
        catch (UpdateException ex)
        {
            Log.Warning(ex, "No se pudo actualizar a {Version} ({Step})", _offer.Version, ex.Failure);
            ShowError(MessageOf(ex));
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Falló la actualización a {Version}", _offer.Version);
            ShowError(Textos.Actualizar_Error_Inesperado);
        }
    }

    /// <summary>Closing ends the output: whoever is projecting says so first.</summary>
    private static bool ConfirmClosing(bool projecting) =>
        !projecting
        || Notice.Confirm(Textos.Actualizar_CerrarProyeccion, Textos.Actualizar_Si, Textos.Actualizar_AhoraNo,
            Textos.Actualizar_Ventana);

    private void CloseAndUpdate()
    {
        if (!ConfirmClosing(_steps.IsProjecting))
            return;

        ShowProgress(Textos.Actualizar_Cambiando, -1);
        try
        {
            _steps.CloseAndUpdate(_offer);
        }
        catch (UpdateException ex)
        {
            Log.Warning(ex, "No se pudo cambiar a {Version} ({Step})", _offer.Version, ex.Failure);
            ShowError(MessageOf(ex));
        }
    }

    /// <summary>The words for what failed (Core's own message stays in the log).</summary>
    public static string MessageOf(UpdateException ex) => ex.Failure switch
    {
        UpdateFailure.Download => Textos.Actualizar_Error_Descarga,
        UpdateFailure.Invalid => Textos.Actualizar_Error_Invalida,
        UpdateFailure.Backup => Textos.Actualizar_Error_Copia,
        UpdateFailure.Unpack => Textos.Actualizar_Error_Abrir,
        // ERROR_CANCELLED (1223): the operator said no to Windows' permission.
        UpdateFailure.Launch => ex.InnerException is System.ComponentModel.Win32Exception { NativeErrorCode: 1223 }
            ? Textos.Actualizar_Error_Permiso
            : Textos.Actualizar_Error_Instalador,
        _ => Textos.Actualizar_Error_Inesperado,
    };

    private void OnProgress(UpdateProgress progress)
    {
        if (Current != Step.Working)
            return;

        switch (progress.Step)
        {
            case UpdateStep.Downloading when progress.Percent >= 0:
                ShowProgress(string.Format(Textos.Actualizar_DescargandoPorcentaje, progress.Percent.ToString("0")), progress.Percent);
                break;
            case UpdateStep.Downloading:
                ShowProgress(Textos.Actualizar_Descargando, -1);
                break;
            case UpdateStep.Verifying:
                ShowProgress(Textos.Actualizar_Comprobando, -1);
                break;
            case UpdateStep.BackingUp when _installer is not null:
                ShowProgress(Textos.Actualizar_GuardandoCopia, -1);
                break;
            case UpdateStep.Unpacking:
                ShowProgress(Textos.Actualizar_Abriendo, -1);
                break;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        // Closing the window in the middle of a download is cancelling it.
        if (Current == Step.Working)
            _cancellation?.Cancel();
        base.OnClosed(e);
    }
}
