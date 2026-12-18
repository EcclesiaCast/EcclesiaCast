using EcclesiaCast.App.ViewModels;
using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.App.Services;

public sealed class ThemeManagerDialogService(
    IThemeRepository themes, ISettingsStore settings, ISongRepository songs)
    : IThemeManagerDialog
{
    public bool Show() => Open(null);

    public bool ShowForSong(Song song) => Open(song);

    private bool Open(Song? song)
    {
        var viewModel = new ThemeManagerViewModel(themes, settings, songs, song);
        // Over whichever window asked: the sermon editor opens it too.
        var owner = System.Windows.Application.Current.Windows.OfType<System.Windows.Window>().FirstOrDefault(w => w.IsActive)
                    ?? System.Windows.Application.Current.MainWindow;

        // A song keeps the shape chosen for it; the themes ask every time.
        var canvas = song is null
            ? DesignShapes.CanvasFor(DesignShapes.Ask(owner, "los temas"))
            : DesignShapes.For(song, songs, owner);
        Action<bool>? keep = song is null ? null : onScreen => DesignShapes.Keep(song, onScreen, songs);
        var window = new ThemeManagerWindow(viewModel, canvas, keep) { Owner = owner };
        window.ShowDialog();
        return viewModel.ChangesMade;
    }
}
