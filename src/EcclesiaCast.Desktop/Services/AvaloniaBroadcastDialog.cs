using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>The windows of «Transmisión», waiting for the operator like the WPF ones.</summary>
public sealed class AvaloniaBroadcastDialog(IClipboardText clipboard) : IBroadcastDialog
{
    public void ShowPages(RemoteControlServer server, Action<string> obsPinChanged) =>
        Modal.Run(new BroadcastWindow(new BroadcastPagesViewModel(server, obsPinChanged, clipboard), () => ShowStyles(server)));

    // The styles window comes with the next window of batch 18.
    public void ShowStyles(IRemoteAccess? stream) => Notice.Show(NotOnMacYet.Message, "Todavía no", NoticeKind.Info);
}
