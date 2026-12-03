using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EcclesiaCast.App;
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
        yield return ("principal-barra", TopBar, 1440);
        yield return ("principal-salida-juntos", () => Output(split: false), 320);
        yield return ("principal-salida-separados", () => Output(split: true), 320);
        // Batch 20a: the library with the songs tab, and the playlist.
        yield return ("principal-canciones", () => Library(), LeftWidth);
        yield return ("principal-canciones-busqueda", () => Library(vm => vm.SearchText = "cuan"), LeftWidth);
        yield return ("principal-canciones-vacia", () => Library(songs: false), LeftWidth);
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
        Block("SlidesPanel", SlidesHeight, set: null, songs, before: set);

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
        string name, double height, Action<MainViewModel>? set, bool songs, Action<MainViewModel>? before = null)
    {
        var window = Window(songs: songs, before: before);
        set?.Invoke((MainViewModel)window.DataContext);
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
        bool split = false, bool video = false, bool songs = true, Action<MainViewModel>? before = null)
    {
        var sample = new MainWindowSamples(songs);
        Samples.Add(sample);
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
    private static FrameworkElement TopBar()
    {
        var window = Window();
        var content = (Grid)window.FindName("WindowContent");
        var bar = content.Children.OfType<Border>().Single(b => Grid.GetRow(b) == 1);
        return Detach(window, bar);
    }

    /// <summary>LIVE and PREVIEW, without the text tools under them (batch 21 on the Mac).</summary>
    private static FrameworkElement Output(bool split)
    {
        var window = Window(split, video: true);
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
