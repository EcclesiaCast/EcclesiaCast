using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

public sealed class SlideMenusTests
{
    private static ViewModelWorld WorldWithJohn()
    {
        var world = new ViewModelWorld();
        world.Bibles.Import("Prueba", "PRB", "es", new ParsedBible(
        [
            new ParsedBook(43, "Juan",
            [
                new ParsedVerse(3, 16, "Porque de tal manera amó Dios al mundo."),
                new ParsedVerse(3, 17, "Porque no envió Dios a su Hijo para condenar."),
                new ParsedVerse(3, 18, "El que en él cree, no es condenado."),
                new ParsedVerse(4, 1, "Cuando el Señor entendió."),
            ]),
        ]));
        return world;
    }

    [Fact]
    public void A_slide_of_a_song_has_its_whole_menu_in_order()
    {
        using var world = new ViewModelWorld();
        world.Songs.Save(new Song
        {
            Title = "Sublime gracia",
            Sections = { new SongSection { Label = "Verso 1", Text = "Sublime gracia" } },
        });
        var vm = world.Build();
        vm.SelectedSong = vm.Songs.Single();
        var slide = vm.Slides[0];

        var rows = SlideMenus.Card(vm, slide);

        Assert.Equal(
            ["Editar canción (diseño)", "Edición rápida (solo texto)", "Editar como texto plano (canción)",
             "Tema de esta canción…", "", "Copiar", "Pegar", "Duplicar", "Nueva diapositiva después de esta…",
             "", "Eliminar"],
            rows.Select(r => r.Header));
        Assert.Equal([4, 9], rows.Select((r, i) => (r.Kind, i)).Where(r => r.Kind == MenuRowKind.Separator).Select(r => r.i));
        var items = rows.Where(r => r.Kind == MenuRowKind.Item).ToList();
        Assert.Equal(
            [vm.EditSongDesignCommand, vm.QuickEditSlideCommand, vm.EditSongAsTextCommand, vm.EditSongThemeCommand,
             vm.CopySlideCommand, vm.PasteSlideCommand, vm.DuplicateSlideCommand, vm.NewSlideCommand,
             vm.DeleteSlideCommand],
            items.Select(r => r.Command));
        Assert.Null(items[3].CommandParameter);
        Assert.All(items.Where((_, i) => i != 3), r => Assert.Same(slide, r.CommandParameter));
    }

    [Fact]
    public void A_verse_offers_itself_and_from_the_one_on_screen_up_to_it()
    {
        using var world = WorldWithJohn();
        var vm = world.Build();
        vm.SelectedBibleBook = vm.BibleBooksAvailable.Single(b => b.Number == 43);
        vm.SelectChapterCommand.Execute(vm.BibleChapters.Single(c => c.Number == 3));
        var verses = vm.Slides.Where(s => s.Verses is not null).ToList();

        var alone = Assert.Single(SlideMenus.Card(vm, verses[2]));
        Assert.Equal("Agregar 3:18 a la playlist", alone.Header);
        Assert.Same(vm.AddVerseSlideToPlaylistCommand, alone.Command);
        Assert.Same(verses[2], alone.CommandParameter);

        vm.ProjectSlideCommand.Execute(verses[0]);
        var rows = SlideMenus.Card(vm, verses[2]);

        Assert.Equal(["Agregar 3:18 a la playlist", "Agregar 3:16-18 a la playlist"], rows.Select(r => r.Header));
        Assert.Same(vm.AddRangeToSlideToPlaylistCommand, rows[1].Command);
        Assert.Same(verses[2], rows[1].CommandParameter);
        // The verse on screen offers only itself.
        Assert.Single(SlideMenus.Card(vm, verses[0]));
    }

    [Fact]
    public void The_cards_that_jump_to_another_chapter_have_no_menu()
    {
        using var world = WorldWithJohn();
        var vm = world.Build();
        vm.SelectedBibleBook = vm.BibleBooksAvailable.Single(b => b.Number == 43);
        vm.SelectChapterCommand.Execute(vm.BibleChapters.Single(c => c.Number == 3));

        var jump = vm.Slides.First(s => s.JumpTarget is not null);

        Assert.Empty(SlideMenus.Card(vm, jump));
    }

    [Fact]
    public void A_page_of_a_presentation_only_has_its_properties()
    {
        using var world = new ViewModelWorld();
        var vm = world.Build();
        var page = new MediaItem { Id = 7, Name = "Hoja", Type = MediaType.Image };
        var card = new SlideItemViewModel(new NoImages(), 0, "1", new SlideContent("Página 1")) { Page = page };

        var row = Assert.Single(SlideMenus.Card(vm, card));

        Assert.Equal("Propiedades…", row.Header);
        Assert.Same(vm.InspectMediaCommand, row.Command);
        Assert.Same(page, row.CommandParameter);
    }
}
