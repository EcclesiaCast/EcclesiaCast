using System.Windows;
using System.Windows.Media;
using EcclesiaCast.App.Controls;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.Services;

/// <summary>
/// A background of colour or gradient (tanda R) drawn the way the screen
/// draws it (<see cref="SlideDecor.Background"/>): as a brush, or as a
/// picture of the size of the screen for what shows a song's own background
/// as a picture (the gallery of looks, the sermon design editor).
/// </summary>
public static class FillPicture
{
    public static Brush Brush(BackgroundFill fill) =>
        SlideDecor.Background(fill.Over(SlideTheme.Fallback), Brushes.Black);

    public static ImageSource Of(BackgroundFill fill)
    {
        var drawing = new GeometryDrawing(Brush(fill), null, new RectangleGeometry(new Rect(0, 0, 160, 90)));
        var picture = new DrawingImage(drawing);
        picture.Freeze();
        return picture;
    }
}
