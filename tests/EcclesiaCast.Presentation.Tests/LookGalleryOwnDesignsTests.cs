using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// Renaming and deleting a design of the church's own from the gallery
/// (tanda M, on the Mac since 28n). The store is the program's one
/// (<see cref="OwnSermonDesignSettings"/>): it is put back as it was after.
/// </summary>
[Collection("ViewModels")]
public sealed class LookGalleryOwnDesignsTests : IDisposable
{
    private sealed class MemorySettings : ISettingsStore
    {
        private readonly Dictionary<string, string> _values = [];

        public string? Get(string key) => _values.GetValueOrDefault(key);

        public void Set(string key, string value) => _values[key] = value;
    }

    private readonly OwnSermonDesigns? _before = OwnSermonDesignSettings.Current;

    public LookGalleryOwnDesignsTests() => OwnSermonDesignSettings.Load(new MemorySettings());

    public void Dispose() =>
        typeof(OwnSermonDesignSettings).GetProperty(nameof(OwnSermonDesignSettings.Current))!.SetValue(null, _before);

    private static LookGalleryModel Gallery()
    {
        var theme = SermonDesigns.All[0].ApplyTo(new SlideTheme { TextColor = "#FFFFFF" });
        return new LookGalleryModel(new LookGalleryRequest
        {
            Title = "Diseño del sermón «Uno»",
            IsSermon = true,
            Choices = LookChoices.ForSermon(theme, false, null, OwnSermonDesignSettings.All),
            Slides = [new GallerySlide("Título", new SlideContent("Uno", Theme: theme), null)],
            Canvas = SlideCanvas.Design,
        });
    }

    [Fact]
    public void A_design_of_its_own_is_renamed_in_its_place_and_a_taken_name_says_so()
    {
        var store = OwnSermonDesignSettings.Current!;
        store.Add(SermonDesigns.All[1], "Jóvenes");
        store.Add(SermonDesigns.All[2], "Navidad");
        var model = Gallery();
        var own = model.Cards.First(c => c.Name == "Jóvenes");
        var at = model.Cards.IndexOf(own);
        Assert.True(LookGalleryModel.ShowsOwnButtons(own, hovering: false));
        Assert.False(LookGalleryModel.ShowsOwnButtons(own, hovering: true));

        Assert.Null(model.Rename(own, "Navidad", out var taken));
        Assert.True(taken);

        var renamed = model.Rename(own, " Retiro ", out taken);
        Assert.False(taken);
        Assert.Equal("Retiro", renamed!.Name);
        Assert.Equal("Retiro", renamed.Design!.Name);
        Assert.Same(renamed, model.Cards[at]);
        Assert.Contains(store.All, d => d.Name == "Retiro");
        Assert.False(model.ChangedHere(renamed));
    }

    [Fact]
    public void A_design_of_its_own_is_deleted_from_the_store_and_the_gallery()
    {
        OwnSermonDesignSettings.Current!.Add(SermonDesigns.All[1], "Jóvenes");
        var model = Gallery();
        var own = model.Cards.First(c => c.Name == "Jóvenes");

        Assert.True(model.Delete(own));

        Assert.DoesNotContain(model.Cards, c => c.Name == "Jóvenes");
        Assert.Empty(OwnSermonDesignSettings.All);
        model.SetWithoutBackground(true);
        Assert.DoesNotContain(model.Cards, c => c.Name == "Jóvenes");
    }
}
