using EcclesiaCast.App.Views;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Services;

public sealed class RemoteControlDialogService(IPlatformInfo platform) : IRemoteControlDialog
{
    public bool Show(RemoteControlServer server, Action<string> pinChanged)
    {
        var window = new RemoteControlWindow(new RemoteControlViewModel(server, pinChanged, platform))
        {
            Owner = System.Windows.Application.Current.MainWindow,
        };
        window.ShowDialog();
        return window.StopRequested;
    }
}
