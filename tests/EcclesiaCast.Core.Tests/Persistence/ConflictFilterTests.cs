using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.Core.Tests.Persistence;

/// <summary>
/// The filters of «Ya tenés cosas con el mismo nombre» (tanda K, 10/12/2026):
/// with 141 conflicts and 137 the same, the list has to start with the ones
/// to decide and let the operator narrow it by kind and by name.
/// </summary>
public class ConflictFilterTests
{
    private static long _id;

    private static RestoreConflict Conflict(ConflictKind kind, string name, bool identical, string? tab = null) => new()
    {
        Kind = kind,
        Name = name,
        Tab = tab,
        SourceId = ++_id,
        TargetId = _id,
        Identical = identical,
    };

    private static readonly RestoreConflict[] Sample =
    [
        Conflict(ConflictKind.Song, "Cuán grande es Él", identical: false),
        Conflict(ConflictKind.Song, "Sublime gracia", identical: true),
        Conflict(ConflictKind.Sermon, "La gracia que alcanza", identical: true),
        Conflict(ConflictKind.Bible, "RVR1909", identical: true),
        Conflict(ConflictKind.Theme, "Azul", identical: false),
        Conflict(ConflictKind.Media, "fondo.jpg", identical: true, tab: "Fondos"),
        Conflict(ConflictKind.Media, "anuncio.mp4", identical: false, tab: "Anuncios"),
        Conflict(ConflictKind.Media, "otro fondo.jpg", identical: true, tab: "fondos"),
        Conflict(ConflictKind.Logo, "Logo iglesia", identical: true),
        Conflict(ConflictKind.Music, "Preludio.mp3", identical: true),
    ];

    [Fact]
    public void Starts_with_only_the_different_ones()
    {
        var filter = ConflictFilter.Default(Sample);

        Assert.Equal(ConflictSameness.Different, filter.Sameness);
        Assert.Equal(["Cuán grande es Él", "Azul", "anuncio.mp4"], filter.Apply(Sample).Select(c => c.Name));
        Assert.True(filter.IsNarrowed);
    }

    [Fact]
    public void Starts_with_all_of_them_when_every_one_is_the_same()
    {
        var same = Sample.Where(c => c.Identical).ToList();

        var filter = ConflictFilter.Default(same);

        Assert.Equal(ConflictSameness.All, filter.Sameness);
        Assert.Equal(same.Count, filter.Apply(same).Count);
        Assert.False(filter.IsNarrowed);
    }

    [Fact]
    public void Only_the_same_ones()
    {
        var filter = new ConflictFilter { Sameness = ConflictSameness.Identical };

        Assert.All(filter.Apply(Sample), c => Assert.True(c.Identical));
        Assert.Equal(7, filter.Apply(Sample).Count);
    }

    [Fact]
    public void Groups_list_only_the_kinds_there_are_with_their_counts()
    {
        var groups = ConflictFilter.Groups(Sample);

        Assert.Equal(
            ["Todo (10)", "Canciones (2)", "Sermones (1)", "Biblias (1)", "Temas (1)", "Anuncios (1)", "Fondos (2)", "Logos (1)", "Música (1)"],
            groups.Select(g => $"{g.Label} ({g.Count})"));
        Assert.Null(groups[0].Key);

        var onlySongs = ConflictFilter.Groups([Sample[0], Sample[1]]);
        Assert.Equal(["Todo", "Canciones"], onlySongs.Select(g => g.Label));
    }

    [Fact]
    public void Each_group_shows_only_its_kind()
    {
        foreach (var group in ConflictFilter.Groups(Sample))
        {
            var filter = new ConflictFilter { Group = group.Key };
            Assert.Equal(group.Count, filter.Apply(Sample).Count);
        }

        var fondos = new ConflictFilter { Group = ConflictFilter.GroupKey(Sample[5]) };
        Assert.Equal(["fondo.jpg", "otro fondo.jpg"], fondos.Apply(Sample).Select(c => c.Name));

        // Songs and sermons are told apart.
        var songs = new ConflictFilter { Group = ConflictKind.Song.ToString() };
        Assert.DoesNotContain(songs.Apply(Sample), c => c.Kind == ConflictKind.Sermon);
    }

    [Fact]
    public void Search_ignores_accents_and_capitals()
    {
        var filter = new ConflictFilter { Search = "CUAN grande" };
        Assert.Equal(["Cuán grande es Él"], filter.Apply(Sample).Select(c => c.Name));

        filter.Search = "gracia";
        Assert.Equal(["Sublime gracia", "La gracia que alcanza"], filter.Apply(Sample).Select(c => c.Name));

        filter.Search = "   ";
        Assert.Equal(Sample.Length, filter.Apply(Sample).Count);
        Assert.False(filter.IsNarrowed);
    }

    [Fact]
    public void Filters_add_up()
    {
        var filter = new ConflictFilter
        {
            Group = ConflictFilter.GroupKey(Sample[5]),
            Sameness = ConflictSameness.Identical,
            Search = "otro",
        };

        Assert.Equal(["otro fondo.jpg"], filter.Apply(Sample).Select(c => c.Name));

        filter.Sameness = ConflictSameness.Different;
        Assert.Empty(filter.Apply(Sample));
    }

    [Fact]
    public void Filtering_does_not_touch_the_decisions()
    {
        var conflicts = Sample.Select(c => new RestoreConflict
        {
            Kind = c.Kind, Name = c.Name, Tab = c.Tab, SourceId = c.SourceId, TargetId = c.TargetId,
            Identical = c.Identical, Action = c.Identical ? ConflictAction.Skip : ConflictAction.Copy,
        }).ToList();

        var shown = new ConflictFilter { Sameness = ConflictSameness.Different }.Apply(conflicts);
        foreach (var conflict in shown)
            conflict.Action = ConflictAction.Replace;

        Assert.Equal(3, conflicts.Count(c => c.Action == ConflictAction.Replace));
        Assert.Equal(7, conflicts.Count(c => c.Action == ConflictAction.Skip));
    }
}
