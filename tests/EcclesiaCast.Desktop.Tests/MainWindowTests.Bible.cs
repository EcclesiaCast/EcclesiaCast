using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The Bible tab (batch 21a): its keys, its history, ⌘+click and its texts, against WPF's.</summary>
public sealed partial class MainWindowTests
{
    private static BibleTab BibleOf(OpenWindow open) => open.Named<BibleTab>("Bible");

    private static T InBible<T>(OpenWindow open, string name) where T : Control =>
        BibleOf(open).FindControl<T>(name)!;

    /// <summary>The window on the Bible tab, with the focus in the box of the citation.</summary>
    private static TextBox OpenBibleBox(OpenWindow open, string text = "")
    {
        open.Vm.ShowBibleTabCommand.Execute(null);
        ScreenBenchTests.Settle();
        var box = InBible<TextBox>(open, "BibleQueryBox");
        open.Vm.BibleQuery = text;
        box.Focus();
        Dispatcher.UIThread.RunJobs();
        return box;
    }

    private static string LiveLabel(OpenWindow open) => open.Vm.Slides[open.Vm.LiveSlideIndex].Label;

    /// <summary>The chapter open (Juan 3) with its first verse on the screen, the focus on the window.</summary>
    private static void ReadJohnThree(OpenWindow open, bool section)
    {
        open.Vm.ShowBibleTabCommand.Execute(null);
        open.Vm.IsBibleSection = section;
        MainWindowSamples.ChooseJohnThree(open.Vm);
        open.Vm.ProjectSlideCommand.Execute(open.Vm.Slides.First(s => s.Label == "3:16"));
        open.Window.Focus();
        ScreenBenchTests.Settle();
        Assert.Equal("3:16", LiveLabel(open));
    }

    [AvaloniaFact]
    public void Up_and_down_change_verse_only_while_the_chapter_is_read()
    {
        using var open = new OpenWindow();
        ReadJohnThree(open, section: true);
        Assert.True(open.Vm.IsBibleReading);

        Press(open, PhysicalKey.ArrowDown);
        Assert.Equal("3:17", LiveLabel(open));
        Press(open, PhysicalKey.ArrowDown);
        Assert.Equal("3:18", LiveLabel(open));
        Press(open, PhysicalKey.ArrowUp);
        Assert.Equal("3:17", LiveLabel(open));
        // As ← and →: no extra Shift or ⌘.
        Press(open, PhysicalKey.ArrowDown, RawInputModifiers.Shift);
        Assert.Equal("3:17", LiveLabel(open));

        using var cards = new OpenWindow();
        ReadJohnThree(cards, section: false);
        Assert.False(cards.Vm.IsBibleReading);
        Press(cards, PhysicalKey.ArrowDown);
        Press(cards, PhysicalKey.ArrowUp);
        Assert.Equal("3:16", LiveLabel(cards));
        Press(cards, PhysicalKey.ArrowRight);
        Assert.Equal("3:17", LiveLabel(cards));
    }

    [AvaloniaFact]
    public void Up_and_down_stay_with_a_box_that_has_the_focus()
    {
        using var open = new OpenWindow();
        ReadJohnThree(open, section: true);
        var box = InBible<TextBox>(open, "BibleQueryBox");
        box.Focus();
        Dispatcher.UIThread.RunJobs();

        Press(open, PhysicalKey.ArrowDown);

        Assert.Equal("3:16", LiveLabel(open));
    }

    /// <summary>
    /// ↑ and ↓ stay with whatever moves its own focus with them: the right-click
    /// menu (a MenuBase, not a Menu) and any selector, tabs too; a button leaves them to the verses.
    /// </summary>
    [AvaloniaFact]
    public void Up_and_down_stay_with_menus_and_selectors()
    {
        Assert.True(MainWindow.OwnsVerticalArrows(new ContextMenu()));
        Assert.True(MainWindow.OwnsVerticalArrows(new TabControl()));
        Assert.True(MainWindow.OwnsVerticalArrows(new ComboBox()));
        Assert.True(MainWindow.OwnsVerticalArrows(new TextBox()));
        Assert.False(MainWindow.OwnsVerticalArrows(new Button()));
        Assert.False(MainWindow.OwnsVerticalArrows(null));
    }

    [AvaloniaFact]
    public void The_button_over_the_verses_switches_between_reading_and_cards()
    {
        using var open = new OpenWindow();
        ReadJohnThree(open, section: true);
        var slides = open.Named<SlidesBlock>("SlideView");
        var button = slides.FindControl<Button>("BibleSectionButton")!;
        var reading = slides.FindControl<StackPanel>("ReadingFace")!;
        var cards = slides.FindControl<StackPanel>("CardsFace")!;

        // It says how the middle looks now.
        Assert.True(reading.IsEffectivelyVisible);
        Assert.False(cards.IsEffectivelyVisible);
        Assert.Equal("Cambiar cómo se ven los versículos", Avalonia.Automation.AutomationProperties.GetName(button));

        button.Command!.Execute(null);
        ScreenBenchTests.Settle();

        Assert.False(open.Vm.IsBibleSection);
        Assert.False(reading.IsEffectivelyVisible);
        Assert.True(cards.IsEffectivelyVisible);

        button.Command!.Execute(null);
        Assert.True(open.Vm.IsBibleSection);
    }

    [AvaloniaFact]
    public void The_grid_of_verses_steps_aside_only_when_asked_and_with_the_chapter_in_reading()
    {
        using var open = new OpenWindow();
        open.Vm.ShowBibleTabCommand.Execute(null);
        open.Vm.IsBibleSection = true;
        if (!open.Vm.IsBibleGridView)
            open.Vm.ToggleBibleViewCommand.Execute(null);
        open.Vm.BibleChaptersOpen = true;
        MainWindowSamples.ChooseJohnThree(open.Vm);
        ScreenBenchTests.Settle();

        var verses = InBible<DockPanel>(open, "VersesPane");
        var chapters = InBible<DockPanel>(open, "ChaptersPane");
        Assert.True(verses.IsVisible);
        Assert.Equal(1, Grid.GetColumnSpan(chapters));

        open.Vm.HideBibleNumberGrids = true;
        Assert.False(verses.IsVisible);
        Assert.Equal(3, Grid.GetColumnSpan(chapters));

        // Without the reading the grid is needed again.
        open.Vm.IsBibleSection = false;
        Assert.True(verses.IsVisible);
        Assert.Equal(1, Grid.GetColumnSpan(chapters));
    }

    /// <summary>The row of a book in the list: the coloured border its template draws.</summary>
    private static Border BookRow(OpenWindow open, int number)
    {
        var list = InBible<ListBox>(open, "BooksList");
        var index = open.Vm.BibleBooksAvailable.ToList().FindIndex(b => b.Number == number);
        Assert.True(index >= 0);
        return Assert.IsType<Border>(list.ContainerFromIndex(index)!.GetVisualDescendants().OfType<Border>()
            .First(b => b.BorderThickness.Left == 3));
    }

    [AvaloniaFact]
    public void The_books_in_the_list_take_the_colour_of_their_group_when_asked()
    {
        using var open = new OpenWindow();
        open.Vm.ShowBibleTabCommand.Execute(null);
        open.Vm.IsBibleSection = false;
        ScreenBenchTests.Settle();

        // Genesis (the Law) and John (the Gospels): two groups, two colours; off, none.
        Assert.Equal(Colors.Transparent, ((ISolidColorBrush)BookRow(open, 1).Background!).Color);
        Assert.False(open.Vm.IsBibleListColored);

        open.Vm.IsBibleListColored = true;
        ScreenBenchTests.Settle();

        var law = BookRow(open, 1);
        var gospels = BookRow(open, 43);
        var lawColor = Avalonia.Media.Color.Parse(EcclesiaCast.Core.Bible.BibleBookGroups.ColorHex(EcclesiaCast.Core.Bible.BibleBookGroups.GroupOf(1)));
        Assert.Equal(lawColor, ((ISolidColorBrush)law.BorderBrush!).Color);
        Assert.Equal(0x30, ((ISolidColorBrush)law.Background!).Color.A);
        Assert.NotEqual(((ISolidColorBrush)law.BorderBrush!).Color, ((ISolidColorBrush)gospels.BorderBrush!).Color);
    }

    [AvaloniaFact]
    public void Enter_in_the_box_projects_the_verse_and_leaves_the_caret_at_the_end()
    {
        using var open = new OpenWindow();
        var box = OpenBibleBox(open, "juan 3 17");

        Press(open, PhysicalKey.Enter);

        Assert.Equal("3:17", LiveLabel(open));
        Assert.Equal(box.Text!.Length, box.CaretIndex);
        Assert.True(open.Vm.ArrowsDriveSlidesFromSearch);
    }

    [AvaloniaFact]
    public void Down_in_the_empty_box_opens_the_history_and_with_text_it_does_not()
    {
        using var open = new OpenWindow();
        OpenBibleBox(open, "juan");
        var popup = InBible<Popup>(open, "BibleHistoryPopup");

        Press(open, PhysicalKey.ArrowDown);
        Assert.False(popup.IsOpen);

        open.Vm.BibleQuery = string.Empty;
        Press(open, PhysicalKey.ArrowDown, RawInputModifiers.Shift);
        Assert.False(popup.IsOpen);

        Press(open, PhysicalKey.ArrowDown);
        Assert.True(popup.IsOpen);
        popup.IsOpen = false;
    }

    [AvaloniaFact]
    public void The_history_opens_on_the_newest_entry_Esc_closes_it_and_Enter_projects()
    {
        using var open = new OpenWindow();
        var wasProjecting = open.Vm.IsProjecting;
        OpenBibleBox(open);
        var popup = InBible<Popup>(open, "BibleHistoryPopup");
        var list = InBible<ListBox>(open, "HistoryListBox");

        Press(open, PhysicalKey.ArrowDown);
        Assert.True(popup.IsOpen);
        Assert.Equal(0, list.SelectedIndex);
        Assert.True(list.ContainerFromIndex(0)!.IsFocused);

        // Esc is the box's here: the output stays.
        Press(open, PhysicalKey.Escape);
        Assert.False(popup.IsOpen);
        Assert.Equal(wasProjecting, open.Vm.IsProjecting);
        Assert.True(InBible<TextBox>(open, "BibleQueryBox").IsFocused);

        Press(open, PhysicalKey.ArrowDown);
        Press(open, PhysicalKey.ArrowDown);
        Assert.Equal(1, list.SelectedIndex);
        var entry = (BibleHistoryEntry)list.SelectedItem!;
        Press(open, PhysicalKey.Enter);

        Assert.False(popup.IsOpen);
        Assert.Equal(entry.BookNumber, open.Vm.SelectedBibleBook!.Number);
        Assert.Equal($"{entry.Chapter}:{entry.VerseStart}", LiveLabel(open));
    }

    [AvaloniaFact]
    public void One_click_on_the_history_opens_the_chapter_and_a_double_click_projects()
    {
        using var open = new OpenWindow();
        OpenBibleBox(open);
        var popup = InBible<Popup>(open, "BibleHistoryPopup");
        Click(open, InBible<Button>(open, "BibleHistoryButton"));
        Assert.True(popup.IsOpen);
        ScreenBenchTests.Settle();
        var list = InBible<ListBox>(open, "HistoryListBox");
        var row = RowOf(list, 1);
        var entry = (BibleHistoryEntry)row.DataContext!;

        var root = TopLevel.GetTopLevel(row)!;
        var at = row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height / 2), root)!.Value;
        root.MouseDown(at, MouseButton.Left);
        root.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(entry.BookNumber, open.Vm.SelectedBibleBook!.Number);
        // The chapter is in the grid with its verse marked, not on the air.
        Assert.True(open.Vm.LiveSlideIndex < 0);
        Assert.Equal($"{entry.Chapter}:{entry.VerseStart}", open.Vm.Slides[open.Vm.PreviewSlideIndex].Label);
        Assert.True(popup.IsOpen);

        root.MouseDown(at, MouseButton.Left);
        root.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.False(popup.IsOpen);
        Assert.Equal($"{entry.Chapter}:{entry.VerseStart}", LiveLabel(open));
    }

    /// <summary>
    /// In WPF a click on 🕘 with the history open closed it and opened it again
    /// at once (the 250 ms of MainWindow.xaml.cs). Avalonia's popup takes the
    /// press that closes it: the button never sees it, and no wait is needed.
    /// </summary>
    [AvaloniaFact]
    public void A_click_on_the_clock_with_the_history_open_closes_it()
    {
        using var open = new OpenWindow();
        OpenBibleBox(open);
        var popup = InBible<Popup>(open, "BibleHistoryPopup");
        var button = InBible<Button>(open, "BibleHistoryButton");

        Click(open, button);
        Assert.True(popup.IsOpen);
        Click(open, button);
        Assert.False(popup.IsOpen);
        Click(open, button);
        Assert.True(popup.IsOpen);
        popup.IsOpen = false;
    }

    [AvaloniaFact]
    public void The_side_arrows_in_the_box_move_the_caret_and_not_the_slides()
    {
        using var open = new OpenWindow();
        var box = OpenBibleBox(open, "juan 3");
        box.CaretIndex = 2;
        var live = open.Vm.LiveSlideIndex;

        Press(open, PhysicalKey.ArrowRight);
        Press(open, PhysicalKey.ArrowLeft);
        Press(open, PhysicalKey.ArrowLeft);

        Assert.Equal(live, open.Vm.LiveSlideIndex);
        Assert.Equal(1, box.CaretIndex);
    }

    [AvaloniaFact]
    public void A_click_in_the_box_gives_the_arrows_back_to_the_text()
    {
        using var open = new OpenWindow();
        var box = OpenBibleBox(open, "juan 3 16");
        Press(open, PhysicalKey.Enter);
        Assert.True(open.Vm.ArrowsDriveSlidesFromSearch);

        Click(open, box);

        Assert.False(open.Vm.ArrowsDriveSlidesFromSearch);
    }

    /// <summary>The Mac's command key is ⌘: with it a click adds a second version; with Ctrl it does not.</summary>
    [AvaloniaTheory]
    [InlineData(RawInputModifiers.Meta, true)]
    [InlineData(RawInputModifiers.Control, false)]
    public void Command_click_on_a_version_adds_it_as_the_second(RawInputModifiers held, bool second)
    {
        using var open = new OpenWindow(keyboard: new AvaloniaKeyboardState(KeyModifiers.Meta));
        OpenBibleBox(open);
        var other = open.Vm.BibleVersionOptions.Single(o => o.Info.Name == MainWindowSamples.SecondVersionName);
        Assert.False(other.IsSelected);
        var chip = InBible<ItemsControl>(open, "VersionsRow").GetVisualDescendants().OfType<Button>()
            .Single(b => ReferenceEquals(b.DataContext, other));

        var at = Middle(open, chip);
        open.Window.MouseDown(at, MouseButton.Left, held);
        open.Window.MouseUp(at, MouseButton.Left, held);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(second, other.IsSecondary);
        Assert.Equal(second ? 2 : 1, open.Vm.BibleVersionOptions.Count(o => o.IsSelected));
    }

    [AvaloniaFact]
    public void The_history_button_loses_its_word_in_a_narrow_panel()
    {
        using var open = new OpenWindow();
        OpenBibleBox(open);
        var word = InBible<TextBlock>(open, "HistoryWord");
        var row = InBible<Control>(open, "BibleQueryRow");
        Assert.Equal(MainLayout.BibleHistoryLabel(row.Bounds.Width).Replace("🕘 ", "", StringComparison.Ordinal), word.Text!.Trim());

        open.Named<Grid>("MainArea").ColumnDefinitions[0].Width = new GridLength(520);
        ScreenBenchTests.Settle();
        Assert.True(row.Bounds.Width >= MainLayout.BibleHistoryWordWidth);
        Assert.Equal("Historial", word.Text!.Trim());
    }

    /// <summary>At the window's first size the tools of the Bible take a row under the title; wide, they sit beside it.</summary>
    [AvaloniaFact]
    public void The_tools_of_the_Bible_go_under_the_title_when_they_would_crowd_it()
    {
        using var open = new OpenWindow();
        MainWindowSamples.ChooseJohnThree(open.Vm);
        ScreenBenchTests.Settle();
        var grid = open.Named<SlidesBlock>("SlideView");
        var tools = grid.FindControl<WrapPanel>("BibleGridTools")!;
        var header = grid.FindControl<DockPanel>("GridHeader")!;
        Assert.True(tools.IsVisible);
        Assert.Equal(
            MainLayout.BibleToolsGoBelowTitle(header.Bounds.Width, tools.Children.Sum(c => c.DesiredSize.Width)) ? Dock.Bottom : Dock.Right,
            DockPanel.GetDock(tools));

        open.Window.Width = 2400;
        ScreenBenchTests.Settle();
        Assert.Equal(Dock.Right, DockPanel.GetDock(tools));
    }

    /// <summary>
    /// Every button, text and tooltip of WPF's Bible tab, and of the Bible's
    /// tools over the slides, is in the Mac's, in any of its states.
    /// </summary>
    [AvaloniaFact]
    public void The_Bible_tab_has_every_text_of_the_WPF_one()
    {
        XNamespace wpfSpace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var window = WpfWindow();
        var body = window.Descendants(wpfSpace + "Grid").First(g => (string?)g.Attribute(x + "Name") == "LibraryBody");
        var tab = body.Elements(wpfSpace + "DockPanel").ElementAt(1);
        var tools = window.Descendants(wpfSpace + "WrapPanel").First(w => (string?)w.Attribute(x + "Name") == "BibleGridTools");
        var wpf = WrittenTexts(tab).Concat(WrittenTexts(tools))
            // The tooltips a style sets.
            .Concat(tab.Descendants(wpfSpace + "Setter")
                .Where(s => (string?)s.Attribute("Property") == "ToolTip")
                .Select(s => (string)s.Attribute("Value")!))
            .Distinct().ToList();
        Assert.True(wpf.Count >= 30, "No se pudo leer la pestaña Biblia de MainWindow.xaml.");

        using var open = new OpenWindow();
        OpenBibleBox(open);
        var ours = new HashSet<string>();
        void Collect()
        {
            ScreenBenchTests.Settle();
            var root = BibleOf(open);
            foreach (var text in TextsOf(root).Concat(MenusOf(root)))
                ours.Add(Plain(text));
            foreach (var text in TextsOf(open.Named<SlidesBlock>("SlideView").FindControl<WrapPanel>("BibleGridTools")!))
                ours.Add(Plain(text));
        }

        MainWindowSamples.ChooseJohnThree(open.Vm);
        Collect();
        open.Vm.IsBibleVersionsExpanded = true;
        Collect();
        open.Vm.IsBibleVersionsExpanded = false;
        open.Vm.ToggleBibleViewCommand.Execute(null);
        for (var format = 0; format < 3; format++)
        {
            Collect();
            open.Vm.BibleChaptersOpen = !open.Vm.BibleChaptersOpen;
            Collect();
            InBible<Button>(open, "TileFormatButton").Command?.Execute(null);
        }

        var missing = wpf.Where(t => !ours.Contains(Plain(t)) && !MacPending.Has(t)).ToList();
        Assert.True(missing.Count == 0, "Faltan: " + string.Join(" | ", missing));
    }

    /// <summary>The rows of the menus a tree carries (right click, or the «📥 Biblias» button), with their tooltips.</summary>
    private static IEnumerable<string> MenusOf(Control root) =>
        root.GetLogicalDescendants().OfType<Control>().Prepend(root)
            .Select(c => c.ContextMenu).OfType<ContextMenu>().Distinct()
            .SelectMany(m => m.Items.OfType<MenuItem>())
            .SelectMany(m => new[] { m.Header as string, ToolTip.GetTip(m) as string })
            .OfType<string>();
}
