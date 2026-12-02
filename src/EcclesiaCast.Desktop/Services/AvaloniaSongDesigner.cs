using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>The song designer behind <see cref="ISongDesigner"/>, as the WPF one: true when the operator saved.</summary>
public sealed class AvaloniaSongDesigner(IColorPicker colorPicker, IFontCatalog fonts) : ISongDesigner
{
    public bool Edit(Song song, SlideTheme resolvedTheme, int selectIndex)
    {
        var viewModel = new SongDesignerViewModel(song, resolvedTheme, colorPicker, fonts);
        Modal.Run(new SongDesignerWindow(viewModel, selectIndex));
        return viewModel.Saved;
    }
}
