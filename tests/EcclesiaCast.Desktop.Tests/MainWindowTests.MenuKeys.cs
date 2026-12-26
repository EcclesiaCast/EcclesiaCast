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

    [AvaloniaTheory]
    [MemberData(nameof(MenuKeys))]
    public void The_menu_keys_open_the_menu_of_a_slide_card(PhysicalKey key, RawInputModifiers modifiers)
    {
        using var open = new OpenWindow();

        Assert.Single(AskForMenu(open, CardOf(open, 1), key, modifiers, () => GridOf(open).CardMenu));
    }
}
