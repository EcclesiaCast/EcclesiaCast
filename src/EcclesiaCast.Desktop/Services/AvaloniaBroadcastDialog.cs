using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The windows of «Transmisión», waiting for the operator like the WPF ones.
/// The styles open over whichever window is active (the main one, or the OBS
/// output when «Editar los estilos…» opens them).
/// </summary>
public sealed class AvaloniaBroadcastDialog(
    IClipboardText clipboard,
    ISettingsStore settings,
    IColorPicker colorPicker,
    IFontCatalog fonts,
    IDialogs dialogs,
    IShell shell,
    IWebBrowserFactory? web = null) : IBroadcastDialog
{
    public void ShowPages(RemoteControlServer server, Action<string> obsPinChanged) =>
        Modal.Run(new BroadcastWindow(
            new BroadcastPagesViewModel(server, obsPinChanged, clipboard, CommandKey.System) { Settings = settings },
            () => ShowStyles(server)));

    public void ShowStyles(IRemoteAccess? stream) =>
        Modal.Run(new BroadcastStyleWindow(
            new BroadcastStyleViewModel(settings, colorPicker, fonts, dialogs, shell, stream), web));
}
