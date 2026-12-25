using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Services;

/// <summary>
/// The song designer of Windows. Since 1.6.1 (sermons, verses, looks) the WPF
/// window keeps its own logic again, as in main; <see cref="SongDesignerViewModel"/>
/// is the Mac's, without the sermon parts yet (docs/plan-mac.md, pending).
/// </summary>
public sealed class SongDesignerService(ISongRepository songs) : ISongDesigner
{
    public bool Edit(Song song, SlideTheme resolvedTheme, int selectIndex, SermonLook? look = null)
    {
        var owner = System.Windows.Application.Current.MainWindow;
        var canvas = DesignShapeQuestion.For(song, songs, owner);
        var window = new SongDesignerWindow(song, resolvedTheme, selectIndex, canvas,
            onScreen => DesignShapes.Keep(song, onScreen, songs), look)
        {
            Owner = owner,
            PictureInUse = songs.UsesPicture,
        };
        window.ShowDialog();
        return window.Saved;
    }

    public LookGalleryAnswer? ChooseLook(LookGalleryRequest request)
    {
        var window = new LookGalleryWindow(request)
        {
            // Over whichever window asked: the editor opens it too.
            Owner = System.Windows.Application.Current.Windows.OfType<System.Windows.Window>().FirstOrDefault(w => w.IsActive)
                    ?? System.Windows.Application.Current.MainWindow,
        };
        window.ShowDialog();
        return window.Answer;
    }

    public SermonDesignAnswer? EditSermonDesign(SermonDesignRequest request)
    {
        var owner = System.Windows.Application.Current.Windows.OfType<System.Windows.Window>().FirstOrDefault(w => w.IsActive)
                    ?? System.Windows.Application.Current.MainWindow;
        var song = request.Song;
        var window = new SermonDesignWindow(request, DesignShapeQuestion.For(song, songs, owner),
            onScreen => DesignShapes.Keep(song, onScreen, songs))
        {
            Owner = owner,
        };
        return window.ShowDialog() == true ? window.Answer : null;
    }
}
