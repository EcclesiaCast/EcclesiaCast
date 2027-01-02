using EcclesiaCast.Core.Media;
using EcclesiaCast.Data.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EcclesiaCast.Core.Tests.Persistence;

public class ResetMediaColourMigrationTests
{
    [Fact]
    public void Brightness_and_tint_left_from_before_start_from_zero()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ecclesiacast-test-{Guid.NewGuid():N}.db");
        try
        {
            using (var old = new AppDbContext(path))
            {
                old.GetService<IMigrator>().Migrate("20261211153640_AddMediaSortOrder");
                old.Add(new MediaItem { Name = "viejo", Path = "a.jpg", Brightness = -40, Tint = "#FF0000", TintStrength = 60 });
                old.SaveChanges();
            }

            using (var upgraded = new AppDbContext(path))
                upgraded.Database.Migrate();

            var media = Assert.Single(new MediaRepository(path).GetAll());
            Assert.Equal((0d, null, 0d), (media.Brightness, media.Tint, media.TintStrength));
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

    [Fact]
    public void What_is_set_afterwards_is_kept()
    {
        using var temp = new TempDatabase();
        var repository = new MediaRepository(temp.Path);
        repository.Add(new MediaItem { Name = "nuevo", Path = "a.jpg", Brightness = -40, Tint = "#FF0000", TintStrength = 60 });

        using (var again = new AppDbContext(temp.Path))
            again.Database.Migrate();

        var media = Assert.Single(repository.GetAll());
        Assert.Equal((-40d, "#FF0000", 60d), (media.Brightness, media.Tint, media.TintStrength));
    }
}
