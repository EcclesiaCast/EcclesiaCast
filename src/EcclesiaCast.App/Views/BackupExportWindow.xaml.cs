using System.ComponentModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.App.Views;

/// <summary>
/// Before saving a copy: which files go inside, one tick per media tab (and
/// logos, music, theme backgrounds), with how much each weighs. The library
/// itself always goes whole — restoring replaces everything, so a copy
/// without the songs would erase them.
/// </summary>
public partial class BackupExportWindow : Window
{
    /// <summary>One group of files in the list.</summary>
    public sealed partial class Row(string group, IReadOnlyList<LibraryFile> files) : ObservableObject
    {
        public string Group { get; } = group;

        public IReadOnlyList<LibraryFile> Files { get; } = files;

        public long Size { get; } = files.Sum(file => file.TotalSize);

        public string Title => Group;

        public string Detail => $"{(Files.Count == 1 ? "1 archivo" : $"{Files.Count} archivos")} · {FormatSize(Size)}";

        [ObservableProperty]
        private bool _isChecked = true;
    }

    private readonly List<Row> _rows;

    public BackupExportWindow(IReadOnlyList<LibraryFile> files, int missing)
    {
        InitializeComponent();

        _rows = files
            .GroupBy(file => file.Group, StringComparer.CurrentCultureIgnoreCase)
            .Select(group => new Row(group.Key, group.ToList()))
            .ToList();

        foreach (var row in _rows)
            row.PropertyChanged += Row_PropertyChanged;

        GroupsList.ItemsSource = _rows;
        if (_rows.Count == 0)
        {
            NoFilesText.Visibility = Visibility.Visible;
            AllNonePanel.Visibility = Visibility.Collapsed;
        }

        if (missing > 0)
        {
            WarningText.Text = missing == 1
                ? "1 archivo de la biblioteca no está en esta computadora, así que no puede ir en la copia."
                : $"{missing} archivos de la biblioteca no están en esta computadora, así que no pueden ir en la copia.";
            WarningBox.Visibility = Visibility.Visible;
        }

        UpdateTotal();
    }

    /// <summary>The files of the ticked groups.</summary>
    public IReadOnlyList<LibraryFile> ChosenFiles =>
        _rows.Where(row => row.IsChecked).SelectMany(row => row.Files).ToList();

    private void Row_PropertyChanged(object? sender, PropertyChangedEventArgs e) => UpdateTotal();

    private void UpdateTotal()
    {
        var size = _rows.Where(row => row.IsChecked).Sum(row => row.Size);
        TotalText.Text = size == 0
            ? "La copia va a ser chica: sólo la biblioteca, sin archivos."
            : $"Los archivos elegidos suman {FormatSize(size)}, más la biblioteca. Fijate que entre donde la vas a guardar.";
    }

    private void CheckAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var row in _rows)
            row.IsChecked = true;
    }

    private void CheckNone_Click(object sender, RoutedEventArgs e)
    {
        foreach (var row in _rows)
            row.IsChecked = false;
    }

    private void Accept_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    /// <summary>A size the way people say it: «850 MB», «1,4 GB».</summary>
    public static string FormatSize(long bytes)
    {
        const double mb = 1024d * 1024d;
        const double gb = mb * 1024d;
        return bytes >= gb ? $"{bytes / gb:0.0} GB"
            : bytes >= mb ? $"{bytes / mb:0.0} MB"
            : $"{Math.Max(1, bytes / 1024):0} KB";
    }
}
