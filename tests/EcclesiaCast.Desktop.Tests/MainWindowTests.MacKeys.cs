using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The keys that are only on a Mac keyboard (tanda 22a). The Mac's command key
/// is tried on any computer with <c>OpenWindow(mac: true)</c>; the keys are
/// pressed as keys, never by calling the command.
/// </summary>
public sealed partial class MainWindowTests
{
    [AvaloniaFact]
    public void On_the_Mac_cmd_1_to_4_do_what_F1_to_F4_do()
    {
        using var open = new OpenWindow(mac: true);
        open.Window.Focus();

        Press(open, PhysicalKey.Digit1, RawInputModifiers.Meta);
        Assert.True(open.Vm.IsBlackActive);
        Press(open, PhysicalKey.Digit1, RawInputModifiers.Meta);
        Assert.False(open.Vm.IsBlackActive);

        Press(open, PhysicalKey.Digit2, RawInputModifiers.Meta);
        Assert.True(open.Vm.IsClearActive);
        Press(open, PhysicalKey.Digit2, RawInputModifiers.Meta);
        Assert.False(open.Vm.IsClearActive);

        Press(open, PhysicalKey.Digit3, RawInputModifiers.Meta);
        Assert.True(open.Vm.IsLogoActive);
        Press(open, PhysicalKey.Digit3, RawInputModifiers.Meta);
        Assert.False(open.Vm.IsLogoActive);

        // ⌘4 is «Sin fondo»: the key is the one of that command.
        Assert.Same(open.Vm.ClearBackgroundCommand,
            open.Window.KeyBindings.Single(b => b.Gesture.Key == Key.D4 && b.Gesture.KeyModifiers == KeyModifiers.Meta).Command);

        // F1 to F4 stay as they were.
        Press(open, PhysicalKey.F1);
        Assert.True(open.Vm.IsBlackActive);
    }

    [AvaloniaFact]
    public void On_Windows_Ctrl_1_to_4_do_not_exist()
    {
        using var open = new OpenWindow();
        open.Window.Focus();

        foreach (var key in new[] { PhysicalKey.Digit1, PhysicalKey.Digit2, PhysicalKey.Digit3, PhysicalKey.Digit4 })
            Press(open, key, RawInputModifiers.Control);

        Assert.False(open.Vm.IsBlackActive);
        Assert.False(open.Vm.IsClearActive);
        Assert.False(open.Vm.IsLogoActive);
        Assert.DoesNotContain(open.Window.KeyBindings, b => b.Gesture.Key is Key.D1 or Key.D2 or Key.D3 or Key.D4);
    }

    [AvaloniaFact]
    public void The_buttons_of_the_screen_say_cmd_1_to_4_on_the_Mac_and_F1_to_F4_on_Windows()
    {
        using (var mac = new OpenWindow(mac: true))
        {
            Assert.Equal(
                new[] { "⌘1", "⌘2", "⌘3", "⌘4" },
                new[] { "Black", "Clear", "Logo", "Sin fondo" }.Select(name => HintOf(mac, name)));
        }

        using var windows = new OpenWindow();
        Assert.Equal(
            new[] { "F1", "F2", "F3", "F4" },
            new[] { "Black", "Clear", "Logo", "Sin fondo" }.Select(name => HintOf(windows, name)));
    }

    private static string? HintOf(OpenWindow open, string button) =>
        EcclesiaCast.Desktop.Controls.ShortcutHint.GetText(open.Named<Avalonia.Controls.StackPanel>("ScreenButtons")
            .Children.OfType<Avalonia.Controls.Button>().First(b => b.Content as string == button));
}
