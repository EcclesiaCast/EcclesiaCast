using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using EcclesiaCast.Core.Diagnostics;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The menu of a Mac, up in the system's bar (batch 22b), made in memory from
/// the rows of the window's menu. That it really shows up there is only seen
/// on a Mac.
/// </summary>
public sealed partial class MainWindowTests
{
    /// <summary>A row as both menus have it: where it hangs, what it says, its key, if it ticks.</summary>
    private sealed record MenuLine(string Path, string Header, string? Gesture, bool Ticks);

    private static readonly MenuRequest[] ProgramMenuRows = [MenuRequest.About, MenuRequest.Settings, MenuRequest.Exit];

    private static IEnumerable<MenuLine> LinesOf(string path, IEnumerable<object?> items)
    {
        foreach (var item in items.OfType<MenuItem>())
        {
            if (item.Tag is MenuRequest request && ProgramMenuRows.Contains(request))
                continue;

            var header = MacMenuBar.Plain(item.Header);
            yield return new(path, header, item.InputGesture?.ToString(), item.ToggleType == MenuItemToggleType.CheckBox);
            foreach (var inside in LinesOf(path + "/" + header, item.Items))
                yield return inside;
        }
    }

    private static IEnumerable<MenuLine> LinesOf(string path, NativeMenu menu)
    {
        foreach (var item in RowsOf(menu))
        {
            var header = item.Header ?? string.Empty;
            yield return new(path, header, item.Gesture?.ToString(), item.ToggleType == MenuItemToggleType.CheckBox);
            if (item.Menu is { } inside)
            {
                foreach (var line in LinesOf(path + "/" + header, inside))
                    yield return line;
            }
        }
    }

    /// <summary>The rows of a menu of the bar, without its lines (a line is a row named «-» there).</summary>
    private static List<NativeMenuItem> RowsOf(NativeMenu menu) =>
        [.. menu.Items.OfType<NativeMenuItem>().Where(i => i is not NativeMenuItemSeparator)];

    /// <summary>
    /// What the Mac does when a row of its bar is chosen: Avalonia raises the
    /// row's Click from inside (it is not public, so it is reached here).
    /// </summary>
    private static void Press(NativeMenuItem row)
    {
        var methods = typeof(NativeMenuItem).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var raise = methods.FirstOrDefault(m => m.Name.EndsWith("RaiseClicked", StringComparison.Ordinal) && m.GetParameters().Length == 0)
            ?? methods.FirstOrDefault(m => m.Name.EndsWith("RaiseClick", StringComparison.Ordinal) && m.GetParameters().Length == 0)
            ?? throw new InvalidOperationException("NativeMenuItem: "
                + string.Join(", ", methods.Where(m => m.Name.Contains("Click", StringComparison.Ordinal)).Select(m => m.Name)));
        raise.Invoke(row, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static NativeMenuItem Top(MacMenuBar bar, string header) =>
        RowsOf(bar.WindowMenu).Single(i => i.Header == header);

    private static NativeMenuItem RowOf(NativeMenuItem top, string header) =>
        RowsOf(top.Menu!).Single(i => i.Header == header);

    [AvaloniaFact]
    public void On_Windows_the_menu_stays_in_the_window()
    {
        using var open = new OpenWindow();

        Assert.Null(open.Window.MacMenu);
        Assert.True(open.Menu.IsVisible);
        Assert.Null(NativeMenu.GetMenu(open.Window));
    }

    [AvaloniaFact]
    public void On_a_Mac_the_menu_goes_up_and_leaves_the_window()
    {
        using var open = new OpenWindow(mac: true);

        var bar = open.Window.MacMenu;
        Assert.NotNull(bar);
        Assert.False(open.Menu.IsVisible);
        Assert.Same(bar.WindowMenu, NativeMenu.GetMenu(open.Window));
    }

    [AvaloniaFact]
    public void The_bar_of_the_Mac_has_every_row_of_the_window_with_its_key_and_tick()
    {
        using var open = new OpenWindow(mac: true);
        var bar = open.Window.MacMenu!;
        // The rows that come and go (the tutorials) as they are when Ayuda opens.
        bar.Opening(Top(bar, "Ayuda"));

        var window = LinesOf(string.Empty, open.Menu.MenuBar.Items).ToList();
        var mac = LinesOf(string.Empty, bar.WindowMenu).ToList();

        Assert.True(window.Count > 60, "No se pudo leer el menú de la ventana.");
        Assert.Equal(window, mac);
        Assert.Equal(
            new[] { "Archivo", "Edición", "Canciones", "Biblias", "Fondos", "Ver", "Proyección", "Transmisión", "Ayuda" },
            RowsOf(bar.WindowMenu).Select(i => i.Header));
        // The keys are the rows' own (⌘K, ⌘1… on a Mac, by OnPlatform in MainMenu.axaml).
        Assert.Contains(mac, l => l.Header == "Buscar en todo" && l.Gesture is not null);
        Assert.Contains(mac, l => l.Header == "Black" && l.Gesture is not null);
        // The tutorials are there, read from Ayuda as it opened.
        Assert.True(RowsOf(RowOf(Top(bar, "Ayuda"), "Tutoriales").Menu!).Count > 5);
    }

    [AvaloniaFact]
    public void The_program_s_menu_has_about_settings_and_quit_and_they_are_nowhere_else()
    {
        using var open = new OpenWindow(mac: true);
        var bar = open.Window.MacMenu!;

        var rows = RowsOf(bar.ProgramMenu);
        Assert.Equal(new[] { "Acerca de EcclesiaCast", "Ajustes…", SystemTexts.MacQuitRow }, rows.Select(r => r.Header));
        Assert.Equal(open.Menu.Row(MenuRequest.Settings)!.InputGesture, rows[1].Gesture);
        Assert.Equal(new KeyGesture(Key.Q, KeyModifiers.Meta), rows[2].Gesture);
        Assert.IsType<NativeMenuItemSeparator>(bar.ProgramMenu.Items[2]);

        var elsewhere = LinesOf(string.Empty, bar.WindowMenu).Select(l => l.Header).ToList();
        Assert.DoesNotContain("Salir", elsewhere);
        Assert.DoesNotContain("Ajustes…", elsewhere);
        Assert.DoesNotContain("Acerca de EcclesiaCast", elsewhere);
        // Archivo keeps its three rows (save, restore, missing files), without a loose line under them.
        Assert.Equal(3,Top(bar, "Archivo").Menu!.Items.Count);
    }

    [AvaloniaFact]
    public void The_Mac_offers_the_search_of_updates_and_a_program_that_does_not_update_itself_does_not()
    {
        // The Mac updates itself since batch 25: the two rows are in its
        // menu bar, as in Windows' Ayuda.
        using (var mac = new OpenWindow(mac: true))
        {
            var bar = mac.Window.MacMenu!;
            var ayuda = Top(bar, "Ayuda");
            bar.Opening(ayuda);

            Assert.True(RowOf(ayuda, "Buscar actualizaciones…").IsVisible);
            Assert.True(RowOf(ayuda, "Buscar actualizaciones al abrir").IsVisible);
            Assert.All(WindowRows(mac, "Buscar actualizaciones"), row => Assert.True(row.IsVisible));
        }

        // Where the program does not update itself (the Avalonia program on
        // Windows), «Buscar actualizaciones…» would say «Buscando…» and then
        // nothing: the rows are not there.
        using var windows = new OpenWindow(platform: new WithoutFeature(Feature.Updates));
        Assert.Equal(2, WindowRows(windows, "Buscar actualizaciones").Count);
        Assert.All(WindowRows(windows, "Buscar actualizaciones"), row => Assert.False(row.IsVisible));
    }

    [AvaloniaFact]
    public void The_new_version_button_shows_only_while_a_version_is_waiting()
    {
        using (var mac = new OpenWindow(mac: true))
        {
            var button = mac.Named<Button>("UpdateAvailableButton");
            Assert.False(button.IsVisible);

            mac.Vm.HasUpdate = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(button.IsVisible);
            Assert.Equal(Presentation.Strings.Textos.Actualizar_Boton, button.Content);
            Assert.Same(mac.Vm.ShowUpdateCommand, button.Command);
        }

        // On Windows it goes in the row of the menu, as WPF's.
        using var windows = new OpenWindow();
        Assert.Same(windows.Named<Panel>("MenuRow"), windows.Named<Button>("UpdateAvailableButton").Parent);
    }

    [AvaloniaFact]
    public void Seguir_la_cancion_is_offered_only_where_the_system_can_listen()
    {
        // Its hidden file is there, but the Mac cannot listen yet: the row
        // would open a window whose listener does nothing.
        using (var mac = new OpenWindow(mac: true, hiddenFeature: HiddenFeatures.FollowTheSong))
        {
            Assert.True(mac.Vm.IsListeningAvailable);
            Assert.False(mac.Menu.Row(MenuRequest.Listening)!.IsVisible);
        }

        using (var windows = new OpenWindow(hiddenFeature: HiddenFeatures.FollowTheSong))
            Assert.True(windows.Menu.Row(MenuRequest.Listening)!.IsVisible);

        // Without its file, nowhere (as before).
        using var hidden = new OpenWindow();
        Assert.False(hidden.Menu.Row(MenuRequest.Listening)!.IsVisible);
    }

    /// <summary>The rows of the window's menu whose words start with <paramref name="start"/>.</summary>
    private static List<MenuItem> WindowRows(OpenWindow open, string start) =>
        [.. open.Menu.MenuBar.Items.OfType<MenuItem>()
            .SelectMany(top => top.Items.OfType<MenuItem>())
            .Where(row => MacMenuBar.Plain(row.Header).StartsWith(start, StringComparison.Ordinal))];

    [AvaloniaFact]
    public void A_row_up_in_the_bar_does_what_the_row_of_the_window_does()
    {
        using var open = new OpenWindow(mac: true);
        var dialogs = new RecordingDialogs();
        open.Window.AttachDialogs(dialogs);
        var bar = open.Window.MacMenu!;
        var closed = false;
        open.Window.Closed += (_, _) => closed = true;
        var program = RowsOf(bar.ProgramMenu);

        // A request of the window (OnMenuRow), from the program's menu and from Proyección.
        Press(program[0]);
        Press(program[1]);
        Press(RowOf(Top(bar, "Proyección"), "Transiciones…"));
        Assert.Equal(new[] { "Acerca de", "Ajustes", "Transiciones" }, dialogs.Asked);

        // A command of the view model.
        Assert.False(open.Vm.IsBlackActive);
        Assert.True(RowOf(Top(bar, "Proyección"), "Black").IsEnabled);
        Press(RowOf(Top(bar, "Proyección"), "Black"));
        Assert.True(open.Vm.IsBlackActive);

        // A row that ticks and is bound to the view model.
        var low = open.Vm.IsLowPerformance;
        Press(RowOf(Top(bar, "Ver"), "Modo de bajo rendimiento"));
        Assert.Equal(!low, open.Vm.IsLowPerformance);

        // «Salir de EcclesiaCast» asks as closing the window does, then closes.
        Press(program[2]);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Al cerrar", dialogs.Asked.Last());
        Assert.True(closed);
    }

    [AvaloniaFact]
    public void The_ticks_of_Ver_are_read_again_when_the_system_opens_it()
    {
        using var open = new OpenWindow(mac: true);
        var bar = open.Window.MacMenu!;
        var view = Top(bar, "Ver");
        const string libraryRight = "Canciones y playlist a la derecha";
        bar.Opening(view);
        var before = RowOf(view, libraryRight).IsChecked;

        Press(RowOf(view, libraryRight));
        bar.Opening(view);

        Assert.Equal(!before, RowOf(view, libraryRight).IsChecked);
        Assert.Equal(open.Window.Layout.IsOn(Presentation.Services.MainWindowSettings.MirroredKey),
            RowOf(view, libraryRight).IsChecked);
        // One of the two layouts, ticked as in the window.
        Assert.NotEqual(RowOf(view, "Diseño de aprendizaje (con atajos a la vista)").IsChecked,
            RowOf(view, "Diseño avanzado (menos texto, sin atajos)").IsChecked);
    }

    [AvaloniaFact]
    public void The_countdown_row_says_what_the_window_s_says()
    {
        using var open = new OpenWindow(mac: true);
        var bar = open.Window.MacMenu!;

        Assert.Contains(RowsOf(Top(bar, "Proyección").Menu!), r => r.Header == "Cuenta regresiva…");
    }

    /// <summary>
    /// ⌘Q or «Salir» of the Dock (a request to end the program, batch 22b,
    /// point 8): it asks once, a second one while it asks opens nothing more,
    /// and then the window closes.
    /// </summary>
    [AvaloniaFact]
    public void Quitting_the_program_asks_like_closing_the_window_and_only_once()
    {
        using var open = new OpenWindow(mac: true);
        var dialogs = new RecordingDialogs();
        open.Window.AttachDialogs(dialogs);
        var closed = false;
        open.Window.Closed += (_, _) => closed = true;
        bool? heldWhileAsking = null;
        dialogs.WhileAsking = () => heldWhileAsking = open.Window.HoldQuit(systemEnding: false);

        var held = open.Window.HoldQuit(systemEnding: false);
        Assert.True(held);
        Assert.False(closed);

        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        Assert.True(heldWhileAsking);
        Assert.Equal(new[] { "Al cerrar" }, dialogs.Asked);
        Assert.True(closed);
        // Once closed, it no longer holds anything up.
        Assert.False(open.Window.HoldQuit(systemEnding: false));
    }

    [AvaloniaFact]
    public void The_system_shutting_down_is_not_held_and_nobody_is_asked()
    {
        using var open = new OpenWindow(mac: true);
        var dialogs = new RecordingDialogs();
        open.Window.AttachDialogs(dialogs);

        Assert.False(open.Window.HoldQuit(systemEnding: true));
        Dispatcher.UIThread.RunJobs();

        Assert.Empty(dialogs.Asked);
        Assert.True(open.Window.IsVisible);
    }

    /// <summary>A click on the icon of the Dock (batch 22b, point 11).</summary>
    [AvaloniaFact]
    public void The_Dock_brings_back_a_minimized_window_as_it_was()
    {
        using var open = new OpenWindow(mac: true);
        open.Window.WindowState = WindowState.Maximized;
        open.Window.WindowState = WindowState.Minimized;
        Dispatcher.UIThread.RunJobs();

        open.Window.ComeBackFromDock();
        Assert.Equal(WindowState.Maximized, open.Window.WindowState);

        open.Window.WindowState = WindowState.Normal;
        open.Window.WindowState = WindowState.Minimized;
        open.Window.ComeBackFromDock();
        Assert.Equal(WindowState.Normal, open.Window.WindowState);

        // Not minimized: it stays as it is.
        open.Window.ComeBackFromDock();
        Assert.Equal(WindowState.Normal, open.Window.WindowState);
    }

    [AvaloniaFact]
    public void Avalonia_still_says_whether_the_system_is_ending()
    {
        // If an update of Avalonia takes it away, every request would count as
        // the system ending (never held up) and the Dock's «Salir» would not ask.
        Assert.True(Services.SystemEnding.CanTell);
        var request = new Avalonia.Controls.ApplicationLifetimes.ShutdownRequestedEventArgs();
        Assert.False(Services.SystemEnding.Of(request, onWindows: false));
        // On Windows it is the installer of an update or a log-off, which Avalonia
        // does not tell from «Salir»: holding it would leave the update stuck.
        Assert.True(Services.SystemEnding.Of(request, onWindows: true));
    }

    [AvaloniaFact]
    public void While_a_dialog_waits_the_program_s_menu_takes_nothing()
    {
        using var open = new OpenWindow(mac: true);
        var bar = open.Window.MacMenu!;
        bool[]? enabledWhileWaiting = null;
        var dialog = new Window();
        dialog.Opened += (_, _) =>
        {
            bar.ProgramMenuOpening();
            enabledWhileWaiting = [.. RowsOf(bar.ProgramMenu).Select(i => i.IsEnabled)];
            Dispatcher.UIThread.Post(dialog.Close);
        };

        Views.Modal.Run(dialog);
        bar.ProgramMenuOpening();

        Assert.Equal(new[] { false, false, false }, enabledWhileWaiting);
        Assert.All(RowsOf(bar.ProgramMenu), i => Assert.True(i.IsEnabled));
    }
}
