using System.Windows;
using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.App.Services;

public sealed class NamePlateDesignerService(
    IColorPicker colorPicker, IFontCatalog fonts, IUiTimerFactory timers, IUiDispatcher dispatcher) : INamePlateDesigner
{
    public NamePlateDesignerResult? Design(NamePlate sample)
    {
        var viewModel = new NamePlateDesignerViewModel(
            sample, NamePlateStyleSettings.Current, colorPicker, fonts, timers, dispatcher);
        var window = new NamePlateDesignerWindow(viewModel) { Owner = Application.Current.MainWindow };
        return window.ShowDialog() == true ? window.Design : null;
    }
}
