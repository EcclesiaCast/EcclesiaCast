using Avalonia.Threading;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

public sealed class AvaloniaSongImportDialog(
    SongSaver songSaver, IPlatformPaths paths, IDialogs dialogs, IShell shell, IPlatformInfo platform)
    : ISongImportDialog
{
    public string? Show(bool powerPoint = false)
    {
        var viewModel = new SongImportViewModel(songSaver, paths, platform.System);
        var window = new SongImportWindow(viewModel, dialogs, shell);
        // Posted after the window's own, which picks a program once it has looked.
        if (powerPoint)
            window.Opened += (_, _) => Dispatcher.UIThread.Post(window.ChoosePowerPoint);
        Modal.Run(window);
        return window.Accepted ? viewModel.Summary : null;
    }
}
