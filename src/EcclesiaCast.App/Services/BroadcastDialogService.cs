using System.Windows;
using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Services;

/// <summary>
/// The windows of «Transmisión» in WPF. Since 1.6.1 (transitions per layer,
/// the sermons' layer) the styles window keeps its own logic, as in main;
/// <see cref="BroadcastStyleViewModel"/> is the Mac's, with the same since
/// batch 28g (BroadcastStyleParityTests keeps what both say in step).
/// </summary>
public sealed class BroadcastDialogService(ISettingsStore settings, IClipboardText clipboard) : IBroadcastDialog
{
    public void ShowPages(RemoteControlServer server, Action<string> obsPinChanged) =>
        new BroadcastWindow(
            new BroadcastPagesViewModel(server, obsPinChanged, clipboard) { Settings = settings },
            owner => ShowStylesOver(owner))
        {
            Owner = Application.Current.MainWindow,
        }.ShowDialog();

    public void ShowStyles(IRemoteAccess? stream) => ShowStylesOver(Application.Current.MainWindow);

    private void ShowStylesOver(Window owner) =>
        new BroadcastStyleWindow(settings)
        {
            Owner = owner,
        }.ShowDialog();
}
