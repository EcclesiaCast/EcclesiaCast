using System.Net.Http;
using EcclesiaCast.Core.Media;
using Serilog;

namespace EcclesiaCast.Presentation.Services;

public static partial class YtDlp
{
    private static readonly HttpClient TitleClient = CreateTitleClient();

    private static HttpClient CreateTitleClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 256 * 1024 };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("EcclesiaCast");
        return client;
    }

    /// <summary>
    /// The title of a YouTube video, for one added to play over the internet
    /// (tanda K). First YouTube's oEmbed (a small answer, no tools); if that
    /// fails and yt-dlp is already on this computer, yt-dlp. Never downloads
    /// tools or the video. Null without internet or when YouTube says nothing.
    /// </summary>
    public static async Task<string?> TitleAsync(string videoId, CancellationToken cancellation)
    {
        try
        {
            using var response = await TitleClient.GetAsync(YouTubeTitles.OEmbedUrl(videoId), cancellation);
            if (response.IsSuccessStatusCode
                && YouTubeTitles.ParseOEmbed(await response.Content.ReadAsStringAsync(cancellation)) is { } title)
                return title;
            Log.Debug("El oEmbed de YouTube no dio el título de {Id} ({Status})", videoId, (int)response.StatusCode);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellation.IsCancellationRequested)
        {
            // No internet, or YouTube slow: maybe yt-dlp gets through, else next time.
            Log.Debug(ex, "No se pudo pedir el título de {Id} a YouTube", videoId);
        }

        if (FindExecutable() is null)
            return null;

        try
        {
            var arguments = new List<string>
            {
                "--no-playlist", "--no-warnings", "--ignore-config", "--ignore-no-formats-error",
                "--skip-download", "--print", "%(title)s",
            };
            if (FindRuntime() is { } runtime)
            {
                arguments.Add("--js-runtimes");
                arguments.Add($"deno:{runtime}");
            }

            arguments.Add(YouTubeUrl.WatchUrl(videoId));
            var lines = await CaptureAsync(arguments, TimeSpan.FromSeconds(45), cancellation);
            return lines.Select(YouTubeTitles.Clean).FirstOrDefault(line => line is not null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Log.Debug(ex, "yt-dlp no dio el título de {Id}", videoId);
            return null;
        }
    }
}
