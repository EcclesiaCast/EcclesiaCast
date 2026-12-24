namespace EcclesiaCast.Presentation.Platform;

/// <summary>
/// A frozen picture of what the output window shows, for «/salida/pantalla».
/// It is taken on the screen's thread; reading and compressing it can happen
/// on any other, so the program goes on drawing meanwhile.
/// </summary>
public interface IScreenPicture
{
    int Width { get; }

    int Height { get; }

    /// <summary>Its pixels, four bytes each, to know whether anything changed since the last one.</summary>
    byte[] Pixels();

    /// <summary>The picture as a JPEG.</summary>
    byte[] ToJpeg(int quality);
}
