using System.Windows.Media;
using System.Windows.Media.Imaging;
using LibVLCSharp.Shared;
using Serilog;

namespace EcclesiaCast.App.Services;

/// <summary>
/// The frame <see cref="VideoFrameGrabber"/> reads from a video, as a WPF picture.
/// </summary>
public static class VideoThumbnail
{
    /// <summary>Returns a poster frame, or null if none could be decoded.</summary>
    public static BitmapSource? TryGet(LibVLC libVlc, string sourcePath, int width, int height)
    {
        if (VideoFrameGrabber.TryGet(libVlc, sourcePath, width, height) is not { } frame)
            return null;

        try
        {
            // RV32 is BGRX: the fourth byte is padding, so read it as Bgr32 and
            // the thumbnail comes out opaque instead of fully transparent.
            var source = BitmapSource.Create(
                frame.Width, frame.Height, 96, 96, PixelFormats.Bgr32, null, frame.Pixels, frame.Width * 4);
            source.Freeze();
            return source;
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "Falló la extracción de miniatura con VLC para {Path}", sourcePath);
            return null;
        }
    }
}
