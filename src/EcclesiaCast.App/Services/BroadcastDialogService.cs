using System.Windows;
using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Services;

public sealed class BroadcastDialogService(
    ISettingsStore settings,
    IColorPicker colorPicker,
    IClipboardText clipboard,
    IFontCatalog fonts,
    IDialogs dialogs,
    IShell shell)
    : IBroadcastDialog
{
    public void ShowPages(RemoteControlServer server, Action<string> obsPinChanged) =>
        new BroadcastWindow(new BroadcastPagesViewModel(server, obsPinChanged, clipboard), owner => ShowStylesOver(owner, server))
        {
            Owner = Application.Current.MainWindow,
        }.ShowDialog();

    public void ShowStyles(IRemoteAccess? stream) => ShowStylesOver(Application.Current.MainWindow, stream);

    private void ShowStylesOver(Window owner, IRemoteAccess? stream) =>
        new BroadcastStyleWindow(new BroadcastStyleViewModel(settings, colorPicker, fonts, dialogs, shell, stream))
        {
            Owner = owner,
        }.ShowDialog();
}
