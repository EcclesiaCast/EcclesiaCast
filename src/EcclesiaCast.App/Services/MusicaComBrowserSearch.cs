using EcclesiaCast.Core.Songs.Web;
using Microsoft.Web.WebView2.Core;

namespace EcclesiaCast.App.Services;

/// <summary>
/// The invisible WebView2 of the search of lyrics by a line
/// (<see cref="MusicaComPhraseSearch"/>).
/// </summary>
public sealed class MusicaComBrowserSearch(IntPtr ownerWindow) : IDisposable
{
    private CoreWebView2Controller? _controller;

    public async Task<IReadOnlyList<WebSongHit>> SearchAsync(string query, CancellationToken cancel)
    {
        var web = await EnsureBrowserAsync();
        return await MusicaComPhraseSearch.SearchAsync(query, web.Navigate, web.ExecuteScriptAsync, cancel);
    }

    private async Task<CoreWebView2> EnsureBrowserAsync()
    {
        if (_controller is not null)
            return _controller.CoreWebView2;

        var environment = await WebViewProfile.GetEnvironmentAsync();
        _controller = await environment.CreateCoreWebView2ControllerAsync(ownerWindow);
        _controller.IsVisible = false;

        var web = _controller.CoreWebView2;
        web.IsMuted = true;
        web.Settings.AreDevToolsEnabled = false;
        web.Settings.AreDefaultScriptDialogsEnabled = false;
        web.NewWindowRequested += (_, e) => e.Handled = true;

        // Only the result links matter: skip the pictures, videos and fonts
        // of the page and its ads, which are most of what it would download.
        web.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Image);
        web.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Media);
        web.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Font);
        web.WebResourceRequested += (_, e) =>
            e.Response = environment.CreateWebResourceResponse(null, 204, "No Content", "");

        return web;
    }

    public void Dispose()
    {
        _controller?.Close();
        _controller = null;
    }
}
