using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The countdown window of the Mac, as WPF's: when, the words, what happens at
/// zero, where it goes and how it looks.
/// </summary>
public sealed class AvaloniaCountdownDialog(IColorPicker colorPicker, IFontCatalog fonts) : ICountdownDialog
{
    public CountdownChoice? Show(
        CountdownSettings settings,
        bool isRunning,
        IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)> backgrounds)
    {
        var countdown = new CountdownViewModel(settings, isRunning, colorPicker: colorPicker, fonts: fonts, backgrounds: backgrounds);
        var window = new CountdownWindow(countdown);
        Modal.Run(window);
        return window.Accepted ? countdown.Choice : null;
    }
}
