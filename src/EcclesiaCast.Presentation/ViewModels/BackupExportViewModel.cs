using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Localization;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>One group of files in the list of «Guardar una copia» (a media tab, «Logos», «Música»…).</summary>
public sealed partial class BackupExportRow(string group, IReadOnlyList<LibraryFile> files) : ObservableObject
{
    public string Group { get; } = group;

    public IReadOnlyList<LibraryFile> Files { get; } = files;

    public long Size { get; } = files.Sum(file => file.TotalSize);

    public string Title => Say.T(Group);

    /// <summary>«12 archivos · 850 MB».</summary>
    public string Detail => string.Format(Textos.Copias_Guardar_Detalle,
        BackupExportViewModel.Count(Files.Count, Textos.Copias_Guardar_UnArchivo, Textos.Copias_Guardar_Archivos),
        BackupExportViewModel.FormatSize(Size));

    [ObservableProperty]
    private bool _isChecked = true;
}

/// <summary>
/// Before saving a copy (WPF's BackupExportWindow, kept there in its
/// code-behind): which files go inside, one tick per media tab (and logos,
/// music, theme backgrounds), with how much each weighs. The library itself
/// always goes whole — restoring replaces everything, so a copy without the
/// songs would erase them.
/// </summary>
public sealed partial class BackupExportViewModel : ObservableObject
{
    public BackupExportViewModel(IReadOnlyList<LibraryFile> files, int missing)
    {
        Rows = files
            .GroupBy(file => file.Group, StringComparer.CurrentCultureIgnoreCase)
            .Select(group => new BackupExportRow(group.Key, group.ToList()))
            .ToList();
        foreach (var row in Rows)
            row.PropertyChanged += Row_PropertyChanged;

        Warning = missing switch
        {
            0 => string.Empty,
            1 => Textos.Copias_Guardar_FaltaUno,
            _ => string.Format(Textos.Copias_Guardar_FaltanVarios, missing),
        };
        UpdateTotal();
    }

    public IReadOnlyList<BackupExportRow> Rows { get; }

    /// <summary>With no files there is nothing to tick: a line says so and «Todo / Nada» go.</summary>
    public bool HasRows => Rows.Count > 0;

    public bool HasNoFiles => Rows.Count == 0;

    /// <summary>The files of the library that are not on this computer, said under the list.</summary>
    public string Warning { get; }

    public bool HasWarning => Warning.Length > 0;

    /// <summary>How much the ticked groups weigh.</summary>
    [ObservableProperty]
    private string _total = string.Empty;

    /// <summary>The files of the ticked groups.</summary>
    public IReadOnlyList<LibraryFile> ChosenFiles =>
        Rows.Where(row => row.IsChecked).SelectMany(row => row.Files).ToList();

    public void CheckAll()
    {
        foreach (var row in Rows)
            row.IsChecked = true;
    }

    public void CheckNone()
    {
        foreach (var row in Rows)
            row.IsChecked = false;
    }

    private void Row_PropertyChanged(object? sender, PropertyChangedEventArgs e) => UpdateTotal();

    private void UpdateTotal()
    {
        var size = Rows.Where(row => row.IsChecked).Sum(row => row.Size);
        Total = size == 0
            ? Textos.Copias_Guardar_TotalNada
            : string.Format(Textos.Copias_Guardar_Total, FormatSize(size));
    }

    /// <summary>A size the way people say it: «850 MB», «1,4 GB».</summary>
    public static string FormatSize(long bytes)
    {
        const double mb = 1024d * 1024d;
        const double gb = mb * 1024d;
        return bytes >= gb ? $"{bytes / gb:0.0} GB"
            : bytes >= mb ? $"{bytes / mb:0.0} MB"
            : $"{Math.Max(1, bytes / 1024):0} KB";
    }

    /// <summary>«1 archivo» or «12 archivos»: <paramref name="many"/> carries the number as {0}.</summary>
    public static string Count(int n, string one, string many) => n == 1 ? one : string.Format(many, n);
}
