using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.App.Services;

public sealed class ThemeManagerDialogService(
    IThemeRepository themes, ISettingsStore settings, ISongRepository songs,
    IUiDispatcher dispatcher, IDialogs dialogs, ITextPrompt prompt, IColorPicker colorPicker)
    : IThemeManagerDialog
{
    public bool Show() => Open(null);

    public bool ShowForSong(Song song) => Open(song);

    private bool Open(Song? song)
    {
        var viewModel = new ThemeManagerViewModel(themes, settings, songs, dispatcher, dialogs, prompt, colorPicker, song);
        var window = new ThemeManagerWindow(viewModel)
        {
            // Over whichever window asked: the sermon editor opens it too.
            Owner = System.Windows.Application.Current.Windows.OfType<System.Windows.Window>().FirstOrDefault(w => w.IsActive)
                    ?? System.Windows.Application.Current.MainWindow,
        };
        window.ShowDialog();
        return viewModel.ChangesMade;
    }
}
