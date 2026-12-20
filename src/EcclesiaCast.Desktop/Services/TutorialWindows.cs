using Avalonia.Controls;
using Avalonia.Threading;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Songs.Web;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The real windows of the program a tutorial step opens beside its card
/// (<see cref="TourActions"/>): the same ones the menus open, so what the card
/// talks about is what the person will see.
/// </summary>
public sealed class TutorialWindows(
    IThemeRepository themes,
    SongSaver songSaver,
    ISongRepository songs,
    IPlatformPaths paths,
    IPlatformInfo platform,
    IClipboardText clipboard,
    IDialogs dialogs,
    IShell shell,
    IBroadcastDialog broadcast,
    ISettingsStore settings)
{
    /// <summary>
    /// The window, built but not shown. Null if it cannot be opened (the phone
    /// and OBS windows need the local server).
    /// </summary>
    public Window? Create(MainViewModel main, string id)
    {
        switch (id)
        {
            case TourActions.SongEditor:
                return new SongEditorWindow(null, themes.GetAll());
            case TourActions.SongSearch:
                return new WebSongSearchWindow(
                    // As Services/AvaloniaWebSongSearchDialog: without a browser,
                    // no search by a line of the lyrics is promised.
                    new WebSongSearchViewModel(songSaver, songs, new WebSongClient()) { PhraseSearchPromised = false },
                    shell);
            case TourActions.SongImport:
                return SongImport();
            case TourActions.SongImportHolyrics:
                var import = SongImport();
                import.Opened += (_, _) => Dispatcher.UIThread.Post(import.ChooseHolyrics);
                return import;
            case TourActions.SongImportPowerPoint:
                var presentations = SongImport();
                presentations.Opened += (_, _) => Dispatcher.UIThread.Post(presentations.ChoosePowerPoint);
                return presentations;
            case TourActions.Broadcast when main.RemoteForTutorial() is { } server:
                return new BroadcastWindow(
                    new BroadcastPagesViewModel(server, main.KeepObsPin, clipboard, platform.System) { Settings = settings },
                    () => broadcast.ShowStyles(server));
            case TourActions.Remote when main.RemoteForTutorial() is { } server:
                return new RemoteControlWindow(new RemoteControlViewModel(server, main.KeepRemotePin, platform));
            default:
                return null;
        }
    }

    private SongImportWindow SongImport() =>
        new(new SongImportViewModel(songSaver, paths, platform.System), dialogs, shell);
}
