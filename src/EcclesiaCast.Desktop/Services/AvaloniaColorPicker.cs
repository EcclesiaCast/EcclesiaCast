using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The colour picker window behind <see cref="IColorPicker"/>. It opens over
/// the window in front (the theme editor, a designer), as the WPF one does.
/// </summary>
public sealed class AvaloniaColorPicker(ISettingsStore settings) : IColorPicker
{
    public string Transparent => ColorPickerViewModel.Transparent;

    public string? Pick(string? currentHex, bool allowTransparent = false)
    {
        var window = new ColorPickerWindow(settings, currentHex, allowTransparent);
        Modal.Run(window);
        return window.Accepted ? window.Result : null;
    }
}
