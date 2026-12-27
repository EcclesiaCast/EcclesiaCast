using EcclesiaCast.Core.Localization;

namespace EcclesiaCast.Data.Persistence;

/// <summary>What a restore does with the library that is already there.</summary>
public enum RestoreMode
{
    /// <summary>What the copy brings is added to what is here; nothing here is lost.</summary>
    Merge,

    /// <summary>What the copy brings takes the place of what is here (of the chosen kinds).</summary>
    Replace,
}

/// <summary>What to do with something of the copy that the library already has by that name.</summary>
public enum ConflictAction
{
    /// <summary>Bring it anyway, with «(copia)» after its name.</summary>
    Copy,

    /// <summary>Put the copy's over the one here (same place, so playlists keep pointing at it).</summary>
    Replace,

    /// <summary>Leave the one here and do not bring the copy's.</summary>
    Skip,
}

/// <summary>The kinds of things a conflict can be about.</summary>
public enum ConflictKind
{
    Song,
    Sermon,
    Bible,
    Theme,
    Media,
    Logo,
    Music,
}

/// <summary>One media tab of a copy (or «Logos», «Música») and how many it holds.</summary>
public sealed record MediaTabCount(string Name, int Count);

/// <summary>What a copy holds, sermons counted apart from songs.</summary>
public sealed record LibraryContents(
    int Songs, int Sermons, int Bibles, int Themes, int Playlists,
    IReadOnlyList<MediaTabCount> MediaTabs, int Files)
{
    public int MediaItems => MediaTabs.Sum(tab => tab.Count);
}

/// <summary>Which kinds of a copy come back.</summary>
public sealed class RestoreSelection
{
    public bool Songs { get; set; }
    public bool Sermons { get; set; }
    public bool Bibles { get; set; }
    public bool Themes { get; set; }
    public bool Playlists { get; set; }

    /// <summary>Media tabs (by name), plus <see cref="LibraryPackage.LogosGroup"/> and <see cref="LibraryPackage.MusicGroup"/>.</summary>
    public HashSet<string> MediaTabs { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool HasMedia(string? tab) => MediaTabs.Contains(LibraryMerge.TabName(tab));

    public bool Logos => MediaTabs.Contains(LibraryPackage.LogosGroup);

    public bool Music => MediaTabs.Contains(LibraryPackage.MusicGroup);

    public bool IsEmpty => !Songs && !Sermons && !Bibles && !Themes && !Playlists && MediaTabs.Count == 0;

    /// <summary>Everything the copy has.</summary>
    public static RestoreSelection All(LibraryContents contents)
    {
        var all = new RestoreSelection { Songs = true, Sermons = true, Bibles = true, Themes = true, Playlists = true };
        foreach (var tab in contents.MediaTabs)
            all.MediaTabs.Add(tab.Name);
        return all;
    }

    /// <summary>True when every kind of the copy is chosen (a replace can then swap the whole file).</summary>
    public bool IsEverything(LibraryContents contents) =>
        (Songs || contents.Songs == 0) && (Sermons || contents.Sermons == 0) && (Bibles || contents.Bibles == 0)
        && (Themes || contents.Themes == 0) && (Playlists || contents.Playlists == 0)
        && contents.MediaTabs.All(tab => tab.Count == 0 || MediaTabs.Contains(tab.Name));
}

/// <summary>
/// Something of the copy that the library already has by the same name. The
/// operator decides what to do with it; when both are the same, the
/// suggestion is to leave it.
/// </summary>
public sealed class RestoreConflict
{
    public required ConflictKind Kind { get; init; }

    /// <summary>The name both share.</summary>
    public required string Name { get; init; }

    /// <summary>The media tab, for media.</summary>
    public string? Tab { get; init; }

    /// <summary>The row in the copy.</summary>
    public required long SourceId { get; init; }

    /// <summary>The row in the library that has the same name.</summary>
    public required long TargetId { get; init; }

    /// <summary>Both look the same (same lyrics, same file size, same settings).</summary>
    public required bool Identical { get; init; }

    public ConflictAction Action { get; set; }

    // ── For pictures, videos and music: what to look at to compare ──────

    /// <summary>The file here.</summary>
    public string? CurrentPath { get; init; }

    /// <summary>A picture of the one here (its poster, or the picture itself).</summary>
    public string? CurrentPreview { get; init; }

    public long? CurrentSize { get; init; }

    public DateTime? CurrentCreated { get; init; }

    public DateTime? CurrentModified { get; init; }

    /// <summary>Where the copy's file was on the computer it came from.</summary>
    public string? CopyPath { get; init; }

    /// <summary>The path (as the copy remembers it) of a picture of the copy's one, to take out of the package.</summary>
    public string? CopyPreviewOriginal { get; init; }

    public long? CopySize { get; init; }

    public DateTime? CopyCreated { get; init; }

    public DateTime? CopyModified { get; init; }

    /// <summary>The kind as the operator reads it.</summary>
    public string KindName => Kind switch
    {
        ConflictKind.Song => Say.T("Canción"),
        ConflictKind.Sermon => Say.T("Sermón"),
        ConflictKind.Bible => Say.T("Biblia"),
        ConflictKind.Theme => Say.T("Tema"),
        ConflictKind.Logo => "Logo",
        ConflictKind.Music => Say.T("Música"),
        _ => string.IsNullOrWhiteSpace(Tab) ? Say.T("Medio") : Say.F("Medio · {0}", Say.T(Tab)),
    };
}

/// <summary>How many of each kind a merge brought.</summary>
public sealed record MergeResult(int Added, int Replaced, int Skipped, int FilesPlaced);

/// <summary>A file the package carries, as its index remembers it.</summary>
public sealed record PackageFileInfo(string Original, long Size, bool Poster, DateTime? Created, DateTime? Modified);
