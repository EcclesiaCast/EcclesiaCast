using EcclesiaCast.Core.Localization;
using System.IO.Compression;
using System.Text.Json;
using EcclesiaCast.Core.IO;
using EcclesiaCast.Core.Presentation;
using Microsoft.Data.Sqlite;

namespace EcclesiaCast.Data.Persistence;

/// <summary>
/// A file the library points at, as the copy offers it: which group it is
/// listed under (a media tab, «Logos», «Música», «Fondos de los temas») and
/// how much it weighs, with its poster when it has one.
/// </summary>
public sealed record LibraryFile(string Path, string Group, long Size, string? Companion, long CompanionSize)
{
    public long TotalSize => Size + CompanionSize;
}

/// <summary>How a package came out: how many files went in and which could not be read.</summary>
public sealed record PackageResult(int FilesIncluded, IReadOnlyList<string> Skipped);

/// <summary>How a search for missing files went.</summary>
public sealed record RelinkResult(int Found, int StillMissing);

/// <summary>
/// The library and its files in one «.ecbackup».
///
/// The database only remembers where each picture, video or song is on this
/// computer, so a copy of the database alone came back on another one with
/// the names and nothing behind them (pedido de una iglesia de Sevilla,
/// 3/12/2026). The package is a zip with the database and, if the operator
/// wants them, the files: on restoring, the files go to a single folder of
/// the program's and the library is rewritten to point there.
///
/// The extension stays «.ecbackup» for both shapes; the first bytes tell
/// them apart, so copies made before this keep opening.
/// </summary>
public static class LibraryPackage
{
    /// <summary>Format of the package, written in its index.</summary>
    public const int Format = 1;

    private const string DatabaseEntry = "biblioteca.db";
    private const string IndexEntry = "archivos.json";
    private const string FilesFolder = "archivos/";
    private const string ImagesFolder = SlideImages.FolderName + "/";

    /// <summary>Tables and columns that hold a path to a file on disk.</summary>
    private static readonly (string Table, string Column)[] PathColumns =
    [
        ("MediaItems", "Path"),
        ("MediaItems", "ThumbnailPath"),
        ("Logos", "Path"),
        ("Logos", "PosterPath"),
        ("AudioTracks", "Path"),
        ("Themes", "BackgroundImagePath"),
    ];

    public const string LogosGroup = "Logos";
    public const string MusicGroup = "Música";
    public const string ThemesGroup = "Fondos de los temas";

    /// <summary>The one folder where the files of a restored copy are put, beside the library.</summary>
    public static string RestoredFilesFolder(string dbPath) =>
        Path.Combine(Path.GetDirectoryName(dbPath)!, "medios");

    /// <summary>
    /// The name of a file as the library remembers it, whatever system wrote
    /// it. A copy made on Windows says «C:\Users\…\fondo.jpg», and on a Mac the
    /// backslash is no separator, so <see cref="Path.GetFileName(string)"/>
    /// would give back the whole path. Gives the same as Windows does there.
    /// </summary>
    public static string RememberedName(string path)
    {
        var cut = path.LastIndexOfAny(['\\', '/']);
        if (cut < 0 && IsDriveLetter(path))
            cut = 1;
        return path[(cut + 1)..];
    }

    private static bool IsDriveLetter(string path) =>
        path.Length >= 2 && path[1] == ':' && char.IsAsciiLetter(path[0]);

    /// <summary>
    /// A name a file can have in a folder of this system, for a file a copy
    /// brings (revisión de la 28o). A copy made on a Mac may bring
    /// «¿Quién es?.jpg» or «10:30.jpg», which Windows does not allow (the whole
    /// restore failed on them), and a copy made by hand anything at all: «..»,
    /// or «C:fuera.jpg», which on Windows is a place outside the folder. What
    /// this system cannot hold in a name becomes «_». A name Windows writes is
    /// left exactly as it is.
    /// </summary>
    public static string SafeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var safe = string.Concat(name.Select(c => c is '\\' or '/' || Array.IndexOf(invalid, c) >= 0 ? '_' : c));

        if (OperatingSystem.IsWindows())
        {
            // Windows drops a dot or a space at the end, and «CON», «NUL»… are
            // devices, not files, whatever their extension.
            safe = safe.TrimEnd('.', ' ');
            var stem = safe.Split('.')[0].TrimEnd(' ');
            if (WindowsDevices.Contains(stem))
                safe = "_" + safe;
        }

        return safe.Trim('.', ' ').Length == 0 ? "archivo" : safe;
    }

    private static readonly HashSet<string> WindowsDevices = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$",
        "COM0", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "COM¹", "COM²", "COM³",
        "LPT0", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9", "LPT¹", "LPT²", "LPT³",
    };

    // ── What the library points at ───────────────────────────────────────

    /// <summary>
    /// The files the library uses, one entry each, grouped for the operator
    /// to choose. Only files that are on this computer: the missing ones are
    /// in <see cref="MissingFiles"/>.
    /// </summary>
    public static IReadOnlyList<LibraryFile> ReferencedFiles(string dbPath)
    {
        var files = new List<LibraryFile>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(string? path, string group, string? companion)
        {
            if (!IsLocalFile(path) || !seen.Add(path!) || !IsHere(path!))
                return;

            var size = new FileInfo(path!).Length;
            if (IsLocalFile(companion) && IsHere(companion!) && seen.Add(companion!))
                files.Add(new LibraryFile(path!, group, size, companion, new FileInfo(companion!).Length));
            else
                files.Add(new LibraryFile(path!, group, size, null, 0));
        }

        using var connection = Open(dbPath, readOnly: true);

        // Pictures and videos only: YouTube, pages and windows are no files.
        foreach (var row in Rows(connection, "SELECT Category, Path, ThumbnailPath FROM MediaItems WHERE Type IN (0, 1) ORDER BY Id", 3))
            Add(row[1], string.IsNullOrWhiteSpace(row[0]) ? "Fondos" : row[0]!, row[2]);

        if (ColumnExists(connection, "Logos", "PosterPath"))
            foreach (var row in Rows(connection, "SELECT Path, PosterPath FROM Logos ORDER BY Id", 2))
                Add(row[0], LogosGroup, row[1]);

        if (TableExists(connection, "AudioTracks"))
            foreach (var row in Rows(connection, "SELECT Path FROM AudioTracks ORDER BY Id", 1))
                Add(row[0], MusicGroup, null);

        foreach (var row in Rows(connection, "SELECT BackgroundImagePath FROM Themes ORDER BY Id", 1))
            Add(row[0], ThemesGroup, null);

        return files;
    }

    /// <summary>
    /// Files the library points at that are not on this computer. Posters are
    /// left out: the program draws them again once the media is back.
    /// </summary>
    public static IReadOnlyList<string> MissingFiles(string dbPath)
    {
        using var connection = Open(dbPath, readOnly: true);
        return MainPaths(connection)
            .Where(path => !IsHere(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    // ── Making a package ─────────────────────────────────────────────────

    /// <summary>
    /// Writes the library and <paramref name="files"/> (with their posters) to
    /// <paramref name="destination"/>. Nothing is left there unless it finishes:
    /// it is written aside and moved into place at the end.
    /// </summary>
    public static PackageResult Create(string dbPath, string destination, IReadOnlyCollection<LibraryFile> files,
        IProgress<double>? progress = null, CancellationToken cancellation = default)
    {
        var work = destination + ".part";
        var snapshot = Path.Combine(Path.GetTempPath(), $"ecclesiacast-copia-{Guid.NewGuid():N}.db");
        var skipped = new List<string>();
        var included = 0;

        try
        {
            DatabaseBackup.Create(dbPath, snapshot);

            var posters = files
                .Where(file => file.Companion is not null)
                .Select(file => file.Companion!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var paths = files
                .SelectMany(file => file.Companion is null ? [file.Path] : new[] { file.Path, file.Companion })
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var total = Math.Max(1, files.Sum(file => file.TotalSize) + new FileInfo(snapshot).Length);
            long done = 0;

            DeleteIfThere(work);
            using (var zip = ZipFile.Open(work, ZipArchiveMode.Create))
            {
                zip.CreateEntryFromFile(snapshot, DatabaseEntry, CompressionLevel.Optimal);
                done += new FileInfo(snapshot).Length;
                progress?.Report((double)done / total);

                var index = new List<IndexItem>();
                var number = 0;
                foreach (var path in paths)
                {
                    cancellation.ThrowIfCancellationRequested();
                    number++;
                    var name = $"{FilesFolder}{number:0000}-{Path.GetFileName(path)}";

                    try
                    {
                        using var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                        // Pictures and videos are compressed already: squeezing
                        // them again only costs time.
                        var entry = zip.CreateEntry(name, CompressionLevel.NoCompression);
                        using (var target = entry.Open())
                            done = Copy(source, target, done, total, progress, cancellation);

                        var poster = posters.Contains(path);
                        // The dates let a restore that merges show which of two
                        // files with the same name is newer.
                        var info = new FileInfo(path);
                        index.Add(new IndexItem(path, name, source.Length, poster, info.CreationTime, info.LastWriteTime));
                        if (!poster)
                            included++;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        // A file that vanished or is locked does not ruin the
                        // whole copy: it is left out and said (a poster is
                        // drawn again, so it is not worth a word).
                        if (!posters.Contains(path))
                            skipped.Add(path);
                    }
                }

                // The pictures put on slides are the library's own copies and
                // always go, whatever was chosen: without them the slides
                // come back with holes.
                var images = SlideImages.FolderFor(dbPath);
                if (Directory.Exists(images))
                {
                    foreach (var path in Directory.EnumerateFiles(images))
                    {
                        cancellation.ThrowIfCancellationRequested();
                        if (!SlideImages.Extensions.Contains(Path.GetExtension(path).ToLowerInvariant()))
                            continue;
                        try
                        {
                            zip.CreateEntryFromFile(path, ImagesFolder + Path.GetFileName(path), CompressionLevel.NoCompression);
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                        {
                            skipped.Add(path);
                        }
                    }
                }

                var indexEntry = zip.CreateEntry(IndexEntry, CompressionLevel.Optimal);
                using (var stream = indexEntry.Open())
                    JsonSerializer.Serialize(stream, new PackageIndex(Format, index), JsonOptions);
            }

            DeleteIfThere(destination);
            File.Move(work, destination);
            progress?.Report(1);
            return new PackageResult(included, skipped);
        }
        finally
        {
            DeleteIfThere(work);
            DeleteIfThere(snapshot);
        }
    }

    // ── Reading a package ────────────────────────────────────────────────

    /// <summary>True when <paramref name="file"/> is a package (a zip), not a bare database.</summary>
    public static bool IsPackage(string file)
    {
        try
        {
            using var stream = File.OpenRead(file);
            Span<byte> head = stackalloc byte[4];
            return stream.Read(head) == 4 && head[0] == (byte)'P' && head[1] == (byte)'K' && head[2] == 3 && head[3] == 4;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Writes the package's database to <paramref name="destination"/>; false when it has none.</summary>
    public static bool ExtractDatabase(string package, string destination)
    {
        try
        {
            using var zip = ZipFile.OpenRead(package);
            var entry = zip.GetEntry(DatabaseEntry);
            if (entry is null)
                return false;

            entry.ExtractToFile(destination, overwrite: true);
            return true;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    /// <summary>How many files (not counting posters) the package carries.</summary>
    public static int FileCount(string package)
    {
        using var zip = ZipFile.OpenRead(package);
        return ReadIndex(zip).Archivos.Count(item => !item.Miniatura);
    }

    /// <summary>
    /// Leaves the package ready to become the library on the next start: its
    /// files go into <paramref name="filesFolder"/> (one folder, no tree) and
    /// the library is rewritten to point at them. A file that is already where
    /// the library says, with the same size (restoring on the same computer),
    /// is left where it is. Returns how many files were placed.
    /// </summary>
    public static int StageRestore(string package, string dbPath, string filesFolder,
        IProgress<double>? progress = null, CancellationToken cancellation = default)
    {
        var prepared = DatabaseBackup.PendingPath(dbPath) + ".part";
        var written = new List<string>();

        try
        {
            using var zip = ZipFile.OpenRead(package);
            var dbEntry = zip.GetEntry(DatabaseEntry)
                ?? throw new InvalidDataException(Say.T("La copia no tiene la biblioteca adentro."));

            DeleteIfThere(prepared);
            dbEntry.ExtractToFile(prepared);

            var map = PlaceFiles(zip, ReadIndex(zip), filesFolder, null, written, progress, cancellation);
            RewritePaths(prepared, map);
            PlaceImages(zip, SlideImages.FolderFor(dbPath), written);

            var pending = DatabaseBackup.PendingPath(dbPath);
            DeleteIfThere(pending);
            File.Move(prepared, pending);
            progress?.Report(1);
            return written.Count;
        }
        catch
        {
            // Half a restore is worse than none: what this run put in the
            // folder goes, and the library is left as it was.
            foreach (var file in written)
                DeleteIfThere(file);
            throw;
        }
        finally
        {
            DeleteIfThere(prepared);
        }
    }

    /// <summary>The files the package carries, as its index remembers them (copies before 1.6.1 have no dates).</summary>
    public static IReadOnlyList<PackageFileInfo> Files(string package)
    {
        using var zip = ZipFile.OpenRead(package);
        return ReadIndex(zip).Archivos
            .Select(item => new PackageFileInfo(item.Original, item.Bytes, item.Miniatura, item.Creado, item.Modificado))
            .ToList();
    }

    /// <summary>
    /// Takes <paramref name="originals"/> (paths as the copy remembers them)
    /// out of the package into <paramref name="folder"/>, to look at them
    /// before restoring. Returns where each one went.
    /// </summary>
    public static IReadOnlyDictionary<string, string> ExtractFiles(string package, IEnumerable<string> originals, string folder)
    {
        var wanted = originals.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var placed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var zip = ZipFile.OpenRead(package);
        foreach (var item in ReadIndex(zip).Archivos)
        {
            if (!wanted.Contains(item.Original) || placed.ContainsKey(item.Original) || zip.GetEntry(item.Entrada) is not { } entry)
                continue;

            Directory.CreateDirectory(folder);
            var target = Path.Combine(folder, SafeFileName($"{placed.Count:0000}-{RememberedName(item.Original)}"));
            entry.ExtractToFile(target, overwrite: true);
            placed[item.Original] = target;
        }

        return placed;
    }

    /// <summary>
    /// Puts the files of the package that are in <paramref name="needed"/> (all
    /// of them when null) into <paramref name="filesFolder"/>, and says where
    /// each one is now. A file that is already where the copy says, with the
    /// same size, stays there. What is written is added to <paramref name="written"/>
    /// so a caller that fails later can take it away.
    /// </summary>
    public static Dictionary<string, string> PlaceFiles(string package, string filesFolder, IReadOnlySet<string>? needed,
        List<string> written, IProgress<double>? progress = null, CancellationToken cancellation = default)
    {
        using var zip = ZipFile.OpenRead(package);
        return PlaceFiles(zip, ReadIndex(zip), filesFolder, needed, written, progress, cancellation);
    }

    private static Dictionary<string, string> PlaceFiles(ZipArchive zip, PackageIndex index, string filesFolder,
        IReadOnlySet<string>? needed, List<string> written, IProgress<double>? progress, CancellationToken cancellation)
    {
        var items = index.Archivos.Where(item => needed is null || needed.Contains(item.Original)).ToList();
        var total = Math.Max(1, items.Sum(item => item.Bytes));
        long done = 0;
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? part = null;

        try
        {
            foreach (var item in items)
            {
                cancellation.ThrowIfCancellationRequested();
                var entry = zip.GetEntry(item.Entrada);
                if (entry is null)
                    continue;

                if (IsHere(item.Original) && new FileInfo(item.Original).Length == entry.Length)
                {
                    done += entry.Length;
                    progress?.Report((double)done / total);
                    continue;
                }

                // Only made when something has to go in it.
                Directory.CreateDirectory(filesFolder);
                var target = PlaceFor(filesFolder, RememberedName(item.Original), entry.Length, out var alreadyThere);
                if (!alreadyThere)
                {
                    part = target + ".part";
                    using (var source = entry.Open())
                    using (var output = new FileStream(part, FileMode.Create, FileAccess.Write))
                        done = Copy(source, output, done, total, progress, cancellation);

                    File.Move(part, target);
                    written.Add(target);
                    part = null;
                }
                else
                {
                    done += entry.Length;
                    progress?.Report((double)done / total);
                }

                map[item.Original] = target;
            }

            progress?.Report(1);
            return map;
        }
        finally
        {
            if (part is not null)
                DeleteIfThere(part);
        }
    }

    /// <summary>
    /// Takes the pictures of the slides out of a package into
    /// <paramref name="folder"/>. Their names are of their contents, so one
    /// that is already there is the same picture and is left alone.
    /// </summary>
    internal static void PlaceImages(string package, string folder, List<string> written)
    {
        using var zip = ZipFile.OpenRead(package);
        PlaceImages(zip, folder, written);
    }

    private static void PlaceImages(ZipArchive zip, string folder, List<string> written)
    {
        foreach (var entry in zip.Entries)
        {
            if (!entry.FullName.StartsWith(ImagesFolder, StringComparison.Ordinal))
                continue;

            // Only the names the program gives: an entry cannot write outside the folder.
            var name = entry.FullName[ImagesFolder.Length..];
            if (!SlideImages.IsName(name))
                continue;

            var target = Path.Combine(folder, name);
            if (File.Exists(target))
                continue;

            Directory.CreateDirectory(folder);
            entry.ExtractToFile(target);
            written.Add(target);
        }
    }

    // ── Finding files that moved ─────────────────────────────────────────

    /// <summary>
    /// Looks inside <paramref name="folder"/> (and the folders in it) for the
    /// missing files, by name, and points the library at what it finds. Used
    /// with a copy made before files travelled in it, and when someone moved
    /// their pictures to another folder.
    /// </summary>
    public static RelinkResult Relink(string dbPath, string folder, CancellationToken cancellation = default)
    {
        var missing = MissingFiles(dbPath);
        if (missing.Count == 0)
            return new RelinkResult(0, 0);

        // By name as people read it: a Mac may write «Canción» with the accent
        // apart and Windows with it together (tanda 28o).
        var wanted = missing
            .Select(RememberedName)
            .Where(name => !string.IsNullOrEmpty(name))
            .ToHashSet(PortablePath.Names);

        var found = new Dictionary<string, string>(PortablePath.Names);
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        foreach (var file in Directory.EnumerateFiles(folder, "*", options))
        {
            cancellation.ThrowIfCancellationRequested();
            var name = Path.GetFileName(file);
            if (wanted.Contains(name))
                found.TryAdd(name, file);
        }

        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in missing)
        {
            if (found.TryGetValue(RememberedName(path), out var place))
                map[path] = place;
        }

        RewritePaths(dbPath, map);
        return new RelinkResult(map.Count, missing.Count - map.Count);
    }

    // ── Shared pieces ────────────────────────────────────────────────────

    /// <summary>Changes every path in <paramref name="map"/> wherever the library has it.</summary>
    internal static void RewritePaths(string dbPath, IReadOnlyDictionary<string, string> map)
    {
        var changes = map.Where(pair => !string.Equals(pair.Key, pair.Value, StringComparison.Ordinal)).ToList();
        if (changes.Count == 0)
            return;

        using var connection = Open(dbPath, readOnly: false);
        using var transaction = connection.BeginTransaction();

        foreach (var (table, column) in PathColumns)
        {
            if (!ColumnExists(connection, table, column))
                continue;

            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            // Table and column names come from the list above, never from the user.
            command.CommandText = $"UPDATE {table} SET {column} = $new WHERE {column} = $old COLLATE NOCASE";
            var oldValue = command.Parameters.Add("$old", SqliteType.Text);
            var newValue = command.Parameters.Add("$new", SqliteType.Text);

            foreach (var (from, to) in changes)
            {
                oldValue.Value = from;
                newValue.Value = to;
                command.ExecuteNonQuery();
            }
        }

        transaction.Commit();
    }

    /// <summary>
    /// Where a restored file goes: its own name in the folder, or «name (2)»
    /// and on when another file already took it. The same file restored twice
    /// (same name, same size) is used again instead of copied once more.
    /// </summary>
    private static string PlaceFor(string folder, string name, long size, out bool alreadyThere)
    {
        name = SafeFileName(name);

        var stem = Path.GetFileNameWithoutExtension(name);
        var extension = Path.GetExtension(name);

        for (var n = 1; ; n++)
        {
            var candidate = Path.Combine(folder, n == 1 ? name : $"{stem} ({n}){extension}");
            if (!File.Exists(candidate))
            {
                alreadyThere = false;
                return candidate;
            }

            if (new FileInfo(candidate).Length == size)
            {
                alreadyThere = true;
                return candidate;
            }
        }
    }

    /// <summary>The paths of the media themselves, without posters.</summary>
    private static IEnumerable<string> MainPaths(SqliteConnection connection)
    {
        foreach (var row in Rows(connection, "SELECT Path FROM MediaItems WHERE Type IN (0, 1)", 1))
            if (IsLocalFile(row[0])) yield return row[0]!;

        if (TableExists(connection, "Logos"))
            foreach (var row in Rows(connection, "SELECT Path FROM Logos", 1))
                if (IsLocalFile(row[0])) yield return row[0]!;

        if (TableExists(connection, "AudioTracks"))
            foreach (var row in Rows(connection, "SELECT Path FROM AudioTracks", 1))
                if (IsLocalFile(row[0])) yield return row[0]!;

        foreach (var row in Rows(connection, "SELECT BackgroundImagePath FROM Themes", 1))
            if (IsLocalFile(row[0])) yield return row[0]!;
    }

    /// <summary>
    /// A full path on a disk (not empty, not a web address). A Windows path
    /// («C:\…» or «\\server\…») counts on every system, and so does a Mac one
    /// («/Users/…», tanda 28o): restored on the other system, it is a file
    /// that is missing there, not something else.
    /// </summary>
    private static bool IsLocalFile(string? path) => PortablePath.IsFullPath(path);

    /// <summary>
    /// The file a copy remembers, when it can be on this computer: a path of
    /// the other system («C:\…» on a Mac, «/Users/…» on Windows, where it would
    /// be read as «C:\Users\…») is never looked for here.
    /// </summary>
    private static bool IsHere(string path) => Path.IsPathFullyQualified(path) && File.Exists(path);

    private static long Copy(Stream source, Stream target, long done, long total,
        IProgress<double>? progress, CancellationToken cancellation)
    {
        var buffer = new byte[1024 * 1024];
        int read;
        while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancellation.ThrowIfCancellationRequested();
            target.Write(buffer, 0, read);
            done += read;
            progress?.Report(Math.Min(1, (double)done / total));
        }

        return done;
    }

    private static PackageIndex ReadIndex(ZipArchive zip)
    {
        var entry = zip.GetEntry(IndexEntry);
        if (entry is null)
            return new PackageIndex(Format, []);

        using var stream = entry.Open();
        return JsonSerializer.Deserialize<PackageIndex>(stream, JsonOptions) ?? new PackageIndex(Format, []);
    }

    private static SqliteConnection Open(string dbPath, bool readOnly)
    {
        var connection = new SqliteConnection($"Data Source={dbPath}{(readOnly ? ";Mode=ReadOnly" : "")};Pooling=False");
        connection.Open();
        return connection;
    }

    private static IEnumerable<string?[]> Rows(SqliteConnection connection, string sql, int columns)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var row = new string?[columns];
            for (var i = 0; i < columns; i++)
                row[i] = reader.IsDBNull(i) ? null : reader.GetString(i);
            yield return row;
        }
    }

    private static bool TableExists(SqliteConnection connection, string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = $name";
        command.Parameters.AddWithValue("$name", table);
        return command.ExecuteScalar() is not null;
    }

    private static bool ColumnExists(SqliteConnection connection, string table, string column)
    {
        if (!TableExists(connection, table))
            return false;

        using var command = connection.CreateCommand();
        // The table name comes from this file, never from the user.
        command.CommandText = $"SELECT 1 FROM pragma_table_info('{table}') WHERE name = $column";
        command.Parameters.AddWithValue("$column", column);
        return command.ExecuteScalar() is not null;
    }

    private static void DeleteIfThere(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Left behind; the next copy overwrites it.
        }
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>The package's index: which file of the zip was which path.</summary>
    private sealed record PackageIndex(int Formato, List<IndexItem> Archivos);

    /// <summary>One file: where it was, its name inside the zip, its size and whether it is a poster.</summary>
    private sealed record IndexItem(string Original, string Entrada, long Bytes, bool Miniatura = false,
        DateTime? Creado = null, DateTime? Modificado = null);
}
