using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The media bar (batch 21b), pressed with a mouse and keys in memory.</summary>
public sealed partial class MainWindowTests
{
    private static MediaBar BarOf(OpenWindow open) => open.Named<MediaBar>("MediaBody");

    private static T InBar<T>(OpenWindow open, string name) where T : Control =>
        BarOf(open).FindControl<T>(name) ?? throw new InvalidOperationException(name + " is not in the media bar");

    /// <summary>The sample's media bar on «Fondos», with two cards picked and one on the screen.</summary>
    private static OpenWindow WithMediaBar(Presentation.Platform.IPlatformInfo? platform = null, bool mac = false)
    {
        var open = new OpenWindow(platform: platform, mac: mac);
        MainWindowSamples.OpenMediaBar(open.Vm);
        ScreenBenchTests.Settle();
        return open;
    }

    /// <summary>The card of a media of the open tab.</summary>
    private static Button MediaCardOf(OpenWindow open, string name)
    {
        Dispatcher.UIThread.RunJobs();
        return InBar<ItemsControl>(open, "MediaCards").GetVisualDescendants().OfType<Button>()
            .Single(b => b.Classes.Contains("media") && b.DataContext is MediaItem m && m.Name == name);
    }

    [AvaloniaFact]
    public void The_width_of_the_media_tabs_is_dragged_kept_and_given_back_with_a_double_click()
    {
        using var open = WithMediaBar();
        var tabs = InBar<DockPanel>(open, "MediaTabsPanel");
        var border = InBar<Avalonia.Controls.Primitives.Thumb>(open, "MediaTabsSplitter");

        void Drag(double by)
        {
            border.RaiseEvent(new VectorEventArgs
            {
                RoutedEvent = Avalonia.Controls.Primitives.Thumb.DragDeltaEvent, Vector = new Vector(by, 0),
            });
            border.RaiseEvent(new VectorEventArgs { RoutedEvent = Avalonia.Controls.Primitives.Thumb.DragCompletedEvent });
        }

        Drag(60);
        Assert.Equal(178, tabs.Width);
        Assert.Equal("178", open.Settings.Get("layout.media.tabs.width"));

        // With the mouse, in several moves, the border stays under the pointer.
        ScreenBenchTests.Settle();
        var grip = border.TranslatePoint(new Point(border.Bounds.Width / 2, 20), open.Window)!.Value;
        open.Window.MouseDown(grip, MouseButton.Left);
        foreach (var moved in new[] { 10, 25, 40 })
            open.Window.MouseMove(grip + new Point(moved, 0), RawInputModifiers.LeftMouseButton);
        open.Window.MouseUp(grip + new Point(40, 0), MouseButton.Left);
        Assert.Equal(218, tabs.Width);
        Assert.Equal("218", open.Settings.Get("layout.media.tabs.width"));

        // Two moves before anything is drawn again do not count twice.
        ScreenBenchTests.Settle();
        Drag(10);
        Drag(20);
        Assert.Equal(238, tabs.Width);

        // Neither thinner nor wider than it can be.
        Drag(-500);
        Assert.Equal(70, tabs.Width);
        Drag(1000);
        Assert.Equal(360, tabs.Width);

        // The double click, with the mouse on the border itself.
        ScreenBenchTests.Settle();
        var at = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), open.Window)!.Value;
        for (var click = 0; click < 2; click++)
        {
            open.Window.MouseDown(at, MouseButton.Left);
            open.Window.MouseUp(at, MouseButton.Left);
        }
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(118, tabs.Width);
        Assert.Equal(string.Empty, open.Settings.Get("layout.media.tabs.width"));
    }

    [AvaloniaFact]
    public void On_the_Mac_the_bar_has_no_YouTube_web_pictures_or_window_buttons_but_has_the_link()
    {
        using var open = WithMediaBar(new AvaloniaPlatformInfo());

        foreach (var name in new[] { "MediaYouTubeButton", "MediaWebButton", "MediaImagesButton", "MediaWindowButton" })
            Assert.False(open.Named<Button>(name).IsVisible, name + " se ve en la Mac.");
        // 🔗 came back with yt-dlp (batch 24b).
        foreach (var name in new[] { "MediaAddButton", "MediaPixabayButton", "MediaDiceButton", "MediaNewTabButton", "MediaLinkButton" })
            Assert.True(open.Named<Button>(name).IsVisible, name + " no se ve.");
    }

    [AvaloniaFact]
    public void Where_everything_exists_every_button_of_the_bar_shows()
    {
        using var open = WithMediaBar();

        foreach (var name in new[] { "MediaAddButton", "MediaYouTubeButton", "MediaWebButton", "MediaImagesButton",
                     "MediaPixabayButton", "MediaWindowButton", "MediaLinkButton", "MediaDiceButton" })
            Assert.True(open.Named<Button>(name).IsVisible, name + " no se ve.");
    }

    [AvaloniaFact]
    public void The_cards_show_which_are_picked_and_which_is_on_the_screen()
    {
        using var open = WithMediaBar();

        var live = MediaCardOf(open, "Olas");
        Assert.Contains("live", live.Classes);
        Assert.DoesNotContain("selected", live.Classes);
        foreach (var name in new[] { "Montañas", "Atardecer" })
        {
            Assert.Contains("selected", MediaCardOf(open, name).Classes);
            Assert.DoesNotContain("live", MediaCardOf(open, name).Classes);
        }

        Assert.Contains("onair", open.Named<Border>("MediaPanel").Classes);

        // And it is seen: the red frame on the one on the screen, the accent
        // fill on the picked ones.
        Assert.True(Mark("Olas", "onair"));
        Assert.False(Mark("Olas", "picked"));
        Assert.True(Mark("Montañas", "picked"));
        Assert.False(Mark("Montañas", "onair"));

        // They look again when what is picked changes.
        open.Vm.ClearMediaSelection();
        Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain("selected", MediaCardOf(open, "Montañas").Classes);
        Assert.False(Mark("Montañas", "picked"));

        bool Mark(string card, string mark) => MediaCardOf(open, card).GetVisualDescendants()
            .OfType<Border>().Single(b => b.Classes.Contains(mark)).IsVisible;
    }

    [AvaloniaFact]
    public void A_click_on_a_card_projects_it_and_leaves_only_it_picked()
    {
        using var open = WithMediaBar();

        Click(open, MediaCardOf(open, "Montañas"));

        Assert.Equal("Montañas", open.Vm.Projection.Background?.Name);
        Assert.Equal([open.Vm.MediaItems.Single(m => m.Name == "Montañas")], open.Vm.SelectedMedia);
        Assert.Contains("live", MediaCardOf(open, "Montañas").Classes);
    }

    [AvaloniaFact]
    public void The_menu_of_a_card_has_the_shared_rows_and_picks_the_card_first()
    {
        using var open = WithMediaBar();
        var olas = open.Vm.MediaItems.Single(m => m.Name == "Olas");

        Click(open, MediaCardOf(open, "Olas"), MouseButton.Right);

        Assert.Equal([olas], open.Vm.SelectedMedia);
        var menu = BarOf(open).OpenMenu!;
        Assert.True(menu.IsOpen);
        var shared = MediaMenus.Card(open.Vm, olas);
        Assert.Equal(
            shared.Where(r => r.Kind == MenuRowKind.Item).Select(r => r.Header),
            menu.Items.OfType<MenuItem>().Select(m => m.Header as string ?? ((TextBlock)m.Header!).Text));
        Assert.Equal(shared.Count(r => r.Kind == MenuRowKind.Separator), menu.Items.OfType<Separator>().Count());
        var inspect = menu.Items.OfType<MenuItem>().Single(m => m.Header as string == "Propiedades (Inspector)…");
        Assert.Same(open.Vm.InspectMediaCommand, inspect.Command);
        Assert.Same(olas, inspect.CommandParameter);
        menu.Close();
    }

    [AvaloniaFact]
    public void The_menu_of_a_tab_draws_its_signs_and_says_what_it_will_do()
    {
        using var open = WithMediaBar();
        var list = InBar<ListBox>(open, "MediaTabsList");
        var index = open.Vm.MediaTabs.IndexOf(MainWindowSamples.BackgroundsTab);

        RowOf(list, index).RaiseEvent(new ContextRequestedEventArgs());
        Dispatcher.UIThread.RunJobs();

        var menu = BarOf(open).OpenMenu!;
        var items = menu.Items.OfType<MenuItem>().ToList();
        Assert.Equal(
            MediaMenus.Tab(open.Vm, MainWindowSamples.BackgroundsTab).Where(r => r.Kind == MenuRowKind.Item).Select(r => r.Header),
            items.Select(m => m.Header is SignedLabel signed ? signed.Text : (string)m.Header!));
        // The signs go drawn in the ink of the words, not as coloured emoji.
        Assert.IsType<SignedLabel>(items[0].Header);
        Assert.IsType<SignedLabel>(items.Single(m => m.Command == open.Vm.ToggleMediaTabMuteCommand).Header);
        Assert.All(items, m => Assert.Equal(MainWindowSamples.BackgroundsTab, m.CommandParameter));
        menu.Close();
    }

    [AvaloniaFact]
    public void The_tabs_mark_the_one_that_goes_on_top_of_everything()
    {
        using var open = WithMediaBar();
        var list = InBar<ListBox>(open, "MediaTabsList");

        Avalonia.Controls.Shapes.Path OnTop(string tab) =>
            RowOf(list, open.Vm.MediaTabs.IndexOf(tab)).GetVisualDescendants()
                .OfType<Avalonia.Controls.Shapes.Path>().Single(p => p.Name == "OnTopIcon");
        PathIcon Muted(string tab) =>
            RowOf(list, open.Vm.MediaTabs.IndexOf(tab)).GetVisualDescendants().OfType<PathIcon>().Single(p => p.Name == "MuteIcon");

        Assert.True(OnTop(MainWindowSamples.OnTopTab).IsVisible);
        Assert.False(OnTop(MainWindowSamples.BackgroundsTab).IsVisible);
        Assert.False(Muted(MainWindowSamples.BackgroundsTab).IsVisible);

        open.Vm.ToggleMediaTabMuteCommand.Execute(MainWindowSamples.BackgroundsTab);
        Dispatcher.UIThread.RunJobs();
        Assert.True(Muted(MainWindowSamples.BackgroundsTab).IsVisible);
    }

    [AvaloniaFact]
    public void Ctrl_and_the_wheel_change_the_size_of_the_media_cards()
    {
        using var open = WithMediaBar();
        var at = Middle(open, MediaCardOf(open, "Montañas"));
        var before = open.Vm.MediaCardScale;

        open.Window.MouseWheel(at, new Vector(0, 1), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(before, open.Vm.MediaCardScale);

        open.Window.MouseWheel(at, new Vector(0, 1), RawInputModifiers.Control);
        ScreenBenchTests.Settle();
        Assert.True(open.Vm.MediaCardScale > before);
        Assert.Equal(open.Vm.MediaCardScale, InBar<Slider>(open, "MediaScaleSlider").Value, 3);
        Assert.Equal(open.Vm.MediaCardWidth,
            MediaCardOf(open, "Montañas").GetVisualDescendants().OfType<Border>().First(b => b.Classes.Contains("card")).Bounds.Width, 1.0);
    }

    [AvaloniaFact]
    public void The_background_controls_show_with_a_background_and_its_sound()
    {
        using var open = WithMediaBar();

        Assert.True(InBar<Border>(open, "BackgroundControls").IsVisible);
        Assert.True(open.Vm.IsBackgroundVideo);
        Assert.Equal(open.Vm.IsBackgroundMuted, InBar<Button>(open, "BackgroundSoundOnButton").IsVisible);
        Assert.Equal(!open.Vm.IsBackgroundMuted, InBar<Button>(open, "BackgroundSoundOffButton").IsVisible);

        open.Vm.ClearBackgroundCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Assert.False(InBar<Border>(open, "BackgroundControls").IsVisible);
    }

    // ── Con teclas y modificadores de verdad ─────────────────────
    // In these tests the command key is Ctrl (they run on Windows); on the Mac
    // it is ⌘: the bar asks the system which one (HotkeyConfiguration).

    [AvaloniaFact]
    public void Ctrl_click_and_Shift_click_only_pick_and_do_not_project()
    {
        using var open = WithMediaBar();
        open.Vm.ClearMediaSelection();
        var cards = open.Vm.MediaItems.Where(m => m.Category == MainWindowSamples.BackgroundsTab)
            .OrderBy(m => Middle(open, MediaCardOf(open, m.Name)).X).ToList();
        var first = Middle(open, MediaCardOf(open, cards[0].Name));
        var last = Middle(open, MediaCardOf(open, cards[^1].Name));

        open.Window.MouseDown(first, MouseButton.Left, RawInputModifiers.Control);
        open.Window.MouseUp(first, MouseButton.Left, RawInputModifiers.Control);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal([cards[0]], open.Vm.SelectedMedia);

        open.Window.MouseDown(last, MouseButton.Left, RawInputModifiers.Shift);
        open.Window.MouseUp(last, MouseButton.Left, RawInputModifiers.Shift);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(cards.Select(m => m.Name).Order(), open.Vm.SelectedMedia.Select(m => m.Name).Order());

        // Ctrl+click on a picked one takes it out.
        open.Window.MouseDown(first, MouseButton.Left, RawInputModifiers.Control);
        open.Window.MouseUp(first, MouseButton.Left, RawInputModifiers.Control);
        Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain(cards[0], open.Vm.SelectedMedia);

        Assert.Equal("Olas", open.Vm.Projection.Background?.Name);
    }

    [AvaloniaFact]
    public void Ctrl_A_picks_every_card_Esc_lets_go_and_Supr_asks_before_taking_them_out()
    {
        using var open = WithMediaBar();
        var count = open.Vm.MediaItems.Count;
        var playlist = Captions(open);
        // A Ctrl+click on the empty space gives the bar the keys and keeps what was picked.
        var space = EmptySpaceOfBar(open);
        open.Window.MouseDown(space, MouseButton.Left, RawInputModifiers.Control);
        open.Window.MouseUp(space, MouseButton.Left, RawInputModifiers.Control);
        Dispatcher.UIThread.RunJobs();

        Press(open, PhysicalKey.A, RawInputModifiers.Control);
        var all = open.Vm.MediaItems.Where(m => m.Category == MainWindowSamples.BackgroundsTab).Select(m => m.Name).Order();
        Assert.Equal(all, open.Vm.SelectedMedia.Select(m => m.Name).Order());

        // Esc lets go of the cards, and the output stays on: the window's Esc waits.
        Press(open, PhysicalKey.Escape);
        Assert.Empty(open.Vm.SelectedMedia);
        Assert.True(open.Vm.IsProjecting);

        // With nothing picked, Esc goes on to the window, as always.
        Press(open, PhysicalKey.Escape);
        Assert.False(open.Vm.IsProjecting);

        // Supr asks first (in these tests the answer is «Quitar»): the picked
        // cards go from the library, and the playlist is not touched.
        Press(open, PhysicalKey.A, RawInputModifiers.Control);
        Press(open, PhysicalKey.Delete);
        Assert.DoesNotContain(open.Vm.MediaItems, m => m.Category == MainWindowSamples.BackgroundsTab);
        Assert.True(open.Vm.MediaItems.Count < count);
        Assert.Equal(playlist, Captions(open));
    }

    [AvaloniaFact]
    public void Folding_the_bar_leaves_only_the_title_and_the_buttons()
    {
        using var open = WithMediaBar();

        Click(open, open.Named<TextBlock>("MediaTitle"));

        Assert.False(BarOf(open).IsVisible);
        Assert.False(open.Named<Button>("MediaNewTabButton").IsVisible);
        Assert.False(open.Named<CheckBox>("MediaContinuousCheck").IsVisible);
        Assert.False(open.Named<CheckBox>("MediaRandomCheck").IsVisible);
        Assert.True(open.Named<Button>("MediaAddButton").IsVisible);
    }
}
