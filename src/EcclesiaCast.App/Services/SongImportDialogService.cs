using System.Windows;
using EcclesiaCast.App.Views;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Services;

public sealed class SongImportDialogService(SongSaver songSaver, IPlatformPaths paths) : ISongImportDialog
{
    public string? Show(bool powerPoint = false)
    {
        var viewModel = new SongImportViewModel(songSaver, paths);
        var window = new SongImportWindow(viewModel)
        {
            Owner = Application.Current.MainWindow,
        };
        if (powerPoint)
            window.Loaded += (_, _) => window.ChoosePowerPoint();

        return window.ShowDialog() == true ? viewModel.Summary : null;
    }
}
