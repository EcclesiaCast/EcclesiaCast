using System.ComponentModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// PROVISORIO. The Bible of the old test window (batch 13), inside the Bible
/// tab of the library so the Mac can still be tried out. The songs and the
/// slides have their real blocks since batch 20. Every button is a command of
/// <see cref="MainViewModel"/> and every list one of its collections, with no
/// logic of its own; its look does not matter. Nothing is added to it: it
/// leaves with the real Bible tab (21).
/// </summary>
public sealed class ProvisionalLibrary : UserControl
{
    private readonly MainViewModel _vm;
    private readonly ListBox _books;
    private readonly ComboBox _versions;
    private readonly WrapPanel _chapters = new();
    private readonly WrapPanel _verses = new();

    public ProvisionalLibrary(MainViewModel vm)
    {
        _vm = vm;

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

        var all = new StackPanel { Margin = new Thickness(10, 0, 10, 10) };
        all.Children.Add(Label("Biblia"));
        all.Children.Add(_versions);
        all.Children.Add(_books);
        all.Children.Add(Label("Capítulo"));
        all.Children.Add(_chapters);
        all.Children.Add(Label("Versículo"));
        all.Children.Add(_verses);
        Content = new ScrollViewer { Content = all };

        vm.PropertyChanged += OnViewModelChanged;
        DetachedFromVisualTree += (_, _) => vm.PropertyChanged -= OnViewModelChanged;
        SyncFromViewModel();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e) => SyncFromViewModel();

    /// <summary>What the view model says, shown back: the choices made.</summary>
    private void SyncFromViewModel()
    {
        if (!Equals(_books.SelectedItem, _vm.SelectedBibleBook))
            _books.SelectedItem = _vm.SelectedBibleBook;
        if (!ReferenceEquals(_versions.SelectedItem, _vm.SelectedBibleVersionOption))
            _versions.SelectedItem = _vm.SelectedBibleVersionOption;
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

    // ── Piezas ───────────────────────────────────────────────────

    private static void Run(ICommand command, object? parameter)
    {
        if (command.CanExecute(parameter))
            command.Execute(parameter);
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
