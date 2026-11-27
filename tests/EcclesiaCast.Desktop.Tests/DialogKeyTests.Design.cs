using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The keys of the windows of design (batch 17a).</summary>
public sealed partial class DialogKeyTests
{
    private static ColorPickerWindow Picker() =>
        new(DesignSamples.SettingsWithRecentColors(), "#2F63C9", allowTransparent: true);

    private static void FocusOn(Control control)
    {
        Assert.True(control.Focus(), control.Name ?? control.GetType().Name);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("HexBox")]
    [InlineData("HueSlider")]
    public void The_colour_picker_enter_accepts(string? focused)
    {
        var window = Picker();
        var closed = Open(window);
        if (focused is not null)
        {
            Named<ToggleButton>(window, "FineToggle").IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            FocusOn(Named<Control>(window, focused));
        }

        Hit(window, PhysicalKey.Enter);

        Assert.True(closed());
        Assert.True(window.Accepted);
        Assert.Equal("#2F63C9", window.Result);
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("HexBox")]
    [InlineData("FineToggle")]
    public void The_colour_picker_escape_cancels(string? focused)
    {
        var window = Picker();
        var closed = Open(window);
        if (focused is not null)
            FocusOn(Named<Control>(window, focused));

        Hit(window, PhysicalKey.Escape);

        Assert.True(closed());
        Assert.False(window.Accepted);
    }

    [AvaloniaFact]
    public void Enter_on_a_swatch_takes_it_and_stays_open_as_a_button_does()
    {
        var window = Picker();
        var closed = Open(window);
        var swatch = Named<UniformGrid>(window, "PaletteGrid").Children.OfType<Button>().First();
        FocusOn(swatch);

        Hit(window, PhysicalKey.Enter);

        Assert.False(closed());
        Assert.Equal("#FFBFBF", Named<TextBox>(window, "HexBox").Text);
        window.Close();
    }

    [AvaloniaFact]
    public void Writing_a_code_and_moving_a_slider_change_the_colour()
    {
        var window = Picker();
        Open(window);
        var hex = Named<TextBox>(window, "HexBox");

        // Half a code is left as it was written.
        hex.Text = "#12";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("#12", hex.Text);

        hex.Text = "#ff0000";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("#FF0000", hex.Text);
        Assert.Equal(100, Named<Slider>(window, "SatSlider").Value);

        Named<Slider>(window, "HueSlider").Value = 120;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("#00FF00", hex.Text);

        Named<ToggleButton>(window, "FineToggle").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        FocusOn(Named<Slider>(window, "ValSlider"));
        Press(window, PhysicalKey.ArrowLeft, RawInputModifiers.None);
        Assert.Equal(99.9, Named<Slider>(window, "ValSlider").Value, 3);
        window.Close();
    }

    [AvaloniaFact]
    public void Transparent_is_offered_only_when_asked_for()
    {
        var plain = new ColorPickerWindow(null, "#000000");
        Assert.False(Named<Button>(plain, "TransparentButton").IsVisible);
        Assert.False(Named<StackPanel>(plain, "RecentPanel").IsVisible);

        var window = Picker();
        var closed = Open(window);
        Named<Button>(window, "TransparentButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.True(closed());
        Assert.True(window.Accepted);
        Assert.Equal("TRANSPARENT", window.Result);
    }
}
