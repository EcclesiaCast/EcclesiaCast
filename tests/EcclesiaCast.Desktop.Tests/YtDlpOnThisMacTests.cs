using System.Diagnostics;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// yt-dlp and deno for the Mac, for real (batch 24b): downloaded by the
/// program's own <see cref="ToolInstaller"/> from GitHub to a temporary folder,
/// marked as programs, and run with <c>--version</c>. Nothing else: no video is
/// downloaded. It goes to the internet, so it runs only where asked
/// (<c>ECCLESIACAST_PROBAR_YTDLP=1</c>, the desktop-mac.yml run on GitHub's Mac).
/// </summary>
public sealed class YtDlpOnThisMacTests
{
    private const string AskedFor = "ECCLESIACAST_PROBAR_YTDLP";

    [Fact]
    [System.Runtime.Versioning.SupportedOSPlatform("macos")]
    public async Task The_Mac_downloads_yt_dlp_and_deno_and_both_run()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable(AskedFor) == "1",
            $"Baja de internet: sólo con {AskedFor}=1 (la Mac de GitHub).");
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "Es la prueba de la Mac.");

        var tools = HelperTools.Current!;
        var folder = Path.Combine(Path.GetTempPath(), "ecclesiacast-tools-" + Guid.NewGuid().ToString("N"));
        var installer = new ToolInstaller(folder, tools);
        var progress = new Progress<(double, string)>();
        try
        {
            await installer.DownloadYtDlpAsync(progress, TestContext.Current.CancellationToken);
            await installer.DownloadDenoAsync(progress, TestContext.Current.CancellationToken);

            foreach (var file in new[] { installer.YtDlpPath!, installer.DenoPath! })
            {
                Assert.True(File.Exists(file), file);
                Assert.True(File.GetUnixFileMode(file).HasFlag(UnixFileMode.UserExecute), file + " no quedó como programa.");
                Assert.DoesNotContain("com.apple.quarantine", await RunAsync("/usr/bin/xattr", file));

                var version = await RunAsync(file, "--version");
                Console.WriteLine($"{Path.GetFileName(file)} --version: {version}");
                Assert.Matches(@"\d", version);
            }
        }
        finally
        {
            try { Directory.Delete(folder, recursive: true); } catch (IOException) { /* es un temporal */ }
        }
    }

    /// <summary>Runs a program and gives back what it printed; it must end well within two minutes.</summary>
    private static async Task<string> RunAsync(string program, string argument)
    {
        var info = new ProcessStartInfo(program)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        info.ArgumentList.Add(argument);
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await process.WaitForExitAsync(timeout.Token);
        Assert.True(process.ExitCode == 0, $"{program} {argument} terminó con {process.ExitCode}: {await errors}");
        return (await output).Trim();
    }
}
