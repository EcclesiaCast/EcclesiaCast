using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>One kind of the copy in the list of «Restaurar desde una copia».</summary>
public sealed partial class BackupRestorePart(string title, int count, string one, string many, Action<RestoreSelection> choose)
    : ObservableObject
{
    public string Title { get; } = title;

    public int Count { get; } = count;

    /// <summary>A kind the copy does not have is shown, greyed out.</summary>
    public bool HasAny => Count > 0;

    /// <summary>«1 canción», «44 canciones», «(la copia no tiene)».</summary>
    public string Detail => Count == 0
        ? Textos.Copias_Restaurar_NoTiene
        : BackupExportViewModel.Count(Count, one, many);

    public Action<RestoreSelection> Choose { get; } = choose;

    [ObservableProperty]
    private bool _isChecked = count > 0;
}

/// <summary>
/// Before restoring a copy (WPF's BackupRestoreWindow, kept there in its
/// code-behind): what it holds, which kinds come back (songs, sermons,
/// Bibles, themes, playlists and each media tab, like the window that saves
/// it) and whether they are added to what is here or take its place.
/// </summary>
public sealed partial class BackupRestoreViewModel : ObservableObject
{
    private readonly LibraryContents _contents;

    public BackupRestoreViewModel(LibraryContents contents, bool carriesFiles)
    {
        _contents = contents;

        Parts =
        [
            new(Textos.Copias_Restaurar_Canciones, contents.Songs, Textos.Copias_Restaurar_UnaCancion, Textos.Copias_Restaurar_VariasCanciones, s => s.Songs = true),
            new(Textos.Copias_Restaurar_Sermones, contents.Sermons, Textos.Copias_Restaurar_UnSermon, Textos.Copias_Restaurar_VariosSermones, s => s.Sermons = true),
            new(Textos.Copias_Restaurar_Biblias, contents.Bibles, Textos.Copias_Restaurar_UnaVersion, Textos.Copias_Restaurar_VariasVersiones, s => s.Bibles = true),
            new(Textos.Copias_Restaurar_Temas, contents.Themes, Textos.Copias_Restaurar_UnTema, Textos.Copias_Restaurar_VariosTemas, s => s.Themes = true),
            new(Textos.Copias_Restaurar_Playlists, contents.Playlists, Textos.Copias_Restaurar_UnaPlaylist, Textos.Copias_Restaurar_VariasPlaylists, s => s.Playlists = true),
        ];
        foreach (var tab in contents.MediaTabs)
        {
            var name = tab.Name;
            Parts.Add(name == LibraryPackage.LogosGroup
                ? new BackupRestorePart(name, tab.Count, Textos.Copias_Restaurar_UnLogo, Textos.Copias_Restaurar_VariosLogos, s => s.MediaTabs.Add(name))
                : name == LibraryPackage.MusicGroup
                    ? new BackupRestorePart(Textos.Nucleo_Musica, tab.Count, Textos.Copias_Restaurar_UnaPista, Textos.Copias_Restaurar_VariasPistas, s => s.MediaTabs.Add(name))
                    : new BackupRestorePart(string.Format(Textos.Copias_Restaurar_MediosDe, FactoryNames.Name(FactoryKind.MediaTab, name)), tab.Count,
                        Textos.Copias_Restaurar_UnMedio, Textos.Copias_Restaurar_VariosMedios, s => s.MediaTabs.Add(name)));
        }

        foreach (var part in Parts)
            part.PropertyChanged += Part_PropertyChanged;

        SummaryText = string.Format(Textos.Copias_Restaurar_LaCopiaTiene, Summary(contents));
        Warning = !carriesFiles && contents.MediaItems > 0 ? Textos.Copias_Restaurar_SinArchivos : string.Empty;
        Update();
    }

    public List<BackupRestorePart> Parts { get; }

    /// <summary>«La copia tiene 44 canciones, 3 sermones, … y 12 playlists.»</summary>
    public string SummaryText { get; }

    /// <summary>A copy without its files whose library has media: said before restoring.</summary>
    public string Warning { get; }

    public bool HasWarning => Warning.Length > 0;

    /// <summary>«Sumar lo de la copia a lo que ya tengo», chosen at first.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReplace), nameof(Mode))]
    private bool _isMerge = true;

    public bool IsReplace
    {
        get => !IsMerge;
        set => IsMerge = !value;
    }

    public RestoreMode Mode => IsMerge ? RestoreMode.Merge : RestoreMode.Replace;

    /// <summary>What «Reemplazar» does with what is ticked: everything, or only that.</summary>
    [ObservableProperty]
    private string _replaceDetail = string.Empty;

    /// <summary>«Seguir» needs something ticked.</summary>
    [ObservableProperty]
    private bool _canAccept;

    /// <summary>The kinds ticked.</summary>
    public RestoreSelection Selection
    {
        get
        {
            var selection = new RestoreSelection();
            foreach (var part in Parts.Where(part => part.IsChecked && part.HasAny))
                part.Choose(selection);
            return selection;
        }
    }

    /// <summary>True when every kind of the copy is ticked.</summary>
    public bool IsEverything => Selection.IsEverything(_contents);

    /// <summary>The titles of the ticked kinds, as the operator reads them.</summary>
    public IReadOnlyList<string> ChosenTitles =>
        Parts.Where(part => part.IsChecked && part.HasAny).Select(part => part.Title).ToList();

    public void CheckAll()
    {
        foreach (var part in Parts.Where(part => part.HasAny))
            part.IsChecked = true;
    }

    public void CheckNone()
    {
        foreach (var part in Parts)
            part.IsChecked = false;
    }

    /// <summary>«44 canciones, 3 sermones, 5 versiones de la Biblia, …».</summary>
    public static string Summary(LibraryContents contents)
    {
        static string Count(int n, string one, string many) => BackupExportViewModel.Count(n, one, many);

        var parts = new List<string>
        {
            Count(contents.Songs, Textos.Copias_Restaurar_UnaCancion, Textos.Copias_Restaurar_VariasCanciones),
            Count(contents.Sermons, Textos.Copias_Restaurar_UnSermon, Textos.Copias_Restaurar_VariosSermones),
            Count(contents.Bibles, Textos.Copias_Restaurar_UnaVersionDeLaBiblia, Textos.Copias_Restaurar_VariasVersionesDeLaBiblia),
            Count(contents.Themes, Textos.Copias_Restaurar_UnTema, Textos.Copias_Restaurar_VariosTemas),
            Count(contents.MediaItems, Textos.Copias_Restaurar_UnMedio, Textos.Copias_Restaurar_VariosMedios),
            Count(contents.Playlists, Textos.Copias_Restaurar_UnaPlaylist, Textos.Copias_Restaurar_VariasPlaylists),
        };
        if (contents.Files > 0)
            parts.Add(Count(contents.Files, Textos.Copias_Restaurar_UnArchivo, Textos.Copias_Restaurar_VariosArchivos));

        return string.Format(Textos.Copias_Restaurar_Y, string.Join(", ", parts.Take(parts.Count - 1)), parts[^1]);
    }

    private void Part_PropertyChanged(object? sender, PropertyChangedEventArgs e) => Update();

    private void Update()
    {
        var selection = Selection;
        CanAccept = !selection.IsEmpty;
        ReplaceDetail = selection.IsEverything(_contents)
            ? Textos.Copias_Restaurar_ReemplazarTodoDetalle
            : Textos.Copias_Restaurar_ReemplazarParteDetalle;
    }
}
