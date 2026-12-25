using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>The name plate designer behind <see cref="INamePlateDesigner"/>, as the WPF one: the styles, or null if cancelled.</summary>
public sealed class AvaloniaNamePlateDesigner(
    IColorPicker colorPicker, IFontCatalog fonts, IUiTimerFactory timers, IUiDispatcher dispatcher, ITextPrompt prompt)
    : INamePlateDesigner
{
    public NamePlateDesignerResult? Design(NamePlate sample)
    {
        var viewModel = new NamePlateDesignerViewModel(
            sample, NamePlateStyleSettings.Current, colorPicker, fonts, timers, dispatcher);
        var window = new NamePlateDesignerWindow(
            viewModel, DesignShapeQuestion.Each(prompt, Textos.FormaDiseno_PreguntaPlacas));
        Modal.Run(window);
        return window.Saved ? window.Design : null;
    }
}
