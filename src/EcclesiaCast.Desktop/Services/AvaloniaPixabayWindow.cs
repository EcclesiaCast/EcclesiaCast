using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// «Buscar fondos en Pixabay»: one window, beside the main one (not modal),
/// that keeps its results; asking again brings it to the front, as in WPF.
/// </summary>
public sealed class AvaloniaPixabayWindow(MainViewModel main, IShell shell, IImageFactory images) : IPixabayWindow
{
    private PixabayWindow? _window;

    public void Show()
    {
        if (_window is not null)
        {
            _window.Activate();
            return;
        }

        _window = new PixabayWindow(main, shell, new PixabayThumbnails(images));
        _window.Closed += (_, _) => _window = null;
        if (Modal.Owner is { } owner)
            _window.Show(owner);
        else
            _window.Show();
    }
}
