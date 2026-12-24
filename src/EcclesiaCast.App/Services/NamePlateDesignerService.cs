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
        var owner = Application.Current.MainWindow;
        var canvas = DesignShapes.CanvasFor(DesignShapeQuestion.Ask(owner, "las placas"));
        var window = new NamePlateDesignerWindow(viewModel, canvas) { Owner = owner };
        return window.ShowDialog() == true ? window.Design : null;
    }
}
