using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Rendering;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>The theme editor behind <see cref="IThemeManagerDialog"/>.</summary>
public sealed class AvaloniaThemeManagerDialog(
    IThemeRepository themes, ISettingsStore settings, ISongRepository songs,
    IUiDispatcher dispatcher, IDialogs dialogs, ITextPrompt prompt, IColorPicker colorPicker,
    IFontCatalog fonts)
    : IThemeManagerDialog
{
    public bool Show() => Open(null);

    public bool ShowForSong(Song song) => Open(song);

    private bool Open(Song? song)
    {
        var viewModel = new ThemeManagerViewModel(
            themes, settings, songs, dispatcher, dialogs, prompt, colorPicker, song);

        // A song keeps the shape chosen for it; the themes ask every time.
        var canvas = song is null
            ? DesignShapeQuestion.Each(prompt, Textos.FormaDiseno_PreguntaTemas)
            : DesignShapeQuestion.For(song, songs, prompt);
        Modal.Run(new ThemeManagerWindow(viewModel, fonts, canvas,
            song is null ? null : onScreen => DesignShapes.Keep(song, onScreen, songs)));
        return viewModel.ChangesMade;
    }
}
