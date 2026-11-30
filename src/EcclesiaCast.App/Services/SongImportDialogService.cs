using System.Windows;
using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Abstractions;

namespace EcclesiaCast.App.Services;

public sealed class SongImportDialogService(SongSaver songSaver, ISettingsStore settings) : ISongImportDialog
{
    public string? Show(bool powerPoint = false)
    {
        var window = new SongImportWindow(songSaver, settings)
        {
            Owner = Application.Current.MainWindow,
        };
        if (powerPoint)
            window.Loaded += (_, _) => window.ChoosePowerPoint();

        return window.ShowDialog() == true ? window.Summary : null;
    }
}
