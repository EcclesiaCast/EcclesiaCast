using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The screens of design (batch 17a), with the sample data the two benches
/// share (DesignSamples). The names are those of DesignScreens in the WPF bench.
/// </summary>
public sealed partial class ScreenBenchTests
{
    [AvaloniaTheory]
    [InlineData("selector-color", false, false)]
    [InlineData("selector-color-ajuste-fino", true, true)]
    public void The_colour_picker_is_drawn(string name, bool transparent, bool fine)
    {
        var window = new ColorPickerWindow(
            DesignSamples.SettingsWithRecentColors(), DesignSamples.PickedColor, transparent);
        window.FindControl<ToggleButton>("FineToggle")!.IsChecked = fine;

        Assert.Equal(360, DrawWindow(window, name).Width);
    }
}
