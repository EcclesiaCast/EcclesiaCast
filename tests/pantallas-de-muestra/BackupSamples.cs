using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.ScreenSamples;

/// <summary>
/// The sample copy of the windows of the copies (tanda 28o): what is saved,
/// what a copy holds and what it shares by name with the library. The two
/// screen benches compile this same file.
/// </summary>
public static class BackupSamples
{
    private const long Mb = 1024 * 1024;

    public static IReadOnlyList<LibraryFile> Files { get; } =
    [
        new(@"C:\Iglesia\Fondos\olas.mp4", "Fondos", 850 * Mb, @"C:\Iglesia\miniaturas\olas.png", 120 * 1024),
        new(@"C:\Iglesia\Fondos\cielo.jpg", "Fondos", 2 * Mb, null, 0),
        new(@"C:\Iglesia\Anuncios\retiro.png", "Anuncios", 3 * Mb / 2, null, 0),
        new(@"C:\Iglesia\Logos\iglesia.png", LibraryPackage.LogosGroup, 200 * 1024, null, 0),
        new(@"C:\Iglesia\Música\ofrenda.mp3", LibraryPackage.MusicGroup, 12 * Mb, null, 0),
    ];

    public const int Missing = 3;

    public static LibraryContents Contents { get; } = new(
        Songs: 124, Sermons: 8, Bibles: 3, Themes: 6, Playlists: 14,
        [
            new MediaTabCount("Fondos", 23),
            new MediaTabCount("Anuncios", 9),
            new MediaTabCount(LibraryPackage.LogosGroup, 2),
            new MediaTabCount(LibraryPackage.MusicGroup, 0),
        ],
        Files: 31);

    public static IReadOnlyList<RestoreConflict> Conflicts() =>
    [
        new()
        {
            Kind = ConflictKind.Song, Name = "Cuán grande es Él", SourceId = 1, TargetId = 1, Identical = true,
            Action = ConflictAction.Skip,
        },
        new()
        {
            Kind = ConflictKind.Song, Name = "Sublime gracia", SourceId = 2, TargetId = 2, Identical = false,
        },
        new()
        {
            Kind = ConflictKind.Media, Name = "Olas", Tab = "Fondos", SourceId = 3, TargetId = 3, Identical = false,
            CurrentPath = @"C:\Iglesia\Fondos\olas.mp4", CurrentSize = 850 * Mb,
            CurrentCreated = new DateTime(2025, 3, 3), CurrentModified = new DateTime(2025, 3, 3),
            CopyPath = "/Users/iglesia/Movies/olas.mp4", CopySize = 790 * Mb,
            CopyCreated = new DateTime(2024, 6, 1), CopyModified = new DateTime(2026, 11, 12),
        },
        new()
        {
            Kind = ConflictKind.Music, Name = "Ofrenda", SourceId = 4, TargetId = 4, Identical = false,
            CurrentPath = @"D:\Música\ofrenda.mp3", CopyPath = @"C:\Iglesia\Música\ofrenda.mp3", CopySize = 5 * Mb,
        },
    ];
}
