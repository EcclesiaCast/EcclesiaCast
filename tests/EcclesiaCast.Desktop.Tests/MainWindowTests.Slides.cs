using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The slide grid (batch 20b), pressed with a mouse and keys in memory.</summary>
public sealed partial class MainWindowTests
{
    private static SlidesBlock GridOf(OpenWindow open) => open.Named<SlidesBlock>("SlideView");

    private static T InGrid<T>(OpenWindow open, string name) where T : Control =>
        GridOf(open).FindControl<T>(name) ?? throw new InvalidOperationException(name + " is not in the grid");

    private static Button CardOf(OpenWindow open, int index)
    {
        ScreenBenchTests.Settle();
        var container = InGrid<ItemsControl>(open, "SlideGrid").ContainerFromIndex(index)!;
        return container.GetVisualDescendants().OfType<Button>().First();
    }

    private static Border BoxOf(Button card) =>
        card.GetVisualDescendants().OfType<Border>().First(b => b.Classes.Contains("card"));

    private static TextBlock CardTextOf(Button card) =>
        card.GetVisualDescendants().OfType<TextBlock>().First(t => t.Name == "CardText");

    [AvaloniaFact]
    public void The_cards_are_the_slides_and_a_click_projects_one()
    {
        using var open = new OpenWindow();
        Assert.Equal(open.Vm.Slides.Count, InGrid<ItemsControl>(open, "SlideGrid").ItemCount);

        Click(open, CardOf(open, 1));

        Assert.Equal(1, open.Vm.LiveSlideIndex);
        var box = BoxOf(CardOf(open, 1));
        Assert.Contains("onair", box.Classes);
        Assert.Equal(new Thickness(2), box.BorderThickness);
        Assert.Contains("onair", open.Named<Border>("SlidesPanel").Classes);
        Assert.Equal(new Thickness(2), open.Named<Border>("SlidesPanel").BorderThickness);
        Assert.True(InGrid<Border>(open, "GridLiveBadge").IsVisible);
        Assert.False(InGrid<TextBlock>(open, "SlidesEmpty").IsVisible);
        Assert.Equal("Coro", open.Vm.Slides[1].Label);
        Assert.Equal(open.Vm.Slides[1].PreviewText, CardTextOf(CardOf(open, 1)).Text);

        // Off the air, the same card keeps a dim border and the panel its line.
        open.Vm.ToggleClearCommand.Execute(null);
        ScreenBenchTests.Settle();
        Assert.Contains("live", box.Classes);
        Assert.DoesNotContain("onair", box.Classes);
        Assert.Equal(new Thickness(1), open.Named<Border>("SlidesPanel").BorderThickness);
    }

    [AvaloniaFact]
    public void The_found_slide_stands_out_over_the_others()
    {
        using var open = new OpenWindow();
        // The words are in the first slide, which is on the air, and in the third.
        open.Vm.LyricsSearchText = "las";
        var onAir = BoxOf(CardOf(open, 0));
        var other = BoxOf(CardOf(open, 2));

        // As in WPF: the red of what is on the air wins over the yellow border.
        Assert.Equal("#C43B3B", ColorOf(onAir.BorderBrush));
        Assert.Equal("#2A2818", ColorOf(onAir.Background));
        Assert.Equal(new Thickness(2), other.BorderThickness);
        Assert.Equal("#B8932A", ColorOf(other.BorderBrush));

        open.Vm.NextLyricsMatchCommand.Execute(null);
        ScreenBenchTests.Settle();
        Assert.Equal(new Thickness(3), other.BorderThickness);
        Assert.Equal("#E8B931", ColorOf(other.BorderBrush));
    }

    private static string ColorOf(IBrush? brush)
    {
        var color = Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;
        return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    [AvaloniaFact]
    public void A_long_slide_reads_smaller_instead_of_being_cut()
    {
        using var open = new OpenWindow();
        // The text only cards (the previous and next chapter) are what shrinks the words
        // now: the others draw the slide itself. The first one is shown as such.
        var text = CardTextOf(CardOf(open, 0));
        text.GetVisualAncestors().OfType<FittedText>().First().IsVisible = true;
        ScreenBenchTests.Settle();
        Assert.Equal(open.Vm.SlideCardFontSize, text.FontSize);

        text.Text = string.Join(" ", Enumerable.Repeat("aleluya gloria", 40));
        ScreenBenchTests.Settle();

        Assert.True(text.FontSize < open.Vm.SlideCardFontSize);
        Assert.True(text.DesiredSize.Height <= BoxOf(CardOf(open, 0)).Bounds.Height);
    }

    [AvaloniaFact]
    public void Ctrl_and_the_wheel_change_the_size_of_the_cards()
    {
        using var open = new OpenWindow();
        var at = Middle(open, CardOf(open, 0));
        var before = open.Vm.SlideCardScale;

        open.Window.MouseWheel(at, new Vector(0, 1), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(before, open.Vm.SlideCardScale);

        open.Window.MouseWheel(at, new Vector(0, 1), RawInputModifiers.Control);
        ScreenBenchTests.Settle();
        Assert.True(open.Vm.SlideCardScale > before);
        // Rounded to whole pixels of the screen.
        Assert.Equal(open.Vm.SlideCardWidth, BoxOf(CardOf(open, 0)).Bounds.Width, 1.0);
        Assert.Equal(open.Vm.SlideCardScale, InGrid<Slider>(open, "SlideSizeSlider").Value, 3);
    }

    [AvaloniaFact]
    public void The_live_card_is_brought_into_sight()
    {
        using var open = new OpenWindow();
        open.Window.Height = 640;
        open.Vm.SlideCardScale = 1.8;
        ScreenBenchTests.Settle();
        var scroll = InGrid<ScrollViewer>(open, "SlidesScroll");
        Assert.Equal(0, scroll.Offset.Y);

        open.Vm.ProjectSlideCommand.Execute(open.Vm.Slides[^1]);
        ScreenBenchTests.Settle();

        Assert.True(scroll.Offset.Y > 0);
    }

    [AvaloniaFact]
    public void With_nothing_open_the_grid_says_how_to_start_and_a_media_of_the_playlist_shows_there()
    {
        using var open = new OpenWindow(songs: false);
        Assert.True(InGrid<TextBlock>(open, "SlidesEmpty").IsVisible);
        Assert.False(InGrid<DockPanel>(open, "GridHeader").IsVisible);
        Assert.False(InGrid<Grid>(open, "PreviewMediaView").IsVisible);

        open.Vm.PreviewMedia = new MediaItem { Id = 1, Name = "Olas", Type = MediaType.Video };
        ScreenBenchTests.Settle();

        Assert.True(InGrid<Grid>(open, "PreviewMediaView").IsVisible);
        Assert.False(InGrid<TextBlock>(open, "SlidesEmpty").IsVisible);
        Assert.Same(open.Vm.ProjectPreviewMediaCommand, InGrid<Button>(open, "ProjectPreviewButton").Command);
    }

    [AvaloniaFact]
    public void The_keys_of_the_search_box_stay_in_it_and_an_empty_one_lets_Escape_through()
    {
        using var open = new OpenWindow();
        var box = InGrid<TextBox>(open, "LyricsSearchBox");
        Assert.True(InGrid<StackPanel>(open, "LyricsHint").IsVisible);
        box.Focus();

        open.Window.KeyTextInput("las");
        ScreenBenchTests.Settle();

        Assert.Equal("las", open.Vm.LyricsSearchText);
        Assert.False(InGrid<StackPanel>(open, "LyricsHint").IsVisible);
        Assert.Equal("1 de 2", InGrid<TextBlock>(open, "LyricsStatus").Text);

        Press(open, PhysicalKey.ArrowDown);
        Assert.Equal("2 de 2", open.Vm.LyricsSearchStatus);
        Press(open, PhysicalKey.ArrowUp);
        Assert.Equal("1 de 2", open.Vm.LyricsSearchStatus);
        // F3 is the logo's everywhere else.
        Press(open, PhysicalKey.F3);
        Assert.Equal("2 de 2", open.Vm.LyricsSearchStatus);
        Press(open, PhysicalKey.F3, RawInputModifiers.Shift);
        Assert.Equal("1 de 2", open.Vm.LyricsSearchStatus);
        Assert.NotEqual(OutputState.Logo, open.Vm.Projection.State);

        Press(open, PhysicalKey.ArrowDown);
        Press(open, PhysicalKey.Enter);
        Assert.Equal(2, open.Vm.LiveSlideIndex);

        // Esc with text clears the box and leaves the output on; with it empty
        // it is the window's, which turns the output off.
        open.Vm.IsProjecting = true;
        Press(open, PhysicalKey.Escape);
        Assert.Equal(string.Empty, open.Vm.LyricsSearchText);
        Assert.True(open.Vm.IsProjecting);
        Press(open, PhysicalKey.Escape);
        Assert.False(open.Vm.IsProjecting);
    }

    [AvaloniaFact]
    public void The_lock_turns_yellow_when_open_and_undo_says_why_it_is_off()
    {
        using var open = new OpenWindow();
        var button = InGrid<Button>(open, "SlidesLockButton");
        Assert.True(InGrid<StackPanel>(open, "LockedFace").IsEffectivelyVisible);
        var undo = InGrid<Button>(open, "UndoButton");
        Assert.False(undo.IsEffectivelyEnabled);
        Assert.Equal(open.Vm.UndoSongHint, ToolTip.GetTip(undo));
        Assert.True(ToolTip.GetShowOnDisabled(undo));

        Click(open, button);
        ScreenBenchTests.Settle();

        Assert.False(open.Vm.SlidesOrderLocked);
        Assert.Contains("unlocked", button.Classes);
        Assert.Equal("#E8B931", ColorOf(button.Background));
        Assert.True(InGrid<StackPanel>(open, "UnlockedFace").IsVisible);
        Assert.False(InGrid<StackPanel>(open, "LockedFace").IsVisible);

        MainWindowSamples.ChooseJohnThree(open.Vm);
        ScreenBenchTests.Settle();
        Assert.False(InGrid<DockPanel>(open, "SongToolsBar").IsVisible);
    }

    /// <summary>
    /// Every button, text and tooltip of WPF's slide grid and the bar over it
    /// is in the Mac's. The Bible's own controls are the Bible tab's (batch 21).
    /// </summary>
    [AvaloniaFact]
    public void The_slide_grid_has_every_text_of_the_WPF_one()
    {
        XNamespace wpfSpace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var panel = WpfWindow().Descendants(wpfSpace + "Border").First(b => (string?)b.Attribute(x + "Name") == "SlidesPanel");
        panel.Descendants().Where(e => (string?)e.Attribute(x + "Name") == "BibleGridTools").Remove();
        var wpf = WrittenTexts(panel)
            // The lock says its tooltips in the setters of its style.
            .Concat(panel.Descendants(wpfSpace + "Setter")
                .Where(s => (string?)s.Attribute("Property") == "ToolTip")
                .Select(s => (string)s.Attribute("Value")!))
            .ToList();
        Assert.True(wpf.Count >= 20, "No se pudo leer la grilla de MainWindow.xaml.");

        using var open = new OpenWindow();
        var ours = TextsOf(open.Named<Border>("SlidesPanel")).Select(Plain).ToHashSet();

        var missing = wpf.Where(t => !ours.Contains(Plain(t)) && !MacPending.Has(t)).ToList();
        Assert.True(missing.Count == 0, "Faltan: " + string.Join(" | ", missing));
    }

    [AvaloniaFact]
    public void A_right_click_on_a_card_opens_its_menu_without_projecting_it()
    {
        using var open = new OpenWindow();
        var card = CardOf(open, 1);

        Click(open, card, MouseButton.Right);

        var menu = GridOf(open).CardMenu!;
        Assert.True(menu.IsOpen);
        var shared = SlideMenus.Card(open.Vm, open.Vm.Slides[1]);
        Assert.Equal(
            shared.Where(r => r.Kind == MenuRowKind.Item).Select(r => r.Header),
            menu.Items.OfType<MenuItem>().Select(m => m.Header as string ?? ((TextBlock)m.Header!).Text));
        Assert.Equal(2, menu.Items.OfType<Separator>().Count());
        var duplicate = menu.Items.OfType<MenuItem>().Single(m => m.Header is "Duplicar");
        Assert.Same(open.Vm.DuplicateSlideCommand, duplicate.Command);
        Assert.Same(open.Vm.Slides[1], duplicate.CommandParameter);
        Assert.Equal(0, open.Vm.LiveSlideIndex);
        menu.Close();
    }

    [AvaloniaFact]
    public void A_verse_offers_the_playlist_and_the_menu_key_opens_it_too()
    {
        using var open = new OpenWindow();
        MainWindowSamples.ChooseJohnThree(open.Vm);
        var index = open.Vm.Slides.ToList().FindIndex(s => s.Label == "3:17");

        CardOf(open, index).RaiseEvent(new ContextRequestedEventArgs());
        Dispatcher.UIThread.RunJobs();

        var menu = GridOf(open).CardMenu!;
        Assert.Equal("Agregar 3:17 a la playlist", (string)Assert.Single(menu.Items.OfType<MenuItem>()).Header!);
        menu.Close();
    }

    [AvaloniaFact]
    public void A_background_menu_has_its_submenus_with_names_as_written_and_the_mark_of_what_goes_on_top()
    {
        using var open = new OpenWindow();
        var rows = new MenuRow[]
        {
            new(MenuRowKind.Item, "Elegir un fondo de la biblioteca", Rows:
            [
                new MenuRow(MenuRowKind.Item, "Anuncios", OnTop: true, IsName: true, Rows: []),
                new MenuRow(MenuRowKind.Item, "mi_cielo", IsName: true),
            ]),
        };

        var choices = Assert.Single(MainWindow.MenuOf(rows).Items.OfType<MenuItem>());

        var inside = choices.Items.OfType<MenuItem>().ToList();
        Assert.Equal(2, inside.Count);
        var onTop = Assert.IsType<StackPanel>(inside[0].Header);
        Assert.Equal("Anuncios", onTop.Children.OfType<TextBlock>().Single().Text);
        Assert.Single(onTop.Children.OfType<Avalonia.Controls.Shapes.Path>());
        Assert.Equal(OnTopIcon.Explanation, ToolTip.GetTip(onTop));
        Assert.Equal("mi_cielo", Assert.IsType<TextBlock>(inside[1].Header).Text);
    }
}
