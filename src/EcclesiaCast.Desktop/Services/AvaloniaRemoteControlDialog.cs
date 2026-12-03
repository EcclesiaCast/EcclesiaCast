using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>The phone remote's window, waiting for the operator like the WPF one.</summary>
public sealed class AvaloniaRemoteControlDialog(IPlatformInfo platform) : IRemoteControlDialog
{
    public bool Show(RemoteControlServer server, Action<string> pinChanged)
    {
        var window = new RemoteControlWindow(new RemoteControlViewModel(server, pinChanged, platform));
        Modal.Run(window);
        return window.StopRequested;
    }
}
