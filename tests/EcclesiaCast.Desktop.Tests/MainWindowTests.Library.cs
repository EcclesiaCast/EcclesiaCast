using System.Xml.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The songs tab of the library (batch 20a), pressed with a mouse and keys in memory.</summary>
public sealed partial class MainWindowTests
{
    private static SongsTab SongsOf(OpenWindow open) => open.Named<SongsTab>("Songs");

    private static ListBox SongsList(OpenWindow open) => SongsOf(open).FindControl<ListBox>("SongsList")!;

    private static ListBoxItem RowOf(ListBox list, int index)
    {
        Dispatcher.UIThread.RunJobs();
        return (ListBoxItem)list.ContainerFromIndex(index)!;
    }

    /// <summary>The middle of a control, in the window's coordinates.</summary>
    private static Point Middle(OpenWindow open, Visual control) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), open.Window)!.Value;

    private static void Click(OpenWindow open, Visual control, MouseButton button = MouseButton.Left)
    {
        var at = Middle(open, control);
        open.Window.MouseDown(at, button);
        open.Window.MouseUp(at, button);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Typing_cuan_finds_the_song_with_its_accent()
    {
        using var open = new OpenWindow();
        var box = SongsOf(open).FindControl<TextBox>("SongSearchBox")!;

        box.Text = "cuan";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([MainWindowSamples.SongTitle], open.Vm.Songs.Select(s => s.Title));
        Assert.Equal(1, SongsList(open).ItemCount);

        box.Text = "zzzz";
        Dispatcher.UIThread.RunJobs();
        Assert.True(SongsOf(open).FindControl<TextBlock>("NoMatches")!.IsVisible);
    }

    [AvaloniaFact]
    public void One_click_chooses_a_song_and_a_double_click_projects_its_first_slide()
    {
        using var open = new OpenWindow();
        var list = SongsList(open);
        var other = open.Vm.Songs.ToList().FindIndex(s => s.Title == "Renuévame");

        Click(open, RowOf(list, other));
        Assert.Equal("Renuévame", open.Vm.SelectedSong?.Title);
        // The click only chose it: the song on screen is still the one before.
        Assert.StartsWith("Señor", open.Vm.Projection.Slide?.MainText);

        // A second click in the same place, at once: a double click.
        Click(open, RowOf(list, other));
        Assert.StartsWith("Renuévame", open.Vm.Projection.Slide?.MainText);
    }

    [AvaloniaFact]
    public void Enter_on_the_list_of_songs_projects_the_first_slide_and_the_arrows_still_move_the_slides()
    {
        using var open = new OpenWindow();
        var list = SongsList(open);
        var chosen = RowOf(list, list.SelectedIndex);
        Assert.True(chosen.Focus());
        Dispatcher.UIThread.RunJobs();
        open.Vm.ProjectSlideCommand.Execute(open.Vm.Slides[1]);

        Press(open, PhysicalKey.Enter);
        Assert.Equal(0, open.Vm.LiveSlideIndex);

        // The list does not keep ← and → to move its own focus.
        var song = list.SelectedIndex;
        Press(open, PhysicalKey.ArrowRight);
        Assert.Equal(1, open.Vm.LiveSlideIndex);
        Assert.Equal(song, list.SelectedIndex);

        // In the box of the search they move the cursor.
        var box = SongsOf(open).FindControl<TextBox>("SongSearchBox")!;
        box.Text = "cu";
        Dispatcher.UIThread.RunJobs();
        Assert.True(box.Focus());
        box.CaretIndex = 2;
        var live = open.Vm.LiveSlideIndex;
        Press(open, PhysicalKey.ArrowLeft);
        Assert.Equal(live, open.Vm.LiveSlideIndex);
        Assert.Equal(1, box.CaretIndex);
    }

    [AvaloniaFact]
    public void The_right_click_menu_of_a_song_has_the_rows_of_WPF_and_each_one_its_command_over_that_song()
    {
        using var open = new OpenWindow();
        var list = SongsList(open);
        var at = open.Vm.Songs.ToList().FindIndex(s => s.Title == "Sublime gracia");
        var row = RowOf(list, at);

        Click(open, row, MouseButton.Right);

        var menu = row.GetVisualDescendants().OfType<Border>().Select(b => b.ContextMenu).First(m => m is not null)!;
        Assert.True(menu.IsOpen, "El clic derecho no abrió el menú.");
        var rows = menu.Items.OfType<MenuItem>().ToList();
        Assert.Equal(
            ["Editar canción (diseño)", "Editar como texto plano", "Tema de esta canción…",
             "Agregar a la playlist", "Duplicar canción", "Eliminar canción"],
            rows.Select(r => (string)r.Header!));
        Assert.Equal(3, menu.Items.OfType<Separator>().Count());

        var vm = open.Vm;
        System.Windows.Input.ICommand[] commands =
        [
            vm.EditSongDesignForCommand, vm.EditSongTextForCommand, vm.EditSongThemeForCommand,
            vm.AddSongToPlaylistCommand, vm.DuplicateSongCommand, vm.DeleteSongForCommand,
        ];
        for (var i = 0; i < rows.Count; i++)
        {
            Assert.Same(commands[i], rows[i].Command);
            Assert.Same(vm.Songs[at], rows[i].CommandParameter);
        }

        // Pressing a row does it: the song goes to the end of the playlist.
        var before = vm.PlaylistItems.Count;
        rows[3].RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(before + 1, vm.PlaylistItems.Count);
        Assert.Equal("Sublime gracia — John Newton", vm.PlaylistItems[^1].Caption);
    }

    [AvaloniaFact]
    public void The_add_menu_is_built_from_the_shared_rows_with_their_tooltips()
    {
        using var open = new OpenWindow();
        var rows = LibraryMenus.AddSong(open.Vm);

        var menu = MainWindow.MenuOf(rows);

        var items = menu.Items.OfType<MenuItem>().ToList();
        var shared = rows.Where(r => r.Kind == MenuRowKind.Item).ToList();
        Assert.Equal(shared.Select(r => r.Header), items.Select(m => (string)m.Header!));
        Assert.Equal(shared.Select(r => r.ToolTip), items.Select(m => (string?)ToolTip.GetTip(m)));
        Assert.Equal(2, menu.Items.OfType<Separator>().Count());
    }

    [AvaloniaFact]
    public void The_tabs_change_the_library_and_the_red_dot_says_where_the_screen_comes_from()
    {
        using var open = new OpenWindow();
        var songs = open.Named<RadioButton>("SongsTabButton");
        var bible = open.Named<RadioButton>("BibleTabButton");
        Assert.True(songs.IsChecked);
        Assert.True(songs.GetLogicalDescendants().OfType<Avalonia.Controls.Shapes.Ellipse>().Single().IsVisible);
        Assert.False(bible.GetLogicalDescendants().OfType<Avalonia.Controls.Shapes.Ellipse>().Single().IsVisible);

        Click(open, bible);
        Assert.True(open.Vm.IsBibleTabActive);
        Assert.True(bible.IsChecked);
        Assert.False(SongsOf(open).IsVisible);
        Assert.True(open.Named<Panel>("BibleHost").IsVisible);
        // Until their batches, the lists that are left of the test window live
        // there and in the media bar.
        Assert.IsType<ProvisionalLibrary>(Assert.Single(open.Named<Panel>("BibleHost").Children));
        Assert.IsType<ProvisionalMedia>(Assert.Single(open.Named<Panel>("MediaBody").Children));

        Click(open, songs);
        Assert.False(open.Vm.IsBibleTabActive);
        Assert.True(songs.IsChecked);
        Assert.True(SongsOf(open).IsVisible);
    }

    [AvaloniaFact]
    public void The_add_button_loses_its_word_in_a_narrow_panel_and_the_title_folds_it()
    {
        using var open = new OpenWindow();
        var word = SongsOf(open).FindControl<TextBlock>("AddWord")!;
        Assert.True(word.IsVisible);

        open.Named<Grid>("MainArea").ColumnDefinitions[0].Width = new GridLength(220);
        ScreenBenchTests.Settle();
        Assert.False(word.IsVisible);

        Click(open, SongsOf(open).FindControl<TextBlock>("SongsTitle")!);
        Assert.False(open.Named<Panel>("LibraryBody").IsVisible);
    }

    /// <summary>
    /// Every button, text and tooltip of WPF's songs tab and tabs of the
    /// library is in the Mac's.
    /// </summary>
    [AvaloniaFact]
    public void The_songs_tab_has_every_text_of_the_WPF_one()
    {
        var wpf = WpfLibraryTexts();
        Assert.True(wpf.Count >= 15, "No se pudo leer la pestaña Canciones de MainWindow.xaml.");

        using var open = new OpenWindow();
        var panel = open.Named<Border>("LibraryPanel");
        var list = SongsList(open);
        var menu = RowOf(list, 0).GetVisualDescendants().OfType<Border>().Select(b => b.ContextMenu).First(m => m is not null)!;
        var ours = TextsOf(panel).Concat(menu.Items.OfType<MenuItem>().Select(m => (string)m.Header!))
            .Select(Plain).ToHashSet();

        var missing = wpf.Where(t => !ours.Contains(Plain(t))).ToList();
        Assert.True(missing.Count == 0, "Faltan: " + string.Join(" | ", missing));
    }

    /// <summary>Texts, button contents, tooltips and names for screen readers of a tree.</summary>
    private static IEnumerable<string> TextsOf(Control root)
    {
        foreach (var control in root.GetLogicalDescendants().OfType<Control>().Prepend(root))
        {
            if (ToolTip.GetTip(control) is string tip)
                yield return tip;
            if (AutomationProperties.GetName(control) is { Length: > 0 } name)
                yield return name;
            if (control is TextBlock { Text: { } text })
                yield return text;
            // A text written in runs (a sign with its own font) reads as one.
            if (control is TextBlock { Inlines.Count: > 0 } block)
                yield return string.Concat(block.Inlines.OfType<Avalonia.Controls.Documents.Run>().Select(r => r.Text));
            // Buttons, and the choices of a box.
            if (control is ContentControl { Content: string content })
                yield return content;
            // A button written as a sign and a word reads as one text.
            if (control is Button button && button.Content is StackPanel words)
                yield return string.Concat(words.Children.OfType<TextBlock>().Select(t => t.Text));
        }
    }

    /// <summary>The written texts of WPF's tabs of the library and its songs tab.</summary>
    private static List<string> WpfLibraryTexts()
    {
        XNamespace wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var panel = WpfWindow().Descendants(wpf + "Border").First(b => (string?)b.Attribute(x + "Name") == "LibraryPanel");
        var body = panel.Descendants(wpf + "Grid").First(g => (string?)g.Attribute(x + "Name") == "LibraryBody");
        var songs = body.Elements(wpf + "DockPanel").First();
        var header = panel.Element(wpf + "DockPanel")!.Elements(wpf + "DockPanel").First();
        return WrittenTexts(header).Concat(WrittenTexts(songs)).ToList();
    }

    private static XDocument WpfWindow()
    {
        var root = Directory.GetParent(Directory.GetParent(RenderCases.Folder)!.FullName)!.FullName;
        return XDocument.Load(Path.Combine(root, "src", "EcclesiaCast.App", "MainWindow.xaml"));
    }

    /// <summary>
    /// The texts written in the XAML (not the bound ones): Text, Content,
    /// Header, ToolTip and AutomationProperties.Name, and the ones a style or a
    /// trigger sets.
    /// </summary>
    private static IEnumerable<string> WrittenTexts(XElement root)
    {
        string[] names = ["Text", "Content", "Header", "ToolTip", "AutomationProperties.Name"];
        foreach (var element in root.DescendantsAndSelf())
        {
            foreach (var attribute in element.Attributes())
            {
                if (names.Contains(attribute.Name.LocalName) && Written(attribute.Value))
                    yield return attribute.Value;
            }

            if (element.Name.LocalName == "Setter"
                && (string?)element.Attribute("Property") is "Text" or "Content"
                && (string?)element.Attribute("Value") is { } value && Written(value))
                yield return value;
        }
    }

    /// <summary>Written words: not a binding, and not only a sign.</summary>
    private static bool Written(string value) => !value.StartsWith('{') && value.Any(char.IsLetter);
}
