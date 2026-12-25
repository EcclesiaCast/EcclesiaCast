using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EcclesiaCast.App;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.ScreenBench.Wpf;

/// <summary>
/// The operator's main window (batch 19) over the sample program
/// (MainWindowSamples): the whole window, the top bar and the right panel
/// (LIVE and PREVIEW merged and split, with a video on the output so its
/// controls show). Nothing here runs the dispatcher (see Program.Main): the
/// window starts its clocks, the welcome tour and the saved layout on Loaded
/// and ContentRendered, and a window that is never shown gets neither. The
/// layout saved in the sample (LIVE and PREVIEW split) is put on as
/// App.xaml.cs does, with AttachLayoutPersistence.
/// </summary>
internal static class MainWindowScreens
{
    /// <summary>What the system's title bar takes from the window.</summary>
    private const double TitleBar = 39;

    // The samples live as long as the bench: the pictures are drawn after Make returns.
    private static readonly List<MainWindowSamples> Samples = [];

    public static IEnumerable<(string Name, Func<FrameworkElement> Make, double Width)> All()
    {
        yield return ("principal", Whole, 1280);
        // At the window's first size (1280) the end of the bar is cut: drawn wider to show it all.
        yield return ("principal-barra", () => TopBar(compact: false), 1440);
        yield return ("principal-salida-juntos", () => Output(split: false), 320);
        yield return ("principal-salida-separados", () => Output(split: true), 320);
        // Batch 20a: the library with the songs tab, and the playlist.
        yield return ("principal-canciones", () => Library(), LeftWidth);
        yield return ("principal-canciones-busqueda", () => Library(vm => vm.SearchText = "cuan"), LeftWidth);
        yield return ("principal-canciones-vacia", () => Library(songs: false), LeftWidth);
        // Batch 28f: the «Sermones» tab of the library.
        yield return ("principal-sermones", () => Library(MainWindowSamples.OpenSermons), LeftWidth);
        yield return ("principal-sermones-vacia", () => Library(vm => vm.ChooseSermonsTabCommand.Execute(null), songs: false), LeftWidth);
        yield return ("principal-playlist", () => Playlist(vm => vm.SelectedPlaylistItem = vm.PlaylistItems[1]), LeftWidth);
        yield return ("principal-playlist-vacia",
            () => Playlist(vm => vm.SelectedPlaylist = vm.Playlists.Single(p => p.Name == MainWindowSamples.EmptyPlaylistName)),
            LeftWidth);
        // Batch 20b: the centre panel with the slide grid.
        yield return ("principal-diapositivas", () => Slides(), SlidesWidth);
        yield return ("principal-diapositivas-busqueda", () => Slides(vm =>
        {
            vm.SlidesOrderLocked = false;
            vm.LyricsSearchText = MainWindowSamples.LyricsWords;
        }), SlidesWidth);
        yield return ("principal-diapositivas-vacia", () => Slides(songs: false), SlidesWidth);
        // Batch 21a: the Bible tab and its tools over the grid. The grid of
        // books takes a library width of its own (MainLayout.BibleGridWidth).
        yield return ("principal-biblia", () => Library(MainWindowSamples.OpenBibleList), LeftWidth);
        yield return ("principal-biblia-grilla", () => Library(MainWindowSamples.OpenBibleGrid), BibleGridWidth);
        yield return ("principal-biblia-busqueda", () => Library(MainWindowSamples.SearchBible), LeftWidth);
        yield return ("principal-biblia-versiones", () => Library(MainWindowSamples.OpenBibleVersions), LeftWidth);
        yield return ("principal-diapositivas-biblia", () => Slides(MainWindowSamples.OpenBibleList), SlidesWidth);
        // Batch 28e: the Bible in its own section, the chapter to read in the middle.
        yield return ("principal-biblia-seccion", () => Library(MainWindowSamples.OpenBibleReading), BibleGridWidth);
        yield return ("principal-diapositivas-lectura", () => Slides(MainWindowSamples.OpenBibleReading), SlidesWidth - (BibleGridWidth - LeftWidth));
        // Batch 21b: the media bar (under the library and the slides) and the
        // text tools with the Music tab, or folded to their icons.
        yield return ("principal-medios", () => Media(MainWindowSamples.OpenMediaBar), MediaWidth);
        yield return ("principal-medios-vacia", () => Media(MainWindowSamples.OpenEmptyMediaTab), MediaWidth);
        yield return ("principal-medios-brillo", () => Media(MainWindowSamples.DarkenMediaBar), MediaWidth);
        yield return ("principal-herramientas-musica", () => Tools(folded: false), RightWidth);
        yield return ("principal-herramientas-iconos", () => Tools(folded: true), RightWidth);
        // Batch 21c: the other six tabs of the text tools, and the welcome tour.
        yield return ("principal-herramientas-texto", () => Tool("TabQuick", MainWindowSamples.WriteQuickText), RightWidth);
        yield return ("principal-herramientas-aviso", () => Tool("TabOverlay", MainWindowSamples.ShowFootNotice), RightWidth);
        yield return ("principal-herramientas-placas", () => Tool("TabPlates", MainWindowSamples.WritePlate), RightWidth);
        yield return ("principal-herramientas-resaltar", () => Tool("TabHighlight", MainWindowSamples.WriteHighlight), RightWidth);
        yield return ("principal-herramientas-notas", () => Tool("TabNotes", MainWindowSamples.ShowNotes), RightWidth);
        yield return ("principal-herramientas-tiempos", () => Tool("TabTimes", MainWindowSamples.RunTimes), RightWidth);
        yield return ("principal-recorrido", Tour, 1280);
        // Batch 28i: the thin top bar, and LIVE and PREVIEW with the heights the operator gave them.
        yield return ("principal-barra-achicada", () => TopBar(compact: true), 1440);
        yield return ("principal-salida-separados-altos", () => Output(split: true, heights: true), 320);
        yield return ("principal-salida-juntos-alto", () => Output(split: false, heights: true), 320);
        // Batch 28h: the Multivista at its first size and at a small one.
        yield return ("multivista", () => Multiview(560), 1100);
        yield return ("multivista-chica", () => Multiview(360), 640);
        yield return ("multivista-baja", () => Multiview(339), 900);
        // Batch 28k: one card of each kind (background of its own with «Brillo», the sermon's card, a verse).
        yield return ("diapositivas-miniaturas", Thumbnails, ThumbnailsWidth);
        // The boxes of the stage screen with their frames and fills, at half size.
        yield return ("escenario-marcos", StageFrames, 960);
        // Batch 28l: the countdown of the main screen in each ready style, with the time frozen.
        yield return ("salida-cuenta-regresiva-estilos", CountdownScreens, CountdownScreensWidth);
        // Batch 28m: the eight ready designs of the name plates, and the label and the QR, over a lyric.
        yield return ("salida-placas-disenos", PlateScreens, PlateScreensWidth);
    }

    /// <summary>The width of the sample of the plates: three screens with 2 around each.</summary>
    private const double PlateScreensWidth = PlateSamples.Columns * (PlateSamples.CellWidth + 4);

    private static FrameworkElement PlateScreens()
    {
        var panel = new WrapPanel { Width = PlateScreensWidth, Background = Brushes.Black };
        foreach (var (_, plate) in PlateSamples.Screens())
        {
            // The slide view of the output window, with a lyric and the plate on it.
            var view = new EcclesiaCast.App.Controls.SlideView
            {
                Width = PlateSamples.CellWidth,
                Height = PlateSamples.CellHeight,
                AnimateTransitions = false,
                Slide = new EcclesiaCast.Core.Presentation.SlideContent(PlateSamples.Lyric),
                NamePlate = plate,
            };
            panel.Children.Add(new Border
            {
                Margin = new Thickness(2),
                Width = PlateSamples.CellWidth,
                Height = PlateSamples.CellHeight,
                Background = Brushes.Black,
                Child = view,
            });
        }

        return panel;
    }

    /// <summary>The width of the sample of the countdown: four screens with 2 around each.</summary>
    private const double CountdownScreensWidth = CountdownSamples.Columns * (CountdownSamples.CellWidth + 4);

    private static FrameworkElement CountdownScreens()
    {
        var panel = new WrapPanel { Width = CountdownScreensWidth, Background = Brushes.Black };
        foreach (var (_, countdown) in CountdownSamples.Screens())
        {
            // The slide view of the output window, with nothing else on it.
            var view = new EcclesiaCast.App.Controls.SlideView
            {
                Width = CountdownSamples.CellWidth,
                Height = CountdownSamples.CellHeight,
                AnimateTransitions = false,
                Countdown = countdown,
            };
            panel.Children.Add(new Border
            {
                Margin = new Thickness(2),
                Width = CountdownSamples.CellWidth,
                Height = CountdownSamples.CellHeight,
                Background = Brushes.Black,
                Child = view,
            });
        }

        return panel;
    }

    private static FrameworkElement StageFrames()
    {
        var canvas = new Canvas { Width = 1920, Height = 1080, Background = Brushes.Black, ClipToBounds = true };
        foreach (var box in StageFrameSamples.Boxes())
            canvas.Children.Add(new EcclesiaCast.App.Controls.StageBoxView(box, null));
        return new Viewbox { Width = 960, Height = 540, Stretch = Stretch.Uniform, Child = canvas };
    }

    /// <summary>The width of the sample of cards: four of 240 with 6 around each.</summary>
    private const double ThumbnailsWidth = 4 * (240 + 12);

    private static FrameworkElement Thumbnails()
    {
        var pixels = ThumbnailSamples.Picture();
        var picture = BitmapSource.Create(ThumbnailSamples.PictureWidth, ThumbnailSamples.PictureHeight, 96, 96,
            PixelFormats.Bgra32, null, pixels, ThumbnailSamples.PictureWidth * 4);
        picture.Freeze();

        var panel = new WrapPanel();
        foreach (var sample in ThumbnailSamples.Cards())
        {
            var card = new EcclesiaCast.App.Controls.SlideThumbnail
            {
                Slide = sample.Slide,
                Backdrop = sample.OwnPicture ? picture : null,
                BackdropBrightness = sample.Brightness,
            };
            panel.Children.Add(new Border
            {
                Width = 240,
                Height = 135,
                Margin = new Thickness(6),
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(Color.FromRgb(0x10, 0x14, 0x1E)),
                BorderBrush = (Brush)Application.Current.Resources["LineBrush"],
                BorderThickness = new Thickness(1),
                Padding = new Thickness(1),
                Child = card,
            });
        }

        // Drawn now: the bench never runs the dispatcher the cards wait for.
        panel.Measure(new Size(ThumbnailsWidth, double.PositiveInfinity));
        panel.Arrange(new Rect(panel.DesiredSize));
        foreach (var card in VisualDescendants<EcclesiaCast.App.Controls.SlideThumbnail>(panel))
            card.DrawNow();
        panel.UpdateLayout();
        return panel;
    }

    /// <summary>
    /// The Multivista over the sample program, as the Mac draws it: without the
    /// TRANSMISIÓN · OBS cell, which needs the page of «/salida» inside a
    /// WebView2 and has no twin there (MissingOnMac, «Transmisión»), and with
    /// the stage over the whole right column, as the Mac leaves it meanwhile
    /// (it only shows in a low window: «multivista-baja»).
    /// </summary>
    private static FrameworkElement Multiview(double height)
    {
        var sample = new MainWindowSamples();
        Samples.Add(sample);
        var vm = sample.Build();
        var window = new EcclesiaCast.App.Views.MultiviewWindow(sample.WindowSettings.Store) { DataContext = vm };
        var grid = (Grid)window.Content;
        var stream = grid.Children.OfType<DockPanel>().Single(d => Grid.GetRow(d) == 2 && Grid.GetColumn(d) == 2);
        grid.Children.Remove(stream);

        // The stage's arrangement is read from the window above it, which is not
        // there once the content is taken out: put by hand, as the window would.
        var stageCell = grid.Children.OfType<DockPanel>().Single(d => Grid.GetRow(d) == 0 && Grid.GetColumn(d) == 2);
        Grid.SetRowSpan(stageCell, 3);
        var stage = stageCell
            .Children.OfType<EcclesiaCast.App.Controls.AspectFitBox>().Single().Child is Border { Child: Viewbox { Child: EcclesiaCast.App.Controls.StageView view } }
            ? view
            : throw new InvalidOperationException("The stage view of the Multivista is not where it was.");
        stage.Layout = vm.ActiveStageLayout;
        return LibraryScreens.Take(window, height - TitleBar);
    }

    /// <summary>One tab of the text tools, with what the sample writes in it.</summary>
    private static FrameworkElement Tool(string tab, Action<MainViewModel> set) =>
        Block("ToolsPanel", ToolsHeight, set, songs: true,
            window: w => ((RadioButton)w.FindName(tab)).IsChecked = true);

    /// <summary>
    /// The whole window with the greeting of the welcome tour over it. The
    /// content is laid out first (the tour measures it) and the tour is then
    /// started as the program does: what it leaves in the queue (the keyboard,
    /// a second look) is never run here.
    /// </summary>
    private static FrameworkElement Tour()
    {
        var window = Window();
        var content = DialogScreens.Take(window, 800 - TitleBar);
        var host = new Border
        {
            Width = 1280,
            Child = content,
            Background = (Brush)Application.Current.Resources["BgBrush"],
        };
        TextElement.SetFontFamily(host, new FontFamily("Segoe UI"));
        TextElement.SetFontSize(host, 12);
        host.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        host.Arrange(new Rect(host.DesiredSize));
        host.UpdateLayout();
        window.StartWelcomeTour();
        host.UpdateLayout();
        return host;
    }

    /// <summary>The media bar spans the library and the slides (270 + 6 + 658), at this height.</summary>
    private const double MediaWidth = 934;

    private const double MediaHeight = 200;

    /// <summary>The right column, and the height the text tools are drawn at (the same in Avalonia).</summary>
    private const double RightWidth = 320;

    private const double ToolsHeight = 520;

    /// <summary>
    /// The media bar. The cards take their picked and live frames on Loaded
    /// (MediaCard_Loaded), which a window never shown does not get: it is
    /// raised by hand on each card once they exist, as the guide says (5).
    /// The 🔇 and «on top» marks of each tab look for the window
    /// (AncestorType=Window), which the content taken out of it no longer has:
    /// they are put as the program puts them, from the same two sets.
    /// </summary>
    private static FrameworkElement Media(Action<MainViewModel> set) =>
        Block("MediaPanel", MediaHeight, set, songs: true, laidOut: window =>
        {
            var cards = (ItemsControl)window.FindName("MediaCards");
            foreach (var card in VisualDescendants<Button>(cards))
                card.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent, card));

            var vm = (MainViewModel)window.DataContext;
            var tabs = (ListBox)window.FindName("MediaTabsList");
            foreach (var row in VisualDescendants<ListBoxItem>(tabs))
            {
                var tab = (string)row.DataContext;
                if (row.Template.FindName("muteIcon", row) is FrameworkElement mute)
                    mute.Visibility = vm.MutedMediaTabs.Contains(tab) ? Visibility.Visible : Visibility.Collapsed;
                if (row.Template.FindName("onTopIcon", row) is FrameworkElement onTop)
                    onTop.Visibility = vm.OnTopMediaTabs.Contains(tab) ? Visibility.Visible : Visibility.Collapsed;

                // Batch 28j: the ▶ of a carrusel and the 📡 of the stream have no
                // name in the template; they are found by what they say.
                foreach (var mark in VisualDescendants<TextBlock>(row))
                {
                    if (mark.Text == "▶")
                        mark.Visibility = vm.SlideshowMediaTabs.Contains(tab) ? Visibility.Visible : Visibility.Collapsed;
                    else if (mark.Text == "📡")
                        mark.Visibility = vm.StreamMediaTabs.Contains(tab) ? Visibility.Visible : Visibility.Collapsed;
                }
            }
        });

    /// <summary>
    /// The text tools with the Music tab chosen (the audio list, one loaded),
    /// or folded to their strip of icons as Ver leaves them: then only as tall
    /// as the strip, as the window gives it (NaN: its own height).
    /// </summary>
    private static FrameworkElement Tools(bool folded) =>
        Block("ToolsPanel", folded ? double.NaN : ToolsHeight, MainWindowSamples.LoadAudio, songs: true,
            settings: folded ? s => s.WriteFlag(MainWindowSettings.ToolsCollapsedKey, true) : null,
            window: w => ((RadioButton)w.FindName("TabMusic")).IsChecked = true);

    private static IEnumerable<T> VisualDescendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T found)
                yield return found;
            foreach (var deeper in VisualDescendants<T>(child))
                yield return deeper;
        }
    }

    private const double BibleGridWidth = 420;

    /// <summary>The width of the centre column in a window of 1280, and the height the grid is drawn at (the same in Avalonia).</summary>
    private const double SlidesWidth = 658;

    private const double SlidesHeight = 480;

    /// <summary>
    /// The centre panel. What is set goes into the program before the window
    /// gets it: the window never hears of a search, so it has no slide to bring
    /// into view.
    /// </summary>
    private static FrameworkElement Slides(Action<MainViewModel>? set = null, bool songs = true) =>
        Block("SlidesPanel", SlidesHeight, set: null, songs, before: set, laidOut: PlaceBibleTools);

    /// <summary>
    /// The Bible's tools beside the title or under it, by the program's own rule.
    /// MainWindow.PlaceBibleGridTools leaves at once in a window that is never
    /// shown (its IsVisible is false), so without this the picture has them
    /// always beside the title, over it, as the program never does.
    /// </summary>
    private static void PlaceBibleTools(MainWindow window)
    {
        var tools = (WrapPanel)window.FindName("BibleGridTools");
        if (tools.Visibility != Visibility.Visible)
            return;

        var wanted = tools.Children.OfType<FrameworkElement>().Sum(child =>
        {
            child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return child.DesiredSize.Width;
        });
        var header = (FrameworkElement)window.FindName("GridHeader");
        var below = MainLayout.BibleToolsGoBelowTitle(header.ActualWidth, wanted);
        DockPanel.SetDock(tools, below ? Dock.Bottom : Dock.Right);
        tools.Margin = new Thickness(0, below ? 6 : 0, 0, 0);
    }

    /// <summary>The width of the left column and the heights the two blocks are drawn at (the same in Avalonia).</summary>
    private const double LeftWidth = 270;

    private const double LibraryHeight = 420;

    private const double PlaylistHeight = 240;

    private static FrameworkElement Library(Action<MainViewModel>? set = null, bool songs = true) =>
        Block("LibraryPanel", LibraryHeight, set, songs);

    private static FrameworkElement Playlist(Action<MainViewModel>? set = null) =>
        Block("PlaylistPanel", PlaylistHeight, set, songs: true);

    /// <summary>
    /// A block of the left column, at the size asked for. It is laid out inside
    /// the whole window and then cut out of it: taken out on its own, the tabs
    /// of the library (options with a GroupName) come out unticked (guide, 5).
    /// </summary>
    private static FrameworkElement Block(
        string name, double height, Action<MainViewModel>? set, bool songs, Action<MainViewModel>? before = null,
        Action<MainWindowSettings>? settings = null, Action<MainWindow>? window = null, Action<MainWindow>? laidOut = null)
    {
        var whole = Window(songs: songs, before: before, settings: settings);
        set?.Invoke((MainViewModel)whole.DataContext);
        window?.Invoke(whole);
        return Cut(whole, name, height, laidOut);
    }

    private static FrameworkElement Cut(MainWindow window, string name, double height, Action<MainWindow>? laidOut)
    {
        var part = (FrameworkElement)window.FindName(name);
        part.Height = height;
        part.VerticalAlignment = VerticalAlignment.Top;
        // The block takes the whole left column, so its height fits.
        Grid.SetRow(part, 0);
        Grid.SetRowSpan(part, 3);

        var content = DialogScreens.Take(window, 800 - TitleBar);
        var host = new Border
        {
            Width = 1280,
            Child = content,
            Background = (Brush)Application.Current.Resources["BgBrush"],
        };
        TextElement.SetFontFamily(host, new FontFamily("Segoe UI"));
        TextElement.SetFontSize(host, 12);
        host.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        host.Arrange(new Rect(host.DesiredSize));
        host.UpdateLayout();
        if (laidOut is not null)
        {
            laidOut(window);
            host.UpdateLayout();
        }

        // The cards of the slide grid draw themselves when the computer is free,
        // which never happens here (batch 28k): drawn now, so the picture shows
        // the slides as the program does.
        var cards = VisualDescendants<EcclesiaCast.App.Controls.SlideThumbnail>(part).ToList();
        if (cards.Count > 0)
        {
            foreach (var card in cards)
                card.DrawNow();
            host.UpdateLayout();
        }

        // Out of their window, the options of one GroupName untick those of
        // the windows drawn before and can be left all unticked: here each
        // picture gets its own group and reads the program's value again.
        foreach (var option in Descendants<RadioButton>(part).Where(o => o.GroupName.Length > 0))
        {
            option.GroupName += Samples.Count;
            BindingOperations.GetBindingExpression(option, ToggleButton.IsCheckedProperty)?.UpdateTarget();
        }

        host.UpdateLayout();

        var size = new Size(part.ActualWidth, part.ActualHeight);
        var drawing = new DrawingVisual();
        using (var context = drawing.RenderOpen())
            context.DrawRectangle(new VisualBrush(part), null, new Rect(size));
        var picture = new RenderTargetBitmap(
            (int)Math.Ceiling(size.Width), (int)Math.Ceiling(size.Height), 96, 96, PixelFormats.Pbgra32);
        picture.Render(drawing);
        picture.Freeze();
        return new Image { Source = picture, Width = size.Width, Height = size.Height, Stretch = Stretch.None };
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            if (child is T found)
                yield return found;
            foreach (var deeper in Descendants<T>(child))
                yield return deeper;
        }
    }

    /// <summary>After drawing: the temporary libraries of the samples go away.</summary>
    public static void CleanUp()
    {
        foreach (var sample in Samples)
            sample.Dispose();
        Samples.Clear();
    }

    private static MainWindow Window(
        bool split = false, bool video = false, bool songs = true, Action<MainViewModel>? before = null,
        Action<MainWindowSettings>? settings = null)
    {
        var sample = new MainWindowSamples(songs);
        Samples.Add(sample);
        settings?.Invoke(sample.WindowSettings);
        var vm = sample.Build(split);
        if (video)
            MainWindowSamples.PlayVideo(vm);
        before?.Invoke(vm);

        var window = new MainWindow { DataContext = vm };
        window.AttachLayoutPersistence(sample.WindowSettings, _ => { });
        return window;
    }

    private static FrameworkElement Whole() => DialogScreens.Take(Window(), 800 - TitleBar);

    /// <summary>The bar under the menu: the second row of the window.</summary>
    private static FrameworkElement TopBar(bool compact = false)
    {
        var window = Window(settings: compact ? s => s.WriteFlag(MainWindowSettings.TopBarCompactKey, true) : null);
        var content = (Grid)window.FindName("WindowContent");
        var bar = content.Children.OfType<Border>().Single(b => Grid.GetRow(b) == 1);
        return Detach(window, bar);
    }

    /// <summary>LIVE and PREVIEW, without the text tools under them (batch 21 on the Mac).</summary>
    private static FrameworkElement Output(bool split, bool heights = false)
    {
        // The heights the operator dragged them to (the same in Avalonia).
        var window = Window(split, video: true, settings: heights
            ? s =>
            {
                s.WriteSize(MainWindowSettings.LiveBoxHeightKey, 150);
                s.WriteSize(MainWindowSettings.PreviewBoxHeightKey, 190);
                s.WriteSize(MainWindowSettings.MergedBoxHeightKey, 160);
            }
            : null);
        var panel = (Grid)window.FindName("RightPanel");
        panel.Children.Remove((UIElement)window.FindName("ToolsPanel"));
        panel.RowDefinitions[4].MinHeight = 0;
        panel.RowDefinitions[4].Height = GridLength.Auto;
        return Detach(window, panel);
    }

    /// <summary>A part of the window, drawn on its own with the window's data.</summary>
    private static FrameworkElement Detach(MainWindow window, FrameworkElement part)
    {
        ((Panel)part.Parent).Children.Remove(part);
        part.DataContext = window.DataContext;
        Grid.SetRow(part, 0);
        Grid.SetColumn(part, 0);
        Grid.SetRowSpan(part, 1);
        return part;
    }
}
