using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The song designer behind <see cref="ISongDesigner"/>, as the WPF one: true
/// when the operator saved. The sermons' parts of 1.6.x (choosing a design
/// from the editor, the gallery of looks, the sermon design editor) are not
/// on the Mac yet.
/// </summary>
public sealed class AvaloniaSongDesigner(IColorPicker colorPicker, IFontCatalog fonts) : ISongDesigner
{
    public bool Edit(Song song, SlideTheme resolvedTheme, int selectIndex, SermonLook? look = null)
    {
        var viewModel = new SongDesignerViewModel(song, resolvedTheme, colorPicker, fonts, look);
        Modal.Run(new SongDesignerWindow(viewModel, selectIndex));
        return viewModel.Saved;
    }

    public LookGalleryAnswer? ChooseLook(LookGalleryRequest request)
    {
        Notice.Show(NotOnMacYet.Message);
        return null;
    }

    /// <summary>The sermon design editor (tanda 28n), as WPF's: the design as it was left, or null if cancelled.</summary>
    public SermonDesignAnswer? EditSermonDesign(SermonDesignRequest request)
    {
        var window = new SermonDesignWindow(
            new SermonDesignEditor(request, SermonDesignWindow.ColorOf), fonts.InstalledFamilies(), colorPicker);
        Modal.Run(window);
        return window.Answer;
    }
}
