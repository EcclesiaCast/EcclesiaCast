using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The song designer behind <see cref="ISongDesigner"/>, as the WPF one: true
/// when the operator saved. Since tanda 28n it also has the sermons' parts of
/// 1.6.x: the formats, the look from the editor, the gallery of looks and the
/// sermon design editor (the verses of the Bible inside the editor are not
/// on the Mac yet).
/// </summary>
public sealed class AvaloniaSongDesigner(IColorPicker colorPicker, IFontCatalog fonts) : ISongDesigner
{
    public bool Edit(Song song, SlideTheme resolvedTheme, int selectIndex, SermonLook? look = null)
    {
        var viewModel = new SongDesignerViewModel(song, resolvedTheme, colorPicker, fonts, look);
        Modal.Run(new SongDesignerWindow(viewModel, selectIndex));
        return viewModel.Saved;
    }

    /// <summary>The gallery of looks (tanda 28n), as WPF's, over whichever window asked.</summary>
    public LookGalleryAnswer? ChooseLook(LookGalleryRequest request)
    {
        var window = new LookGalleryWindow(request);
        Modal.Run(window);
        return window.Answer;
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
