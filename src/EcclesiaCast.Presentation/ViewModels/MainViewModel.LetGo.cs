using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// What the view model listens to that belongs to the whole process. Those
/// events are static: whatever stays hooked to them is never freed, and with
/// it the whole main window. The program has a single view model and closes
/// with it, but the tests make hundreds in one process: before
/// <see cref="LetGo"/> they all stayed in memory (12 GB by the end) and the
/// run got slower until its ten-minute limit cut it.
/// </summary>
public sealed partial class MainViewModel
{
    private void OnFloatingShapeChanged(object? sender, EventArgs e) => OnPropertyChanged(nameof(OutputAspectRatio));

    private void OnOutputAreaChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(OutputAspectRatio));
        SyncStageCanvas();
    }

    private void OnBroadcastShapeChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(OutputAspectRatio));
        SyncBroadcastCanvas();
    }

    private void OnNamePlateStylesChanged(object? sender, EventArgs e) => LoadNamePlateStyleNames();

    private void OnLightCopyMessage(string message) => _dispatcher.Post(() => StatusText = message);

    /// <summary>Unhooks the view model from the events of the whole process, for whoever throws it away.</summary>
    public void LetGo()
    {
        FloatingOutputSettings.ShapeChanged -= OnFloatingShapeChanged;
        OutputAreaSettings.Changed -= OnOutputAreaChanged;
        BroadcastShapeSettings.Changed -= OnBroadcastShapeChanged;
        NamePlateStyleSettings.Changed -= OnNamePlateStylesChanged;
        LightVideoCache.StatusChanged -= OnLightCopyMessage;
    }
}
