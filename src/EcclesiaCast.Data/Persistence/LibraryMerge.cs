using EcclesiaCast.Core.IO;
using EcclesiaCast.Core.Presentation;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EcclesiaCast.Data.Persistence;

/// <summary>
/// Restoring part of a copy, or adding it to what is already here.
///
/// Until 1.6.1 a restore always replaced the whole library. Alexis asked
/// (9/12/2026) to choose what comes back and to be able to add it instead:
/// a church that brings the songs of another computer does not want to lose
/// its own. The rule of a merge is that nothing that is here goes away; when
/// something of the copy has the same name as something here, the operator
/// decides (bring it as a copy, put it over, leave it).
///
/// Everything happens between two files with the same shape: a snapshot of
/// the library (the one that will become the library on the next start) and
/// the copy's library brought up to date by the migrations. Rows are copied
/// with SQL column by column, so a column added tomorrow travels without
/// touching this file; only the columns that point at other rows are looked
/// after here.
/// </summary>
public static class LibraryMerge
{
    /// <summary>The tab of a media without one.</summary>
    public const string DefaultTab = "Fondos";

    public static string TabName(string? category) =>
        string.IsNullOrWhiteSpace(category) ? DefaultTab : category.Trim();

    /// <summary>Brings a copy's library to the shape of this version (the copy may be older).</summary>
    public static void BringUpToDate(string file)
    {
        using (var db = new AppDbContext(file))
            db.Database.Migrate();
        SqliteConnection.ClearAllPools();
    }

    // ── What a copy holds ────────────────────────────────────────────────

    /// <summary>What <paramref name="libraryDb"/> holds, by kind. The trash is not counted.</summary>
    public static LibraryContents Describe(string libraryDb, int files = 0)
    {
        using var connection = Open(libraryDb);
        var tabs = new List<MediaTabCount>();
        foreach (var row in Query(connection, "SELECT Category, COUNT(*) FROM MediaItems GROUP BY Category"))
        {
            var name = TabName(row[0] as string);
            var count = Convert.ToInt32(row[1]);
            var same = tabs.FindIndex(tab => string.Equals(tab.Name, name, StringComparison.OrdinalIgnoreCase));
            if (same >= 0)
                tabs[same] = tabs[same] with { Count = tabs[same].Count + count };
            else
                tabs.Add(new MediaTabCount(name, count));
        }

        var logos = Scalar(connection, "SELECT COUNT(*) FROM Logos");
        if (logos > 0)
            tabs.Add(new MediaTabCount(LibraryPackage.LogosGroup, (int)logos));
        var music = Scalar(connection, "SELECT COUNT(*) FROM AudioTracks");
        if (music > 0)
            tabs.Add(new MediaTabCount(LibraryPackage.MusicGroup, (int)music));

        return new LibraryContents(
            (int)Scalar(connection, "SELECT COUNT(*) FROM Songs WHERE DeletedAt IS NULL AND IsSermon = 0"),
            (int)Scalar(connection, "SELECT COUNT(*) FROM Songs WHERE DeletedAt IS NULL AND IsSermon = 1"),
            (int)Scalar(connection, "SELECT COUNT(*) FROM BibleVersions"),
            (int)Scalar(connection, "SELECT COUNT(*) FROM Themes WHERE DeletedAt IS NULL AND OwnerSongId IS NULL"),
            (int)Scalar(connection, "SELECT COUNT(*) FROM Playlists"),
            tabs,
            files);
    }

    // ── What would be stepped on ─────────────────────────────────────────

    /// <summary>
    /// The things of <paramref name="sourceDb"/> (of the chosen kinds) that
    /// <paramref name="targetDb"/> already has by the same name, each with the
    /// suggested action: leave it when both are the same, bring it as a copy
    /// when they differ. <paramref name="packageFiles"/> (the files a package
    /// carries) let pictures and videos be compared by size and date.
    /// </summary>
    public static IReadOnlyList<RestoreConflict> FindConflicts(string targetDb, string sourceDb,
        RestoreSelection selection, IReadOnlyList<PackageFileInfo>? packageFiles = null)
    {
        using var connection = Open(targetDb, attach: sourceDb);
        return new Conflicts(connection, selection, packageFiles).Find();
    }

    private sealed class Conflicts(SqliteConnection connection, RestoreSelection selection, IReadOnlyList<PackageFileInfo>? files)
    {
        private readonly Dictionary<string, PackageFileInfo> _files =
            (files ?? []).GroupBy(file => file.Original, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        private readonly List<RestoreConflict> _found = [];

        public List<RestoreConflict> Find()
        {
            if (selection.Songs)
                Songs(sermon: false);
            if (selection.Sermons)
                Songs(sermon: true);
            if (selection.Bibles)
                Bibles();
            if (selection.Themes)
                Themes();
            if (selection.MediaTabs.Count > 0)
                Media();
            if (selection.Logos)
                Logos();
            if (selection.Music)
                Music();
            return _found;
        }

        private void Songs(bool sermon)
        {
            var filter = $"DeletedAt IS NULL AND IsSermon = {(sermon ? 1 : 0)}";
            var here = FirstByName(connection, $"SELECT Id, Title FROM main.Songs WHERE {filter} ORDER BY Id");
            foreach (var row in Query(connection, $"SELECT Id, Title, Artist FROM src.Songs WHERE {filter} ORDER BY Id"))
            {
                if (!here.TryGetValue(Key(row[1]), out var target))
                    continue;

                var id = Convert.ToInt64(row[0]);
                var artist = Scalar<string>(connection, "SELECT Artist FROM main.Songs WHERE Id = $id", target);
                var identical = string.Equals(artist ?? "", row[2] as string ?? "", StringComparison.Ordinal)
                                && Lyrics(connection, "main", target) == Lyrics(connection, "src", id);
                Add(sermon ? ConflictKind.Sermon : ConflictKind.Song, (string)row[1]!, null, id, target, identical);
            }
        }

        private void Bibles()
        {
            var here = FirstByName(connection, "SELECT Id, Name FROM main.BibleVersions ORDER BY Id");
            foreach (var row in Query(connection, "SELECT Id, Name FROM src.BibleVersions ORDER BY Id"))
            {
                if (!here.TryGetValue(Key(row[1]), out var target))
                    continue;

                var id = Convert.ToInt64(row[0]);
                var identical = Same(connection, "BibleVersions", target, id)
                                && BibleText(connection, "main", target) == BibleText(connection, "src", id);
                Add(ConflictKind.Bible, (string)row[1]!, null, id, target, identical);
            }
        }

        private void Themes()
        {
            const string filter = "DeletedAt IS NULL AND OwnerSongId IS NULL";
            var here = FirstByName(connection, $"SELECT Id, Kind || '|' || Name FROM main.Themes WHERE {filter} ORDER BY Id");
            foreach (var row in Query(connection, $"SELECT Id, Kind || '|' || Name, Name, BackgroundImagePath FROM src.Themes WHERE {filter} ORDER BY Id"))
            {
                if (!here.TryGetValue(Key(row[1]), out var target))
                    continue;

                var id = Convert.ToInt64(row[0]);
                var background = Scalar<string>(connection, "SELECT BackgroundImagePath FROM main.Themes WHERE Id = $id", target);
                var identical = Same(connection, "Themes", target, id, "DeletedAt", "OwnerSongId", "BackgroundImagePath")
                                && PortablePath.SameName(PortablePath.FileName(background ?? ""), PortablePath.FileName(row[3] as string ?? ""));
                Add(ConflictKind.Theme, (string)row[2]!, null, id, target, identical);
            }
        }

        private void Media()
        {
            var here = new Dictionary<string, object?[]>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in Query(connection, "SELECT Id, Category, Name, Type, Path, ThumbnailPath FROM main.MediaItems ORDER BY Id"))
                here.TryAdd(TabName(row[1] as string) + "|" + Key(row[2]), row);

            foreach (var row in Query(connection, "SELECT Id, Category, Name, Type, Path, ThumbnailPath FROM src.MediaItems ORDER BY Id"))
            {
                var tab = TabName(row[1] as string);
                if (!selection.HasMedia(tab) || !here.TryGetValue(tab + "|" + Key(row[2]), out var target))
                    continue;

                var isFile = Convert.ToInt64(row[3]) is 0 or 1;
                var sameType = Convert.ToInt64(row[3]) == Convert.ToInt64(target[3]);
                var image = Convert.ToInt64(row[3]) == 0;
                AddFile(ConflictKind.Media, (string)row[2]!, tab, Convert.ToInt64(row[0]), Convert.ToInt64(target[0]),
                    sameType, isFile,
                    target[4] as string, target[5] as string, row[4] as string, row[5] as string, image);
            }
        }

        private void Logos()
        {
            var here = FirstByName(connection, "SELECT Id, Name FROM main.Logos ORDER BY Id");
            foreach (var row in Query(connection, "SELECT Id, Name, Path, PosterPath, Kind FROM src.Logos ORDER BY Id"))
            {
                if (!here.TryGetValue(Key(row[1]), out var target))
                    continue;

                var mine = Query(connection, "SELECT Path, PosterPath FROM main.Logos WHERE Id = $id", target).Single();
                var sameLook = Same(connection, "Logos", target, Convert.ToInt64(row[0]), "Order", "Path", "PosterPath", "FillMediaId");
                var isFile = !string.IsNullOrWhiteSpace(row[2] as string) || !string.IsNullOrWhiteSpace(mine[0] as string);
                AddFile(ConflictKind.Logo, (string)row[1]!, null, Convert.ToInt64(row[0]), target, sameLook, isFile,
                    mine[0] as string, mine[1] as string, row[2] as string, row[3] as string, image: Convert.ToInt64(row[4]) == 1);
            }
        }

        private void Music()
        {
            var here = FirstByName(connection, "SELECT Id, Name FROM main.AudioTracks ORDER BY Id");
            foreach (var row in Query(connection, "SELECT Id, Name, Path FROM src.AudioTracks ORDER BY Id"))
            {
                if (!here.TryGetValue(Key(row[1]), out var target))
                    continue;

                var mine = Scalar<string>(connection, "SELECT Path FROM main.AudioTracks WHERE Id = $id", target);
                AddFile(ConflictKind.Music, (string)row[1]!, null, Convert.ToInt64(row[0]), target, true, true,
                    mine, null, row[2] as string, null, image: false);
            }
        }

        private void AddFile(ConflictKind kind, string name, string? tab, long sourceId, long targetId,
            bool sameSettings, bool isFile, string? currentPath, string? currentPoster,
            string? copyPath, string? copyPoster, bool image)
        {
            FileInfo? current = !string.IsNullOrWhiteSpace(currentPath) && File.Exists(currentPath) ? new FileInfo(currentPath) : null;
            _files.TryGetValue(copyPath ?? "", out var carried);

            // A copy without its files (or an old .db) made on this computer:
            // the file it remembers may still be here.
            FileInfo? copyLocal = carried is null && IsHere(copyPath)
                ? new FileInfo(copyPath) : null;
            long? copySize = carried?.Size ?? copyLocal?.Length;

            bool identical;
            if (!sameSettings)
                identical = false;
            else if (!isFile)
                identical = true;
            // No file of this system to weigh (a web address, or a path of the
            // other system the copy did not carry): the same text is the same
            // thing, as before the 28o. A Mac copy added twice on Windows
            // without its files does not bring its media again.
            else if (!string.IsNullOrWhiteSpace(copyPath) && !string.IsNullOrWhiteSpace(currentPath)
                     && copySize is null && !IsPathOfThisSystem(copyPath))
                identical = string.Equals(copyPath, currentPath, StringComparison.OrdinalIgnoreCase);
            else
                identical = current is not null && copySize == current.Length
                            && string.Equals(Path.GetExtension(copyPath), Path.GetExtension(currentPath), StringComparison.OrdinalIgnoreCase);

            string? copyPreview = null;
            if (!string.IsNullOrWhiteSpace(copyPoster) && (_files.ContainsKey(copyPoster) || IsHere(copyPoster)))
                copyPreview = copyPoster;
            else if (image && copySize is not null)
                copyPreview = copyPath;

            string? currentPreview = !string.IsNullOrWhiteSpace(currentPoster) && File.Exists(currentPoster) ? currentPoster
                : image && current is not null ? currentPath : null;

            _found.Add(new RestoreConflict
            {
                Kind = kind,
                Name = name,
                Tab = tab,
                SourceId = sourceId,
                TargetId = targetId,
                Identical = identical,
                Action = identical ? ConflictAction.Skip : ConflictAction.Copy,
                CurrentPath = currentPath,
                CurrentPreview = currentPreview,
                CurrentSize = current?.Length,
                CurrentCreated = current?.CreationTime,
                CurrentModified = current?.LastWriteTime,
                CopyPath = copyPath,
                CopyPreviewOriginal = copyPreview,
                CopySize = copySize,
                CopyCreated = carried?.Created ?? copyLocal?.CreationTime,
                CopyModified = carried?.Modified ?? copyLocal?.LastWriteTime,
            });
        }

        private void Add(ConflictKind kind, string name, string? tab, long sourceId, long targetId, bool identical) =>
            _found.Add(new RestoreConflict
            {
                Kind = kind,
                Name = name,
                Tab = tab,
                SourceId = sourceId,
                TargetId = targetId,
                Identical = identical,
                Action = identical ? ConflictAction.Skip : ConflictAction.Copy,
            });
    }

    // ── Merging ──────────────────────────────────────────────────────────

    /// <summary>
    /// Brings the chosen kinds of <paramref name="sourceDb"/> into
    /// <paramref name="targetDb"/>. In <see cref="RestoreMode.Merge"/> nothing
    /// of the target goes away and every name clash follows its
    /// <see cref="RestoreConflict.Action"/> (when <paramref name="conflicts"/>
    /// is null, the suggested one). In <see cref="RestoreMode.Replace"/> the
    /// chosen kinds of the target are left as in the copy: what has the same
    /// name is put over (so playlists keep pointing at it) and the rest of
    /// those kinds goes. Kinds that are not chosen are never touched.
    /// The paths of the files must already point where the files are.
    /// </summary>
    public static MergeResult Merge(string targetDb, string sourceDb, RestoreSelection selection,
        RestoreMode mode = RestoreMode.Merge, IReadOnlyList<RestoreConflict>? conflicts = null)
    {
        var decided = Decide(targetDb, sourceDb, selection, mode, conflicts);

        using var connection = Open(targetDb, attach: sourceDb);
        using (var off = connection.CreateCommand())
        {
            // Every row this file deletes is deleted by hand, children first:
            // no cascade should surprise it.
            off.CommandText = "PRAGMA foreign_keys = OFF";
            off.ExecuteNonQuery();
        }

        using var transaction = connection.BeginTransaction();
        var merger = new Merger(connection, transaction, selection, mode, decided);
        var result = merger.Run();
        transaction.Commit();
        return result;
    }

    /// <summary>The conflicts with the action each will have.</summary>
    private static IReadOnlyList<RestoreConflict> Decide(string targetDb, string sourceDb, RestoreSelection selection,
        RestoreMode mode, IReadOnlyList<RestoreConflict>? conflicts)
    {
        if (mode == RestoreMode.Merge && conflicts is not null)
            return conflicts;

        var found = FindConflicts(targetDb, sourceDb, selection);
        if (mode == RestoreMode.Replace)
            foreach (var conflict in found)
                conflict.Action = ConflictAction.Replace;
        return found;
    }

    /// <summary>
    /// The paths (as the copy has them) of the files the rows that will be
    /// brought point at: those are the ones worth taking out of the package.
    /// </summary>
    public static IReadOnlySet<string> NeededFiles(string sourceDb, RestoreSelection selection,
        IReadOnlyList<RestoreConflict> conflicts)
    {
        var skipped = conflicts.Where(conflict => conflict.Action == ConflictAction.Skip)
            .Select(conflict => (conflict.Kind, conflict.SourceId))
            .ToHashSet();
        var needed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Take(object? path)
        {
            if (path is string text && !string.IsNullOrWhiteSpace(text))
                needed.Add(text);
        }

        using var connection = Open(sourceDb);

        foreach (var row in Query(connection, "SELECT Id, Category, Path, ThumbnailPath FROM MediaItems"))
            if (selection.HasMedia(row[1] as string) && !skipped.Contains((ConflictKind.Media, Convert.ToInt64(row[0]))))
            {
                Take(row[2]);
                Take(row[3]);
            }

        if (selection.Logos)
            foreach (var row in Query(connection, "SELECT Id, Path, PosterPath FROM Logos"))
                if (!skipped.Contains((ConflictKind.Logo, Convert.ToInt64(row[0]))))
                {
                    Take(row[1]);
                    Take(row[2]);
                }

        if (selection.Music)
            foreach (var row in Query(connection, "SELECT Id, Path FROM AudioTracks"))
                if (!skipped.Contains((ConflictKind.Music, Convert.ToInt64(row[0]))))
                    Take(row[1]);

        if (selection.Themes)
            foreach (var row in Query(connection, "SELECT Id, BackgroundImagePath FROM Themes WHERE OwnerSongId IS NULL AND DeletedAt IS NULL"))
                if (!skipped.Contains((ConflictKind.Theme, Convert.ToInt64(row[0]))))
                    Take(row[1]);

        // The look of a song of its own travels with the song.
        foreach (var row in Query(connection,
                     "SELECT s.Id, s.IsSermon, t.BackgroundImagePath FROM Songs s JOIN Themes t ON t.OwnerSongId = s.Id AND t.Id = s.ThemeId WHERE s.DeletedAt IS NULL"))
        {
            var sermon = Convert.ToInt64(row[1]) == 1;
            if ((sermon ? selection.Sermons : selection.Songs)
                && !skipped.Contains((sermon ? ConflictKind.Sermon : ConflictKind.Song, Convert.ToInt64(row[0]))))
                Take(row[2]);
        }

        return needed;
    }

    /// <summary>
    /// The whole merge from a package (or a bare library) to the library that
    /// will open on the next start: a snapshot of the current one gets what
    /// was chosen, and is left waiting like a normal restore. The current
    /// library itself is not touched, and on the next start it is kept as
    /// «before-restore», so there is always a way back.
    /// </summary>
    public static MergeResult StageMerge(string? package, string sourceDb, string dbPath, string filesFolder,
        RestoreSelection selection, RestoreMode mode, IReadOnlyList<RestoreConflict>? conflicts,
        IProgress<double>? progress = null, CancellationToken cancellation = default)
    {
        var work = DatabaseBackup.PendingPath(dbPath) + ".part";
        var source = Path.Combine(Path.GetTempPath(), $"ecclesiacast-fusion-{Guid.NewGuid():N}.db");
        var written = new List<string>();

        try
        {
            DatabaseBackup.Create(dbPath, work);
            File.Copy(sourceDb, source, overwrite: true);
            progress?.Report(0.05);

            var decided = Decide(work, source, selection, mode, conflicts);
            if (package is not null)
            {
                var needed = NeededFiles(source, selection, decided);
                var scaled = progress is null ? null : new Progress<double>(value => progress.Report(0.05 + value * 0.85));
                var map = LibraryPackage.PlaceFiles(package, filesFolder, needed, written, scaled, cancellation);
                LibraryPackage.RewritePaths(source, map);
            }

            cancellation.ThrowIfCancellationRequested();
            var result = Merge(work, source, selection, mode, decided) with { FilesPlaced = written.Count };
            // After the count: these are not media the operator chose.
            if (package is not null)
                LibraryPackage.PlaceImages(package, SlideImages.FolderFor(dbPath), written);
            SqliteConnection.ClearAllPools();

            var pending = DatabaseBackup.PendingPath(dbPath);
            if (File.Exists(pending))
                File.Delete(pending);
            File.Move(work, pending);
            progress?.Report(1);
            return result;
        }
        catch
        {
            // Nothing half done: the files this run put in the folder go.
            foreach (var file in written)
                try { File.Delete(file); } catch (IOException) { }
            throw;
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (var leftover in new[] { work, source, source + "-wal", source + "-shm", work + "-wal", work + "-shm" })
                try { if (File.Exists(leftover)) File.Delete(leftover); } catch (IOException) { }
        }
    }

    private sealed class Merger(SqliteConnection connection, SqliteTransaction transaction,
        RestoreSelection selection, RestoreMode mode, IReadOnlyList<RestoreConflict> conflicts)
    {
        private readonly Dictionary<(ConflictKind, long), RestoreConflict> _conflicts =
            conflicts.GroupBy(c => (c.Kind, c.SourceId)).ToDictionary(g => g.Key, g => g.First());

        /// <summary>Rows of the target that were put over: each only once.</summary>
        private readonly HashSet<(ConflictKind, long)> _replaced = [];

        private readonly Dictionary<long, long?> _themes = [];
        private readonly Dictionary<long, long?> _media = [];
        private readonly Dictionary<long, long?> _songs = [];
        private readonly Dictionary<long, long?> _bibles = [];
        private readonly Dictionary<string, List<string>> _columns = [];

        private int _added, _replacedCount, _skipped;

        // Every command here goes inside the merge's transaction.
        private List<object?[]> Query(SqliteConnection c, string sql, object? id = null, SqliteTransaction? t = null) =>
            LibraryMerge.Query(c, sql, id, t ?? transaction);

        private T? Scalar<T>(SqliteConnection c, string sql, object? id, SqliteTransaction? t = null) =>
            LibraryMerge.Scalar<T>(c, sql, id, t ?? transaction);

        public MergeResult Run()
        {
            // What the chosen kinds have now: in a replace, what is not put over goes at the end.
            var before = mode == RestoreMode.Replace ? Existing() : null;

            if (selection.Themes)
                Themes();
            if (selection.MediaTabs.Count > 0)
                Media();
            if (selection.Logos)
                Logos();
            if (selection.Music)
                Music();
            if (selection.Bibles)
                Bibles();
            if (selection.Songs)
                Songs(sermon: false);
            if (selection.Sermons)
                Songs(sermon: true);
            if (selection.Playlists)
                Playlists();

            if (before is not null)
                RemoveLeftovers(before);

            return new MergeResult(_added, _replacedCount, _skipped, 0);
        }

        // ── Each kind ───────────────────────────────────────────────────

        private void Themes()
        {
            foreach (var row in Query(connection, "SELECT Id, Name, Kind FROM src.Themes WHERE DeletedAt IS NULL AND OwnerSongId IS NULL ORDER BY Id"))
            {
                var id = Convert.ToInt64(row[0]);
                _themes[id] = Bring(ConflictKind.Theme, "Themes", id, (string)row[1]!,
                    name => Exists($"SELECT 1 FROM main.Themes WHERE Name = $p COLLATE ECNAME AND Kind = {Convert.ToInt64(row[2])} AND DeletedAt IS NULL AND OwnerSongId IS NULL", name),
                    "Name", new() { ["DeletedAt"] = null, ["OwnerSongId"] = null });
            }

            if (mode == RestoreMode.Replace)
            {
                // The copy's main themes become the main themes here too.
                foreach (var key in new[] { ThemeSeeder.DefaultSongThemeKey, ThemeSeeder.DefaultBibleThemeKey })
                {
                    var value = Scalar<string>(connection, "SELECT Value FROM src.Settings WHERE Key = $id", key, transaction);
                    if (long.TryParse(value, out var old) && _themes.TryGetValue(old, out var mapped) && mapped is not null)
                        Execute("INSERT INTO main.Settings (Key, Value) VALUES ($a, $b) ON CONFLICT(Key) DO UPDATE SET Value = $b",
                            ("$a", key), ("$b", mapped.Value.ToString()));
                }
            }
        }

        private void Media()
        {
            var brought = new List<long>();
            foreach (var row in Query(connection, "SELECT Id, Name, Category FROM src.MediaItems ORDER BY Id"))
            {
                var tab = TabName(row[2] as string);
                if (!selection.HasMedia(tab))
                    continue;

                var id = Convert.ToInt64(row[0]);
                var result = Bring(ConflictKind.Media, "MediaItems", id, (string)row[1]!,
                    name => Exists("SELECT 1 FROM main.MediaItems WHERE Name = $p COLLATE ECNAME AND IFNULL(NULLIF(TRIM(Category), ''), 'Fondos') = $q COLLATE ECNAME", name, tab),
                    "Name", new(), out var written);
                _media[id] = result;
                if (written)
                    brought.Add(id);
            }

            // A video that goes on with another one, or fills its bars with
            // another: pointed at the same one here.
            foreach (var id in brought)
            {
                var row = Query(connection, "SELECT NextMediaId, FillMediaId FROM src.MediaItems WHERE Id = $id", id, transaction).Single();
                var next = row[0] is null ? null : MediaId(Convert.ToInt64(row[0]));
                var fill = row[1] is null ? (long?)null
                    : Convert.ToInt64(row[1]) < 0 ? Convert.ToInt64(row[1]) : MediaId(Convert.ToInt64(row[1]));
                Execute("UPDATE main.MediaItems SET NextMediaId = $a, FillMediaId = $b WHERE Id = $c",
                    ("$a", next), ("$b", fill), ("$c", _media[id]));
            }
        }

        private void Logos()
        {
            foreach (var row in Query(connection, "SELECT Id, Name, FillMediaId FROM src.Logos ORDER BY \"Order\", Id"))
            {
                var id = Convert.ToInt64(row[0]);
                var order = Scalar<long>(connection, "SELECT IFNULL(MAX(\"Order\"), -1) + 1 FROM main.Logos", null, transaction);
                var fill = row[2] is null ? (long?)null
                    : Convert.ToInt64(row[2]) < 0 ? Convert.ToInt64(row[2]) : MediaId(Convert.ToInt64(row[2]));
                Bring(ConflictKind.Logo, "Logos", id, (string)row[1]!,
                    name => Exists("SELECT 1 FROM main.Logos WHERE Name = $p COLLATE ECNAME", name),
                    "Name", new() { ["FillMediaId"] = fill }, out _, newOnly: new() { ["Order"] = order });
            }
        }

        private void Music()
        {
            foreach (var row in Query(connection, "SELECT Id, Name FROM src.AudioTracks ORDER BY \"Order\", Id"))
            {
                var id = Convert.ToInt64(row[0]);
                var order = Scalar<long>(connection, "SELECT IFNULL(MAX(\"Order\"), -1) + 1 FROM main.AudioTracks", null, transaction);
                Bring(ConflictKind.Music, "AudioTracks", id, (string)row[1]!,
                    name => Exists("SELECT 1 FROM main.AudioTracks WHERE Name = $p COLLATE ECNAME", name),
                    "Name", new(), out _, newOnly: new() { ["Order"] = order });
            }
        }

        private void Bibles()
        {
            foreach (var row in Query(connection, "SELECT Id, Name FROM src.BibleVersions ORDER BY Id"))
            {
                var id = Convert.ToInt64(row[0]);
                var target = Bring(ConflictKind.Bible, "BibleVersions", id, (string)row[1]!,
                    name => Exists("SELECT 1 FROM main.BibleVersions WHERE Name = $p COLLATE ECNAME", name),
                    "Name", new(), out var written, replaceChildren: version =>
                    {
                        Execute("DELETE FROM main.BibleVerses WHERE BookId IN (SELECT Id FROM main.BibleBooks WHERE VersionId = $a)", ("$a", version));
                        Execute("DELETE FROM main.BibleBooks WHERE VersionId = $a", ("$a", version));
                    });
                _bibles[id] = target;
                if (!written || target is null)
                    continue;

                CopyChildren("BibleBooks", "VersionId", id, target.Value);

                var verseColumns = Columns("BibleVerses").Where(c => c != "BookId").ToList();
                Execute(
                    $"INSERT INTO main.BibleVerses (BookId, {string.Join(", ", verseColumns.Select(Quote))}) "
                    + $"SELECT nb.Id, {string.Join(", ", verseColumns.Select(c => "v." + Quote(c)))} "
                    + "FROM src.BibleVerses v JOIN src.BibleBooks ob ON v.BookId = ob.Id "
                    + "JOIN main.BibleBooks nb ON nb.VersionId = $a AND nb.Number = ob.Number "
                    + "WHERE ob.VersionId = $b ORDER BY v.Id",
                    ("$a", target.Value), ("$b", id));
            }
        }

        private void Songs(bool sermon)
        {
            var kind = sermon ? ConflictKind.Sermon : ConflictKind.Song;
            var flag = sermon ? 1 : 0;
            foreach (var row in Query(connection, $"SELECT Id, Title, ThemeId, BackgroundMediaId FROM src.Songs WHERE DeletedAt IS NULL AND IsSermon = {flag} ORDER BY Id"))
            {
                var id = Convert.ToInt64(row[0]);
                var background = row[3] is null ? null : MediaId(Convert.ToInt64(row[3]));
                long? previousOwn = null;

                var target = Bring(kind, "Songs", id, (string)row[1]!,
                    name => Exists($"SELECT 1 FROM main.Songs WHERE Title = $p COLLATE ECNAME AND DeletedAt IS NULL AND IsSermon = {flag}", name),
                    "Title", new() { ["DeletedAt"] = null, ["ThemeId"] = null, ["BackgroundMediaId"] = background },
                    out var written, replaceChildren: song =>
                    {
                        Execute("DELETE FROM main.SongSections WHERE SongId = $a", ("$a", song));
                        previousOwn = Scalar<long?>(connection, "SELECT Id FROM main.Themes WHERE OwnerSongId = $id ORDER BY Id LIMIT 1", song, transaction);
                    });
                _songs[id] = target;
                if (!written || target is null)
                    continue;

                CopyChildren("SongSections", "SongId", id, target.Value);
                SlideBackgroundsHere(target.Value);

                // Its theme: one of its own travels with it; a shared one is
                // the same theme here (brought, or by its name).
                long? theme = null;
                if (row[2] is not null)
                {
                    var themeId = Convert.ToInt64(row[2]);
                    var owner = Scalar<long?>(connection, "SELECT OwnerSongId FROM src.Themes WHERE Id = $id", themeId, transaction);
                    if (owner == id)
                    {
                        var title = Scalar<string>(connection, "SELECT Title FROM main.Songs WHERE Id = $id", target.Value, transaction);
                        var set = new Dictionary<string, object?>
                        {
                            ["OwnerSongId"] = target.Value,
                            ["DeletedAt"] = null,
                            ["Name"] = $"Tema propio de «{title}»",
                        };
                        if (previousOwn is long own)
                        {
                            Update("Themes", own, themeId, set);
                            theme = own;
                            previousOwn = null;
                        }
                        else
                            theme = Insert("Themes", themeId, set);
                    }
                    else
                        theme = ThemeId(themeId);
                }

                Execute("UPDATE main.Songs SET ThemeId = $a WHERE Id = $b", ("$a", theme), ("$b", target.Value));

                // The song put over had a look of its own that the copy's does not.
                if (previousOwn is long orphan)
                    Execute("DELETE FROM main.Themes WHERE Id = $a", ("$a", orphan));
            }
        }

        private void Playlists()
        {
            foreach (var row in Query(connection, "SELECT Id, Name FROM src.Playlists ORDER BY Id"))
            {
                var id = Convert.ToInt64(row[0]);
                var name = (string)row[1]!;
                if (Exists("SELECT 1 FROM main.Playlists WHERE Name = $p COLLATE ECNAME", name) && mode == RestoreMode.Merge)
                    name = UniqueName(name, candidate => Exists("SELECT 1 FROM main.Playlists WHERE Name = $p COLLATE ECNAME", candidate));

                var playlist = Insert("Playlists", id, new() { ["Name"] = name });
                _added++;

                var order = 0;
                foreach (var item in Query(connection,
                             "SELECT Id, Type, SongId, BibleVersionId, MediaId FROM src.PlaylistItems WHERE PlaylistId = $id ORDER BY \"Order\", Id",
                             id, transaction))
                {
                    var type = Convert.ToInt64(item[1]);
                    long? song = null, bible = null, media = null;
                    var keep = type switch
                    {
                        0 => item[2] is not null && (song = SongId(Convert.ToInt64(item[2]))) is not null,
                        1 => item[3] is not null && (bible = BibleId(Convert.ToInt64(item[3]))) is not null,
                        _ => item[4] is not null && (media = MediaId(Convert.ToInt64(item[4]))) is not null,
                    };

                    // What the copy's playlist points at and is not here
                    // (left out, or skipped and not found by name) is dropped
                    // instead of left pointing at nothing.
                    if (!keep)
                        continue;

                    Insert("PlaylistItems", Convert.ToInt64(item[0]), new()
                    {
                        ["PlaylistId"] = playlist,
                        ["Order"] = order++,
                        ["SongId"] = song,
                        ["BibleVersionId"] = bible,
                        ["MediaId"] = media,
                    });
                }
            }
        }

        // ── Replace: what the chosen kinds had and the copy did not ─────

        private Dictionary<ConflictKind, List<long>> Existing()
        {
            var existing = new Dictionary<ConflictKind, List<long>>();

            List<long> Ids(string sql) => Query(connection, sql, null, transaction).Select(r => Convert.ToInt64(r[0])).ToList();

            if (selection.Songs)
                existing[ConflictKind.Song] = Ids("SELECT Id FROM main.Songs WHERE DeletedAt IS NULL AND IsSermon = 0");
            if (selection.Sermons)
                existing[ConflictKind.Sermon] = Ids("SELECT Id FROM main.Songs WHERE DeletedAt IS NULL AND IsSermon = 1");
            if (selection.Bibles)
                existing[ConflictKind.Bible] = Ids("SELECT Id FROM main.BibleVersions");
            if (selection.Themes)
                existing[ConflictKind.Theme] = Ids("SELECT Id FROM main.Themes WHERE DeletedAt IS NULL AND OwnerSongId IS NULL");
            if (selection.MediaTabs.Count > 0)
                existing[ConflictKind.Media] = Query(connection, "SELECT Id, Category FROM main.MediaItems", null, transaction)
                    .Where(r => selection.HasMedia(r[1] as string)).Select(r => Convert.ToInt64(r[0])).ToList();
            if (selection.Logos)
                existing[ConflictKind.Logo] = Ids("SELECT Id FROM main.Logos");
            if (selection.Music)
                existing[ConflictKind.Music] = Ids("SELECT Id FROM main.AudioTracks");
            if (selection.Playlists)
                existing[(ConflictKind)(-1)] = Ids("SELECT Id FROM main.Playlists");
            return existing;
        }

        private void RemoveLeftovers(Dictionary<ConflictKind, List<long>> before)
        {
            foreach (var (kind, ids) in before)
            {
                foreach (var id in ids.Where(id => !_replaced.Contains((kind, id))))
                {
                    var p = ("$a", (object?)id);
                    switch (kind)
                    {
                        case ConflictKind.Song or ConflictKind.Sermon:
                            Execute("DELETE FROM main.PlaylistItems WHERE Type = 0 AND SongId = $a", p);
                            Execute("DELETE FROM main.SongSections WHERE SongId = $a", p);
                            Execute("DELETE FROM main.Themes WHERE OwnerSongId = $a", p);
                            Execute("DELETE FROM main.Songs WHERE Id = $a", p);
                            break;
                        case ConflictKind.Bible:
                            Execute("DELETE FROM main.PlaylistItems WHERE Type = 1 AND BibleVersionId = $a", p);
                            Execute("DELETE FROM main.BibleVerses WHERE BookId IN (SELECT Id FROM main.BibleBooks WHERE VersionId = $a)", p);
                            Execute("DELETE FROM main.BibleBooks WHERE VersionId = $a", p);
                            Execute("DELETE FROM main.BibleVersions WHERE Id = $a", p);
                            break;
                        case ConflictKind.Theme:
                            Execute("UPDATE main.Songs SET ThemeId = NULL WHERE ThemeId = $a", p);
                            Execute("DELETE FROM main.Themes WHERE Id = $a", p);
                            break;
                        case ConflictKind.Media:
                            Execute("DELETE FROM main.PlaylistItems WHERE Type IN (2, 3) AND MediaId = $a", p);
                            Execute("UPDATE main.Songs SET BackgroundMediaId = NULL WHERE BackgroundMediaId = $a", p);
                            Execute("UPDATE main.MediaItems SET NextMediaId = NULL WHERE NextMediaId = $a", p);
                            Execute("UPDATE main.MediaItems SET FillMediaId = NULL WHERE FillMediaId = $a", p);
                            Execute("UPDATE main.Logos SET FillMediaId = NULL WHERE FillMediaId = $a", p);
                            Execute("DELETE FROM main.MediaItems WHERE Id = $a", p);
                            break;
                        case ConflictKind.Logo:
                            Execute("DELETE FROM main.Logos WHERE Id = $a", p);
                            break;
                        case ConflictKind.Music:
                            Execute("DELETE FROM main.AudioTracks WHERE Id = $a", p);
                            break;
                        default:
                            Execute("DELETE FROM main.PlaylistItems WHERE PlaylistId = $a", p);
                            Execute("DELETE FROM main.Playlists WHERE Id = $a", p);
                            break;
                    }
                }
            }
        }

        // ── Pointing at rows here ───────────────────────────────────────

        private long? ThemeId(long source) => Map(_themes, source,
            "SELECT t.Id FROM main.Themes t JOIN src.Themes s ON s.Id = $id AND t.Kind = s.Kind AND t.Name = s.Name COLLATE ECNAME WHERE t.DeletedAt IS NULL AND t.OwnerSongId IS NULL ORDER BY t.Id LIMIT 1");

        private long? MediaId(long source) => Map(_media, source,
            "SELECT m.Id FROM main.MediaItems m JOIN src.MediaItems s ON s.Id = $id AND m.Name = s.Name COLLATE ECNAME "
            + "AND IFNULL(NULLIF(TRIM(m.Category), ''), 'Fondos') = IFNULL(NULLIF(TRIM(s.Category), ''), 'Fondos') COLLATE ECNAME ORDER BY m.Id LIMIT 1");

        private long? SongId(long source) => Map(_songs, source,
            "SELECT m.Id FROM main.Songs m JOIN src.Songs s ON s.Id = $id AND m.Title = s.Title COLLATE ECNAME AND m.IsSermon = s.IsSermon "
            + "WHERE m.DeletedAt IS NULL ORDER BY m.Id LIMIT 1");

        private long? BibleId(long source) => Map(_bibles, source,
            "SELECT m.Id FROM main.BibleVersions m JOIN src.BibleVersions s ON s.Id = $id AND m.Name = s.Name COLLATE ECNAME ORDER BY m.Id LIMIT 1");

        /// <summary>What was brought, or else the one here with the same name (for kinds not chosen).</summary>
        private long? Map(Dictionary<long, long?> brought, long source, string byName)
        {
            if (brought.TryGetValue(source, out var target))
                return target;
            var found = Scalar<long?>(connection, byName, source, transaction);
            brought[source] = found;
            return found;
        }

        // ── Bringing one row ────────────────────────────────────────────

        private long? Bring(ConflictKind kind, string table, long source, string name, Func<string, bool> taken,
            string nameColumn, Dictionary<string, object?> set) =>
            Bring(kind, table, source, name, taken, nameColumn, set, out _);

        /// <summary>
        /// Brings one row following its conflict, if it has one. Returns the
        /// row here it ends up as (the one left, the one put over or a new
        /// one); <paramref name="written"/> says whether the copy's values went in.
        /// </summary>
        private long? Bring(ConflictKind kind, string table, long source, string name, Func<string, bool> taken,
            string nameColumn, Dictionary<string, object?> set, out bool written,
            Dictionary<string, object?>? newOnly = null, Action<long>? replaceChildren = null)
        {
            if (!_conflicts.TryGetValue((kind, source), out var conflict))
            {
                written = true;
                _added++;
                return Insert(table, source, Join(set, newOnly));
            }

            var action = conflict.Action;
            if (action == ConflictAction.Replace && !_replaced.Add((kind, conflict.TargetId)))
                action = ConflictAction.Copy;

            switch (action)
            {
                case ConflictAction.Skip:
                    written = false;
                    _skipped++;
                    return conflict.TargetId;

                case ConflictAction.Replace:
                    written = true;
                    _replacedCount++;
                    replaceChildren?.Invoke(conflict.TargetId);
                    Update(table, conflict.TargetId, source, set);
                    return conflict.TargetId;

                default:
                    written = true;
                    _added++;
                    var copy = new Dictionary<string, object?>(Join(set, newOnly)) { [nameColumn] = UniqueName(name, taken) };
                    return Insert(table, source, copy);
            }
        }

        private static Dictionary<string, object?> Join(Dictionary<string, object?> set, Dictionary<string, object?>? more)
        {
            if (more is null)
                return set;
            var all = new Dictionary<string, object?>(set);
            foreach (var (key, value) in more)
                all[key] = value;
            return all;
        }

        private bool Exists(string sql, string value, string? second = null)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            command.Parameters.AddWithValue("$p", value);
            if (second is not null)
                command.Parameters.AddWithValue("$q", second);
            return command.ExecuteScalar() is not null;
        }

        private List<string> Columns(string table)
        {
            if (_columns.TryGetValue(table, out var known))
                return known;

            var mine = TableColumns(connection, "main", table, transaction);
            var theirs = TableColumns(connection, "src", table, transaction).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var common = mine.Where(c => theirs.Contains(c) && !string.Equals(c, "Id", StringComparison.OrdinalIgnoreCase)).ToList();
            _columns[table] = common;
            return common;
        }

        private long Insert(string table, long source, Dictionary<string, object?> set)
        {
            var columns = Columns(table);
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            var values = columns.Select((column, i) => set.ContainsKey(column) ? $"$v{i}" : Quote(column));
            // Table and column names come from this file and the database itself, never from the user.
            command.CommandText = $"INSERT INTO main.{Quote(table)} ({string.Join(", ", columns.Select(Quote))}) "
                                  + $"SELECT {string.Join(", ", values)} FROM src.{Quote(table)} WHERE Id = $source";
            command.Parameters.AddWithValue("$source", source);
            for (var i = 0; i < columns.Count; i++)
                if (set.TryGetValue(columns[i], out var value))
                    command.Parameters.AddWithValue($"$v{i}", value ?? DBNull.Value);
            command.ExecuteNonQuery();

            using var last = connection.CreateCommand();
            last.Transaction = transaction;
            last.CommandText = "SELECT last_insert_rowid()";
            return Convert.ToInt64(last.ExecuteScalar());
        }

        private void Update(string table, long target, long source, Dictionary<string, object?> set)
        {
            var columns = Columns(table);
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            var assignments = columns.Select((column, i) => set.ContainsKey(column)
                ? $"{Quote(column)} = $v{i}"
                : $"{Quote(column)} = (SELECT {Quote(column)} FROM src.{Quote(table)} WHERE Id = $source)");
            command.CommandText = $"UPDATE main.{Quote(table)} SET {string.Join(", ", assignments)} WHERE Id = $target";
            command.Parameters.AddWithValue("$source", source);
            command.Parameters.AddWithValue("$target", target);
            for (var i = 0; i < columns.Count; i++)
                if (set.TryGetValue(columns[i], out var value))
                    command.Parameters.AddWithValue($"$v{i}", value ?? DBNull.Value);
            command.ExecuteNonQuery();
        }

        /// <summary>
        /// The slides' own backgrounds (in their design, by the media's id in
        /// the copy) point at the same media here: the one brought, or the
        /// one here with its name; without either, the slide has none.
        /// </summary>
        private void SlideBackgroundsHere(long song)
        {
            var rows = Query(connection,
                "SELECT Id, StyleJson FROM main.SongSections WHERE SongId = $id AND StyleJson LIKE '%BackgroundMediaId%'", song, transaction);
            foreach (var row in rows)
            {
                var section = new EcclesiaCast.Core.Songs.SongSection { StyleJson = row[1] as string };
                if (section.GetOverride() is not { BackgroundMediaId: int old } over)
                    continue;

                var here = MediaId(old);
                section.SetOverride(EcclesiaCast.Core.Presentation.SlideOverride.WithBackground(over, here is long id ? (int)id : null));
                Execute("UPDATE main.SongSections SET StyleJson = $a WHERE Id = $b",
                    ("$a", section.StyleJson), ("$b", Convert.ToInt64(row[0])));
            }
        }

        private void CopyChildren(string table, string parentColumn, long sourceParent, long targetParent)
        {
            var columns = Columns(table);
            var values = columns.Select(c => string.Equals(c, parentColumn, StringComparison.Ordinal) ? "$parent" : Quote(c));
            Execute($"INSERT INTO main.{Quote(table)} ({string.Join(", ", columns.Select(Quote))}) "
                    + $"SELECT {string.Join(", ", values)} FROM src.{Quote(table)} WHERE {Quote(parentColumn)} = $old ORDER BY Id",
                ("$parent", targetParent), ("$old", sourceParent));
        }

        private void Execute(string sql, params (string Name, object? Value)[] parameters)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            foreach (var (name, value) in parameters)
                command.Parameters.AddWithValue(name, value ?? DBNull.Value);
            command.ExecuteNonQuery();
        }
    }

    // ── Shared pieces ────────────────────────────────────────────────────

    /// <summary>«Nombre (copia)», or «(copia 2)» and on when that one is taken too.</summary>
    public static string UniqueName(string name, Func<string, bool> taken)
    {
        var stem = name.Trim();
        for (var n = 1; ; n++)
        {
            var candidate = n == 1 ? $"{stem} (copia)" : $"{stem} (copia {n})";
            if (!taken(candidate))
                return candidate;
        }
    }

    /// <summary>A name as people read it: «Canción» with the accent apart (a Mac's) is «Canción» (tanda 28o).</summary>
    internal static string Key(object? name) => PortablePath.Composed((name as string ?? "").Trim()).ToUpperInvariant();

    /// <summary>
    /// A path to a file of this system (what the merge called local until the
    /// 28o): not a web address, not a path of the other system.
    /// </summary>
    private static bool IsPathOfThisSystem(string path) =>
        !path.Contains("://", StringComparison.Ordinal) && Path.IsPathFullyQualified(path);

    /// <summary>The file, when it can be on this computer (never a path of the other system).</summary>
    private static bool IsHere([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? path) =>
        !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path) && File.Exists(path);

    /// <summary>
    /// The collation every name of this file is compared with: SQLite's
    /// NOCASE (only A–Z fold), after writing the accents one way. On names
    /// written the same way it is NOCASE itself; a name from a Mac («o» and
    /// its accent apart) now matches the same name written on Windows.
    /// </summary>
    internal const string NameCollation = "ECNAME";

    internal static int CompareNames(string? first, string? second)
    {
        var a = PortablePath.Composed(first ?? string.Empty);
        var b = PortablePath.Composed(second ?? string.Empty);
        var length = Math.Min(a.Length, b.Length);
        for (var i = 0; i < length; i++)
        {
            var difference = AsciiLower(a[i]).CompareTo(AsciiLower(b[i]));
            if (difference != 0)
                return difference;
        }

        return a.Length.CompareTo(b.Length);
    }

    private static char AsciiLower(char c) => c is >= 'A' and <= 'Z' ? (char)(c + 32) : c;

    private static string Quote(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";

    private static Dictionary<string, long> FirstByName(SqliteConnection connection, string sql)
    {
        var first = new Dictionary<string, long>();
        foreach (var row in Query(connection, sql))
            first.TryAdd(Key(row[1]), Convert.ToInt64(row[0]));
        return first;
    }

    private static string Lyrics(SqliteConnection connection, string schema, long song)
    {
        var text = new System.Text.StringBuilder();
        foreach (var row in Query(connection, $"SELECT Label, Text, StyleJson FROM {schema}.SongSections WHERE SongId = $id ORDER BY \"Order\", Id", song))
            text.Append(row[0]).Append('\u0001').Append(row[1]).Append('\u0001').Append(row[2]).Append('\u0002');
        return text.ToString();
    }

    private static string BibleText(SqliteConnection connection, string schema, long version)
    {
        var row = Query(connection,
            $"SELECT COUNT(*), IFNULL(SUM(LENGTH(v.Text)), 0) FROM {schema}.BibleVerses v JOIN {schema}.BibleBooks b ON v.BookId = b.Id WHERE b.VersionId = $id",
            version).Single();
        return $"{row[0]}|{row[1]}";
    }

    /// <summary>True when both rows hold the same values, leaving out the id and <paramref name="ignore"/>.</summary>
    private static bool Same(SqliteConnection connection, string table, long target, long source, params string[] ignore)
    {
        var columns = TableColumns(connection, "main", table, null)
            .Intersect(TableColumns(connection, "src", table, null), StringComparer.OrdinalIgnoreCase)
            .Where(c => !string.Equals(c, "Id", StringComparison.OrdinalIgnoreCase) && !ignore.Contains(c, StringComparer.OrdinalIgnoreCase))
            .ToList();
        var list = string.Join(", ", columns.Select(Quote));
        var mine = Query(connection, $"SELECT {list} FROM main.{Quote(table)} WHERE Id = $id", target).Single();
        var theirs = Query(connection, $"SELECT {list} FROM src.{Quote(table)} WHERE Id = $id", source).Single();
        return mine.Zip(theirs).All(pair => Equals(pair.First, pair.Second));
    }

    private static List<string> TableColumns(SqliteConnection connection, string schema, string table, SqliteTransaction? transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        // Schema and table come from this file, never from the user.
        command.CommandText = $"PRAGMA {schema}.table_info({Quote(table)})";
        using var reader = command.ExecuteReader();
        var columns = new List<string>();
        while (reader.Read())
            columns.Add(reader.GetString(1));
        return columns;
    }

    private static SqliteConnection Open(string db, string? attach = null)
    {
        var connection = new SqliteConnection($"Data Source={db};Pooling=False");
        connection.Open();
        connection.CreateCollation(NameCollation, CompareNames);
        if (attach is not null)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "ATTACH DATABASE $file AS src";
            command.Parameters.AddWithValue("$file", attach);
            command.ExecuteNonQuery();
        }

        return connection;
    }

    private static List<object?[]> Query(SqliteConnection connection, string sql, object? id = null, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        if (id is not null)
            command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        var rows = new List<object?[]>();
        while (reader.Read())
        {
            var row = new object?[reader.FieldCount];
            for (var i = 0; i < row.Length; i++)
                row[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            rows.Add(row);
        }

        return rows;
    }

    private static long Scalar(SqliteConnection connection, string sql) =>
        Convert.ToInt64(Query(connection, sql).Single()[0]);

    private static T? Scalar<T>(SqliteConnection connection, string sql, object? id, SqliteTransaction? transaction = null)
    {
        var rows = Query(connection, sql, id, transaction);
        if (rows.Count == 0 || rows[0][0] is null)
            return default;
        var value = rows[0][0]!;
        var type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        return (T)Convert.ChangeType(value, type);
    }
}
