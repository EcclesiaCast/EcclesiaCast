using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Songs.Web;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

public sealed class AvaloniaWebSongSearchDialog(
    SongSaver songSaver, ISongRepository songs, IShell shell, IWebBrowserFactory? web = null)
    : IWebSongSearchDialog
{
    public IReadOnlyList<Song> Show()
    {
        var window = Create(songSaver, songs, shell, web);
        Modal.Run(window);
        return window.Imported;
    }

    /// <summary>
    /// The window, not shown. Without a browser in this system no search by a
    /// line of the lyrics is promised.
    /// </summary>
    internal static WebSongSearchWindow Create(
        SongSaver songSaver, ISongRepository songs, IShell shell, IWebBrowserFactory? web) =>
        new(new WebSongSearchViewModel(songSaver, songs, new WebSongClient()) { PhraseSearchPromised = web is not null }, shell, web);
}
