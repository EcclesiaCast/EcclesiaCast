using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The Multivista (batch 28h): the screens of the bench (the same names as
/// tests/EcclesiaCast.ScreenBench.Wpf/MainWindowScreens.cs), and how it
/// opens, what it draws and what it remembers.
/// </summary>
[Collection("Programa")]
public sealed class MultiviewWindowTests
{
    /// <summary>The system's title bar, taken from the WPF window's height.</summary>
    private const double TitleBar = 39;

    [AvaloniaFact]
    public void The_multiview_is_drawn()
    {
        using var open = new MainWindowTests.OpenWindow();
        var window = new MultiviewWindow(open.Settings.Store) { DataContext = open.Vm };
        Assert.Equal(1100, ScreenBenchTests.DrawWindow(window, "multivista", 560 - TitleBar).Width);
    }

    [AvaloniaFact]
    public void The_multiview_is_drawn_small()
    {
        using var open = new MainWindowTests.OpenWindow();
        var window = new MultiviewWindow(open.Settings.Store) { DataContext = open.Vm, Width = 640 };
        Assert.Equal(640, ScreenBenchTests.DrawWindow(window, "multivista-chica", 360 - TitleBar).Width);
    }

    /// <summary>
    /// A low and wide window: the stage has the whole right column, not the
    /// upper half beside an empty cell (the cell of OBS in WPF).
    /// </summary>
    [AvaloniaFact]
    public void The_multiview_is_drawn_low()
    {
        using var open = new MainWindowTests.OpenWindow();
        var window = new MultiviewWindow(open.Settings.Store) { DataContext = open.Vm, Width = 900 };
        var stage = window.FindControl<StageView>("StageBox")!;
        Assert.Equal(900, ScreenBenchTests.DrawWindow(window, "multivista-baja", 339 - TitleBar, () =>
        {
            // The column is 290 wide: at 16:9 the box is 163 tall, which half the window would not give.
            Assert.Equal(163, stage.Bounds.Height + 2, 1.0);
        }).Width);
    }

    [AvaloniaFact]
    public void The_public_view_shows_what_the_live_box_shows_and_the_stage_view_shows_the_stage()
    {
        using var open = new MainWindowTests.OpenWindow();
        var window = new MultiviewWindow(open.Settings.Store) { DataContext = open.Vm };
        window.Show();
        ScreenBenchTests.Settle();

        var live = open.Named<ProjectedView>("LiveView");
        var shown = window.FindControl<ProjectedView>("PublicView")!;
        Assert.NotNull(open.Vm.Projection.Slide);
        Assert.Same(open.Vm.Projection.Slide, shown.Slide);
        Assert.Same(live.Slide, shown.Slide);
        Assert.Same(open.Vm.Projection, window.FindControl<StageView>("StageBox")!.DataContext);
        window.Close();
    }

    /// <summary>One view per screen and no player of its own: the window only listens to the same projection.</summary>
    [AvaloniaFact]
    public void The_window_has_two_views_and_no_video_player_of_its_own()
    {
        using var open = new MainWindowTests.OpenWindow();
        var window = new MultiviewWindow(open.Settings.Store) { DataContext = open.Vm };
        window.Show();
        ScreenBenchTests.Settle();

        var views = window.GetLogicalDescendants().ToList();
        Assert.Single(views.OfType<ProjectedView>());
        Assert.Single(views.OfType<StageView>());
        Assert.DoesNotContain(views, v => v.GetType().Name.Contains("Video", StringComparison.Ordinal)
                                          && v is not ProjectedView);
        window.Close();
    }

    [AvaloniaFact]
    public void Without_a_view_of_the_stream_opening_it_does_not_turn_the_stream_on()
    {
        using var open = new MainWindowTests.OpenWindow();
        var dialog = new MultiviewDialog(open.Vm, open.Settings.Store);

        dialog.Show();
        ScreenBenchTests.Settle();

        Assert.NotNull(dialog.Window);
        // Told it is open, as WPF; with nothing to show the stream in, no server.
        Assert.True(open.Vm.IsMultiviewOpen);
        Assert.Null(open.Vm.MultiviewBroadcastAddress);
        Assert.False(open.Vm.IsRemoteRunning);
        dialog.Window!.Close();
        Assert.False(open.Vm.IsMultiviewOpen);
    }

    [AvaloniaFact]
    public void There_is_only_one_and_it_opens_again_after_closing()
    {
        using var open = new MainWindowTests.OpenWindow();
        var dialog = new MultiviewDialog(open.Vm, open.Settings.Store);

        dialog.Show();
        var first = dialog.Window;
        dialog.Show();
        Assert.Same(first, dialog.Window);

        first!.Close();
        Assert.Null(dialog.Window);
        dialog.Show();
        Assert.NotNull(dialog.Window);
        Assert.NotSame(first, dialog.Window);
        dialog.Window!.Close();
    }

    /// <summary>As in WPF, where the operator's window owns it.</summary>
    [AvaloniaFact]
    public void It_closes_with_the_operators_window()
    {
        var open = new MainWindowTests.OpenWindow();
        var dialog = new MultiviewDialog(open.Vm, open.Settings.Store);

        dialog.Show(open.Window);
        ScreenBenchTests.Settle();
        Assert.Same(open.Window, dialog.Window!.Owner);

        open.Dispose();
        Assert.Null(dialog.Window);
    }

    [AvaloniaFact]
    public void The_menu_row_and_the_buttons_of_the_box_ask_the_view_model_to_open_it()
    {
        using var open = new MainWindowTests.OpenWindow();
        var dialogs = new MainWindowTests.RecordingDialogs();
        open.Window.AttachDialogs(dialogs);

        open.Menu.GetLogicalDescendants().OfType<MenuItem>()
            .First(m => m.Header is string h && h.StartsWith("Multivista", StringComparison.Ordinal))
            .Command!.Execute(null);
        Assert.Equal(["Multivista"], dialogs.Asked);

        // One next to the tabs of the box (LIVE, and PREVIEW's own) and one with the boxes
        // split; the playlist's ⧉ (duplicate) is another button with another name.
        var buttons = open.Window.GetLogicalDescendants().OfType<Button>()
            .Where(b => Equals(b.Content, "⧉") && Avalonia.Automation.AutomationProperties.GetName(b) == "Multivista")
            .ToList();
        Assert.True(buttons.Count >= 2, "Faltan los botones ⧉ de la Multivista.");
        foreach (var button in buttons)
            button.Command!.Execute(null);

        Assert.Equal(1 + buttons.Count, dialogs.Asked.Count);
        Assert.All(dialogs.Asked, asked => Assert.Equal("Multivista", asked));
    }

    [AvaloniaFact]
    public void The_window_saves_where_it_was_and_goes_back_there()
    {
        using var open = new MainWindowTests.OpenWindow();
        var first = new MultiviewWindow(open.Settings.Store) { DataContext = open.Vm, Width = 900, Height = 500 };
        first.Show();
        ScreenBenchTests.Settle();
        first.Position = new Avalonia.PixelPoint(40, 60);
        ScreenBenchTests.Settle();
        first.Close();

        var saved = MultiviewPlace.Parse(open.Settings.Store.Get(MultiviewPlace.Key), 520, 300);
        Assert.NotNull(saved);
        Assert.Equal(900, saved!.Width);
        Assert.Equal(500, saved.Height);
        Assert.False(saved.Maximized);

        var second = new MultiviewWindow(open.Settings.Store) { DataContext = open.Vm };
        Assert.True(second.WasPlaced);
        Assert.Equal(900, second.Width);
        Assert.Equal(500, second.Height);
        second.Close();
    }

    /// <summary>Opened maximized and closed like that: the place to go back to is not lost.</summary>
    [AvaloniaFact]
    public void A_maximized_window_keeps_the_place_it_goes_back_to()
    {
        using var open = new MainWindowTests.OpenWindow();
        open.Settings.Store.Set(MultiviewPlace.Key, "40;60;900;500;max");

        var window = new MultiviewWindow(open.Settings.Store) { DataContext = open.Vm };
        Assert.True(window.WasPlaced);
        Assert.Equal(WindowState.Maximized, window.WindowState);
        window.Show();
        ScreenBenchTests.Settle();
        window.Close();

        Assert.Equal("40;60;900;500;max", open.Settings.Store.Get(MultiviewPlace.Key));
    }

    [AvaloniaFact]
    public void A_place_that_falls_on_no_screen_is_not_used()
    {
        using var open = new MainWindowTests.OpenWindow();
        open.Settings.Store.Set(MultiviewPlace.Key, "90000;90000;900;500");

        var window = new MultiviewWindow(open.Settings.Store);

        Assert.False(window.WasPlaced);
        Assert.Equal(1100, window.Width);
    }
}
