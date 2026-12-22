using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Playlists;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The playlist (batch 20a), pressed with a mouse and keys in memory.</summary>
public sealed partial class MainWindowTests
{
    private static PlaylistBlock PlaylistOf(OpenWindow open) => open.Named<PlaylistBlock>("Playlist");

    private static ListBox PlaylistList(OpenWindow open) => PlaylistOf(open).FindControl<ListBox>("PlaylistList")!;

    private static IEnumerable<PlaylistItemType> Types(OpenWindow open) => open.Vm.PlaylistItems.Select(i => i.Type);

    [AvaloniaFact]
    public void The_playlist_shows_the_one_in_use_with_the_sign_of_each_kind_of_row()
    {
        using var open = new OpenWindow();
        var picker = PlaylistOf(open).FindControl<ComboBox>("PlaylistPicker")!;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2, picker.ItemCount);
        Assert.Equal(MainWindowSamples.PlaylistName, ((Playlist)picker.SelectedItem!).Name);
        Assert.Equal(
            [PlaylistItemType.Song, PlaylistItemType.BiblePassage, PlaylistItemType.Media, PlaylistItemType.Presentation],
            Types(open));

        string[] signs = ["SongKind", "PassageKind", "MediaKind", "PresentationKind"];
        for (var i = 0; i < signs.Length; i++)
        {
            var row = RowOf(PlaylistList(open), i);
            var shown = row.GetVisualDescendants().OfType<PathIcon>().Where(p => p.IsVisible).ToList();
            Assert.Equal([signs[i]], shown.Select(p => p.Name));
            Assert.NotNull(shown[0].Data);
            Assert.Contains(open.Vm.PlaylistItems[i].Caption,
                row.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
        }

        Assert.False(PlaylistOf(open).FindControl<TextBlock>("PlaylistEmpty")!.IsVisible);

        picker.SelectedItem = open.Vm.Playlists.Single(p => p.Name == MainWindowSamples.EmptyPlaylistName);
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(open.Vm.PlaylistItems);
        Assert.True(PlaylistOf(open).FindControl<TextBlock>("PlaylistEmpty")!.IsVisible);
    }

    [AvaloniaFact]
    public void One_click_on_a_playlist_row_opens_it_and_a_double_click_projects_it()
    {
        using var open = new OpenWindow();
        // With the Bible in its own section the wide library folds the playlist (as in WPF).
        open.Vm.IsBibleSection = false;
        var passage = open.Vm.PlaylistItems[1];

        Click(open, RowOf(PlaylistList(open), 1));
        Assert.Equal(passage.Caption, open.Vm.SelectedPlaylistItem?.Caption);
        Assert.True(open.Vm.IsBibleTabActive);
        // Only opened: the song is still on the screen.
        Assert.StartsWith("Señor", open.Vm.Projection.Slide?.MainText);

        ClickAgain(open, RowOf(PlaylistList(open), 1));
        Assert.Contains("Porque de tal manera", open.Vm.Projection.Slide?.MainText);
    }

    [AvaloniaFact]
    public void Enter_on_a_playlist_row_projects_it()
    {
        using var open = new OpenWindow();
        var list = PlaylistList(open);
        open.Vm.SelectedPlaylistItem = open.Vm.PlaylistItems[1];
        Assert.True(RowOf(list, 1).Focus());
        Dispatcher.UIThread.RunJobs();
        Assert.StartsWith("Señor", open.Vm.Projection.Slide?.MainText);

        Press(open, PhysicalKey.Enter);

        Assert.Contains("Porque de tal manera", open.Vm.Projection.Slide?.MainText);
    }

    [AvaloniaFact]
    public void Delete_removes_the_row_and_leaves_the_one_in_its_place_ready_for_the_next_press()
    {
        using var open = new OpenWindow();
        // With the Bible in its own section the wide library folds the playlist (as in WPF).
        open.Vm.IsBibleSection = false;
        var list = PlaylistList(open);
        Click(open, RowOf(list, 1));

        void Removed(params PlaylistItemType[] left)
        {
            Press(open, PhysicalKey.Delete);
            Assert.Equal(left, Types(open));
        }

        void Chosen(int index)
        {
            Assert.Equal(index, list.SelectedIndex);
            Assert.Same(RowOf(list, index), open.Window.FocusManager!.GetFocusedElement());
        }

        Removed(PlaylistItemType.Song, PlaylistItemType.Media, PlaylistItemType.Presentation);
        Chosen(1);
        Removed(PlaylistItemType.Song, PlaylistItemType.Presentation);
        Chosen(1);
        // The last one: the one above takes the choice.
        Removed(PlaylistItemType.Song);
        Chosen(0);
        Removed();
        Assert.True(PlaylistOf(open).FindControl<TextBlock>("PlaylistEmpty")!.IsVisible);

        // It was written down: the program reads it again like that.
        Assert.Empty(open.Sample.Build().PlaylistItems);
    }

    [AvaloniaFact]
    public void The_right_click_menu_of_a_playlist_row_moves_it_and_takes_it_out()
    {
        using var open = new OpenWindow();
        var list = PlaylistList(open);
        var row = RowOf(list, 2);

        Click(open, row, MouseButton.Right);

        var menu = row.GetVisualDescendants().OfType<Border>().Select(b => b.ContextMenu).First(m => m is not null)!;
        Assert.True(menu.IsOpen, "El clic derecho no abrió el menú.");
        var rows = menu.Items.OfType<MenuItem>().ToList();
        Assert.Equal(["Subir", "Bajar", "Quitar de la playlist"], rows.Select(r => (string)r.Header!));
        Assert.Single(menu.Items.OfType<Separator>());
        var vm = open.Vm;
        Assert.Same(vm.MovePlaylistItemUpCommand, rows[0].Command);
        Assert.Same(vm.MovePlaylistItemDownCommand, rows[1].Command);
        Assert.Same(vm.RemovePlaylistItemCommand, rows[2].Command);
        Assert.All(rows, r => Assert.Same(vm.PlaylistItems[2], r.CommandParameter));
        // The right click does not open the item.
        Assert.StartsWith("Señor", vm.Projection.Slide?.MainText);

        rows[0].RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(
            [PlaylistItemType.Song, PlaylistItemType.Media, PlaylistItemType.BiblePassage, PlaylistItemType.Presentation],
            Types(open));
    }

    [AvaloniaFact]
    public void The_playlist_buttons_have_their_commands_and_stay_when_it_folds()
    {
        using var open = new OpenWindow();
        var buttons = open.Named<StackPanel>("PlaylistTools").Children.OfType<Button>().ToList();

        var vm = open.Vm;
        Assert.Equal(
            [vm.NewPlaylistCommand, vm.RenamePlaylistCommand, vm.DuplicatePlaylistCommand, vm.DeletePlaylistCommand],
            buttons.Select(b => b.Command));

        Click(open, open.Named<TextBlock>("PlaylistTitle"));

        Assert.False(open.Named<Panel>("PlaylistBody").IsVisible);
        Assert.True(open.Named<StackPanel>("PlaylistTools").IsEffectivelyVisible);
    }

    /// <summary>Every button, text, tooltip and menu row of WPF's playlist is in the Mac's.</summary>
    [AvaloniaFact]
    public void The_playlist_has_every_text_of_the_WPF_one()
    {
        XNamespace wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var panel = WpfWindow().Descendants(wpf + "Border").First(b => (string?)b.Attribute(x + "Name") == "PlaylistPanel");
        var theirs = WrittenTexts(panel).ToList();
        Assert.True(theirs.Count >= 12, "No se pudo leer la playlist de MainWindow.xaml.");

        using var open = new OpenWindow();
        var menu = RowOf(PlaylistList(open), 0)
            .GetVisualDescendants().OfType<Border>().Select(b => b.ContextMenu).First(m => m is not null)!;
        var ours = TextsOf(open.Named<Border>("PlaylistPanel"))
            .Concat(menu.Items.OfType<MenuItem>().Select(m => (string)m.Header!))
            .Select(Plain).ToHashSet();

        var missing = theirs.Where(t => !ours.Contains(Plain(t)) && !MacPending.Has(t)).ToList();
        Assert.True(missing.Count == 0, "Faltan: " + string.Join(" | ", missing));
    }
}
