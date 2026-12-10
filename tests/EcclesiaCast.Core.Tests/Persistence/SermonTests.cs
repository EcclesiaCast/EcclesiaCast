using EcclesiaCast.Core.Songs;
using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.Core.Tests.Persistence;

public class SermonTests
{
    private static Song New(string title, bool sermon) => new()
    {
        Title = title,
        IsSermon = sermon,
        Sections = [new SongSection { Order = 0, Label = "Título", Text = title }],
    };

    [Fact]
    public void A_sermon_stays_a_sermon_after_being_edited()
    {
        using var db = new TempDatabase();
        var repo = new SongRepository(db.Path);
        var sermon = repo.Save(New("La fe", sermon: true));

        sermon.Title = "La fe, parte 2";
        repo.Save(sermon);

        Assert.True(repo.Get(sermon.Id)!.IsSermon);
    }

    [Fact]
    public void A_sermon_does_not_take_a_title_away_from_the_songs()
    {
        using var db = new TempDatabase();
        var repo = new SongRepository(db.Path);
        repo.Save(New("Gracia", sermon: true));
        repo.Save(New("Santo", sermon: false));

        Assert.Equal(["Santo"], repo.GetTitles().Select(t => t.Title));
        Assert.Equal(2, repo.Search().Count);
    }

    [Fact]
    public void A_slide_inserted_in_the_middle_keeps_its_place_after_saving()
    {
        using var db = new TempDatabase();
        var repo = new SongRepository(db.Path);
        var sermon = New("La fe", sermon: true);
        sermon.Sections.Add(new SongSection { Order = 1, Label = "Puntos", Text = "• Uno\n• Dos\n• Tres" });
        sermon.Sections.Add(new SongSection { Order = 2, Label = "Versículo", Text = "Juan 3:16" });
        sermon = repo.Save(sermon);

        // As «Separar un punto como diapositiva de título» does: the new slides have Order 0.
        sermon.Sections.Insert(SermonSlides.WhereToSeparate(sermon.Sections, 1, "Tres"),
            SermonSlides.PointAsTitle("Tres", "#FFFFFF"));
        sermon = repo.Save(sermon);
        sermon.Sections.Insert(SermonSlides.WhereToSeparate(sermon.Sections, 1, "Dos"),
            SermonSlides.PointAsTitle("Dos", "#FFFFFF"));
        repo.Save(sermon);

        Assert.Equal(["La fe", "• Uno\n• Dos\n• Tres", "Dos", "Tres", "Juan 3:16"],
            repo.Get(sermon.Id)!.Sections.Select(s => s.Text));
    }
}
