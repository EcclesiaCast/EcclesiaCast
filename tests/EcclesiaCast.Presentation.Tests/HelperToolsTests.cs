using System.Runtime.InteropServices;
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
