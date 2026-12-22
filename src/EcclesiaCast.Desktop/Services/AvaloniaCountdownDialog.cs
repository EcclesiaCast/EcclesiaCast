using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The countdown window of the Mac. It does not offer yet the place, the
/// background, the style or what happens at zero (1.6.x): those stay as they were.
/// </summary>
public sealed class AvaloniaCountdownDialog(IColorPicker colorPicker, IFontCatalog fonts) : ICountdownDialog
{
    public CountdownChoice? Show(
        CountdownSettings settings,
        bool isRunning,
        IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)> backgrounds)
    {
        var countdown = new CountdownViewModel(settings, isRunning, colorPicker: colorPicker, fonts: fonts);
        var window = new CountdownWindow(countdown);
        Modal.Run(window);
        return window.Accepted ? countdown.Choice : null;
    }
}
