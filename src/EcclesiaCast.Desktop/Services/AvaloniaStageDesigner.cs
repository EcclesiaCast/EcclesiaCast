using EcclesiaCast.Core.Stage;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>The stage designer behind <see cref="IStageDesigner"/>, as the WPF one: the layouts, or null if cancelled.</summary>
public sealed class AvaloniaStageDesigner(IColorPicker colorPicker, IFontCatalog fonts) : IStageDesigner
{
    public StageLayoutState? Edit(IReadOnlyList<StageLayout> layouts, string activeName)
    {
        // The prompts open over the designer: it is the window in front.
        var viewModel = new StageDesignerViewModel(layouts, activeName, StageDesignerWindow.Ask, colorPicker, fonts);
        var window = new StageDesignerWindow(viewModel);
        Modal.Run(window);
        return window.Result;
    }
}
