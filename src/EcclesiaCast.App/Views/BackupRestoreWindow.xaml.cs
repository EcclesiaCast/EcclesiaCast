using System.ComponentModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.App.Views;

/// <summary>
/// Before restoring a copy: what it holds, which kinds come back (songs,
/// sermons, Bibles, themes, playlists and each media tab, like the window
/// that saves it) and whether they are added to what is here or take its
/// place. Pedido de Alexis del 9/12/2026: until then a restore always
/// replaced everything.
/// </summary>
public partial class BackupRestoreWindow : Window
{
    /// <summary>One kind of the copy in the list.</summary>
    public sealed partial class Part(string title, int count, string one, string many, Action<RestoreSelection> choose)
        : ObservableObject
    {
        public string Title { get; } = title;

        public int Count { get; } = count;

        public bool HasAny => Count > 0;

        public string Detail => Count == 0 ? "(la copia no tiene)" : Count == 1 ? $"1 {one}" : $"{Count} {many}";

        public Action<RestoreSelection> Choose { get; } = choose;

        [ObservableProperty]
        private bool _isChecked = count > 0;
    }

    private readonly List<Part> _parts;
    private readonly LibraryContents _contents;

    public BackupRestoreWindow(LibraryContents contents, bool carriesFiles)
    {
        InitializeComponent();
        _contents = contents;

        _parts =
        [
            new("Canciones", contents.Songs, "canción", "canciones", s => s.Songs = true),
            new("Sermones", contents.Sermons, "sermón", "sermones", s => s.Sermons = true),
            new("Biblias", contents.Bibles, "versión", "versiones", s => s.Bibles = true),
            new("Temas", contents.Themes, "tema", "temas", s => s.Themes = true),
            new("Playlists", contents.Playlists, "playlist", "playlists", s => s.Playlists = true),
        ];
        foreach (var tab in contents.MediaTabs)
        {
            var name = tab.Name;
            _parts.Add(name == LibraryPackage.LogosGroup
                ? new Part(name, tab.Count, "logo", "logos", s => s.MediaTabs.Add(name))
                : name == LibraryPackage.MusicGroup
                    ? new Part(name, tab.Count, "pista", "pistas", s => s.MediaTabs.Add(name))
                    : new Part($"Medios · {name}", tab.Count, "medio", "medios", s => s.MediaTabs.Add(name)));
        }

        foreach (var part in _parts)
            part.PropertyChanged += Part_PropertyChanged;
        PartsList.ItemsSource = _parts;

        SummaryText.Text = "La copia tiene " + Summary(contents) + ".";

        if (!carriesFiles && contents.MediaItems > 0)
        {
            WarningText.Text = "La copia no trae los archivos de imágenes, videos ni música: si no están en esta "
                               + "computadora, después del reinicio podés buscarlos en una carpeta.";
            WarningBox.Visibility = Visibility.Visible;
        }

        MergeOption.Checked += (_, _) => Update();
        ReplaceOption.Checked += (_, _) => Update();
        Update();
    }

    /// <summary>«44 canciones, 3 sermones, 5 versiones de la Biblia, …».</summary>
    public static string Summary(LibraryContents contents)
    {
        static string Count(int n, string one, string many) => n == 1 ? $"1 {one}" : $"{n} {many}";

        var parts = new List<string>
        {
            Count(contents.Songs, "canción", "canciones"),
            Count(contents.Sermons, "sermón", "sermones"),
            Count(contents.Bibles, "versión de la Biblia", "versiones de la Biblia"),
            Count(contents.Themes, "tema", "temas"),
            Count(contents.MediaItems, "medio", "medios"),
            Count(contents.Playlists, "playlist", "playlists"),
        };
        if (contents.Files > 0)
            parts.Add(Count(contents.Files, "archivo", "archivos") + " de imágenes, videos y música");

        return string.Join(", ", parts.Take(parts.Count - 1)) + " y " + parts[^1];
    }

    /// <summary>The kinds ticked.</summary>
    public RestoreSelection Selection
    {
        get
        {
            var selection = new RestoreSelection();
            foreach (var part in _parts.Where(part => part.IsChecked && part.HasAny))
                part.Choose(selection);
            return selection;
        }
    }

    public RestoreMode Mode => ReplaceOption.IsChecked == true ? RestoreMode.Replace : RestoreMode.Merge;

    /// <summary>The titles of the ticked kinds, as the operator reads them.</summary>
    public IReadOnlyList<string> ChosenTitles =>
        _parts.Where(part => part.IsChecked && part.HasAny).Select(part => part.Title).ToList();

    private void Part_PropertyChanged(object? sender, PropertyChangedEventArgs e) => Update();

    private void Update()
    {
        var selection = Selection;
        AcceptButton.IsEnabled = !selection.IsEmpty;
        ReplaceDetail.Text = selection.IsEverything(_contents)
            ? "Toda tu biblioteca pasa a ser la de la copia, como antes. Lo que tenés ahora queda guardado aparte."
            : "Sólo lo marcado: lo que tengas de eso pasa a ser lo de la copia, y lo demás queda como está.";
    }

    private void CheckAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var part in _parts.Where(part => part.HasAny))
            part.IsChecked = true;
    }

    private void CheckNone_Click(object sender, RoutedEventArgs e)
    {
        foreach (var part in _parts)
            part.IsChecked = false;
    }

    private void Accept_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
