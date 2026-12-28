using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Desktop.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The keys of WPF's window, pressed as keys (punto 4 de la tanda 19).</summary>
public sealed partial class MainWindowTests
{
    private static void Press(OpenWindow open, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        open.Window.KeyPressQwerty(key, modifiers);
        open.Window.KeyReleaseQwerty(key, modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void F1_to_F4_and_Esc_do_what_they_do_in_WPF()
    {
        using var open = new OpenWindow();
        open.Window.Focus();

        Press(open, PhysicalKey.F1);
        Assert.True(open.Vm.IsBlackActive);
        Press(open, PhysicalKey.F1);
        Assert.False(open.Vm.IsBlackActive);

        Press(open, PhysicalKey.F2);
        Assert.True(open.Vm.IsClearActive);
        Press(open, PhysicalKey.F2);

        Press(open, PhysicalKey.F3);
        Assert.True(open.Vm.IsLogoActive);
        Press(open, PhysicalKey.F3);
        Assert.False(open.Vm.IsLogoActive);

        Assert.True(open.Vm.IsProjecting);
        Press(open, PhysicalKey.Escape);
        Assert.False(open.Vm.IsProjecting);
    }

    [AvaloniaFact]
    public void Ctrl_or_cmd_K_F_Z_and_Y_go_to_the_same_commands_as_in_WPF()
    {
        using var open = new OpenWindow();
        var bindings = open.Window.KeyBindings;

        // On Windows (and in these tests) the command key is Ctrl; on the Mac, ⌘.
        System.Windows.Input.ICommand? For(Key key) =>
            bindings.SingleOrDefault(b => b.Gesture.Key == key && b.Gesture.KeyModifiers == KeyModifiers.Control)?.Command;

        Assert.Same(open.Vm.SearchEverythingCommand, For(Key.K));
        Assert.Same(open.Vm.SearchEverythingCommand, For(Key.F));
        // Z and Y go through a guard that leaves them to a box (see OperatorKeys).
        Assert.Same(open.Vm.UndoSongChangeCommand, ((Views.MainWindow.TypingGuard)For(Key.Z)!).Target);
        Assert.Same(open.Vm.RedoSongChangeCommand, ((Views.MainWindow.TypingGuard)For(Key.Y)!).Target);

        // A new view model brings its own commands, and the old ones go away.
        open.Window.DataContext = open.Sample.Build();
        Dispatcher.UIThread.RunJobs();
        // Those four and Ctrl+, (the settings; on a Mac the native menu brings it).
        Assert.Equal(CommandKey.IsMac ? 4 : 5, bindings.Count(b => b.Gesture.KeyModifiers == KeyModifiers.Control));
        Assert.Same(((Presentation.ViewModels.MainViewModel)open.Window.DataContext!).SearchEverythingCommand, For(Key.K));
    }

    [AvaloniaFact]
    public void The_arrows_move_the_slides_but_not_while_typing_in_a_box()
    {
        using var open = new OpenWindow();
        var start = open.Vm.LiveSlideIndex;

        // Focus on the window.
        open.Window.Focus();
        Press(open, PhysicalKey.ArrowRight);
        Assert.Equal(start + 1, open.Vm.LiveSlideIndex);
        Press(open, PhysicalKey.ArrowLeft);
        Assert.Equal(start, open.Vm.LiveSlideIndex);

        // Focus on the list of screens: the list does not take them.
        var screens = open.Named<ComboBox>("OutputCombo");
        screens.Focus();
        var screen = screens.SelectedIndex;
        Press(open, PhysicalKey.ArrowRight);
        Assert.Equal(start + 1, open.Vm.LiveSlideIndex);
        Assert.Equal(screen, screens.SelectedIndex);

        // Focus in a box: the arrows move its cursor, not the slides.
        var box = open.Window.GetVisualDescendants().OfType<TextBox>().First(t => t.IsEffectivelyVisible);
        box.Text = "hola";
        box.Focus();
        box.CaretIndex = 4;
        // The first box is the search of the songs: what it found changed the grid.
        Dispatcher.UIThread.RunJobs();
        var live = open.Vm.LiveSlideIndex;
        Press(open, PhysicalKey.ArrowLeft);
        Assert.Equal(live, open.Vm.LiveSlideIndex);
        Assert.Equal(3, box.CaretIndex);
    }
}
