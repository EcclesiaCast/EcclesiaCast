using EcclesiaCast.Presentation.Platform;
using Microsoft.Web.WebView2.Core;
using Serilog;

namespace EcclesiaCast.Desktop.Windows.Web;

/// <summary>
/// The WebView2 of the Avalonia program on Windows. The profile and the
/// options are those of the WPF program (<c>Services/WebViewProfile</c>): the
/// same session of Google or YouTube, and WebView2 refuses to share a profile
/// between programs that open it with different options.
/// </summary>
/// <param name="dataFolder">The program's data folder: the profile is its «browser» folder.</param>
public sealed class WebView2Factory(string dataFolder) : IWebBrowserFactory
{
    /// <summary>
    /// Sound without a click first, and no pause for a browser that thinks its
    /// window is covered: a page projected live would go black (as WPF).
    /// </summary>
    public const string BrowserArguments = "--autoplay-policy=no-user-gesture-required"
        + " --disable-features=CalculateNativeWinOcclusion"
        + " --disable-backgrounding-occluded-windows";

    private Task<CoreWebView2Environment>? _environment;

    public string UserDataFolder { get; } = Path.Combine(dataFolder, "browser");

    public bool IsRuntimeAvailable()
    {
        try
        {
            return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString());
        }
        catch
        {
            return false;
        }
    }

    public Task<IWebBrowser> CreateAsync(nint window, int width, int height) =>
        MakeAsync<IWebBrowser>(async environment => await WebView2Browser.CreateAsync(environment, window, width, height));

    public Task<IWebWindow> CreateWindowAsync(nint parent, WebWindowKind kind) =>
        MakeAsync<IWebWindow>(async environment => await WebView2Window.CreateAsync(environment, parent, kind));

    private async Task<T> MakeAsync<T>(Func<CoreWebView2Environment, Task<T>> make)
    {
        try
        {
            return await make(await EnvironmentAsync());
        }
        catch (Exception ex) when (_environment is { IsCompletedSuccessfully: true })
        {
            // The one of before belongs to a browser that went away: with a new one it works.
            Log.Warning(ex, "El navegador no arrancó; se prueba otra vez desde cero");
            _environment = null;
            return await make(await EnvironmentAsync());
        }
    }

    private Task<CoreWebView2Environment> EnvironmentAsync()
    {
        Directory.CreateDirectory(UserDataFolder);
        // One that failed is not kept: the operator may install the runtime and try again.
        if (_environment is null or { IsFaulted: true } or { IsCanceled: true })
        {
            _environment = CoreWebView2Environment.CreateAsync(
                browserExecutableFolder: null,
                userDataFolder: UserDataFolder,
                options: new CoreWebView2EnvironmentOptions { AdditionalBrowserArguments = BrowserArguments });
        }

        return _environment;
    }
}
