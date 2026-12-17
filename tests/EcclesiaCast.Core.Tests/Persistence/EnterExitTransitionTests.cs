using EcclesiaCast.Core.Themes;
using EcclesiaCast.Data.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EcclesiaCast.Core.Tests.Persistence;

public class EnterExitTransitionTests
{
    [Fact]
    public void The_three_transitions_are_saved_with_the_theme()
    {
        using var temp = new TempDatabase();
        var themes = new ThemeRepository(temp.Path);
        var saved = themes.Save(new SlideTheme
        {
            Name = "Biblia",
            Kind = ThemeKind.Bible,
            EnterTransition = SlideTransition.SlideUp,
            EnterTransitionMs = 800,
            Transition = SlideTransition.None,
            ExitTransition = SlideTransition.Zoom,
            ExitTransitionMs = 600,
        });

        var read = themes.Get(saved.Id)!;

        Assert.Equal((SlideTransition.SlideUp, 800d), (read.EnterTransition, read.EnterTransitionMs));
        Assert.Equal(SlideTransition.None, read.Transition);
        Assert.Equal((SlideTransition.Zoom, 600d), (read.ExitTransition, read.ExitTransitionMs));
    }

    [Fact]
    public void A_theme_saved_before_keeps_its_one_transition_in_the_three_moments()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ecclesiacast-test-{Guid.NewGuid():N}.db");
        try
        {
            using (var old = new AppDbContext(path))
            {
                old.GetService<IMigrator>().Migrate("20261126031240_AddVerseSplit");
                InsertTheme(old, "Biblia", SlideTransition.SlideUp, 500);
            }

            using (var upgraded = new AppDbContext(path))
                upgraded.Database.Migrate();

            var theme = Assert.Single(new ThemeRepository(path).GetAll());
            Assert.Equal((SlideTransition.SlideUp, 500d), (theme.EnterTransition, theme.EnterTransitionMs));
            Assert.Equal((SlideTransition.SlideUp, 500d), (theme.Transition, theme.TransitionMs));
            Assert.Equal((SlideTransition.SlideUp, 500d), (theme.ExitTransition, theme.ExitTransitionMs));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (var file in new[] { path, path + "-wal", path + "-shm" })
            {
                try { File.Delete(file); } catch (IOException) { }
            }
        }
    }

    /// <summary>
    /// A theme as an older version wrote it. The model already has the new
    /// columns, so it goes in by hand: every column that demands a value gets
    /// an empty one, apart from the ones the test looks at.
    /// </summary>
    private static void InsertTheme(AppDbContext db, string name, SlideTransition transition, double milliseconds)
    {
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        connection.Open();

        var values = new Dictionary<string, object>();
        using (var info = connection.CreateCommand())
        {
            info.CommandText = "PRAGMA table_info(Themes)";
            using var reader = info.ExecuteReader();
            while (reader.Read())
            {
                var column = reader.GetString(1);
                var required = reader.GetInt32(3) == 1;
                if (required && column != "Id")
                    values[column] = reader.GetString(2) == "TEXT" ? string.Empty : 0;
            }
        }

        values["Name"] = name;
        values["Kind"] = (int)ThemeKind.Bible;
        values["Transition"] = (int)transition;
        values["TransitionMs"] = milliseconds;

        using var insert = connection.CreateCommand();
        var columns = values.Keys.ToList();
        insert.CommandText =
            $"INSERT INTO Themes ({string.Join(", ", columns.Select(c => $"\"{c}\""))}) " +
            $"VALUES ({string.Join(", ", columns.Select((_, i) => $"$p{i}"))})";
        for (var i = 0; i < columns.Count; i++)
            insert.Parameters.AddWithValue($"$p{i}", values[columns[i]]);
        insert.ExecuteNonQuery();
    }
}
