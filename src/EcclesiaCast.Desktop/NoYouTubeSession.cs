using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop;

/// <summary>
/// No session to give yt-dlp: where the system brings no browser
/// (<see cref="SystemParts.Web"/>, a Mac) nobody signed in to YouTube.
/// </summary>
public sealed class NoYouTubeSession : IYouTubeSession
{
    public Task<string?> ExportCookiesAsync() => Task.FromResult<string?>(null);
}
