using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

public sealed partial class MainWindowTests
{
    /// <summary>«Achicar la barra de arriba» (batch 28i): the same buttons, smaller, and kept under the same name as in Windows.</summary>
    [AvaloniaFact]
    public void The_top_bar_gets_thin_from_the_menu_and_from_its_own_button()
    {
        using var open = new OpenWindow();
        var bar = open.Named<Border>("TopBar");
        Assert.Equal(new Thickness(14, 9), bar.Padding);
        Assert.Equal("▴", open.Named<Button>("TopBarCompactButton").Content);

        open.Choose(MenuRequest.TopBarCompact);

        Assert.True(open.Window.Layout.TopBarCompact);
        Assert.Equal("1", open.Settings.Get("layout.topbar.compact"));
        Assert.Equal(new Thickness(14, 2), bar.Padding);
        Assert.False(open.Named<TextBlock>("TopBarTitle").IsVisible);
        Assert.Equal("▾", open.Named<Button>("TopBarCompactButton").Content);
        Assert.Equal(new Thickness(4, 0, 0, 0), open.Named<LayoutTransformControl>("ScreenButtonsFrame").Margin);
        foreach (var frame in new[] { "ScreenButtonsFrame", "OutputControlsFrame" })
        {
            var scale = Assert.IsType<ScaleTransform>(open.Named<LayoutTransformControl>(frame).LayoutTransform);
            Assert.Equal((Views.MainWindow.TopBarShrink, Views.MainWindow.TopBarShrink), (scale.ScaleX, scale.ScaleY));
        }

        // The row of Ver is ticked as it is when the menu opens.
        open.OpenViewMenu();
        Assert.True(open.Menu.Row(MenuRequest.TopBarCompact)!.IsChecked);

        // The little button gives it back.
        open.Named<Button>("TopBarCompactButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.False(open.Window.Layout.TopBarCompact);
        Assert.Equal("0", open.Settings.Get("layout.topbar.compact"));
        Assert.Equal(new Thickness(14, 9), bar.Padding);
        Assert.True(open.Named<TextBlock>("TopBarTitle").IsVisible);
        Assert.Null(open.Named<LayoutTransformControl>("ScreenButtonsFrame").LayoutTransform);
        Assert.Equal(new Thickness(24, 0, 0, 0), open.Named<LayoutTransformControl>("ScreenButtonsFrame").Margin);
    }

    [AvaloniaFact]
    public void The_thin_top_bar_comes_back_when_the_layout_goes_back_to_the_original()
    {
        using var open = new OpenWindow();
        open.Choose(MenuRequest.TopBarCompact);

        open.Choose(MenuRequest.ResetLayout);

        Assert.False(open.Window.Layout.TopBarCompact);
        Assert.Equal(new Thickness(14, 9), open.Named<Border>("TopBar").Padding);
    }

    /// <summary>A height chosen for a box is the height of its row, with the minimum WPF gives it.</summary>
    [AvaloniaFact]
    public void A_height_chosen_for_live_or_preview_is_the_height_of_its_row()
    {
        using var open = new OpenWindow();
        open.Window.Layout.LiveBoxHeight = 150;
        open.Window.Layout.PreviewBoxHeight = 200;
        open.Window.Layout.MergedBoxHeight = 170;

        // One box: the merged height, in the box's row.
        open.Choose(MenuRequest.LeftRail);
        open.Choose(MenuRequest.LeftRail);
        var rows = open.Named<Grid>("RightPanel").RowDefinitions;
        Assert.Equal(new GridLength(170), rows[2].Height);
        Assert.Equal(MainLayout.OutputBoxMinHeight, rows[2].MinHeight);
        Assert.Equal(new GridLength(0), rows[0].Height);

        // Two boxes: each one in the row of its place.
        open.Choose(MenuRequest.SplitOutput);
        Assert.Equal(new GridLength(150), rows[0].Height);
        Assert.Equal(new GridLength(200), rows[2].Height);
        Assert.Equal(new GridLength(10), rows[1].Height);
        Assert.True(open.Named<GridSplitter>("OutputBoxesSplitter").IsVisible);

        // Preview above: the heights follow their boxes.
        open.Choose(MenuRequest.LiveBottom);
        Assert.Equal(new GridLength(200), rows[0].Height);
        Assert.Equal(new GridLength(150), rows[2].Height);

    }

    [AvaloniaFact]
    public void A_box_nobody_sized_follows_its_picture()
    {
        using var open = new OpenWindow();
        var rows = open.Named<Grid>("RightPanel").RowDefinitions;

        open.Choose(MenuRequest.SplitOutput);

        Assert.Equal(GridLength.Auto, rows[0].Height);
        Assert.Equal(GridLength.Auto, rows[2].Height);
        Assert.Equal(0, rows[2].MinHeight);
        // Merged again, the divider with the tabs is there while they are open, and gone when they fold.
        open.Choose(MenuRequest.SplitOutput);
        Assert.True(open.Named<GridSplitter>("OutputToolsSplitter").IsVisible);
        Assert.False(open.Named<GridSplitter>("OutputBoxesSplitter").IsVisible);
        open.Choose(MenuRequest.ToolsCollapsed);
        Assert.False(open.Named<GridSplitter>("OutputToolsSplitter").IsVisible);
    }

    /// <summary>Letting go of a divider keeps the heights under the names Windows reads (a library goes from one to the other).</summary>
    [AvaloniaFact]
    public void Letting_go_of_a_divider_saves_the_heights_under_the_names_of_windows()
    {
        using var open = new OpenWindow();
        open.Choose(MenuRequest.SplitOutput);
        var rows = open.Named<Grid>("RightPanel").RowDefinitions;
        rows[0].Height = new GridLength(140);
        rows[2].Height = new GridLength(190);
        open.Window.UpdateLayout();

        open.Named<GridSplitter>("OutputBoxesSplitter").RaiseEvent(
            new VectorEventArgs { RoutedEvent = Avalonia.Controls.Primitives.Thumb.DragCompletedEvent });
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("140", open.Settings.Get("layout.live.height"));
        Assert.Equal("190", open.Settings.Get("layout.preview.height"));

        // «Volver al diseño original» leaves them empty, as in Windows.
        open.Choose(MenuRequest.ResetLayout);
        Assert.Equal(string.Empty, open.Settings.Get("layout.live.height"));
        Assert.Equal(string.Empty, open.Settings.Get("layout.preview.height"));
        Assert.Equal(string.Empty, open.Settings.Get("layout.output.height"));
    }

    /// <summary>
    /// A library from a desktop with Windows, opened on a laptop: the boxes
    /// were sized on a taller screen. They give up height so the tabs under
    /// them (and the divider that sizes them) stay in the window, and what
    /// was saved is not touched: back on the tall screen they are as before.
    /// </summary>
    [AvaloniaFact]
    public void Boxes_sized_on_a_taller_screen_fit_in_the_window_and_stay_as_saved()
    {
        using var open = new OpenWindow(split: true, saved: s =>
        {
            s.WriteSize(MainWindowSettings.LiveBoxHeightKey, 520);
            s.WriteSize(MainWindowSettings.PreviewBoxHeightKey, 480);
        });
        open.Window.Height = 700;
        ScreenBenchTests.Settle();
        ScreenBenchTests.Settle();

        var panel = open.Named<Grid>("RightPanel");
        var rows = panel.RowDefinitions;
        var tools = open.Named<Control>("ToolsPanel");
        Assert.True(rows[0].Height.Value < 520 && rows[2].Height.Value < 480, "Los recuadros no se achicaron.");
        Assert.True(rows[0].Height.Value >= MainLayout.OutputBoxMinHeight && rows[2].Height.Value >= MainLayout.OutputBoxMinHeight);
        Assert.True(tools.Bounds.Height >= MainLayout.ToolsMinHeight, "Las pestañas quedaron sin su alto mínimo.");
        Assert.True(tools.Bounds.Bottom <= panel.Bounds.Height + 0.5, "Las pestañas quedaron fuera de la vista.");
        // The taller one gives up more, so they keep their order.
        Assert.True(rows[0].Height.Value > rows[2].Height.Value);

        // Nothing was dragged: moving a block around or closing keeps what was chosen.
        open.Choose(MenuRequest.LiveBottom);
        open.Choose(MenuRequest.LiveBottom);
        Assert.Equal((520d, 480d), (open.Window.Layout.LiveBoxHeight, open.Window.Layout.PreviewBoxHeight));

        // On a window with room they are as tall as they were chosen.
        open.Window.Height = 1500;
        ScreenBenchTests.Settle();
        ScreenBenchTests.Settle();
        Assert.Equal((new GridLength(520), new GridLength(480)), (rows[0].Height, rows[2].Height));

        // Small again, and a divider is dragged: now what is drawn is what the operator chose here.
        open.Window.Height = 700;
        ScreenBenchTests.Settle();
        ScreenBenchTests.Settle();
        var first = rows[0].Height.Value;
        Assert.True(first < 520);
        rows[2].Height = new GridLength(120);
        open.Window.UpdateLayout();
        open.Named<GridSplitter>("OutputToolsSplitter").RaiseEvent(
            new VectorEventArgs { RoutedEvent = Avalonia.Controls.Primitives.Thumb.DragCompletedEvent });
        ScreenBenchTests.Settle();

        Assert.Equal(first.ToString("0"), open.Settings.Get("layout.live.height"));
        Assert.Equal("120", open.Settings.Get("layout.preview.height"));
        Assert.Equal((new GridLength(first), new GridLength(120)), (rows[0].Height, rows[2].Height));
    }

    /// <summary>The single box too: its height comes from the same kind of library.</summary>
    [AvaloniaFact]
    public void The_single_box_sized_on_a_taller_screen_fits_too()
    {
        using var open = new OpenWindow(saved: s => s.WriteSize(MainWindowSettings.MergedBoxHeightKey, 900));
        open.Window.Height = 700;
        ScreenBenchTests.Settle();
        ScreenBenchTests.Settle();

        var panel = open.Named<Grid>("RightPanel");
        var tools = open.Named<Control>("ToolsPanel");
        Assert.Equal(panel.Bounds.Height - MainLayout.ToolsMinHeight - 10, panel.RowDefinitions[2].Height.Value, 1d);
        Assert.True(tools.Bounds.Bottom <= panel.Bounds.Height + 0.5, "Las pestañas quedaron fuera de la vista.");

        // Folded, the tabs are a strip: the box takes what that leaves, still not the 900.
        open.Choose(MenuRequest.ToolsCollapsed);
        ScreenBenchTests.Settle();
        ScreenBenchTests.Settle();
        Assert.True(tools.Bounds.Bottom <= panel.Bounds.Height + 0.5, "La tira de pestañas quedó fuera de la vista.");
        Assert.True(panel.RowDefinitions[2].Height.Value < 900);

        open.Window.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("900", open.Settings.Get("layout.output.height"));
    }

    /// <summary>The thin bar leaves every button in sight and the right size to touch, the new version's too.</summary>
    [AvaloniaTheory]
    [InlineData("es")]
    [InlineData("en")]
    [InlineData("it")]
    [InlineData("pt-BR")]
    public void Nothing_of_the_thin_top_bar_is_cut(string language)
    {
        using var _ = new LanguageSettingsTests.InLanguage(language);
        using var open = new OpenWindow(saved: s => s.WriteFlag(MainWindowSettings.TopBarCompactKey, true));
        open.Vm.HasUpdate = true;
        // The narrowest the window gets.
        open.Window.Width = open.Window.MinWidth;
        ScreenBenchTests.Settle();

        var bar = open.Named<Border>("TopBar");
        Assert.True(open.Named<Button>("UpdateAvailableButton").IsEffectivelyVisible);

        // The bar hands out its width piece by piece: the one that does not
        // fit is still as wide as it asks, so it sticks out of the bar or
        // goes under the piece next to it, and is drawn cut.
        var strip = (Panel)bar.Child!;
        // The little button at the start sits in the bar's own padding, on purpose.
        var room = new Rect(strip.Bounds.Size).Inflate(bar.Padding);
        var pieces = strip.Children.Where(c => c.IsVisible && c.Bounds.Width > 0).ToList();
        Assert.Contains(open.Named<Control>("ScreenButtonsFrame"), pieces);
        Assert.Contains(open.Named<Control>("OutputControlsFrame"), pieces);
        foreach (var piece in pieces)
        {
            Assert.True(room.Contains(piece.Bounds), $"«{piece.Name}» se sale de la barra: {piece.Bounds} en {strip.Bounds.Size}.");
            foreach (var other in pieces.Where(o => !ReferenceEquals(o, piece)))
            {
                Assert.False(
                    piece.Bounds.Deflate(0.5).Intersects(other.Bounds),
                    $"«{piece.Name}» y «{other.Name}» se pisan: {piece.Bounds} y {other.Bounds}.");
            }
        }
    }

    /// <summary>On a Mac the row is in the system's bar, with its tick.</summary>
    [AvaloniaFact]
    public void The_bar_of_the_Mac_has_the_row_of_the_thin_top_bar_with_its_tick()
    {
        using var open = new OpenWindow(mac: true);
        var bar = open.Window.MacMenu!;
        var view = Top(bar, "Ver");
        bar.Opening(view);
        var row = RowOf(view, "Achicar la barra de arriba");
        Assert.Equal(MenuItemToggleType.CheckBox, row.ToggleType);
        Assert.False(row.IsChecked);

        Press(row);

        Assert.True(open.Window.Layout.TopBarCompact);
        Assert.Equal("1", open.Settings.Get("layout.topbar.compact"));
        bar.Opening(view);
        Assert.True(RowOf(view, "Achicar la barra de arriba").IsChecked);
    }
}
