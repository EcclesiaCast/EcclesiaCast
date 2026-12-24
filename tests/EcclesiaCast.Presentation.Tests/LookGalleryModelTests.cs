using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>The gallery of looks of the Mac (tanda 28n): WPF's LookGalleryWindow logic, shared.</summary>
public sealed class LookGalleryModelTests
{
    private static readonly SlideTheme Theme = SermonDesigns.All[0].ApplyTo(new SlideTheme { TextColor = "#FFFFFF" });

    private static GallerySlide Slide(string label, bool example = false) =>
        new(label, new SlideContent(label, Theme: Theme), null, IsExample: example);

    private static LookGalleryRequest Sermon(bool inEditor = false, int focus = 0, params GallerySlide[] slides) => new()
    {
        Title = "Diseño del sermón «Uno»",
        IsSermon = true,
        Choices = LookChoices.ForSermon(Theme, false, null, [SermonDesigns.All[1] with { Name = "Mío" }]),
        Slides = slides.Length == 0 ? [Slide("Título"), Slide("Puntos"), Slide("Versículo", example: true)] : slides,
        Canvas = SlideCanvas.Design,
        Focus = focus,
        InEditor = inEditor,
    };

    [Fact]
    public void A_sermon_and_a_song_are_named_as_in_WPF()
    {
        var sermon = new LookGalleryModel(Sermon());
        Assert.Equal("DISEÑOS", sermon.CardsTitle);
        Assert.Equal("Retocar el diseño…", sermon.RetouchText);
        Assert.StartsWith("Otras diapositivas del sermón", sermon.SamplesHint);
        Assert.Equal("Pasá el mouse para verlo grande; un clic lo elige y doble clic lo usa.", sermon.CardsHint);

        var song = new LookGalleryModel(new LookGalleryRequest
        {
            Title = "Tema", Choices = [], Slides = [Slide("Coro")], Canvas = SlideCanvas.Design,
        });
        Assert.Equal("TEMAS Y PLANTILLAS", song.CardsTitle);
        Assert.Equal("Retocar letra, colores y fondo…", song.RetouchText);
        Assert.StartsWith("Otras partes de la canción", song.SamplesHint);
        Assert.False(song.ShowsSamples);
    }

    [Fact]
    public void The_cards_go_under_their_headings_in_order()
    {
        var model = new LookGalleryModel(Sermon());

        var groups = model.Groups();

        Assert.Equal(model.Cards.Select(c => c.Group).Distinct(), groups.Select(g => g.Group));
        Assert.Equal(Enumerable.Range(0, model.Cards.Count), groups.SelectMany(g => g.Cards).Order());
        Assert.Contains(groups, g => g.Group == "Tus diseños");
    }

    [Fact]
    public void A_sample_of_example_says_so_and_the_focus_stays_among_the_slides()
    {
        Assert.Equal("Versículo (ejemplo)", LookGalleryModel.SampleLabel(Slide("Versículo", example: true)));
        Assert.Equal("Título", LookGalleryModel.SampleLabel(Slide("Título")));
        Assert.Equal(2, new LookGalleryModel(Sermon(focus: 9)).Focus);
    }

    [Fact]
    public void The_cards_draw_the_slide_in_focus_with_their_look()
    {
        var model = new LookGalleryModel(Sermon());
        var card = model.Cards.First(c => c.Design is not null && !c.IsOn);

        model.Focus = 1;

        Assert.Equal("Puntos", model.Preview(card)!.MainText);
        Assert.Same(card.Theme, model.Preview(card)!.Theme);
    }

    [Fact]
    public void The_card_on_now_cannot_be_used_again()
    {
        var model = new LookGalleryModel(Sermon());
        var on = model.Cards.First(c => c.IsOn);
        var other = model.Cards.First(c => !c.IsOn && c.Kind == LookKind.Design);

        Assert.Same(on, model.FirstChosen);
        Assert.Equal(new LookGalleryApply("Ya está puesto", false,
            "Es el que tiene ahora. Elegí otro a la derecha, o «Retocar» para cambiar la letra, los colores o el fondo."),
            model.Apply(on));
        Assert.Equal($"Usar «{other.Name}»", model.Apply(other).Text);
        Assert.Equal("Se guarda enseguida: cambian los colores y la letra, lo escrito no se toca.", model.Apply(other).Note);
        Assert.Equal("Se ve enseguida en el editor y queda al tocar «Guardar».",
            new LookGalleryModel(Sermon(inEditor: true)).Apply(other).Note);
    }

    [Fact]
    public void Without_background_every_card_changes_and_even_the_one_on_can_be_used()
    {
        var model = new LookGalleryModel(Sermon());

        model.SetWithoutBackground(true);

        var on = model.Cards.First(c => c.IsOn);
        Assert.True(model.ChangedHere(on));
        Assert.True(model.CanUse(on));
        Assert.All(model.Cards, c => Assert.True(c.Theme.TransparentBackground));

        model.SetWithoutBackground(false);
        Assert.False(model.CanUse(model.Cards.First(c => c.IsOn)));
    }

    [Fact]
    public void The_saved_card_says_how_it_was_only_when_another_is_on()
    {
        var saved = new LookChoice(LookKind.Design, "A", "", Theme) { IsSaved = true };

        Assert.Equal("Como estaba", LookGalleryModel.NoteOf(saved));
        Assert.Equal(string.Empty, LookGalleryModel.NoteOf(saved with { IsOn = true }));
    }

    [Fact]
    public void Without_a_store_the_own_designs_are_neither_renamed_nor_deleted()
    {
        if (OwnSermonDesignSettings.Current is not null)
            return; // the store test is running: this case is the other's
        var model = new LookGalleryModel(Sermon());
        var own = model.Cards.First(c => c.Kind == LookKind.OwnDesign);

        Assert.False(LookGalleryModel.ShowsOwnButtons(own, hovering: false));
        Assert.Null(model.Rename(own, "Otro", out var taken));
        Assert.False(taken);
        Assert.False(model.Delete(own));
        Assert.Equal("¿Borrar el diseño «Mío» de la galería?", LookGalleryModel.DeleteQuestion(own).Split('\n')[0].TrimEnd('\r'));
    }
}
