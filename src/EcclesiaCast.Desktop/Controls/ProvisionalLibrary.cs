using System.ComponentModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// PROVISORIO. The lists of the old test window (batch 13), moved as they
/// were into the library's place of the main window (batch 19) so the Mac
/// can still be tried out: songs, the Bible, the slides and the background
/// videos. Every button is a command of <see cref="MainViewModel"/> and every
/// list one of its collections, with no logic of its own; its look does not
/// matter. Nothing is added to it: the batch that brings the real library
/// (20) deletes it.
/// </summary>
public sealed class ProvisionalLibrary : UserControl
{
    private readonly MainViewModel _vm;
    private readonly ListBox _songs;
    private readonly ListBox _slides;
    private readonly ListBox _books;
    private readonly ListBox _videos;
    private readonly ComboBox _versions;
    private readonly ComboBox _mediaTabs;
    private readonly WrapPanel _chapters = new();
    private readonly WrapPanel _verses = new();

    public ProvisionalLibrary(MainViewModel vm)
    {
        _vm = vm;

        // ── Canciones ────────────────────────────────────────────
        var search = new TextBox { PlaceholderText = "Buscar canción…", Text = vm.SearchText };
        search.TextChanged += (_, _) => vm.SearchText = search.Text ?? string.Empty;
        _songs = new ListBox
        {
            Height = 160,
            ItemsSource = vm.Songs,
            ItemTemplate = new FuncDataTemplate<Song>((song, _) => new TextBlock { Text = song?.Title }),
        };
        _songs.SelectionChanged += (_, _) =>
        {
            if (_songs.SelectedItem is Song song && !ReferenceEquals(song, vm.SelectedSong))
            {
                vm.SelectedSong = song;
                vm.ShowSongsTabCommand.Execute(null);
            }
        };

        // ── Biblia ───────────────────────────────────────────────
        _versions = new ComboBox
        {
            ItemsSource = vm.BibleVersionOptions,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemTemplate = new FuncDataTemplate<BibleVersionOption>((option, _) =>
                new TextBlock { Text = option is null ? "" : $"{option.Info.Abbreviation} — {option.Info.Name}" }),
        };
        _versions.SelectionChanged += (_, _) =>
        {
            if (_versions.SelectedItem is BibleVersionOption option)
                Run(vm.ChooseVersionCommand, option);
        };
        _books = new ListBox
        {
            Height = 160,
            ItemsSource = vm.BibleBooksAvailable,
            ItemTemplate = new FuncDataTemplate<BibleBookInfo>((book, _) => new TextBlock { Text = book?.Name }),
        };
        _books.SelectionChanged += (_, _) =>
        {
            if (_books.SelectedItem is BibleBookInfo book && book != vm.SelectedBibleBook)
            {
                vm.ShowBibleTabCommand.Execute(null);
                vm.SelectedBibleBook = book;
            }
        };
        vm.BibleChapters.CollectionChanged += (_, _) => FillChapters();
        vm.BibleVerses.CollectionChanged += (_, _) => FillVerses();

        // ── Diapositivas ─────────────────────────────────────────
        _slides = new ListBox
        {
            Height = 200,
            ItemsSource = vm.Slides,
            ItemTemplate = new FuncDataTemplate<SlideItemViewModel>((slide, _) => new TextBlock
            {
                Text = slide is null ? "" : $"{slide.Label}  {slide.PreviewText}",
                TextWrapping = TextWrapping.Wrap,
                MaxHeight = 60,
            }),
        };
        _slides.DoubleTapped += (_, _) => ProjectSelectedSlide();
        _slides.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
                ProjectSelectedSlide();
        };

        var slideButtons = new WrapPanel();
        slideButtons.Children.Add(Command("◀ Anterior", vm.PreviousSlideCommand));
        slideButtons.Children.Add(Command("Siguiente ▶", vm.NextSlideCommand));
        slideButtons.Children.Add(Command("Proyectar la elegida", null, ProjectSelectedSlide));

        // ── Videos de fondo (las pestañas de la biblioteca) ──────
        _mediaTabs = new ComboBox { ItemsSource = vm.MediaTabs, HorizontalAlignment = HorizontalAlignment.Stretch };
        _mediaTabs.SelectionChanged += (_, _) =>
        {
            if (_mediaTabs.SelectedItem is string tab && tab != vm.SelectedMediaTab)
                vm.SelectedMediaTab = tab;
        };
        _videos = new ListBox
        {
            Height = 140,
            ItemTemplate = new FuncDataTemplate<MediaItem>((item, _) => new TextBlock { Text = item?.Name }),
        };
        FillVideos();
        vm.MediaItems.CollectionChanged += (_, _) => FillVideos();

        var backgroundButtons = new WrapPanel();
        backgroundButtons.Children.Add(Command("Usar de fondo", null, () => Run(vm.ApplyBackgroundCommand, _videos.SelectedItem)));
        backgroundButtons.Children.Add(Command("Sacar el fondo", vm.ClearBackgroundCommand));

        var all = new StackPanel { Margin = new Thickness(10, 0, 10, 10) };
        all.Children.Add(Label("Canciones"));
        all.Children.Add(search);
        all.Children.Add(_songs);
        all.Children.Add(Label("Biblia"));
        all.Children.Add(_versions);
        all.Children.Add(_books);
        all.Children.Add(Label("Capítulo"));
        all.Children.Add(_chapters);
        all.Children.Add(Label("Versículo"));
        all.Children.Add(_verses);
        all.Children.Add(Label("Diapositivas (doble clic o Enter para proyectar)"));
        all.Children.Add(slideButtons);
        all.Children.Add(_slides);
        all.Children.Add(Label("Video de fondo (de la biblioteca)"));
        all.Children.Add(_mediaTabs);
        all.Children.Add(_videos);
        all.Children.Add(backgroundButtons);
        Content = new ScrollViewer { Content = all };

        vm.PropertyChanged += OnViewModelChanged;
        DetachedFromVisualTree += (_, _) => vm.PropertyChanged -= OnViewModelChanged;
        SyncFromViewModel();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e) => SyncFromViewModel();

    /// <summary>What the view model says, shown back: the choices made and the slide that is live.</summary>
    private void SyncFromViewModel()
    {
        if (!ReferenceEquals(_songs.SelectedItem, _vm.SelectedSong))
            _songs.SelectedItem = _vm.SelectedSong;
        if (!Equals(_books.SelectedItem, _vm.SelectedBibleBook))
            _books.SelectedItem = _vm.SelectedBibleBook;
        if (!Equals(_mediaTabs.SelectedItem, _vm.SelectedMediaTab))
            _mediaTabs.SelectedItem = _vm.SelectedMediaTab;
        if (!ReferenceEquals(_versions.SelectedItem, _vm.SelectedBibleVersionOption))
            _versions.SelectedItem = _vm.SelectedBibleVersionOption;
        if (_vm.LiveSlideIndex >= 0 && _vm.LiveSlideIndex < _vm.Slides.Count)
            _slides.SelectedIndex = _vm.LiveSlideIndex;
    }

    private void ProjectSelectedSlide()
    {
        if (_slides.SelectedItem is SlideItemViewModel slide)
            Run(_vm.ProjectSlideCommand, slide);
    }

    private void FillChapters()
    {
        _chapters.Children.Clear();
        foreach (var chapter in _vm.BibleChapters)
            _chapters.Children.Add(Small(chapter.Number.ToString(), () => Run(_vm.SelectChapterCommand, chapter)));
    }

    private void FillVerses()
    {
        _verses.Children.Clear();
        foreach (var verse in _vm.BibleVerses)
            _verses.Children.Add(Small(verse.Number.ToString(), () => Run(_vm.SelectVerseCommand, verse)));
    }

    private void FillVideos()
    {
        var keep = _videos.SelectedItem;
        _videos.ItemsSource = _vm.MediaItems.Where(m => m.Type == MediaType.Video).ToList();
        _videos.SelectedItem = keep;
    }

    // ── Piezas ───────────────────────────────────────────────────

    private static void Run(ICommand command, object? parameter)
    {
        if (command.CanExecute(parameter))
            command.Execute(parameter);
    }

    private static Button Command(string text, ICommand? command, Action? action = null)
    {
        var button = new Button { Content = text, Margin = new Thickness(0, 0, 6, 6) };
        button.Click += (_, _) =>
        {
            if (command is not null)
                Run(command, null);
            action?.Invoke();
        };
        return button;
    }

    private static Button Small(string text, Action action)
    {
        var button = new Button { Content = text, MinWidth = 36, Margin = new Thickness(0, 0, 4, 4), Padding = new Thickness(6, 2) };
        button.Click += (_, _) => action();
        return button;
    }

    private static TextBlock Label(string text) =>
        new() { Text = text, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 6, 0, 2) };
}
