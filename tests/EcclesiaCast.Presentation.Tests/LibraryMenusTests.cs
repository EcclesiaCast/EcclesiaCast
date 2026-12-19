using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

public sealed class LibraryMenusTests
{
    [Fact]
    public void The_add_menu_has_every_way_of_getting_a_song_in_with_its_tooltip()
    {
        using var world = new ViewModelWorld();
        var vm = world.Build();

        var rows = LibraryMenus.AddSong(vm);

        Assert.Equal(
            ["Crear desde cero", "", "Buscar en internet…", "", "Traer de otro programa…", "Importar desde PowerPoint…",
             "Importar archivo (.txt, .pro)…"],
            rows.Select(r => r.Header));
        Assert.Equal([1, 3], rows.Select((r, i) => (r.Kind, i)).Where(r => r.Kind == MenuRowKind.Separator).Select(r => r.i));
        var items = rows.Where(r => r.Kind == MenuRowKind.Item).ToList();
        Assert.Equal(
            [vm.NewSongCommand, vm.SearchSongsOnlineCommand, vm.ImportFromOtherProgramCommand, vm.ImportFromPowerPointCommand,
             vm.ImportSongsCommand],
            items.Select(r => r.Command));
        Assert.Equal(
            ["Una canción nueva en blanco, para escribir la letra",
             "Por nombre, artista, una frase de la letra o número de himno, en musica.com, un himnario y lrclib.net",
             "ProPresenter o EasyWorship: busca solo dónde están instaladas sus bibliotecas y las trae enteras",
             "Cada presentación es una canción y cada diapositiva, un párrafo. Podés elegir varias a la vez",
             "Elegir archivos sueltos de texto o de ProPresenter"],
            items.Select(r => r.ToolTip));
        Assert.All(items, r => Assert.True(r.IsEnabled && !r.Checkable));
    }

    [Fact]
    public void Without_a_browser_the_search_on_the_internet_does_not_promise_a_line_of_the_lyrics()
    {
        // The Mac: its search window only looks for names, artists and hymn numbers.
        using var world = new ViewModelWorld();
        var vm = world.Build(new AllFeatures(Feature.WebPanel));

        var search = LibraryMenus.AddSong(vm).Single(r => r.Header == "Buscar en internet…");

        Assert.Equal("Por nombre, artista o número de himno, en musica.com, un himnario y lrclib.net", search.ToolTip);
        Assert.DoesNotContain("frase", search.ToolTip, StringComparison.Ordinal);
    }

    [Fact]
    public void With_no_backgrounds_the_background_menu_says_where_to_get_them()
    {
        using var world = new ViewModelWorld();
        var vm = world.Build();

        var rows = LibraryMenus.SongBackground(vm);

        Assert.Equal(
            ["Usar el fondo que está en pantalla", "Quitar el fondo propio", "",
             "No hay fondos en la biblioteca todavía (Fondos → Bajar más fondos…)"],
            rows.Select(r => r.Header));
        Assert.Same(vm.UseCurrentBackgroundForSongCommand, rows[0].Command);
        Assert.Equal("La imagen o el video que se ve ahora pasa a ser el fondo de esta canción", rows[0].ToolTip);
        Assert.Same(vm.RemoveSongBackgroundCommand, rows[1].Command);
        Assert.False(rows[1].IsEnabled);
        Assert.False(rows[3].IsEnabled);
        Assert.Null(rows[3].Rows);
    }

    [Fact]
    public void The_backgrounds_are_listed_by_tab_with_what_goes_on_top_marked()
    {
        using var world = new ViewModelWorld();
        var loop = world.Media.Add(new MediaItem { Name = "Cielo_azul", Type = MediaType.Image, Category = "Fondos" });
        world.Media.Add(new MediaItem
        {
            Name = "Aviso", Type = MediaType.Video, Category = "Fondos", Behavior = MediaBehavior.Foreground,
        });
        for (var i = 0; i < LibraryMenus.BackgroundsPerTab + 5; i++)
            world.Media.Add(new MediaItem { Name = $"Anuncio {i:00}", Type = MediaType.Image, Category = "Anuncios" });
        world.Settings.Set("media.tab.anuncios.rule", new MediaTabRule(MediaTabMode.Foreground, false).ToSetting());
        var vm = world.Build();

        var choices = LibraryMenus.BibleBackground(vm)[^1];

        Assert.Equal("Elegir un fondo de la biblioteca", choices.Header);
        var tabs = choices.Rows!;
        Assert.Equal(["Anuncios", "Fondos"], tabs.Select(t => t.Header).Order());
        var ads = tabs.Single(t => t.Header == "Anuncios");
        Assert.True(ads.OnTop && ads.IsName);
        // The tab is marked, so its media are not; and the list has a limit.
        Assert.Equal(LibraryMenus.BackgroundsPerTab, ads.Rows!.Count);
        Assert.All(ads.Rows!, r => Assert.False(r.OnTop));

        var backgrounds = tabs.Single(t => t.Header == "Fondos");
        Assert.False(backgrounds.OnTop);
        var sky = backgrounds.Rows!.Single(r => r.Header == "Cielo_azul");
        Assert.True(sky.IsName && !sky.OnTop);
        Assert.Same(vm.UseMediaAsBibleBackgroundCommand, sky.Command);
        Assert.Equal(loop.Id, Assert.IsType<MediaItem>(sky.CommandParameter).Id);
        Assert.True(backgrounds.Rows!.Single(r => r.Header == "Aviso").OnTop);
    }
}
