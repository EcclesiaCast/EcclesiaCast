using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.ScreenSamples;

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

    // ── Borrar (tanda 22a, punto 3) ──────────────────────────────

    [AvaloniaFact]
    public void On_the_Mac_cmd_borrar_takes_the_playlist_row_out_and_borrar_alone_does_not()
    {
        using var open = new OpenWindow(mac: true);
        // With the Bible in its own section the wide library folds the playlist (as in WPF).
        open.Vm.IsBibleSection = false;
        var list = PlaylistList(open);
        Click(open, RowOf(list, 1));
        var before = Types(open).ToList();

        // The big «borrar» key alone: far too easy to press by mistake.
        Press(open, PhysicalKey.Backspace);
        Assert.Equal(before, Types(open));

        Press(open, PhysicalKey.Backspace, RawInputModifiers.Meta);
        Assert.Equal(before.Count - 1, Types(open).Count());

        // fn + borrar is Supr, and keeps working.
        Press(open, PhysicalKey.Delete);
        Assert.Equal(before.Count - 2, Types(open).Count());
    }

    [AvaloniaFact]
    public void On_Windows_the_borrar_key_never_takes_a_playlist_row_out()
    {
        using var open = new OpenWindow();
        Click(open, RowOf(PlaylistList(open), 1));
        var before = Types(open).ToList();

        Press(open, PhysicalKey.Backspace);
        Press(open, PhysicalKey.Backspace, RawInputModifiers.Control);
        Press(open, PhysicalKey.Backspace, RawInputModifiers.Meta);

        Assert.Equal(before, Types(open));
    }

    [AvaloniaFact]
    public void On_the_Mac_cmd_borrar_takes_the_audio_out_of_the_list()
    {
        using var open = WithMusic(mac: true);
        var list = InMusic<ListBox>(open, "AudioList");
        Click(open, RowOf(list, 2));
        var names = open.Vm.AudioTracks.Select(t => t.Name).ToList();

        Press(open, PhysicalKey.Backspace);
        Assert.Equal(names, open.Vm.AudioTracks.Select(t => t.Name));

        Press(open, PhysicalKey.Backspace, RawInputModifiers.Meta);
        Assert.Equal(names.Take(2), open.Vm.AudioTracks.Select(t => t.Name));
    }

    [AvaloniaFact]
    public void On_Windows_the_borrar_key_never_takes_an_audio_out()
    {
        using var open = WithMusic();
        Click(open, RowOf(InMusic<ListBox>(open, "AudioList"), 2));
        var names = open.Vm.AudioTracks.Select(t => t.Name).ToList();

        Press(open, PhysicalKey.Backspace);
        Press(open, PhysicalKey.Backspace, RawInputModifiers.Control);

        Assert.Equal(names, open.Vm.AudioTracks.Select(t => t.Name));
    }

    [AvaloniaFact]
    public void On_the_Mac_cmd_borrar_takes_out_what_is_picked_in_the_media_bar()
    {
        using var open = WithMediaBar(mac: true);
        var count = open.Vm.MediaItems.Count;
        var space = EmptySpaceOfBar(open);
        open.Window.MouseDown(space, MouseButton.Left, RawInputModifiers.Meta);
        open.Window.MouseUp(space, MouseButton.Left, RawInputModifiers.Meta);
        Dispatcher.UIThread.RunJobs();
        Press(open, PhysicalKey.A, RawInputModifiers.Meta);
        Assert.NotEmpty(open.Vm.SelectedMedia);

        Press(open, PhysicalKey.Backspace);
        Assert.Equal(count, open.Vm.MediaItems.Count);

        // It asks first (the test answers «Quitar»): the picked cards leave the library.
        Press(open, PhysicalKey.Backspace, RawInputModifiers.Meta);
        Assert.True(open.Vm.MediaItems.Count < count);
        Assert.DoesNotContain(open.Vm.MediaItems, m => m.Category == MainWindowSamples.BackgroundsTab);
    }

    [AvaloniaFact]
    public void On_Windows_the_media_bar_has_no_borrar_key()
    {
        using var open = WithMediaBar();

        Assert.DoesNotContain(BarOf(open).KeyBindings, b => b.Gesture.Key == Key.Back);
    }

    // ── Buscar el siguiente en la letra ──────────────────────────

    [AvaloniaFact]
    public void On_the_Mac_cmd_G_finds_the_next_slide_and_shift_cmd_G_the_one_before()
    {
        using var open = new OpenWindow(mac: true);
        var box = InGrid<TextBox>(open, "LyricsSearchBox");
        box.Focus();
        open.Window.KeyTextInput("las");
        ScreenBenchTests.Settle();
        Assert.Equal("1 de 2", open.Vm.LyricsSearchStatus);

        Press(open, PhysicalKey.G, RawInputModifiers.Meta);
        Assert.Equal("2 de 2", open.Vm.LyricsSearchStatus);
        Press(open, PhysicalKey.G, RawInputModifiers.Meta | RawInputModifiers.Shift);
        Assert.Equal("1 de 2", open.Vm.LyricsSearchStatus);

        // F3 stays, and it is still not the logo's while the box has the focus.
        Press(open, PhysicalKey.F3);
        Assert.Equal("2 de 2", open.Vm.LyricsSearchStatus);
        Assert.NotEqual(OutputState.Logo, open.Vm.Projection.State);
    }

    [AvaloniaFact]
    public void On_Windows_the_search_box_has_no_cmd_G()
    {
        using var open = new OpenWindow();
        var box = InGrid<TextBox>(open, "LyricsSearchBox");
        box.Focus();
        open.Window.KeyTextInput("las");
        ScreenBenchTests.Settle();

        Press(open, PhysicalKey.G, RawInputModifiers.Control);
        Press(open, PhysicalKey.G, RawInputModifiers.Meta);

        Assert.Equal("1 de 2", open.Vm.LyricsSearchStatus);
        Assert.DoesNotContain(box.KeyBindings, b => b.Gesture.Key == Key.G);
    }

    // ── Rehacer ──────────────────────────────────────────────────

    [AvaloniaFact]
    public void On_the_Mac_shift_cmd_Z_redoes_beside_cmd_Y_and_on_Windows_there_is_no_such_key()
    {
        using (var mac = new OpenWindow(mac: true))
        {
            Assert.Same(mac.Vm.RedoSongChangeCommand, BindingOf(mac, Key.Z, KeyModifiers.Meta | KeyModifiers.Shift));
            Assert.Same(mac.Vm.RedoSongChangeCommand, BindingOf(mac, Key.Y, KeyModifiers.Meta));
            Assert.Same(mac.Vm.UndoSongChangeCommand, BindingOf(mac, Key.Z, KeyModifiers.Meta));
        }

        using var windows = new OpenWindow();
        Assert.Null(BindingOf(windows, Key.Z, KeyModifiers.Control | KeyModifiers.Shift));
        Assert.Same(windows.Vm.RedoSongChangeCommand, BindingOf(windows, Key.Y, KeyModifiers.Control));
    }

    private static System.Windows.Input.ICommand? BindingOf(OpenWindow open, Key key, KeyModifiers modifiers) =>
        Behind(RawBindingOf(open, key, modifiers));

    /// <summary>Undo and redo go through the guard that leaves them to a box.</summary>
    private static System.Windows.Input.ICommand? Behind(System.Windows.Input.ICommand? command) =>
        command is Views.MainWindow.TypingGuard guard ? guard.Target : command;

    private static System.Windows.Input.ICommand? RawBindingOf(OpenWindow open, Key key, KeyModifiers modifiers) =>
        open.Window.KeyBindings.SingleOrDefault(b => b.Gesture.Key == key && b.Gesture.KeyModifiers == modifiers)?.Command;

    private static string? HintOf(OpenWindow open, string button) =>
        EcclesiaCast.Desktop.Controls.ShortcutHint.GetText(open.Named<Avalonia.Controls.StackPanel>("ScreenButtons")
            .Children.OfType<Avalonia.Controls.Button>().First(b => b.Content as string == button));
}
