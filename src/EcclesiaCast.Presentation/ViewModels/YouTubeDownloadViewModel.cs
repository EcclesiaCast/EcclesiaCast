using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// One yt-dlp download while the operator waits: its progress, cancelling it
/// and the file it leaves. The window closes by itself when the file is there
/// (<see cref="CloseRequested"/>); otherwise it stays open with the reason
/// until the operator closes it.
/// </summary>
public sealed partial class YouTubeDownloadViewModel : ObservableObject
{
    private readonly string _videoId;
    private readonly string _name;
    private readonly Func<IProgress<(double Percent, string Message)>, CancellationToken, Task<string?>> _download;
    private readonly Func<Exception, string> _explain;
    private readonly Func<IProgress<(double Percent, string Message)>, CancellationToken, Task>? _installFfmpeg;
    private CancellationTokenSource _cancellation = new();
    private bool _finished;
    private bool _closed;

    /// <summary>«Activar 1080p» was pressed: the download stops and starts over with ffmpeg.</summary>
    private bool _fullHdRequested;

    /// <summary>«Cancelar» was pressed: it wins over «Activar 1080p», whichever came first.</summary>
    private bool _cancelRequested;

    /// <param name="explain">Turns a failure into something the operator can act on.</param>
    /// <param name="installFfmpeg">
    /// Fetches ffmpeg, for «Activar 1080p»; null where the program cannot (the
    /// Mac), and then there is no such button.
    /// </param>
    public YouTubeDownloadViewModel(
        string videoId, string name, bool hasFfmpeg,
        Func<IProgress<(double Percent, string Message)>, CancellationToken, Task<string?>> download,
        Func<Exception, string>? explain = null,
        Func<IProgress<(double Percent, string Message)>, CancellationToken, Task>? installFfmpeg = null)
    {
        _videoId = videoId;
        _name = name;
        _download = download;
        _explain = explain ?? YtDlp.Explain;
        Title = string.Format(Textos.YouTube_Descarga_Titulo, name);
        _installFfmpeg = installFfmpeg;
        ShowQuality(hasFfmpeg);
    }

    /// <summary>The one that really downloads the video into the downloads folder.</summary>
    /// <param name="exportCookies">The YouTube session for yt-dlp (see <see cref="IYouTubeSession"/>).</param>
    public static YouTubeDownloadViewModel For(string videoId, string name, Func<Task<string?>> exportCookies) =>
        new(videoId, name, YtDlp.HasFfmpeg(),
            (progress, cancellation) => YtDlp.DownloadAsync(
                videoId, YtDlp.DownloadsFolder, exportCookies, progress, cancellation),
            installFfmpeg: YtDlp.CanInstallFfmpeg ? YtDlp.InstallFfmpegAsync : null);

    public string Title { get; }

    /// <summary>What quality will come down.</summary>
    [ObservableProperty]
    private string _quality = string.Empty;

    /// <summary>Whether «Activar 1080p» is offered.</summary>
    [ObservableProperty]
    private bool _canActivateFullHd;

    [ObservableProperty]
    private string _status = Textos.YouTube_Descarga_Preparando;

    [ObservableProperty]
    private bool _isIndeterminate = true;

    /// <summary>0 to 100.</summary>
    [ObservableProperty]
    private double _percent;

    [ObservableProperty]
    private string _closeText = Textos.Actualizar_Cancelar;

    /// <summary>The window has to close now.</summary>
    public event Action? CloseRequested;

    /// <summary>The downloaded file, or null if it failed or was cancelled.</summary>
    public string? DownloadedPath { get; private set; }

    /// <summary>Downloads. Call it on the screen's thread, once the window is up.</summary>
    public async Task RunAsync()
    {
        // Closed before the download could start: there is nothing to do.
        if (_closed)
            return;

        var progress = new Progress<(double Percent, string Message)>(report =>
        {
            if (report.Percent >= 0)
            {
                IsIndeterminate = false;
                Percent = report.Percent;
            }
            else
            {
                IsIndeterminate = true;
            }
            Status = report.Message;
        });

        try
        {
            string? path;
            try
            {
                path = await _download(progress, _cancellation.Token);

                // Pressed just as the video was finishing: it still counts.
                if (_fullHdRequested)
                    throw new OperationCanceledException();
            }
            catch (OperationCanceledException) when (_fullHdRequested && !_cancelRequested && !_closed)
            {
                _cancellation.Dispose();
                _cancellation = new CancellationTokenSource();
                await InstallFullHdAsync(progress);
                path = await _download(progress, _cancellation.Token);
            }

            // Closed while the last of it arrived: nobody is waiting for it.
            if (_closed)
                return;
            DownloadedPath = path;

            if (DownloadedPath is null)
            {
                Status = Textos.YouTube_Descarga_SinArchivo;
                Log.Warning("yt-dlp no informó el archivo de {Id}", _videoId);
                Finish();
                return;
            }

            Status = Textos.YouTube_Descarga_Listo;
            Percent = 100;
            CloseRequested?.Invoke();
        }
        catch (OperationCanceledException)
        {
            Status = Textos.SeguirCancion_Modelo_Cancelado;
            Finish();
        }
        catch (Exception ex)
        {
            // yt-dlp's own message is written for developers; turn the common
            // failures into something the operator can actually do.
            Status = _explain(ex);
            Log.Error(ex, "Falló la descarga de {Id} ({Name})", _videoId, _name);
            Finish();
        }
    }

    /// <summary>«Activar 1080p»: what was coming down stops, ffmpeg is fetched and the video starts over.</summary>
    public void ActivateFullHd()
    {
        if (!CanActivateFullHd)
            return;

        CanActivateFullHd = false;
        Status = Textos.YouTube_Activando1080;
        IsIndeterminate = true;
        _fullHdRequested = true;
        _cancellation.Cancel();
    }

    /// <summary>«Cancelar» while it downloads, «Cerrar» after it stopped.</summary>
    public void PressClose()
    {
        if (_finished)
        {
            CloseRequested?.Invoke();
            return;
        }

        _cancelRequested = true;
        CanActivateFullHd = false;
        Status = Textos.YouTube_Cancelando;
        _cancellation.Cancel();
    }

    private void ShowQuality(bool hasFfmpeg)
    {
        Quality = hasFfmpeg ? Textos.YouTube_Calidad_Mejor
            : _installFfmpeg is null ? Textos.YouTube_Calidad_SinFfmpeg
            : Textos.YouTube_Calidad_Baja;
        CanActivateFullHd = !hasFfmpeg && _installFfmpeg is not null;
    }

    /// <summary>
    /// Brings ffmpeg in. If it can't, the video is still downloaded, in the
    /// normal quality, and the text says so.
    /// </summary>
    private async Task InstallFullHdAsync(IProgress<(double Percent, string Message)> progress)
    {
        Quality = Textos.YouTube_Calidad_UnaVez;
        try
        {
            await _installFfmpeg!(progress, _cancellation.Token);
            ShowQuality(hasFfmpeg: true);
        }
        catch (ToolDownloadException ex)
        {
            Log.Warning(ex, "No se pudo instalar ffmpeg");
            Quality = ex.Message + "\n" + Textos.YouTube_Calidad_Mientras;
        }
    }

    /// <summary>The window closed, however it did.</summary>
    public void Closed()
    {
        if (_closed)
            return;

        _closed = true;
        _cancellation.Cancel();
        _cancellation.Dispose();
    }

    /// <summary>Leaves the window open with the message; the button now closes it.</summary>
    private void Finish()
    {
        _finished = true;
        CanActivateFullHd = false;
        IsIndeterminate = false;
        CloseText = Textos.Actualizar_Cerrar;
    }
}
