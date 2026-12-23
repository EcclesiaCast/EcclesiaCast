using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Services;

public sealed class AvaloniaYouTubeBrowser(IWebBrowserFactory factory) : IYouTubeBrowser
{
    public IReadOnlyList<string> Browse()
    {
        var window = new YouTubeBrowserWindow(factory);
        Modal.Run(window);
        return window.AddedVideoIds;
    }
}
