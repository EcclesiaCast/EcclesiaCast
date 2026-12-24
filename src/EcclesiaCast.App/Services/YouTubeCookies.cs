using System.Windows.Interop;
using EcclesiaCast.Core.Media;
using Microsoft.Web.WebView2.Core;
using Serilog;

namespace EcclesiaCast.App.Services;

/// <summary>
/// Asks the browser inside the program for the church's YouTube session, for
/// yt-dlp; what is written is in <see cref="YouTubeSessionFile"/>.
/// </summary>
public static class YouTubeCookies
{
    private const int WsPopup = unchecked((int)0x80000000);

    /// <summary>
    /// Writes the YouTube and Google cookies to a temporary file and returns
    /// its path, or null when there is no session to hand over.
    /// </summary>
    public static async Task<string?> ExportAsync(CoreWebView2Environment? environment = null)
    {
        HwndSource? host = null;
        CoreWebView2Controller? controller = null;
        try
        {
            environment ??= await WebViewProfile.GetEnvironmentAsync();

            // The cookie manager belongs to a browser instance, so one is created
            // for the occasion. Its window has no WS_VISIBLE style: it is never shown.
            host = new HwndSource(new HwndSourceParameters("EcclesiaCastCookies")
            {
                Width = 1,
                Height = 1,
                PositionX = -32000,
                PositionY = -32000,
                WindowStyle = WsPopup,
            });
            controller = await environment.CreateCoreWebView2ControllerAsync(host.Handle);
            controller.IsVisible = false;

            var all = await controller.CoreWebView2.CookieManager.GetCookiesAsync(null);
            // The cookies of other pages are not even read.
            return await YouTubeSessionFile.WriteAsync(all
                .Where(c => YouTubeSessionFile.IsGoogleDomain(c.Domain))
                .Select(c => new BrowserCookie(
                    c.Domain, c.Path, c.Name, c.Value,
                    c.IsSession ? null : new DateTimeOffset(c.Expires.ToUniversalTime()),
                    c.IsSecure, c.IsHttpOnly)));
        }
        catch (Exception ex)
        {
            // Not being able to read the session must not stop the download.
            Log.Warning(ex, "No se pudo pedir la sesión de YouTube al navegador");
            return null;
        }
        finally
        {
            try { controller?.Close(); } catch (Exception) { /* ya cerrado */ }
            host?.Dispose();
        }
    }
}
