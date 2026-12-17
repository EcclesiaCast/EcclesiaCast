using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

public sealed class AvaloniaSongImportDialog(
    SongSaver songSaver, IPlatformPaths paths, IDialogs dialogs, IShell shell, IPlatformInfo platform)
    : ISongImportDialog
{
    /// <remarks>
    /// The Mac's window has no PowerPoint choice yet (the reading is in
    /// <see cref="SongImportViewModel"/>): <paramref name="powerPoint"/> opens it as always.
    /// </remarks>
    public string? Show(bool powerPoint = false)
    {
        var viewModel = new SongImportViewModel(songSaver, paths, platform.System);
        var window = new SongImportWindow(viewModel, dialogs, shell);
        Modal.Run(window);
        return window.Accepted ? viewModel.Summary : null;
    }
}
