using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Services;

public sealed class AvaloniaWindowPickerDialog : IWindowPickerDialog
{
    public WindowPick? Pick(IWindowCapture capture, bool showCursor)
    {
        var window = new WindowPickerWindow(capture, showCursor);
        Modal.Run(window);
        return window.Result;
    }
}
