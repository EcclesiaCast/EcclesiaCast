using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using EcclesiaCast.Desktop.Controls;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Shift+F10 and the «Menú» key open the right-click menus, once, as in WPF.</summary>
public sealed partial class MainWindowTests
{
    public static TheoryData<PhysicalKey, RawInputModifiers> MenuKeys => new()
    {
        { PhysicalKey.ContextMenu, RawInputModifiers.None },
        { PhysicalKey.F10, RawInputModifiers.Shift },
    };

    /// <summary>Presses the keys over a row and gives back the menus that opened.</summary>
    private static List<ContextMenu> AskForMenu(OpenWindow open, Control row, PhysicalKey key, RawInputModifiers modifiers,
        Func<ContextMenu?> menu)
    {
        var opened = new List<ContextMenu>();
        using var watch = Avalonia.Controls.MenuBase.OpenedEvent.AddClassHandler<ContextMenu>((shown, _) => opened.Add(shown));
        Assert.True(row.Focus());
        Press(open, key, modifiers);
        if (opened.Count > 0)
        {
            Assert.Same(menu(), opened[0]);
            opened[0].Close();
        }

        return opened;
    }

    private static ContextMenu? VisibleMenuIn(Control row) =>
        row.GetVisualDescendants().OfType<Control>()
            .FirstOrDefault(c => c.ContextMenu is not null && c.IsEffectivelyVisible)?.ContextMenu;

    [AvaloniaTheory]
    [MemberData(nameof(MenuKeys))]
    public void The_menu_keys_open_the_menu_of_the_song_and_of_the_playlist_row(PhysicalKey key, RawInputModifiers modifiers)
    {
        using var open = new OpenWindow();
        var song = RowOf(SongsList(open), 0);
        Assert.Single(AskForMenu(open, song, key, modifiers, () => VisibleMenuIn(song)));

        open.Vm.AddSongToPlaylistCommand.Execute(open.Vm.Songs[0]);
        var list = open.Window.GetVisualDescendants().OfType<ListBox>().Single(l => l.Name == "PlaylistList");
        var item = RowOf(list, 0);
        Assert.Single(AskForMenu(open, item, key, modifiers, () => VisibleMenuIn(item)));
    }

    /// <summary>
    /// With a menu open the keys are its own: Esc used to turn the output off
    /// and leave the menu open, and the arrows moved the slide on the screen.
    /// </summary>
    [AvaloniaFact]
    public void With_a_menu_open_escape_only_closes_it_and_the_arrows_leave_the_screen_alone()
    {
        using var open = new OpenWindow();
        open.Vm.Navigate(1, false);
        Assert.True(open.Vm.IsProjecting);
        var live = open.Vm.Slides.FirstOrDefault(s => s.IsLive);
        Assert.NotNull(live);

        Assert.True(CardOf(open, 1).Focus());
        Press(open, PhysicalKey.F10, RawInputModifiers.Shift);
        var menu = GridOf(open).CardMenu!;
        Assert.True(menu.IsOpen);

        Press(open, PhysicalKey.ArrowRight);
        Press(open, PhysicalKey.ArrowLeft);
        Press(open, PhysicalKey.ArrowRight);
        Assert.Same(live, open.Vm.Slides.FirstOrDefault(s => s.IsLive));

        Press(open, PhysicalKey.Escape);
        Assert.False(menu.IsOpen);
        Assert.True(open.Vm.IsProjecting);
        Assert.True(CardOf(open, 1).IsKeyboardFocusWithin); // the keyboard is back where it was

        // Closed, the keys are the window's again.
        Press(open, PhysicalKey.Escape);
        Assert.False(open.Vm.IsProjecting);
    }

    [AvaloniaTheory]
    [MemberData(nameof(MenuKeys))]
    public void The_menu_keys_open_the_menu_of_a_slide_card(PhysicalKey key, RawInputModifiers modifiers)
    {
        using var open = new OpenWindow();

        Assert.Single(AskForMenu(open, CardOf(open, 1), key, modifiers, () => GridOf(open).CardMenu));
    }
}
