using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>One conflict in the list of «Ya tenés cosas con el mismo nombre».</summary>
public sealed partial class BackupConflictRow(RestoreConflict conflict, string? copyPreview) : ObservableObject
{
    public RestoreConflict Conflict { get; } = conflict;

    public string KindName => Conflict.KindName;

    public string Name => Conflict.Name;

    public bool IsIdentical => Conflict.Identical;

    public string State => Conflict.Identical ? Textos.Copias_Conflictos_Igual : Textos.Copias_Conflictos_Distinto;

    /// <summary>Pictures, videos and music show both sides to compare.</summary>
    public bool HasFiles => Conflict.Kind is ConflictKind.Media or ConflictKind.Logo or ConflictKind.Music
                            && (Conflict.CurrentPath is not null || Conflict.CopyPath is not null);

    /// <summary>A picture of the one here, on this computer.</summary>
    public string? CurrentPreview => Conflict.CurrentPreview;

    /// <summary>A picture of the copy's one, taken out of the package.</summary>
    public string? CopyPreview { get; } = copyPreview;

    /// <summary>«♪» for music, «▶» for the rest, when there is no picture.</summary>
    public string CurrentGlyph => CurrentPreview is null ? Glyph : string.Empty;

    public string CopyGlyph => CopyPreview is null ? Glyph : string.Empty;

    private string Glyph => Conflict.Kind == ConflictKind.Music ? "♪" : "▶";

    public string CurrentInfo => Conflict.CurrentSize is null
        ? Textos.Copias_Conflictos_NoEstaAca
        : Info(Conflict.CurrentCreated, Conflict.CurrentModified, Conflict.CurrentSize);

    public string CopyInfo => Conflict.CopySize is null
        ? Textos.Copias_Conflictos_NoLoTrae
        : Info(Conflict.CopyCreated, Conflict.CopyModified, Conflict.CopySize);

    /// <summary>The place of <see cref="RestoreConflict.Action"/> in <see cref="BackupConflictsViewModel.Actions"/>.</summary>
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
            parts.Add(Textos.Copias_Conflictos_SinFecha);
        else
        {
            if (created is DateTime c)
                parts.Add(string.Format(Textos.Copias_Conflictos_Creado, c));
            if (modified is DateTime m && (created is null || m.Date != created.Value.Date))
                parts.Add(string.Format(Textos.Copias_Conflictos_Modificado, m));
        }

        if (size is long bytes)
            parts.Add(BackupExportViewModel.FormatSize(bytes));
        return string.Join(" · ", parts);
    }
}

/// <summary>One entry of the kind filter: «Todo (12)», «Canciones (3)»…</summary>
public sealed record BackupConflictKindOption(string? Key, string Text)
{
    public override string ToString() => Text;
}

/// <summary>
/// Before a merge (WPF's BackupConflictsWindow, kept there in its
/// code-behind): what of the copy the library already has by the same name,
/// and what to do with each (bring it as a copy, put it over, leave it), with
/// buttons for all the ones shown. Pictures and videos show both posters with
/// their dates and sizes, to tell which one is newer. The filters (tanda K)
/// only change what is shown: the decisions and the tally keep every one.
/// </summary>
public sealed partial class BackupConflictsViewModel : ObservableObject
{
    private readonly ConflictFilter _filter;
    private readonly bool _ready;

    /// <param name="conflicts">What the copy shares by name with the library.</param>
    /// <param name="copyPreviews">Where, on this computer, the copy's pictures were taken out to.</param>
    public BackupConflictsViewModel(IReadOnlyList<RestoreConflict> conflicts, IReadOnlyDictionary<string, string> copyPreviews)
    {
        Rows = conflicts
            .Select(conflict => new BackupConflictRow(conflict,
                conflict.CopyPreviewOriginal is { } original && copyPreviews.TryGetValue(original, out var local) ? local : null))
            .ToList();
        foreach (var row in Rows)
            row.PropertyChanged += (_, _) => UpdateTally();

        var same = conflicts.Count(conflict => conflict.Identical);

        // The different ones first: they are the ones to decide.
        _filter = ConflictFilter.Default(conflicts);
        KindOptions = ConflictFilter.Groups(conflicts)
            .Select(group => new BackupConflictKindOption(group.Key, $"{FactoryNames.Tab(group.Label)} ({group.Count})"))
            .ToList();
        _selectedKind = KindOptions[0];
        SamenessOptions =
        [
            string.Format(Textos.Copias_Conflictos_SoloDistintas, conflicts.Count - same),
            string.Format(Textos.Copias_Conflictos_SoloIguales, same),
            string.Format(Textos.Copias_Conflictos_Todas, conflicts.Count),
        ];
        _samenessIndex = _filter.Sameness switch
        {
            ConflictSameness.Different => 0,
            ConflictSameness.Identical => 1,
            _ => 2,
        };

        Heading = (conflicts.Count == 1
                      ? Textos.Copias_Conflictos_UnaYaEsta
                      : string.Format(Textos.Copias_Conflictos_VariasYaEstan, conflicts.Count))
                  + (same == 0 ? "." : same == conflicts.Count
                      ? (same == 1 ? Textos.Copias_Conflictos_YEsIgual : Textos.Copias_Conflictos_YTodasIguales)
                      : string.Format(same == 1 ? Textos.Copias_Conflictos_UnaIgual : Textos.Copias_Conflictos_AlgunasIguales, same));

        _ready = true;
        ApplyFilter();
    }

    /// <summary>What each row can do, in the order of <see cref="ConflictAction"/>.</summary>
    public static IReadOnlyList<string> Actions =>
        [Textos.Copias_Conflictos_TraerComoCopia, Textos.Copias_Conflictos_ReemplazarLoQueTengo, Textos.Copias_Conflictos_NoTraer];

    public IReadOnlyList<string> ActionNames => Actions;

    public IReadOnlyList<BackupConflictRow> Rows { get; }

    /// <summary>«3 cosas de la copia ya están en tu biblioteca con el mismo nombre (1 es igual).»</summary>
    public string Heading { get; }

    public IReadOnlyList<BackupConflictKindOption> KindOptions { get; }

    public IReadOnlyList<string> SamenessOptions { get; }

    [ObservableProperty]
    private BackupConflictKindOption _selectedKind;

    [ObservableProperty]
    private int _samenessIndex;

    [ObservableProperty]
    private string _search = string.Empty;

    /// <summary>The rows the filters let through.</summary>
    [ObservableProperty]
    private IReadOnlyList<BackupConflictRow> _shown = [];

    [ObservableProperty]
    private bool _isEmpty;

    /// <summary>«Con todas (12):», «Con las 3 que se ven:».</summary>
    [ObservableProperty]
    private string _applyLabel = string.Empty;

    [ObservableProperty]
    private bool _canApply;

    /// <summary>What each choice does, counting every conflict (also the hidden ones).</summary>
    [ObservableProperty]
    private string _tally = string.Empty;

    partial void OnSelectedKindChanged(BackupConflictKindOption value) => ApplyFilter();

    partial void OnSamenessIndexChanged(int value) => ApplyFilter();

    partial void OnSearchChanged(string value) => ApplyFilter();

    public void AllCopy() => SetAll(_ => ConflictAction.Copy);

    public void AllReplace() => SetAll(_ => ConflictAction.Replace);

    public void AllSkip() => SetAll(_ => ConflictAction.Skip);

    /// <summary>The same ones are not brought; the different ones come as a copy.</summary>
    public void AllSuggested() => SetAll(row => row.Conflict.Identical ? ConflictAction.Skip : ConflictAction.Copy);

    /// <summary>Sets the action of every row shown (only those: the filters may hide some).</summary>
    private void SetAll(Func<BackupConflictRow, ConflictAction> action)
    {
        foreach (var row in Shown)
            row.Set(action(row));
    }

    private void ApplyFilter()
    {
        if (!_ready)
            return;

        _filter.Group = SelectedKind?.Key;
        _filter.Sameness = SamenessIndex switch
        {
            0 => ConflictSameness.Different,
            1 => ConflictSameness.Identical,
            _ => ConflictSameness.All,
        };
        _filter.Search = Search;

        Shown = Rows.Where(row => _filter.Matches(row.Conflict)).ToList();
        IsEmpty = Shown.Count == 0;

        // The buttons act on what is shown: say so when that is not all of them.
        ApplyLabel = !_filter.IsNarrowed || Shown.Count == Rows.Count
            ? string.Format(Textos.Copias_Conflictos_ConTodas, Rows.Count)
            : Shown.Count == 1
                ? Textos.Copias_Conflictos_ConLaQueSeVe
                : string.Format(Textos.Copias_Conflictos_ConLasQueSeVen, Shown.Count);
        CanApply = Shown.Count > 0;
        UpdateTally();
    }

    private void UpdateTally()
    {
        static string Count(int n, string one, string many) => BackupExportViewModel.Count(n, one, many);

        var copies = Rows.Count(row => row.Conflict.Action == ConflictAction.Copy);
        var replaced = Rows.Count(row => row.Conflict.Action == ConflictAction.Replace);
        var skipped = Rows.Count(row => row.Conflict.Action == ConflictAction.Skip);
        var parts = new List<string>();
        if (copies > 0)
            parts.Add(Count(copies, Textos.Copias_Conflictos_UnaComoCopia, Textos.Copias_Conflictos_VariasComoCopia));
        if (replaced > 0)
            parts.Add(Count(replaced, Textos.Copias_Conflictos_UnaReemplaza, Textos.Copias_Conflictos_VariasReemplazan));
        if (skipped > 0)
            parts.Add(Count(skipped, Textos.Copias_Conflictos_UnaNoSeTrae, Textos.Copias_Conflictos_VariasNoSeTraen));

        // Always every conflict, also the ones the filters hide.
        Tally = (_filter.IsNarrowed ? string.Format(Textos.Copias_Conflictos_DeLas, Rows.Count) : string.Empty)
                + string.Format(Textos.Copias_Conflictos_ElResto, string.Join(", ", parts));
    }
}
