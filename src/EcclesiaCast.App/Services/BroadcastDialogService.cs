using System.Windows;
using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Services;

public sealed class BroadcastDialogService(ISettingsStore settings, IColorPicker colorPicker, IClipboardText clipboard)
    : IBroadcastDialog
{
    public void ShowPages(RemoteControlServer server, Action<string> obsPinChanged) =>
        new BroadcastWindow(new BroadcastPagesViewModel(server, obsPinChanged, clipboard), owner => ShowStylesOver(owner))
        {
            Owner = Application.Current.MainWindow,
        }.ShowDialog();

    public void ShowStyles() => ShowStylesOver(Application.Current.MainWindow);

    private void ShowStylesOver(Window owner) =>
        new BroadcastStyleWindow(new BroadcastStyleViewModel(settings, colorPicker)) { Owner = owner }.ShowDialog();
}
