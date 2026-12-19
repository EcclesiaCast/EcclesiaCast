using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Ajustes → Atajos: choosing a key and using it, on a Mac keyboard.</summary>
public sealed partial class MainWindowTests
{
    private static readonly ShortcutGesture CommandB = new(true, false, "B");

    private static void Click(Button button)
    {
        button.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static void HitWith(Window window, PhysicalKey key, RawInputModifiers modifiers)
    {
        window.KeyPressQwerty(key, modifiers);
        window.KeyReleaseQwerty(key, modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void On_the_Mac_an_assigned_key_runs_its_action()
    {
        using var open = new OpenWindow(mac: true);
        open.Window.Focus();
        Assert.Null(open.Vm.AssignShortcut(ShortcutCatalog.StopwatchToggle, CommandB));

        var before = open.Vm.IsStopwatchRunning;

        Press(open, PhysicalKey.B, RawInputModifiers.Meta);

        Assert.NotEqual(before, open.Vm.IsStopwatchRunning);
    }

    [AvaloniaFact]
    public void A_held_key_does_not_repeat_its_action()
    {
        using var open = new OpenWindow(mac: true);
        open.Window.Focus();
        Assert.Null(open.Vm.AssignShortcut(ShortcutCatalog.StopwatchToggle, CommandB));

        var before = open.Vm.IsStopwatchRunning;

        open.Window.KeyPressQwerty(PhysicalKey.B, RawInputModifiers.Meta);
        open.Window.KeyPressQwerty(PhysicalKey.B, RawInputModifiers.Meta);
        Dispatcher.UIThread.RunJobs();
        Assert.NotEqual(before, open.Vm.IsStopwatchRunning);

        // ⌘ going up is enough; the next press runs it again.
        open.Window.KeyReleaseQwerty(PhysicalKey.MetaLeft, RawInputModifiers.None);
        open.Window.KeyPressQwerty(PhysicalKey.B, RawInputModifiers.Meta);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(before, open.Vm.IsStopwatchRunning);

        // And so is the letter going up with ⌘ still held.
        open.Window.KeyReleaseQwerty(PhysicalKey.B, RawInputModifiers.Meta);
        open.Window.KeyPressQwerty(PhysicalKey.B, RawInputModifiers.Meta);
        Dispatcher.UIThread.RunJobs();
        Assert.NotEqual(before, open.Vm.IsStopwatchRunning);
    }

    [AvaloniaFact]
    public void A_key_from_Windows_that_a_Mac_keeps_says_it_does_not_work()
    {
        using var command = CommandKey.Simulate(KeyModifiers.Meta);
        var action = ShortcutCatalog.Fixed[0];

        Assert.Equal("⌘1 (no en Mac)", new ShortcutRow(action, new ShortcutGesture(true, false, "1"), false).KeyText);
        Assert.Equal("⌘B", new ShortcutRow(action, CommandB, false).KeyText);
    }

    [AvaloniaFact]
    public void The_keys_of_the_settings_are_chosen_by_pressing_them()
    {
        using var command = CommandKey.Simulate(KeyModifiers.Meta);
        using var program = new ProgramTests.TestProgram();
        var vm = program.Services.GetRequiredService<MainViewModel>();
        var dialog = program.Services.GetRequiredService<SettingsDialog>();
        dialog.Show();
        var window = dialog.Window!;
        window.FindControl<RadioButton>("ShortcutsPill")!.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        var row = window.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("key"));
        var message = window.FindControl<TextBlock>("ShortcutMessage")!;

        Click(row);
        // ⌘1 is Black: said why, and it keeps waiting.
        HitWith(window, PhysicalKey.Digit1, RawInputModifiers.Meta);
        Assert.Contains("⌘1", message.Text);
        Assert.Equal(Textos.Ajustes_Atajos_Apreta, row.Content);

        // Esc gives up the choosing, not the window.
        DialogKeyTests.Hit(window, PhysicalKey.Escape);
        Assert.True(window.IsVisible);
        Assert.Equal(Textos.Ajustes_Atajos_SinAtajo, row.Content);

        Click(row);
        HitWith(window, PhysicalKey.B, RawInputModifiers.Meta);
        Assert.Equal("⌘B", row.Content);
        Assert.Equal(CommandB, vm.Shortcuts.For(((ShortcutRow)row.DataContext!).Action.Id));
        window.Close();
    }
}
