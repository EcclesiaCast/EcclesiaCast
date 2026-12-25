using EcclesiaCast.Data.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EcclesiaCast.Core.Tests.Persistence;

/// <summary>
/// The library of 1.6.2 (34 migrations) with something written in every column
/// of every table, opened by the program of today: nothing of it may change,
/// but the colour of the media, which 1.7.0 starts from zero on purpose.
/// </summary>
public sealed class Library162UpgradeTests : IDisposable
{
    private const string Last162 = "20261211153640_AddMediaSortOrder";

    private static readonly string[] StartsFromZero = ["MediaItems.Brightness", "MediaItems.Tint", "MediaItems.TintStrength"];

    private readonly string _folder = Directory.CreateTempSubdirectory("ec-162-").FullName;

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Nothing_written_by_1_6_2_is_lost(bool fromACopy)
    {
        var path = Path.Combine(_folder, "biblioteca.db");
        using (var old = new AppDbContext(path))
            old.GetService<IMigrator>().Migrate(Last162);
        FillEveryTable(path);
        var before = Dump(path);
        Assert.True(before.Count > 100, $"Sólo {before.Count} valores.");

        if (fromACopy)
        {
            var copy = Path.Combine(_folder, "copia.ecbackup");
            DatabaseBackup.Create(path, copy);
            path = copy;
        }

        using (var db = new AppDbContext(path))
        {
            db.Database.Migrate();
            Assert.Empty(db.Database.GetPendingMigrations());
            Assert.False(db.Database.HasPendingModelChanges());
        }

        var after = Dump(path);
        var changed = before.Where(b => !after.TryGetValue(b.Key, out var now) || now != b.Value)
            .Select(b => b.Key).Order(StringComparer.Ordinal);
        Assert.Equal(StartsFromZero, changed);
    }

    /// <summary>
    /// Going back to 1.6.2 or 1.7.0: they open a library already brought up to
    /// date (EF does not mind a migration it does not know) as long as their
    /// columns are still there and the new ones can be left out when they save.
    /// A migration that breaks this has to be told in docs/instalador-1.8.0.md.
    /// </summary>
    [Fact]
    public void An_older_version_can_still_read_and_write_it()
    {
        var path = Path.Combine(_folder, "vuelta.db");
        Dictionary<string, List<string>> before;
        using (var old = new AppDbContext(path))
        {
            old.GetService<IMigrator>().Migrate(Last162);
            using var db = Open(path);
            before = Tables(db).ToDictionary(t => t, t => Columns(db, t).Select(c => c.Name).ToList());
            old.Database.Migrate();
        }

        using var now = Open(path);
        foreach (var (table, columns) in before)
        {
            using var info = now.CreateCommand();
            info.CommandText = $"SELECT name, \"notnull\", dflt_value FROM pragma_table_info('{table}')";
            using var reader = info.ExecuteReader();
            var today = new Dictionary<string, bool>();
            while (reader.Read())
                today[reader.GetString(0)] = reader.GetInt64(1) == 0 || !reader.IsDBNull(2);

            Assert.Empty(columns.Except(today.Keys));
            Assert.All(today.Where(c => !columns.Contains(c.Key)), c => Assert.True(c.Value, $"{table}.{c.Key} es obligatoria."));
        }
    }

    private static void FillEveryTable(string path)
    {
        using var db = Open(path);
        Run(db, "PRAGMA foreign_keys = OFF");
        foreach (var table in Tables(db))
        {
            var columns = Columns(db, table);
            using var insert = db.CreateCommand();
            insert.CommandText = $"INSERT OR REPLACE INTO \"{table}\" ({string.Join(", ", columns.Select(c => $"\"{c.Name}\""))}) "
                                 + $"VALUES ({string.Join(", ", columns.Select((_, i) => "$p" + i))})";
            for (var i = 0; i < columns.Count; i++)
                insert.Parameters.AddWithValue("$p" + i, columns[i].Type switch
                {
                    "INTEGER" => 1000L + i,
                    "REAL" => i + 0.5,
                    "BLOB" => new byte[] { 1, 2, (byte)i },
                    _ => $"{table} · {columns[i].Name} · ñandú",
                });
            insert.ExecuteNonQuery();
        }
    }

    /// <summary>Every value written, by «table.column» (the last row of each table).</summary>
    private static Dictionary<string, string> Dump(string path)
    {
        using var db = Open(path);
        var values = new Dictionary<string, string>();
        foreach (var table in Tables(db))
        {
            using var select = db.CreateCommand();
            select.CommandText = $"SELECT * FROM \"{table}\" ORDER BY rowid DESC LIMIT 1";
            using var row = select.ExecuteReader();
            if (!row.Read())
                continue;
            for (var i = 0; i < row.FieldCount; i++)
                values[$"{table}.{row.GetName(i)}"] = row.GetValue(i) is byte[] bytes ? Convert.ToHexString(bytes) : $"{row.GetValue(i)}";
        }
        return values;
    }

    private static List<string> Tables(SqliteConnection db) =>
        Read(db, "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' "
                 + "AND name NOT LIKE '\\_\\_EF%' ESCAPE '\\' AND sql NOT LIKE 'CREATE VIRTUAL%' ORDER BY name", r => r.GetString(0));

    private static List<(string Name, string Type)> Columns(SqliteConnection db, string table) =>
        Read(db, $"SELECT name, type FROM pragma_table_info('{table}')", r => (r.GetString(0), r.GetString(1)));

    private static List<T> Read<T>(SqliteConnection db, string sql, Func<SqliteDataReader, T> take)
    {
        using var command = db.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var all = new List<T>();
        while (reader.Read())
            all.Add(take(reader));
        return all;
    }

    private static SqliteConnection Open(string path)
    {
        var db = new SqliteConnection($"Data Source={path};Pooling=False");
        db.Open();
        return db;
    }

    private static void Run(SqliteConnection db, string sql)
    {
        using var command = db.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
