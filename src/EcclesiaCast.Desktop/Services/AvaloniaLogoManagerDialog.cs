using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>The window of the church's logos in the Mac version.</summary>
public sealed class AvaloniaLogoManagerDialog(
    ILogoRepository logos, IThumbnailer thumbnails, IColorPicker colorPicker,
    IFontCatalog fonts, IUiTimerFactory timers, IDialogs dialogs) : ILogoManagerDialog
{
    public bool Show()
    {
        var viewModel = new LogoManagerViewModel(logos, thumbnails, colorPicker, fonts, timers, dialogs);
        Modal.Run(new LogoManagerWindow(viewModel));
        return viewModel.ChangesMade;
    }
}
