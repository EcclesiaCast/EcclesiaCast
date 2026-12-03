using System.Windows;
using EcclesiaCast.App.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Services;

/// <summary>«Buscar fondos en Pixabay»: one window, beside the main one, that keeps its results.</summary>
public sealed class PixabayWindowService(MainViewModel main, IShell shell) : IPixabayWindow
{
    private PixabayWindow? _window;

    public void Show()
    {
        if (_window is { IsLoaded: true })
        {
            _window.Activate();
            return;
        }

        _window = new PixabayWindow(main, shell) { Owner = Application.Current.MainWindow };
        _window.Closed += (_, _) => _window = null;
        _window.Show();
    }
}
