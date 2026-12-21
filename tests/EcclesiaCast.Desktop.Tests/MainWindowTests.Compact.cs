using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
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
}
