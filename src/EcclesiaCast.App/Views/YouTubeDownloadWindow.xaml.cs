using System.Windows;
using EcclesiaCast.App.Services;
using Serilog;

namespace EcclesiaCast.App.Views;

/// <summary>Shows the progress of one yt-dlp download and hands back the file.</summary>
public partial class YouTubeDownloadWindow : Window
{
    private readonly string _videoId;
    private readonly string _name;
    private CancellationTokenSource _cancellation = new();
    private bool _finished;
    private bool _closed;

    /// <summary>«Activar 1080p» was pressed: the download stops and starts over with ffmpeg.</summary>
    private bool _fullHdRequested;

    /// <summary>«Cancelar» was pressed: it wins over «Activar 1080p», whichever came first.</summary>
    private bool _cancelRequested;

    public YouTubeDownloadWindow(string videoId, string name)
    {
        InitializeComponent();
        _videoId = videoId;
        _name = name;

        TitleText.Text = $"Descargando «{name}»";
        Progress.IsIndeterminate = true;
        ShowQuality();

        Loaded += async (_, _) => await RunAsync();
    }

    /// <summary>The downloaded file, or null if it failed or was cancelled.</summary>
    public string? DownloadedPath { get; private set; }

    private void ShowQuality()
    {
        var fullHd = YtDlp.HasFfmpeg();
        QualityText.Text = fullHd
            ? "Se baja la mejor calidad hasta 1080p."
            : "Este video va a quedar en calidad baja (por lo general 360p). Con «Activar 1080p» "
            + "el programa baja solo lo que falta (unos 110 MB, una única vez) y el video "
            + "empieza de nuevo en la mejor calidad.";
        FullHdButton.Visibility = fullHd ? Visibility.Collapsed : Visibility.Visible;
    }

    private async Task RunAsync()
    {
        var progress = new Progress<(double Percent, string Message)>(report =>
        {
            if (report.Percent >= 0)
            {
                Progress.IsIndeterminate = false;
                Progress.Value = report.Percent;
            }
            else
            {
                Progress.IsIndeterminate = true;
            }
            StatusText.Text = report.Message;
        });

        try
        {
            string? path;
            try
            {
                path = await YtDlp.DownloadAsync(
                    _videoId, YtDlp.DownloadsFolder, progress, _cancellation.Token);

                // Pressed just as the video was finishing: it still counts.
                if (_fullHdRequested)
                    throw new OperationCanceledException();
            }
            catch (OperationCanceledException) when (_fullHdRequested && !_cancelRequested && !_closed)
            {
                _cancellation.Dispose();
                _cancellation = new CancellationTokenSource();
                await InstallFullHdAsync(progress);
                path = await YtDlp.DownloadAsync(
                    _videoId, YtDlp.DownloadsFolder, progress, _cancellation.Token);
            }

            DownloadedPath = path;
            if (DownloadedPath is null)
            {
                StatusText.Text = "yt-dlp terminó pero no encontré el archivo descargado.";
                Log.Warning("yt-dlp no informó el archivo de {Id}", _videoId);
                Finish(success: false);
                return;
            }

            StatusText.Text = "Listo.";
            Progress.Value = 100;
            DialogResult = true;
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "Descarga cancelada.";
            Finish(success: false);
        }
        catch (Exception ex)
        {
            // yt-dlp's own message is written for developers; turn the common
            // failures into something the operator can actually do.
            StatusText.Text = YtDlp.Explain(ex);
            Log.Error(ex, "Falló la descarga de {Id} ({Name})", _videoId, _name);
            Finish(success: false);
        }
    }

    /// <summary>
    /// Brings ffmpeg in. If it can't, the video is still downloaded, in the
    /// normal quality, and the text says so.
    /// </summary>
    private async Task InstallFullHdAsync(IProgress<(double Percent, string Message)> progress)
    {
        QualityText.Text = "Se baja una única vez; después el video sigue solo, hasta 1080p.";
        try
        {
            await YtDlp.InstallFfmpegAsync(progress, _cancellation.Token);
            ShowQuality();
        }
        catch (ToolDownloadException ex)
        {
            Log.Warning(ex, "No se pudo instalar ffmpeg");
            QualityText.Text = ex.Message
                + "\nMientras tanto, este video va a quedar en calidad baja (por lo general 360p).";
        }
    }

    private void FullHd_Click(object sender, RoutedEventArgs e)
    {
        FullHdButton.Visibility = Visibility.Collapsed;
        StatusText.Text = "Activando 1080p…";
        Progress.IsIndeterminate = true;
        _fullHdRequested = true;
        _cancellation.Cancel();
    }

    /// <summary>Leaves the window open with the message; the button now closes it.</summary>
    private void Finish(bool success)
    {
        _finished = true;
        FullHdButton.Visibility = Visibility.Collapsed;
        Progress.IsIndeterminate = false;
        CloseButton.Content = "Cerrar";
        if (success)
            DialogResult = true;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        if (_finished)
        {
            DialogResult = DownloadedPath is not null;
            return;
        }

        _cancelRequested = true;
        FullHdButton.Visibility = Visibility.Collapsed;
        StatusText.Text = "Cancelando…";
        _cancellation.Cancel();
    }

    protected override void OnClosed(EventArgs e)
    {
        _closed = true;
        _cancellation.Cancel();
        _cancellation.Dispose();
        base.OnClosed(e);
    }
}
