using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using Serilog;

namespace EcclesiaCast.App.Services;

/// <summary>
/// A download that failed for a reason the operator can understand (no
/// internet, GitHub unreachable). The message is already in Spanish.
/// </summary>
public sealed class ToolDownloadException(string message, Exception? inner = null)
    : Exception(message, inner);

/// <summary>
/// Fetches the helper programs EcclesiaCast manages for itself (yt-dlp, the
/// JavaScript runtime it needs for YouTube, and ffmpeg), so the operator never has to
/// install anything by hand. The addresses are properties so a test can point
/// them at a local server instead of GitHub.
/// </summary>
public sealed class ToolInstaller(string folder)
{
    /// <summary>The official yt-dlp release; "latest/download" always serves the newest.</summary>
    public string YtDlpUrl { get; init; } =
        "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";

    /// <summary>
    /// Deno is the runtime yt-dlp uses by default to solve YouTube's
    /// JavaScript challenges. It is a single executable inside a zip.
    /// </summary>
    public string DenoUrl { get; init; } =
        "https://github.com/denoland/deno/releases/latest/download/deno-x86_64-pc-windows-msvc.zip";

    /// <summary>
    /// ffmpeg and ffprobe, from the GitHub releases of the Windows build that
    /// ffmpeg.org links to. A fixed version, unlike the other two: ffmpeg doesn't
    /// go stale, and that way the file can be checked against its SHA-256.
    /// Change both together.
    /// </summary>
    public string FfmpegUrl { get; init; } =
        "https://github.com/GyanD/codexffmpeg/releases/download/8.1.1/ffmpeg-8.1.1-essentials_build.zip";

    public string FfmpegSha256 { get; init; } =
        "6f58ce889f59c311410f7d2b18895b33c03456463486f3b1ebc93d97a0f54541";

    public string YtDlpPath => Path.Combine(folder, "yt-dlp.exe");

    public string DenoPath => Path.Combine(folder, "deno.exe");

    public async Task DownloadYtDlpAsync(
        IProgress<(double Percent, string Message)> progress, CancellationToken cancellation)
    {
        Directory.CreateDirectory(folder);
        var partial = YtDlpPath + ".part";
        await DownloadAsync(YtDlpUrl, partial, "Bajando el descargador de videos", progress, cancellation);
        File.Move(partial, YtDlpPath, overwrite: true);
        Log.Information("yt-dlp instalado en {Path}", YtDlpPath);
    }

    public async Task DownloadDenoAsync(
        IProgress<(double Percent, string Message)> progress, CancellationToken cancellation)
    {
        Directory.CreateDirectory(folder);
        var zip = Path.Combine(folder, "deno.zip.part");
        try
        {
            await DownloadAsync(DenoUrl, zip, "Bajando un componente de YouTube", progress, cancellation);
            progress.Report((-1, "Preparando el componente de YouTube…"));

            using var archive = ZipFile.OpenRead(zip);
            var entry = archive.GetEntry("deno.exe")
                ?? throw new ToolDownloadException("El componente de YouTube bajado no es el esperado.");
            var partial = DenoPath + ".part";
            entry.ExtractToFile(partial, overwrite: true);
            File.Move(partial, DenoPath, overwrite: true);
            Log.Information("deno instalado en {Path}", DenoPath);
        }
        catch (InvalidDataException ex)
        {
            throw new ToolDownloadException("El componente de YouTube bajado está dañado.", ex);
        }
        finally
        {
            try { File.Delete(zip); } catch (IOException) { /* ya se limpiará */ }
        }
    }

    /// <summary>
    /// Downloads ffmpeg and ffprobe. ffmpeg.exe is put in place last: it is what
    /// the program looks for, so an interrupted install never passes for a good one.
    /// </summary>
    public async Task DownloadFfmpegAsync(
        IProgress<(double Percent, string Message)> progress, CancellationToken cancellation)
    {
        const string Failed = "No se pudo bajar el componente para 1080p.";

        Directory.CreateDirectory(folder);
        var zip = Path.Combine(folder, "ffmpeg.zip.part");
        string[] programs = ["ffprobe.exe", "ffmpeg.exe"];
        try
        {
            await DownloadAsync(FfmpegUrl, zip, "Bajando el componente para 1080p", progress, cancellation, Failed);
            progress.Report((-1, "Preparando el componente para 1080p…"));

            // Two programs of 100 MB each: off the window's thread.
            await Task.Run(() =>
            {
                using (var stream = File.OpenRead(zip))
                {
                    var hash = Convert.ToHexString(SHA256.HashData(stream));
                    if (!hash.Equals(FfmpegSha256, StringComparison.OrdinalIgnoreCase))
                        throw new ToolDownloadException("El componente para 1080p bajado no es el esperado.");
                }

                using var archive = ZipFile.OpenRead(zip);
                foreach (var program in programs)
                {
                    cancellation.ThrowIfCancellationRequested();
                    var entry = archive.Entries.FirstOrDefault(e => e.Name == program)
                        ?? throw new ToolDownloadException("El componente para 1080p bajado no es el esperado.");
                    entry.ExtractToFile(Path.Combine(folder, program + ".part"), overwrite: true);
                }

                foreach (var program in programs)
                {
                    var path = Path.Combine(folder, program);
                    File.Move(path + ".part", path, overwrite: true);
                }
            }, cancellation);
            Log.Information("ffmpeg instalado en {Path}", folder);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            // A full disk, or an antivirus holding the file.
            throw new ToolDownloadException(Failed, ex);
        }
        finally
        {
            foreach (var leftover in programs.Select(p => Path.Combine(folder, p + ".part")).Append(zip))
            {
                try { File.Delete(leftover); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* ya se limpiará */ }
            }
        }
    }

    private static async Task DownloadAsync(
        string url,
        string destination,
        string label,
        IProgress<(double Percent, string Message)> progress,
        CancellationToken cancellation,
        string failure = "No pude bajar el programa que descarga los videos.")
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("EcclesiaCast");

            using var response = await client.GetAsync(
                url, HttpCompletionOption.ResponseHeadersRead, cancellation);
            response.EnsureSuccessStatusCode();

            var total = response.Content.Headers.ContentLength;
            await using var source = await response.Content.ReadAsStreamAsync(cancellation);
            await using (var target = File.Create(destination))
            {
                var buffer = new byte[81920];
                long read = 0;
                var lastReported = -1;
                int count;
                while ((count = await source.ReadAsync(buffer, cancellation)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, count), cancellation);
                    read += count;

                    if (total is > 0)
                    {
                        var percent = (int)(read * 100 / total.Value);
                        if (percent != lastReported)
                        {
                            lastReported = percent;
                            progress.Report((percent, $"{label}… {percent}%"));
                        }
                    }
                    else if (lastReported < 0)
                    {
                        lastReported = 0;
                        progress.Report((-1, $"{label}…"));
                    }
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException
                                   && !cancellation.IsCancellationRequested)
        {
            Log.Warning(ex, "No se pudo bajar {Url}", url);
            try { File.Delete(destination); } catch (IOException) { /* ya se limpiará */ }
            throw new ToolDownloadException(
                failure + " Revisá que la computadora tenga internet y probá de nuevo.", ex);
        }
    }
}
