using System.Runtime.InteropServices;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The file names and download addresses of the helper programs (yt-dlp,
/// the JavaScript runtime it needs for YouTube, ffmpeg), which change from
/// one system to another. <see cref="ToolInstaller"/> and <see cref="YtDlp"/>
/// take them only from here. They are downloaded to the tools folder of the
/// program's data (<see cref="IPlatformPaths.ToolsFolder"/>), never inside the
/// program: on a Mac the .app is signed and must not change.
/// </summary>
public sealed record HelperTools(
    string YtDlpFile,
    string YtDlpUrl,
    string DenoFile,
    string DenoUrl,
    string FfmpegFile,
    string FfprobeFile)
{
    /// <summary>
    /// Folders looked at after the PATH. A program opened from the Finder gets
    /// a short PATH without Homebrew's folders, where ffmpeg usually is on a
    /// Mac. None on Windows.
    /// </summary>
    public IReadOnlyList<string> ExtraFolders { get; init; } = [];

    /// <summary>
    /// A downloaded helper must be marked as a program before it runs (chmod
    /// +x), and on a Mac lose the quarantine mark. Not on Windows.
    /// </summary>
    public bool NeedsExecutePermission { get; init; }

    /// <summary>
    /// A zip with ffmpeg and ffprobe that the program can fetch by itself
    /// («Activar 1080p»), or null where there is none and only one the computer
    /// already has is used. A fixed version, unlike the other two: ffmpeg does
    /// not go stale, and that way the file can be checked against its SHA-256.
    /// Change both together.
    /// </summary>
    public string? FfmpegUrl { get; init; }

    /// <summary>The SHA-256 of the file at <see cref="FfmpegUrl"/>.</summary>
    public string? FfmpegSha256 { get; init; }

    /// <summary>
    /// The ones of this system: Windows and the Mac (batch 24b). On any other
    /// system there are none and nothing is downloaded or run.
    /// </summary>
    public static HelperTools? Current { get; } =
        OperatingSystem.IsWindows() ? Windows
        : OperatingSystem.IsMacOS() ? Mac(RuntimeInformation.OSArchitecture)
        : null;

    /// <summary>The helpers of <paramref name="system"/>; a Mac with an Apple chip unless told otherwise.</summary>
    public static HelperTools For(PlatformSystem system, Architecture architecture = Architecture.Arm64) =>
        system == PlatformSystem.Windows ? Windows : Mac(architecture);

    public static HelperTools Windows => new(
        YtDlpFile: "yt-dlp.exe",
        // The official yt-dlp release; "latest/download" always serves the newest.
        YtDlpUrl: "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe",
        // A single executable inside a zip, under this same name.
        DenoFile: "deno.exe",
        DenoUrl: "https://github.com/denoland/deno/releases/latest/download/deno-x86_64-pc-windows-msvc.zip",
        FfmpegFile: "ffmpeg.exe",
        FfprobeFile: "ffprobe.exe")
    {
        // The GitHub releases of the Windows build that ffmpeg.org links to.
        FfmpegUrl = "https://github.com/GyanD/codexffmpeg/releases/download/8.1.1/ffmpeg-8.1.1-essentials_build.zip",
        FfmpegSha256 = "6f58ce889f59c311410f7d2b18895b33c03456463486f3b1ebc93d97a0f54541",
    };

    /// <summary>
    /// The Mac's, checked on the projects' own pages on 13/12/2026: yt-dlp's
    /// README calls <c>yt-dlp_macos</c> the «Universal MacOS (10.15+)
    /// standalone executable» (Apple chip and Intel in one file, and it updates
    /// itself with <c>-U</c>; the <c>.zip</c> one does not); deno has one zip
    /// per chip, <c>deno-aarch64-apple-darwin.zip</c> for an Apple chip and
    /// <c>deno-x86_64-apple-darwin.zip</c> for Intel. ffmpeg is not downloaded:
    /// it is used when the Mac has it (Homebrew).
    /// </summary>
    public static HelperTools Mac(Architecture architecture) => new(
        YtDlpFile: "yt-dlp_macos",
        YtDlpUrl: "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp_macos",
        DenoFile: "deno",
        DenoUrl: architecture == Architecture.X64
            ? "https://github.com/denoland/deno/releases/latest/download/deno-x86_64-apple-darwin.zip"
            : "https://github.com/denoland/deno/releases/latest/download/deno-aarch64-apple-darwin.zip",
        FfmpegFile: "ffmpeg",
        FfprobeFile: "ffprobe")
    {
        // Homebrew: /opt/homebrew on an Apple chip, /usr/local on Intel.
        ExtraFolders = ["/opt/homebrew/bin", "/usr/local/bin"],
        NeedsExecutePermission = true,
    };
}
