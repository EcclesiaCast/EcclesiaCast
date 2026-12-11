using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.App.Views;

/// <summary>
/// Before a merge: what of the copy the library already has by the same
/// name, and what to do with each (bring it as a copy, put it over, leave
/// it), with one button for all of them. Pictures and videos show both
/// posters with their dates and sizes, to tell which one is newer.
/// </summary>
public partial class BackupConflictsWindow : Window
{
    /// <summary>One conflict in the list.</summary>
    public sealed partial class Row : ObservableObject
    {
        private static readonly Brush SameBrush = new SolidColorBrush(Color.FromRgb(0x8F, 0xD1, 0x9E));
        private static readonly Brush DifferentBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xC2, 0x6A));

        private readonly string? _currentPreview;
        private readonly string? _copyPreview;
        private ImageSource? _currentImage;
        private ImageSource? _copyImage;
        private bool _currentLoaded;
        private bool _copyLoaded;

        public Row(RestoreConflict conflict, string? copyPreview)
        {
            Conflict = conflict;
            _currentPreview = conflict.CurrentPreview;
            _copyPreview = copyPreview;
        }

        public RestoreConflict Conflict { get; }

        public string KindName => Conflict.KindName;

        public string Name => Conflict.Name;

        public string State => Conflict.Identical ? "Es igual a lo que ya tenés" : "No es igual a lo que ya tenés";

        public Brush StateBrush => Conflict.Identical ? SameBrush : DifferentBrush;

        public bool HasFiles => Conflict.Kind is ConflictKind.Media or ConflictKind.Logo or ConflictKind.Music
                                && (Conflict.CurrentPath is not null || Conflict.CopyPath is not null);

        // Loaded only when the row is drawn: the list may be long.
        public ImageSource? CurrentImage => _currentLoaded ? _currentImage : _currentImage = Load(_currentPreview, ref _currentLoaded);

        public ImageSource? CopyImage => _copyLoaded ? _copyImage : _copyImage = Load(_copyPreview, ref _copyLoaded);

        public string CurrentGlyph => _currentPreview is null ? Glyph : "";

        public string CopyGlyph => _copyPreview is null ? Glyph : "";

        private string Glyph => Conflict.Kind == ConflictKind.Music ? "♪" : "▶";

        public string CurrentInfo => Conflict.CurrentSize is null
            ? "El archivo no está en esta computadora."
            : Info(Conflict.CurrentCreated, Conflict.CurrentModified, Conflict.CurrentSize);

        public string CopyInfo => Conflict.CopySize is null
            ? "La copia no trae el archivo."
            : Info(Conflict.CopyCreated, Conflict.CopyModified, Conflict.CopySize);

        public int ActionIndex
        {
            get => (int)Conflict.Action;
            set
            {
                if (value < 0 || (int)Conflict.Action == value)
                    return;
                Conflict.Action = (ConflictAction)value;
                OnPropertyChanged();
            }
        }

        public void Set(ConflictAction action) => ActionIndex = (int)action;

        private static string Info(DateTime? created, DateTime? modified, long? size)
        {
            var parts = new List<string>();
            if (created is null && modified is null)
                parts.Add("Sin fecha (copia de antes de la 1.6.1)");
            else
            {
                if (created is DateTime c)
                    parts.Add($"Creado el {c:d/M/yyyy}");
                if (modified is DateTime m && (created is null || m.Date != created.Value.Date))
                    parts.Add($"modificado el {m:d/M/yyyy}");
            }

            if (size is long bytes)
                parts.Add(BackupExportWindow.FormatSize(bytes));
            return string.Join(" · ", parts);
        }

        private static ImageSource? Load(string? path, ref bool loaded)
        {
            loaded = true;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return null;

            try
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.UriSource = new Uri(path);
                image.DecodePixelWidth = 160;
                // Read now and let go of the file: the copy's ones are deleted afterwards.
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch (Exception ex) when (ex is IOException or NotSupportedException or UriFormatException or ArgumentException
                                           or InvalidOperationException)
            {
                // A video, or a picture WPF cannot read: the glyph is enough.
                return null;
            }
        }
    }

    private readonly List<Row> _rows;
    private readonly ConflictFilter _filter = new();
    private List<Row> _shown = [];
    private bool _ready;

    /// <param name="conflicts">What the copy shares by name with the library.</param>
    /// <param name="copyPreviews">Where, on this computer, the copy's pictures were taken out to.</param>
    public BackupConflictsWindow(IReadOnlyList<RestoreConflict> conflicts, IReadOnlyDictionary<string, string> copyPreviews)
    {
        InitializeComponent();

        _rows = conflicts
            .Select(conflict => new Row(conflict,
                conflict.CopyPreviewOriginal is { } original && copyPreviews.TryGetValue(original, out var local) ? local : null))
            .ToList();
        foreach (var row in _rows)
            row.PropertyChanged += (_, _) => UpdateTally();

        var same = conflicts.Count(conflict => conflict.Identical);

        // Filters (tanda K): the different ones first, they are the ones to decide.
        _filter = ConflictFilter.Default(conflicts);
        KindFilter.ItemsSource = ConflictFilter.Groups(conflicts)
            .Select(group => new KindOption(group.Key, $"{group.Label} ({group.Count})"))
            .ToList();
        KindFilter.SelectedIndex = 0;
        SameDifferentItem.Content = $"Sólo las distintas ({conflicts.Count - same})";
        SameIdenticalItem.Content = $"Sólo las iguales ({same})";
        SameAllItem.Content = $"Distintas e iguales ({conflicts.Count})";
        SameFilter.SelectedIndex = _filter.Sameness switch
        {
            ConflictSameness.Different => 0,
            ConflictSameness.Identical => 1,
            _ => 2,
        };
        _ready = true;
        ApplyFilter();

        HeadingText.Text = (conflicts.Count == 1
                               ? "1 cosa de la copia ya está en tu biblioteca con el mismo nombre"
                               : $"{conflicts.Count} cosas de la copia ya están en tu biblioteca con el mismo nombre")
                           + (same == 0 ? "." : same == conflicts.Count
                               ? (same == 1 ? ", y es igual." : ", y todas son iguales.")
                               : $" ({same} {(same == 1 ? "es igual" : "son iguales")}).");
        UpdateTally();
    }

    private void UpdateTally()
    {
        static string Count(int n, string one, string many) => n == 1 ? one : $"{n} {many}";

        var copies = _rows.Count(row => row.Conflict.Action == ConflictAction.Copy);
        var replaced = _rows.Count(row => row.Conflict.Action == ConflictAction.Replace);
        var skipped = _rows.Count(row => row.Conflict.Action == ConflictAction.Skip);
        var parts = new List<string>();
        if (copies > 0)
            parts.Add(Count(copies, "1 viene como copia", "vienen como copia"));
        if (replaced > 0)
            parts.Add(Count(replaced, "1 reemplaza lo tuyo", "reemplazan lo tuyo"));
        if (skipped > 0)
            parts.Add(Count(skipped, "1 no se trae", "no se traen"));
        // Always every conflict, also the ones the filters hide.
        TallyText.Text = (_filter.IsNarrowed ? $"De las {_rows.Count}: " : "")
                         + string.Join(", ", parts) + ". Lo demás de la copia se suma.";
    }

    /// <summary>One entry of the kind filter.</summary>
    private sealed record KindOption(string? Key, string Text);

    private void Filter_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!_ready)
            return;
        _filter.Group = (KindFilter.SelectedItem as KindOption)?.Key;
        _filter.Sameness = SameFilter.SelectedIndex switch
        {
            0 => ConflictSameness.Different,
            1 => ConflictSameness.Identical,
            _ => ConflictSameness.All,
        };
        ApplyFilter();
    }

    private void Search_Changed(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (!_ready)
            return;
        _filter.Search = SearchBox.Text;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        _shown = _rows.Where(row => _filter.Matches(row.Conflict)).ToList();
        ConflictList.ItemsSource = _shown;
        EmptyText.Visibility = _shown.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        // The buttons act on what is shown: say so when that is not all of them.
        ApplyLabel.Text = !_filter.IsNarrowed || _shown.Count == _rows.Count
            ? $"Con todas ({_rows.Count}):"
            : _shown.Count == 1
                ? "Con la que se ve (1):"
                : $"Con las {_shown.Count} que se ven:";
        ApplyButtons.IsEnabled = _shown.Count > 0;
        UpdateTally();
    }

    /// <summary>Sets the action of every row shown (only those: the filters may hide some).</summary>
    private void SetAll(Func<Row, ConflictAction> action)
    {
        foreach (var row in _shown)
            row.Set(action(row));
    }

    private void AllCopy_Click(object sender, RoutedEventArgs e) => SetAll(_ => ConflictAction.Copy);

    private void AllReplace_Click(object sender, RoutedEventArgs e) => SetAll(_ => ConflictAction.Replace);

    private void AllSkip_Click(object sender, RoutedEventArgs e) => SetAll(_ => ConflictAction.Skip);

    private void AllSuggested_Click(object sender, RoutedEventArgs e) =>
        SetAll(row => row.Conflict.Identical ? ConflictAction.Skip : ConflictAction.Copy);

    private void Accept_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
