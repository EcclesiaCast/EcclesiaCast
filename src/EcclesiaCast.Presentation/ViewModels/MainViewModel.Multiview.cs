using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The Multivista window (tanda 10, issue #52): what the congregation sees,
/// the stage screen and the stream (OBS), all at once, in a window of its own
/// that can be made big or taken to another monitor.
/// </summary>
public partial class MainViewModel
{
    /// <summary>The window is open: its stream view needs the page of «/salida».</summary>
    [ObservableProperty]
    private bool _isMultiviewOpen;

    partial void OnIsMultiviewOpenChanged(bool value) => UpdateBroadcastPreview();

    /// <summary>
    /// The address the Multivista's stream view loads; null while the window
    /// is closed, so the page stops asking the computer and its videos stop.
    /// </summary>
    [ObservableProperty]
    private string? _multiviewBroadcastAddress;

    /// <summary>The window opens it (the view model does not build windows of its own).</summary>
    public event EventHandler? MultiviewRequested;

    /// <summary>Ver → Multivista, and the ⧉ next to the tabs of the box.</summary>
    [RelayCommand]
    private void OpenMultiview() => MultiviewRequested?.Invoke(this, EventArgs.Empty);
}
