using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The file names and download addresses of the helper programs (yt-dlp,
/// the JavaScript runtime it needs for YouTube, ffmpeg), which change from
/// one system to another. <see cref="ToolInstaller"/> and <see cref="YtDlp"/>
/// take them only from here.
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
    /// The ones of this system, or null where there are none yet: only Windows
    /// has them. Outside Windows nothing is downloaded or run (a Windows
    /// <c>.exe</c> would never work there); the Mac's come in batch 24b.
    /// </summary>
    public static HelperTools? Current { get; } =
        For(OperatingSystem.IsWindows() ? PlatformSystem.Windows : PlatformSystem.Mac);

    /// <summary>The helpers of <paramref name="system"/>; null for the Mac, for now.</summary>
    public static HelperTools? For(PlatformSystem system) => system == PlatformSystem.Windows ? Windows : null;

    public static HelperTools Windows => new(
        YtDlpFile: "yt-dlp.exe",
        // The official yt-dlp release; "latest/download" always serves the newest.
        YtDlpUrl: "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe",
        // A single executable inside a zip, under this same name.
        DenoFile: "deno.exe",
        DenoUrl: "https://github.com/denoland/deno/releases/latest/download/deno-x86_64-pc-windows-msvc.zip",
        FfmpegFile: "ffmpeg.exe",
        FfprobeFile: "ffprobe.exe");
}
