using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// yt-dlp and its helper exist only in Windows for now: on the Mac nothing is
/// downloaded and no Windows .exe is ever run (batch 21b; the Mac's come in 24).
/// </summary>
public sealed class HelperToolsTests
{
    [Fact]
    public void Only_Windows_has_helpers_and_they_are_its_exe_files()
    {
        Assert.Null(HelperTools.For(PlatformSystem.Mac));
        var windows = HelperTools.For(PlatformSystem.Windows)!;
        Assert.Equal("yt-dlp.exe", windows.YtDlpFile);
        Assert.Equal("deno.exe", windows.DenoFile);
    }

    [Fact]
    public void The_helpers_of_this_system_are_the_ones_of_its_kind()
    {
        Assert.Equal(OperatingSystem.IsWindows(), HelperTools.Current is not null);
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
    public void With_Windows_helpers_the_paths_are_inside_the_folder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "herramientas");
        var installer = new ToolInstaller(folder, HelperTools.Windows);

        Assert.True(installer.HasTools);
        Assert.Equal(Path.Combine(folder, "yt-dlp.exe"), installer.YtDlpPath);
        Assert.Equal(Path.Combine(folder, "deno.exe"), installer.DenoPath);
    }
}
