using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.Services;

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
/// them at a local server instead of GitHub. The names and addresses of each
/// system come from <see cref="HelperTools"/>.
/// </summary>
public sealed class ToolInstaller(string folder, HelperTools? tools)
{
    /// <summary>The helpers of this system (Windows and the Mac; none on another).</summary>
    public ToolInstaller(string folder)
        : this(folder, HelperTools.Current)
    {
    }

    /// <summary>False where this system has no helpers: nothing is downloaded and no path is given.</summary>
    public bool HasTools => tools is not null;

    /// <summary>The official yt-dlp release; "latest/download" always serves the newest.</summary>
    public string YtDlpUrl { get; init; } = tools?.YtDlpUrl ?? string.Empty;

    /// <summary>
    /// Deno is the runtime yt-dlp uses by default to solve YouTube's
    /// JavaScript challenges. It is a single executable inside a zip.
    /// </summary>
    public string DenoUrl { get; init; } = tools?.DenoUrl ?? string.Empty;

    /// <summary>ffmpeg and ffprobe in one zip (see <see cref="HelperTools.FfmpegUrl"/>).</summary>
    public string FfmpegUrl { get; init; } = tools?.FfmpegUrl ?? string.Empty;

    public string FfmpegSha256 { get; init; } = tools?.FfmpegSha256 ?? string.Empty;

    /// <summary>False where the program has no ffmpeg to fetch (the Mac): only one already installed is used.</summary>
    public bool CanInstallFfmpeg => FfmpegUrl.Length > 0;

    public string? YtDlpPath => tools is null ? null : Path.Combine(folder, tools.YtDlpFile);

    public string? DenoPath => tools is null ? null : Path.Combine(folder, tools.DenoFile);

    /// <summary>Stops a download on a system without helpers, before anything is fetched.</summary>
    private HelperTools Tools =>
        tools ?? throw new ToolDownloadException("Esto todavía no está en esta versión del programa.");

    public async Task DownloadYtDlpAsync(
        IProgress<(double Percent, string Message)> progress, CancellationToken cancellation)
    {
        var target = Path.Combine(folder, Tools.YtDlpFile);
        Directory.CreateDirectory(folder);
        var partial = target + ".part";
        await DownloadAsync(YtDlpUrl, partial, "Bajando el descargador de videos", progress, cancellation);
        MakeRunnable(partial);
        File.Move(partial, target, overwrite: true);
        Log.Information("yt-dlp instalado en {Path}", target);
    }

    public async Task DownloadDenoAsync(
        IProgress<(double Percent, string Message)> progress, CancellationToken cancellation)
    {
        var target = Path.Combine(folder, Tools.DenoFile);
        Directory.CreateDirectory(folder);
        var zip = Path.Combine(folder, "deno.zip.part");
        try
        {
            await DownloadAsync(DenoUrl, zip, "Bajando un componente de YouTube", progress, cancellation);
            progress.Report((-1, "Preparando el componente de YouTube…"));

            using var archive = ZipFile.OpenRead(zip);
            var entry = archive.GetEntry(Tools.DenoFile)
                ?? throw new ToolDownloadException("El componente de YouTube bajado no es el esperado.");
            var partial = target + ".part";
            entry.ExtractToFile(partial, overwrite: true);
            MakeRunnable(partial);
            File.Move(partial, target, overwrite: true);
            Log.Information("deno instalado en {Path}", target);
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
    /// Downloads ffmpeg and ffprobe. ffmpeg is put in place last: it is what
    /// the program looks for, so an interrupted install never passes for a good one.
    /// </summary>
    public async Task DownloadFfmpegAsync(
        IProgress<(double Percent, string Message)> progress, CancellationToken cancellation)
    {
        string[] programs = [Tools.FfprobeFile, Tools.FfmpegFile];
        if (!CanInstallFfmpeg)
            throw new ToolDownloadException(Textos.YouTube_Ffmpeg_NoSePudo);

        var zip = Path.Combine(folder, "ffmpeg.zip.part");
        try
        {
            Directory.CreateDirectory(folder);
            await DownloadAsync(
                FfmpegUrl, zip, Textos.YouTube_Ffmpeg_Bajando, progress, cancellation, Textos.YouTube_Ffmpeg_NoSePudo);
            progress.Report((-1, Textos.YouTube_Ffmpeg_Preparando));

            // Two programs of 100 MB each: off the window's thread.
            await Task.Run(() =>
            {
                using (var stream = File.OpenRead(zip))
                {
                    var hash = Convert.ToHexString(SHA256.HashData(stream));
                    if (!hash.Equals(FfmpegSha256, StringComparison.OrdinalIgnoreCase))
                        throw new ToolDownloadException(Textos.YouTube_Ffmpeg_NoEsElEsperado);
                }

                using var archive = ZipFile.OpenRead(zip);
                foreach (var program in programs)
                {
                    cancellation.ThrowIfCancellationRequested();
                    var entry = archive.Entries.FirstOrDefault(e => e.Name == program)
                        ?? throw new ToolDownloadException(Textos.YouTube_Ffmpeg_NoEsElEsperado);
                    var partial = Path.Combine(folder, program + ".part");
                    entry.ExtractToFile(partial, overwrite: true);
                    MakeRunnable(partial);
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
            throw new ToolDownloadException(Textos.YouTube_Ffmpeg_NoSePudo, ex);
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

    /// <summary>
    /// Leaves a downloaded helper ready to run where the system asks for it
    /// (the Mac): marked as a program (rwxr-xr-x, as chmod 755) and without
    /// the quarantine mark, so Gatekeeper does not stop it the first time. A
    /// file the program downloads itself usually has no such mark; it is
    /// taken off anyway, and its absence is not an error. Nothing on Windows.
    /// </summary>
    public void MakeRunnable(string path)
    {
        if (tools is not { NeedsExecutePermission: true } || OperatingSystem.IsWindows() || !File.Exists(path))
            return;

        File.SetUnixFileMode(path,
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
            | UnixFileMode.GroupRead | UnixFileMode.GroupExecute
            | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);

        if (!OperatingSystem.IsMacOS())
            return;

        try
        {
            var info = new System.Diagnostics.ProcessStartInfo("/usr/bin/xattr")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
            };
            info.ArgumentList.Add("-d");
            info.ArgumentList.Add("com.apple.quarantine");
            info.ArgumentList.Add(path);
            using var process = System.Diagnostics.Process.Start(info);
            // xattr ends with an error when there was no mark: that is fine.
            process?.WaitForExit(5000);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            Log.Warning(ex, "No se pudo sacar la marca de cuarentena de {Path}", path);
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
