using EcclesiaCast.Core.Localization;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Data.Persistence;

/// <summary>Which conflicts the list shows by how they compare with what is here.</summary>
public enum ConflictSameness
{
    /// <summary>Only the ones that are not the same (the ones to decide).</summary>
    Different,

    /// <summary>Only the ones that are the same.</summary>
    Identical,

    /// <summary>Both.</summary>
    All,
}

/// <summary>One kind the conflict list can be narrowed to, with how many there are of it.</summary>
/// <param name="Key">What <see cref="ConflictFilter.Group"/> takes; null means every kind.</param>
public sealed record ConflictGroup(string? Key, string Label, int Count);

/// <summary>
/// Narrows the «Ya tenés cosas con el mismo nombre» list (tanda K, 10/12/2026):
/// by kind (songs, sermons, Bibles, themes, each media tab, logos, music),
/// by whether it is the same as what is here, and by name. Only what is
/// shown changes: the decisions and the tally keep counting every conflict.
/// </summary>
public sealed class ConflictFilter
{
    private string _search = "";
    private string _searchFolded = "";

    /// <summary>The kind (a key of <see cref="Groups"/>), or null for every kind.</summary>
    public string? Group { get; set; }

    public ConflictSameness Sameness { get; set; } = ConflictSameness.All;

    /// <summary>Part of the name, without caring about accents or capitals.</summary>
    public string Search
    {
        get => _search;
        set
        {
            _search = value ?? "";
            _searchFolded = LyricsSearch.Normalize(_search);
        }
    }

    /// <summary>
    /// What the list starts with: only the different ones, the ones to decide,
    /// unless they are all the same (then all of them, or the list would be empty).
    /// </summary>
    public static ConflictFilter Default(IEnumerable<RestoreConflict> conflicts) => new()
    {
        Sameness = conflicts.Any(conflict => !conflict.Identical) ? ConflictSameness.Different : ConflictSameness.All,
    };

    /// <summary>The kind a conflict belongs to, as <see cref="Group"/> names it.</summary>
    public static string GroupKey(RestoreConflict conflict) => conflict.Kind == ConflictKind.Media
        ? "media:" + LibraryMerge.TabName(conflict.Tab)
        : conflict.Kind.ToString();

    /// <summary>
    /// «Todo» first, then the kinds the list has, in the order the restore
    /// window lists them (media tabs by name). Kinds with none are left out.
    /// </summary>
    public static IReadOnlyList<ConflictGroup> Groups(IReadOnlyCollection<RestoreConflict> conflicts)
    {
        var groups = new List<ConflictGroup> { new(null, Say.T("Todo"), conflicts.Count) };
        void Add(ConflictKind kind, string label)
        {
            var count = conflicts.Count(conflict => conflict.Kind == kind);
            if (count > 0)
                groups.Add(new ConflictGroup(kind.ToString(), label, count));
        }

        Add(ConflictKind.Song, Say.T("Canciones"));
        Add(ConflictKind.Sermon, Say.T("Sermones"));
        Add(ConflictKind.Bible, Say.T("Biblias"));
        Add(ConflictKind.Theme, Say.T("Temas"));
        foreach (var tab in conflicts
                     .Where(conflict => conflict.Kind == ConflictKind.Media)
                     .GroupBy(conflict => LibraryMerge.TabName(conflict.Tab), StringComparer.OrdinalIgnoreCase)
                     .OrderBy(group => group.Key, StringComparer.CurrentCultureIgnoreCase))
            groups.Add(new ConflictGroup("media:" + tab.Key, tab.Key, tab.Count()));
        Add(ConflictKind.Logo, "Logos");
        Add(ConflictKind.Music, Say.T("Música"));
        return groups;
    }

    /// <summary>True when the conflict is shown.</summary>
    public bool Matches(RestoreConflict conflict)
    {
        if (Group is not null && !string.Equals(Group, GroupKey(conflict), StringComparison.OrdinalIgnoreCase))
            return false;
        if (Sameness == ConflictSameness.Different && conflict.Identical)
            return false;
        if (Sameness == ConflictSameness.Identical && !conflict.Identical)
            return false;
        return _searchFolded.Length == 0 || LyricsSearch.Normalize(conflict.Name).Contains(_searchFolded, StringComparison.Ordinal);
    }

    /// <summary>The conflicts shown, in the order given.</summary>
    public IReadOnlyList<RestoreConflict> Apply(IEnumerable<RestoreConflict> conflicts) => conflicts.Where(Matches).ToList();

    /// <summary>True when something is left out of the list.</summary>
    public bool IsNarrowed => Group is not null || Sameness != ConflictSameness.All || _searchFolded.Length > 0;
}
