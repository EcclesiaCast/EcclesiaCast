using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// yt-dlp and its helper on each system: Windows' .exe files as always, and
/// since batch 24b the Mac's own (yt-dlp_macos and deno for its chip), marked
/// as programs when they arrive. On a system with none nothing is downloaded.
/// </summary>
public sealed class HelperToolsTests
{
    [Fact]
    public void Windows_keeps_its_exe_files_and_nothing_else()
    {
        var windows = HelperTools.For(PlatformSystem.Windows);
        Assert.Equal("yt-dlp.exe", windows.YtDlpFile);
        Assert.Equal("https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe", windows.YtDlpUrl);
        Assert.Equal("deno.exe", windows.DenoFile);
        Assert.Equal("https://github.com/denoland/deno/releases/latest/download/deno-x86_64-pc-windows-msvc.zip", windows.DenoUrl);
        Assert.Equal("ffmpeg.exe", windows.FfmpegFile);
        Assert.Equal("ffprobe.exe", windows.FfprobeFile);
        Assert.Equal("https://github.com/GyanD/codexffmpeg/releases/download/8.1.1/ffmpeg-8.1.1-essentials_build.zip", windows.FfmpegUrl);
        Assert.Equal("6f58ce889f59c311410f7d2b18895b33c03456463486f3b1ebc93d97a0f54541", windows.FfmpegSha256);
        Assert.Empty(windows.ExtraFolders);
        Assert.False(windows.NeedsExecutePermission);
    }

    [Fact]
    public void The_Mac_has_its_own_files_and_the_deno_of_its_chip()
    {
        var apple = HelperTools.For(PlatformSystem.Mac);
        Assert.Equal("yt-dlp_macos", apple.YtDlpFile);
        Assert.Equal("https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp_macos", apple.YtDlpUrl);
        Assert.Equal("deno", apple.DenoFile);
        Assert.Equal("https://github.com/denoland/deno/releases/latest/download/deno-aarch64-apple-darwin.zip", apple.DenoUrl);
        Assert.Equal("ffmpeg", apple.FfmpegFile);
        Assert.Null(apple.FfmpegUrl); // only one the Mac already has: no «Activar 1080p»
        Assert.False(new ToolInstaller("x", apple).CanInstallFfmpeg);
        Assert.Contains("/opt/homebrew/bin", apple.ExtraFolders);
        Assert.True(apple.NeedsExecutePermission);

        var intel = HelperTools.For(PlatformSystem.Mac, Architecture.X64);
        Assert.Equal("https://github.com/denoland/deno/releases/latest/download/deno-x86_64-apple-darwin.zip", intel.DenoUrl);
        Assert.Equal(apple.YtDlpUrl, intel.YtDlpUrl); // one file for both chips
    }

    [Fact]
    public void The_helpers_of_this_system_are_the_ones_of_its_kind()
    {
        if (OperatingSystem.IsWindows())
            Assert.Equal(HelperTools.Windows, HelperTools.Current);
        else if (OperatingSystem.IsMacOS())
            Assert.Equal("yt-dlp_macos", HelperTools.Current?.YtDlpFile);
        else
            Assert.Null(HelperTools.Current);
    }

    [Fact]
    public async Task Without_helpers_nothing_is_downloaded_and_no_path_is_given()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ecclesiacast-tools-" + Guid.NewGuid().ToString("N"));
        var installer = new ToolInstaller(folder, tools: null);

        Assert.False(installer.HasTools);
        Assert.Null(installer.YtDlpPath);
        Assert.Null(installer.DenoPath);
        Assert.Equal(string.Empty, installer.YtDlpUrl);

        var progress = new Progress<(double, string)>();
        await Assert.ThrowsAsync<ToolDownloadException>(() => installer.DownloadYtDlpAsync(progress, CancellationToken.None));
        await Assert.ThrowsAsync<ToolDownloadException>(() => installer.DownloadDenoAsync(progress, CancellationToken.None));
        // It stopped before anything: not even the folder was made.
        Assert.False(Directory.Exists(folder));
    }

    [Fact]
    public void The_paths_are_inside_the_folder_with_the_names_of_each_system()
    {
        var folder = Path.Combine(Path.GetTempPath(), "herramientas");

        var windows = new ToolInstaller(folder, HelperTools.Windows);
        Assert.True(windows.HasTools);
        Assert.Equal(Path.Combine(folder, "yt-dlp.exe"), windows.YtDlpPath);
        Assert.Equal(Path.Combine(folder, "deno.exe"), windows.DenoPath);

        var mac = new ToolInstaller(folder, HelperTools.For(PlatformSystem.Mac));
        Assert.Equal(Path.Combine(folder, "yt-dlp_macos"), mac.YtDlpPath);
        Assert.Equal(Path.Combine(folder, "deno"), mac.DenoPath);
    }

    /// <summary>Serves <paramref name="file"/> once from this computer and tries to install it as ffmpeg.</summary>
    private static async Task<(ToolDownloadException? Error, string[] Files)> Install(
        byte[] file, string? sha256 = null, bool withOld = false)
    {
        var folder = Path.Combine(Path.GetTempPath(), "ecclesiacast-tools-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        using var server = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        server.Start();
        var serving = Task.Run(async () =>
        {
            using var client = await server.AcceptTcpClientAsync();
            var stream = client.GetStream();
            _ = await stream.ReadAsync(new byte[4096]);
            await stream.WriteAsync(System.Text.Encoding.ASCII.GetBytes(
                $"HTTP/1.1 200 OK\r\nContent-Length: {file.Length}\r\nConnection: close\r\n\r\n"));
            await stream.WriteAsync(file);
        });
        try
        {
            if (withOld)
                await File.WriteAllTextAsync(Path.Combine(folder, "ffmpeg.exe"), "viejo");
            var installer = new ToolInstaller(folder, HelperTools.Windows)
            {
                FfmpegUrl = $"http://127.0.0.1:{((IPEndPoint)server.LocalEndpoint).Port}/ffmpeg.zip",
                FfmpegSha256 = sha256 ?? Convert.ToHexString(SHA256.HashData(file)),
            };
            ToolDownloadException? error = null;
            try { await installer.DownloadFfmpegAsync(new Progress<(double, string)>(), CancellationToken.None); }
            catch (ToolDownloadException ex) { error = ex; }
            await serving;
            return (error, [.. Directory.GetFiles(folder)
                .Select(f => Path.GetFileName(f) + "=" + File.ReadAllText(f)).Order()]);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static byte[] Zip(params string[] entries)
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var entry in entries)
            {
                using var writer = new StreamWriter(zip.CreateEntry(entry).Open());
                writer.Write("nuevo");
            }
        }
        return memory.ToArray();
    }

    [Fact]
    public async Task Ffmpeg_comes_out_of_its_zip_with_only_its_two_programs()
    {
        var (error, files) = await Install(
            Zip("ffmpeg-8/README.txt", "ffmpeg-8/bin/ffmpeg.exe", "ffmpeg-8/bin/ffplay.exe", "ffmpeg-8/bin/ffprobe.exe"),
            withOld: true);

        Assert.Null(error);
        Assert.Equal(["ffmpeg.exe=nuevo", "ffprobe.exe=nuevo"], files);
    }

    /// <summary>Another file than the one checked never gets to be a program, and leaves nothing behind.</summary>
    [Fact]
    public async Task A_file_that_is_not_the_ffmpeg_expected_installs_nothing()
    {
        var good = Zip("bin/ffmpeg.exe", "bin/ffprobe.exe");
        var (error, files) = await Install(good, sha256: new string('0', 64));
        Assert.Equal("El componente para 1080p bajado no es el esperado.", error?.Message);
        Assert.Empty(files);

        (error, files) = await Install(Zip("bin/ffmpeg.exe"));
        Assert.Equal("El componente para 1080p bajado no es el esperado.", error?.Message);
        Assert.Empty(files);

        (error, files) = await Install([1, 2, 3]);
        Assert.Equal("No se pudo bajar el componente para 1080p.", error?.Message);
        Assert.Empty(files);
    }

    [Fact]
    public async Task On_the_Mac_no_ffmpeg_is_downloaded()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ecclesiacast-tools-" + Guid.NewGuid().ToString("N"));
        await Assert.ThrowsAsync<ToolDownloadException>(() =>
            new ToolInstaller(folder, HelperTools.For(PlatformSystem.Mac))
                .DownloadFfmpegAsync(new Progress<(double, string)>(), CancellationToken.None));
        Assert.False(Directory.Exists(folder));
    }

    [Fact]
    public void A_helper_arrives_marked_as_a_program_only_where_the_system_asks()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ecclesiacast-tools-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var file = Path.Combine(folder, "yt-dlp_macos");
            File.WriteAllText(file, "#!/bin/sh\n");

            // Windows' helpers never touch the file (and on Windows nothing is marked).
            new ToolInstaller(folder, HelperTools.Windows).MakeRunnable(file);
            new ToolInstaller(folder, HelperTools.For(PlatformSystem.Mac)).MakeRunnable(file);
            if (!OperatingSystem.IsWindows())
                Assert.True(File.GetUnixFileMode(file).HasFlag(UnixFileMode.UserExecute));

            // A file that is not there is not an error.
            new ToolInstaller(folder, HelperTools.For(PlatformSystem.Mac)).MakeRunnable(Path.Combine(folder, "no-está"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
