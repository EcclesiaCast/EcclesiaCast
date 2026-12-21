using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.VisualTree;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The operator's window of the Mac in the screens bench, with the same names
/// as tests/EcclesiaCast.ScreenBench.Wpf/MainWindowScreens.cs: the whole
/// window, the top bar and the right panel (merged and split, with a video so
/// its controls show). The parts are drawn inside the window, so they keep
/// its styles.
/// </summary>
[Collection("Programa")]
public sealed class MainWindowScreenTests
{
    /// <summary>The window of WPF is 1280 × 800 with the system's title bar (39); Avalonia's size is without it.</summary>
    private const double Height = 800 - 39;

    [AvaloniaFact]
    public void The_whole_window_is_drawn()
    {
        using var open = new MainWindowTests.OpenWindow();
        open.Window.Width = 1280;
        open.Window.Height = Height;
        ScreenBenchTests.Settle();

        var size = ScreenBenchTests.Save(open.Window.CaptureRenderedFrame()!, "principal");
        Assert.Equal(1280, size.Width);
    }

    /// <summary>The whole window with the greeting of the welcome tour over it.</summary>
    [AvaloniaFact]
    public void The_welcome_tour_is_drawn()
    {
        using var open = new MainWindowTests.OpenWindow();
        open.Window.Width = 1280;
        open.Window.Height = Height;
        ScreenBenchTests.Settle();

        open.Window.StartWelcomeTour();
        ScreenBenchTests.Settle();

        var size = ScreenBenchTests.Save(open.Window.CaptureRenderedFrame()!, "principal-recorrido");
        Assert.Equal(1280, size.Width);
    }

    /// <summary>
    /// The whole window as the Mac draws it (⌘1 to ⌘4 on the buttons, the
    /// command key in the helps): there is no WPF twin, so no comparison.
    /// </summary>
    [AvaloniaFact]
    public void The_whole_window_is_drawn_as_on_the_Mac()
    {
        using var open = new MainWindowTests.OpenWindow(mac: true);
        open.Window.Width = 1280;
        open.Window.Height = Height;
        ScreenBenchTests.Settle();

        var size = ScreenBenchTests.Save(open.Window.CaptureRenderedFrame()!, "principal-mac");
        Assert.Equal(1280, size.Width);
    }

    /// <summary>The card of the welcome tour that talks about the Bible, as the Mac reads it (⌘+clic).</summary>
    [AvaloniaFact]
    public void The_Bible_card_of_the_tour_is_drawn_as_on_the_Mac()
    {
        using var open = new MainWindowTests.OpenWindow(mac: true);
        open.Window.Width = 1280;
        open.Window.Height = Height;
        ScreenBenchTests.Settle();

        open.Window.StartWelcomeTour();
        ScreenBenchTests.Settle();
        var next = open.Window.TourLayer.FindControl<Button>("NextButton")!;
        for (var i = 0; i < 2; i++)
        {
            next.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            ScreenBenchTests.Settle();
        }

        // The light glides to the Bible on a clock of real time (a third of a
        // second): taken before it gets there, the picture caught it half way
        // and changed from one run to the next.
        // The card fades in on Avalonia's own clock (220 ms), not the light's:
        // with the computer busy it could still be half way when the light
        // got there (review of 28j). Both are waited for.
        var card = open.Window.TourLayer.FindControl<Control>("Card")!;
        var gliding = System.Diagnostics.Stopwatch.StartNew();
        while ((open.Window.TourLayer.IsGliding || card.Opacity < 1) && gliding.Elapsed < TimeSpan.FromSeconds(5))
        {
            Thread.Sleep(20);
            ScreenBenchTests.Settle();
        }

        Assert.False(open.Window.TourLayer.IsGliding, "La luz del recorrido no llegó a la Biblia.");
        Assert.Equal(1, card.Opacity);
        ScreenBenchTests.Settle();
        var size = ScreenBenchTests.Save(open.Window.CaptureRenderedFrame()!, "recorrido-biblia-mac");
        Assert.Equal(1280, size.Width);
    }

    [AvaloniaFact]
    public void The_top_bar_is_drawn()
    {
        using var open = new MainWindowTests.OpenWindow();
        // At 1280 the end of the bar is cut, as in WPF: drawn wider to show it all.
        open.Window.Width = 1440;
        ScreenBenchTests.Settle();

        var bar = open.Named<Grid>("WindowContent").Children.OfType<Border>().Single(b => Grid.GetRow(b) == 1);
        var size = ScreenBenchTests.Save(ScreenBenchTests.CaptureOf(bar), "principal-barra");
        Assert.Equal(1440, size.Width);
    }

    /// <summary>The width of the left column and the height the library block is drawn at (as in WPF).</summary>
    private const double LeftWidth = 270;

    private const double LibraryHeight = 420;

    /// <summary>Batch 28f: the «Sermones» tab, with its two sermons and with none.</summary>
    [AvaloniaTheory]
    [InlineData("principal-sermones", true)]
    [InlineData("principal-sermones-vacia", false)]
    public void The_sermons_tab_is_drawn(string name, bool sermons)
    {
        using var open = new MainWindowTests.OpenWindow(songs: sermons);
        if (sermons)
            ScreenSamples.MainWindowSamples.OpenSermons(open.Vm);
        else
            open.Vm.ChooseSermonsTabCommand.Execute(null);

        Assert.Equal((int)LeftWidth, DrawBlock(open, "LibraryPanel", LibraryHeight, name));
    }

    [AvaloniaTheory]
    [InlineData("principal-canciones", true, "")]
    [InlineData("principal-canciones-busqueda", true, "cuan")]
    [InlineData("principal-canciones-vacia", false, "")]
    public void The_songs_tab_is_drawn(string name, bool songs, string search)
    {
        using var open = new MainWindowTests.OpenWindow(songs: songs);
        open.Vm.SearchText = search;

        Assert.Equal((int)LeftWidth, DrawBlock(open, "LibraryPanel", LibraryHeight, name));
    }

    private const double PlaylistHeight = 240;

    [AvaloniaTheory]
    [InlineData("principal-playlist", false)]
    [InlineData("principal-playlist-vacia", true)]
    public void The_playlist_is_drawn(string name, bool empty)
    {
        using var open = new MainWindowTests.OpenWindow();
        // As in WPF: the passage chosen, or the playlist with nothing.
        if (empty)
            open.Vm.SelectedPlaylist = open.Vm.Playlists.Single(p => p.Name == ScreenSamples.MainWindowSamples.EmptyPlaylistName);
        else
            open.Vm.SelectedPlaylistItem = open.Vm.PlaylistItems[1];

        Assert.Equal((int)LeftWidth, DrawBlock(open, "PlaylistPanel", PlaylistHeight, name));
    }

    /// <summary>The width of the centre column in a window of 1280, and the height the grid is drawn at (as in WPF).</summary>
    private const double SlidesWidth = 658;

    private const double SlidesHeight = 480;

    [AvaloniaTheory]
    [InlineData("principal-diapositivas", true, false)]
    [InlineData("principal-diapositivas-busqueda", true, true)]
    [InlineData("principal-diapositivas-vacia", false, false)]
    public void The_slide_grid_is_drawn(string name, bool songs, bool searching)
    {
        using var open = new MainWindowTests.OpenWindow(songs: songs);
        if (searching)
        {
            open.Vm.SlidesOrderLocked = false;
            open.Vm.LyricsSearchText = ScreenSamples.MainWindowSamples.LyricsWords;
        }

        Assert.Equal((int)SlidesWidth, DrawBlock(open, "SlidesPanel", SlidesHeight, name));
    }

    /// <summary>The grid of books takes a library width of its own (MainLayout.DefaultBibleGridWidth).</summary>
    private const double BibleGridWidth = 420;

    [AvaloniaTheory]
    [InlineData("principal-biblia")]
    [InlineData("principal-biblia-grilla")]
    [InlineData("principal-biblia-busqueda")]
    [InlineData("principal-biblia-versiones")]
    public void The_Bible_tab_is_drawn(string name)
    {
        using var open = new MainWindowTests.OpenWindow();
        Action<MainViewModel> state = name switch
        {
            "principal-biblia" => ScreenSamples.MainWindowSamples.OpenBibleList,
            "principal-biblia-grilla" => ScreenSamples.MainWindowSamples.OpenBibleGrid,
            "principal-biblia-busqueda" => ScreenSamples.MainWindowSamples.SearchBible,
            _ => ScreenSamples.MainWindowSamples.OpenBibleVersions,
        };
        state(open.Vm);

        var width = name == "principal-biblia-grilla" ? BibleGridWidth : LeftWidth;
        Assert.Equal((int)width, DrawBlock(open, "LibraryPanel", LibraryHeight, name));
    }

    [AvaloniaFact]
    public void The_slide_grid_with_a_chapter_is_drawn()
    {
        using var open = new MainWindowTests.OpenWindow();
        ScreenSamples.MainWindowSamples.OpenBibleList(open.Vm);

        Assert.Equal((int)SlidesWidth, DrawBlock(open, "SlidesPanel", SlidesHeight, "principal-diapositivas-biblia"));
    }

    /// <summary>
    /// The Bible in its own section: the library column is wide and the middle
    /// reads the chapter, one row a verse (not the cards), with the names of the versions over it.
    /// </summary>
    [AvaloniaFact]
    public void The_Bible_in_its_own_section_is_drawn()
    {
        using var open = new MainWindowTests.OpenWindow();
        ScreenSamples.MainWindowSamples.OpenBibleReading(open.Vm);

        Assert.Equal((int)BibleGridWidth, DrawBlock(open, "LibraryPanel", LibraryHeight, "principal-biblia-seccion"));
        Assert.Equal((int)(SlidesWidth - (BibleGridWidth - LeftWidth)),
            DrawBlock(open, "SlidesPanel", SlidesHeight, "principal-diapositivas-lectura"));

        var block = open.Named<SlidesBlock>("SlideView");
        var inGrid = block.FindControl<ItemsControl>("SlideGrid")!.GetVisualDescendants().OfType<Border>().ToList();
        var verses = inGrid.Where(b => b.Classes.Contains("verse")).ToList();
        Assert.NotEmpty(verses);
        Assert.All(verses, v => Assert.True(v.IsEffectivelyVisible));
        Assert.DoesNotContain(inGrid, b => b.Classes.Contains("card") && b.IsEffectivelyVisible);
        Assert.True(block.FindControl<Grid>("BibleReadingHeader")!.IsEffectivelyVisible);
    }

    /// <summary>With the section turned off the middle goes back to the cards.</summary>
    [AvaloniaFact]
    public void The_Bible_cards_come_back_without_the_section()
    {
        using var open = new MainWindowTests.OpenWindow();
        ScreenSamples.MainWindowSamples.OpenBibleList(open.Vm);
        ScreenBenchTests.Settle();

        var block = open.Named<SlidesBlock>("SlideView");
        var inGrid = block.FindControl<ItemsControl>("SlideGrid")!.GetVisualDescendants().OfType<Border>().ToList();
        Assert.DoesNotContain(inGrid, b => b.Classes.Contains("verse") && b.IsEffectivelyVisible);
        Assert.Contains(inGrid, b => b.Classes.Contains("card") && b.IsEffectivelyVisible);
        Assert.False(block.FindControl<Grid>("BibleReadingHeader")!.IsEffectivelyVisible);
    }

    /// <summary>The media bar spans the library and the slides (270 + 6 + 658), at this height (as in WPF).</summary>
    private const double MediaWidth = 934;

    private const double MediaHeight = 200;

    [AvaloniaTheory]
    [InlineData("principal-medios")]
    [InlineData("principal-medios-vacia")]
    [InlineData("principal-medios-brillo")]
    public void The_media_bar_is_drawn(string name)
    {
        using var open = new MainWindowTests.OpenWindow();
        if (name == "principal-medios")
            ScreenSamples.MainWindowSamples.OpenMediaBar(open.Vm);
        else if (name == "principal-medios-brillo")
            ScreenSamples.MainWindowSamples.DarkenMediaBar(open.Vm);
        else
            ScreenSamples.MainWindowSamples.OpenEmptyMediaTab(open.Vm);

        Assert.Equal((int)MediaWidth, DrawBlock(open, "MediaPanel", MediaHeight, name));
    }

    /// <summary>The right column, and the height the text tools are drawn at (as in WPF).</summary>
    private const double RightWidth = 320;

    private const double ToolsHeight = 520;

    /// <summary>
    /// The text tools with the Music tab chosen (one audio loaded), or folded
    /// to their strip of icons: then only as tall as the strip.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("principal-herramientas-texto", "TabQuick", false)]
    [InlineData("principal-herramientas-aviso", "TabOverlay", false)]
    [InlineData("principal-herramientas-resaltar", "TabHighlight", false)]
    [InlineData("principal-herramientas-notas", "TabNotes", false)]
    [InlineData("principal-herramientas-placas", "TabPlates", false)]
    [InlineData("principal-herramientas-tiempos", "TabTimes", false)]
    [InlineData("principal-herramientas-musica", "TabMusic", false)]
    [InlineData("principal-herramientas-iconos", "TabMusic", true)]
    [InlineData("principal-herramientas-cuenta", "TabCountdown", false)]
    public void The_text_tools_are_drawn(string name, string tab, bool folded)
    {
        using var open = new MainWindowTests.OpenWindow();
        switch (tab)
        {
            case "TabQuick":
                ScreenSamples.MainWindowSamples.WriteQuickText(open.Vm);
                break;
            case "TabOverlay":
                ScreenSamples.MainWindowSamples.ShowFootNotice(open.Vm);
                break;
            case "TabHighlight":
                ScreenSamples.MainWindowSamples.WriteHighlight(open.Vm);
                break;
            case "TabNotes":
                ScreenSamples.MainWindowSamples.ShowNotes(open.Vm);
                break;
            case "TabPlates":
                ScreenSamples.MainWindowSamples.WritePlate(open.Vm);
                break;
            case "TabTimes":
                ScreenSamples.MainWindowSamples.RunTimes(open.Vm);
                break;
            case "TabCountdown":
                break;
            default:
                ScreenSamples.MainWindowSamples.LoadAudio(open.Vm);
                break;
        }

        open.Named<RadioButton>(tab).IsChecked = true;
        if (folded)
            open.Named<Button>("ToolsCollapseButton").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));

        Assert.Equal((int)RightWidth, DrawBlock(open, "ToolsPanel", folded ? double.NaN : ToolsHeight, name));
    }

    /// <summary>A block of the window at the size of the WPF picture; returns its width.</summary>
    private static int DrawBlock(MainWindowTests.OpenWindow open, string block, double height, string name)
    {
        open.Window.Height = Height;
        var part = open.Named<Border>(block);
        part.Height = height;
        part.VerticalAlignment = VerticalAlignment.Top;
        // The block may span the row the layout gives it: the other ones go.
        Grid.SetRow(part, 0);
        Grid.SetRowSpan(part, 3);
        ScreenBenchTests.Settle();
        return ScreenBenchTests.Save(ScreenBenchTests.CaptureOf(part), name).Width;
    }

    [AvaloniaTheory]
    [InlineData("principal-salida-juntos", false)]
    [InlineData("principal-salida-separados", true)]
    public void The_live_and_the_preview_are_drawn(string name, bool split)
    {
        using var open = new MainWindowTests.OpenWindow(split, video: true);
        open.Window.Height = Height;

        // Without the text tools under them (batch 21 on the Mac), as in WPF.
        var panel = open.Named<Grid>("RightPanel");
        panel.Children.Remove(open.Named<Control>("ToolsPanel"));
        panel.RowDefinitions[4].MinHeight = 0;
        panel.RowDefinitions[4].Height = GridLength.Auto;
        panel.VerticalAlignment = VerticalAlignment.Top;
        ScreenBenchTests.Settle();

        var size = ScreenBenchTests.Save(ScreenBenchTests.CaptureOf(panel), name);
        Assert.Equal(320, size.Width);
    }

    /// <summary>Batch 28i: the thin top bar, as WPF leaves it (the same sizes as the bar above).</summary>
    [AvaloniaFact]
    public void The_thin_top_bar_is_drawn()
    {
        using var open = new MainWindowTests.OpenWindow(
            saved: s => s.WriteFlag(MainWindowSettings.TopBarCompactKey, true));
        open.Window.Width = 1440;
        ScreenBenchTests.Settle();

        var bar = open.Named<Grid>("WindowContent").Children.OfType<Border>().Single(b => Grid.GetRow(b) == 1);
        var size = ScreenBenchTests.Save(ScreenBenchTests.CaptureOf(bar), "principal-barra-achicada");
        Assert.Equal(1440, size.Width);
    }

    /// <summary>Batch 28i: LIVE and PREVIEW with the heights the operator gave them (the same numbers as the WPF bench).</summary>
    [AvaloniaTheory]
    [InlineData("principal-salida-separados-altos", true)]
    [InlineData("principal-salida-juntos-alto", false)]
    public void The_live_and_the_preview_with_their_own_heights_are_drawn(string name, bool split)
    {
        using var open = new MainWindowTests.OpenWindow(split, video: true, saved: s =>
        {
            s.WriteSize(MainWindowSettings.LiveBoxHeightKey, 150);
            s.WriteSize(MainWindowSettings.PreviewBoxHeightKey, 190);
            s.WriteSize(MainWindowSettings.MergedBoxHeightKey, 160);
        });
        open.Window.Height = Height;

        var panel = open.Named<Grid>("RightPanel");
        panel.Children.Remove(open.Named<Control>("ToolsPanel"));
        panel.RowDefinitions[4].MinHeight = 0;
        panel.RowDefinitions[4].Height = GridLength.Auto;
        panel.VerticalAlignment = VerticalAlignment.Top;
        ScreenBenchTests.Settle();

        var size = ScreenBenchTests.Save(ScreenBenchTests.CaptureOf(panel), name);
        Assert.Equal(320, size.Width);
    }
}
