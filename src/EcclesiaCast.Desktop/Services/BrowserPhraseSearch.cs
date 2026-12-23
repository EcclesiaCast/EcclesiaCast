using EcclesiaCast.Core.Songs.Web;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The search of lyrics by a line, with a browser without a window that lives
/// as long as the search window (App/Services/MusicaComBrowserSearch.cs in WPF).
/// </summary>
public sealed class BrowserPhraseSearch(IWebBrowserFactory factory) : IDisposable
{
    private Task<IWebWindow>? _browser;
    private bool _disposed;

    public async Task<IReadOnlyList<WebSongHit>> SearchAsync(string query, CancellationToken cancel)
    {
        var made = _browser ??= MakeAsync();
        IWebWindow browser;
        try
        {
            browser = await made;
        }
        catch
        {
            // The next search tries again.
            if (ReferenceEquals(_browser, made))
                _browser = null;
            throw;
        }

        cancel.ThrowIfCancellationRequested();
        return await MusicaComPhraseSearch.SearchAsync(query, browser.Navigate, script => ReferenceEquals(_browser, made)
            ? browser.RunScriptAsync(script)
            : throw new InvalidOperationException("El navegador de la búsqueda se cerró"), cancel);
    }

    private async Task<IWebWindow> MakeAsync()
    {
        var browser = await factory.CreateWindowAsync(0, WebWindowKind.Reader);
        if (_disposed)
        {
            browser.Dispose();
            throw new OperationCanceledException();
        }

        // One that falls is not asked again: the next search makes another.
        browser.Failed += (_, failure) =>
        {
            if (failure == WebFailure.PageHung)
                return;
            _browser = null;
            browser.Dispose();
        };
        return browser;
    }

    public void Dispose()
    {
        _disposed = true;
        if (_browser is { IsCompletedSuccessfully: true } made)
            made.Result.Dispose();
        _browser = null;
    }
}
