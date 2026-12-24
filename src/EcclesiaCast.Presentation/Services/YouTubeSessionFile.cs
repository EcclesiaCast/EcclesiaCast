using EcclesiaCast.Core.Media;
using Serilog;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// Hands the church's YouTube session to yt-dlp. Chromium keeps its cookie
/// file locked while it runs (and encrypts it), so reading it from disk fails;
/// instead the browser inside the program is asked for its cookies and they
/// are written to a temporary text file that is deleted when the download ends.
/// Their values are the account itself: they go to that file and nowhere else,
/// and the log only gets how many there were.
/// </summary>
public static class YouTubeSessionFile
{
    /// <summary>
    /// Writes the YouTube and Google cookies of <paramref name="all"/> to a
    /// temporary file and returns its path, or null when there is no session
    /// to hand over.
    /// </summary>
    /// <param name="folder">Where to write it; the temporary folder of the system.</param>
    public static async Task<string?> WriteAsync(IEnumerable<BrowserCookie> all, string? folder = null)
    {
        var cookies = all.Where(c => IsGoogleDomain(c.Domain)).ToList();

        // Without a login cookie there is no session; going anonymous is
        // better than sending a file of tracking cookies.
        if (!cookies.Any(c => c.Name is "SID" or "__Secure-1PSID" or "__Secure-3PSID"))
        {
            Log.Information("No hay sesión de YouTube en el navegador del programa; se descarga sin ella.");
            return null;
        }

        var path = Path.Combine(folder ?? Path.GetTempPath(), $"ecclesiacast-{Guid.NewGuid():N}.txt");
        try
        {
            await File.WriteAllTextAsync(path, NetscapeCookies.Format(cookies, DateTimeOffset.UtcNow));
        }
        catch
        {
            // Half a session is not left behind either.
            File.Delete(path);
            throw;
        }

        Log.Debug("Sesión de YouTube exportada: {Count} cookies", cookies.Count);
        return path;
    }

    /// <summary>Of YouTube or Google: the others are of no use to yt-dlp.</summary>
    public static bool IsGoogleDomain(string domain)
    {
        var host = domain.TrimStart('.');
        return host.EndsWith("youtube.com", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith("google.com", StringComparison.OrdinalIgnoreCase);
    }
}
