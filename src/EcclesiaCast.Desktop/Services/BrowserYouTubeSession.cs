using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using Serilog;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The session of the program's own browser (App/Services/YouTubeCookies.cs in
/// WPF): a browser without a window is made to ask it for its cookies, and goes.
/// </summary>
public sealed class BrowserYouTubeSession(IWebBrowserFactory factory) : IYouTubeSession
{
    public async Task<string?> ExportCookiesAsync()
    {
        IWebWindow? browser = null;
        try
        {
            browser = await factory.CreateWindowAsync(0, WebWindowKind.Reader);
            return await YouTubeSessionFile.WriteAsync(await browser.CookiesAsync());
        }
        catch (Exception ex)
        {
            // Not being able to read the session must not stop the download.
            Log.Warning(ex, "No se pudo pedir la sesión de YouTube al navegador");
            return null;
        }
        finally
        {
            browser?.Dispose();
        }
    }
}
