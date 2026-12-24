using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// A window capture as the system gives it: the pictures come as pixels, and
/// <see cref="WindowCaptureWriter"/> puts them where the views draw them from.
/// </summary>
public interface IWindowFrames : IWindowCapture
{
    /// <summary>
    /// A picture of the window, on the capture's own thread: the pixels are
    /// only good during the call.
    /// </summary>
    event Action<WebFrame>? FrameReady;

    /// <summary>
    /// The capture that there was is over, whoever ended it (a stop, another
    /// window in its place). Raised on the caller's thread, after its last
    /// picture and before the first one of the next.
    /// </summary>
    event Action? PictureGone;

    /// <summary>The last picture is on its way to the screen: another one may come.</summary>
    void FrameShown();

    /// <summary>The window Windows' own picker opens over.</summary>
    Func<nint> PickerOwner { set; }

    /// <summary>The small icon of the program of a process, as an image file; null when there is none.</summary>
    Task<byte[]?> IconOfAsync(int processId);
}
