using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Tests.Updates;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Tests.Songs;

public class OwnSermonDesignsTests
{
    private static SermonDesign Retouched()
    {
        var design = SermonDesigns.All[1];
        return design.With(SermonPartKind.Title, design.Part(SermonPartKind.Title) with { Size = 99 });
    }

    [Fact]
    public void A_design_saved_as_new_keeps_its_name_and_comes_back_whole()
    {
        var settings = new MemorySettings();
        var store = new OwnSermonDesigns(settings);

        var saved = store.Add(Retouched(), "  Domingo  ");

        Assert.Equal("Domingo", saved.Name);
        var back = Assert.Single(new OwnSermonDesigns(settings).All);
        Assert.Equal(saved, back);
        Assert.Equal(99, back.Part(SermonPartKind.Title).Size);
        Assert.True(settings.Values.ContainsKey(OwnSermonDesigns.SettingKey));
    }

    [Fact]
    public void A_name_taken_gets_a_number_unless_it_is_replaced()
    {
        var store = new OwnSermonDesigns(new MemorySettings());
        store.Add(Retouched(), "Domingo");

        Assert.Equal("Domingo 2", store.Add(SermonDesigns.All[2], "Domingo").Name);
        Assert.Equal(2, store.All.Count);

        store.Add(SermonDesigns.All[3], "Domingo", replace: true);
        Assert.Equal(2, store.All.Count);
        Assert.Equal(SermonDesigns.All[3].Background, store.All[0].Background);
    }

    [Fact]
    public void Renaming_and_deleting()
    {
        var store = new OwnSermonDesigns(new MemorySettings());
        store.Add(Retouched(), "Uno");
        store.Add(SermonDesigns.All[2], "Dos");

        Assert.False(store.Rename("Uno", "Dos"));
        Assert.True(store.Rename("Uno", "Jóvenes"));
        Assert.True(store.Has("jóvenes"));
        Assert.False(store.Has("Uno"));

        Assert.True(store.Delete("Dos"));
        Assert.False(store.Delete("Dos"));
        Assert.Equal("Jóvenes", Assert.Single(store.All).Name);
    }

    [Fact]
    public void A_setting_that_is_not_a_list_reads_as_none()
    {
        Assert.Empty(OwnSermonDesigns.Parse(null));
        Assert.Empty(OwnSermonDesigns.Parse("no es json"));
    }

    [Fact]
    public void The_gallery_offers_them_under_their_own_heading_before_the_program_designs()
    {
        var store = new OwnSermonDesigns(new MemorySettings());
        store.Add(Retouched(), "Domingo");
        var theme = new SlideTheme { Id = 1, Name = "Principal", BackgroundColor = "#202020" };

        var cards = LookChoices.ForSermon(theme, followsMain: true, own: store.All);

        var mine = cards[1];
        Assert.Equal(LookKind.OwnDesign, mine.Kind);
        Assert.Equal("Tus diseños", mine.Group);
        Assert.Equal("Domingo", mine.Name);
        Assert.Equal(12, cards.Count);
    }

    [Fact]
    public void A_sermon_wearing_one_has_its_card_marked_even_after_a_rename()
    {
        var store = new OwnSermonDesigns(new MemorySettings());
        var saved = store.Add(Retouched(), "Domingo");
        var theme = saved.ApplyTo(new SlideTheme { Id = 1, Name = "Propio" });
        store.Rename("Domingo", "Culto");

        var cards = LookChoices.ForSermon(theme, followsMain: false, own: store.All);

        var on = Assert.Single(cards, c => c.IsSaved);
        Assert.Equal(LookKind.OwnDesign, on.Kind);
        Assert.Equal("Culto", on.Name);
        Assert.True(on.IsOn);
        Assert.DoesNotContain(cards, c => c.Kind == LookKind.AsItIs);
    }

    [Fact]
    public void A_sermon_keeps_its_design_when_the_design_is_deleted()
    {
        var store = new OwnSermonDesigns(new MemorySettings());
        var saved = store.Add(Retouched(), "Domingo");
        var theme = saved.ApplyTo(new SlideTheme { Id = 1, Name = "Propio" });
        store.Delete("Domingo");

        var cards = LookChoices.ForSermon(theme, followsMain: false, own: store.All);

        Assert.Equal(LookKind.AsItIs, cards[0].Kind);
        Assert.Equal("Domingo", cards[0].Name);
        Assert.True(cards[0].IsSaved);
    }

    [Fact]
    public void An_own_design_restyles_the_slides_like_a_program_design()
    {
        var design = new OwnSermonDesigns(new MemorySettings()).Add(Retouched(), "Domingo");
        var card = new LookChoice(LookKind.OwnDesign, design.Name, string.Empty, design.ApplyTo(new SlideTheme()), design);

        var dressed = card.Dress(null, null, "Título");

        Assert.Equal(SermonSlides.Restyle(null, "Título", design), dressed);
    }
}
