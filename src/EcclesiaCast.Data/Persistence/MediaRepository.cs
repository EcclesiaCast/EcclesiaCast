using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Media;
using Microsoft.EntityFrameworkCore;

namespace EcclesiaCast.Data.Persistence;

public sealed class MediaRepository(string dbPath) : IMediaRepository
{
    public IReadOnlyList<MediaItem> GetAll()
    {
        using var db = new AppDbContext(dbPath);
        return db.MediaItems.AsNoTracking().OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToList();
    }

    public MediaItem Add(MediaItem item)
    {
        using var db = new AppDbContext(dbPath);

        // A new card goes to the end of its tab, after any order the cards
        // were dragged into (tanda S de la 1.6.1).
        if (item.SortOrder == 0)
            item.SortOrder = Math.Max(0, db.MediaItems.Max(m => (int?)m.SortOrder) ?? 0) + 1;

        db.MediaItems.Add(item);
        db.SaveChanges();
        return item;
    }

    public void Update(MediaItem item)
    {
        using var db = new AppDbContext(dbPath);
        db.MediaItems.Update(item);
        db.SaveChanges();
    }

    public void Delete(int id)
    {
        using var db = new AppDbContext(dbPath);
        var item = db.MediaItems.Find(id);
        if (item is null)
            return;
        db.MediaItems.Remove(item);
        db.SaveChanges();
    }
}
