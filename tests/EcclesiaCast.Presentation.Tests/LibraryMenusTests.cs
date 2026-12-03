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
            ["Crear desde cero", "", "Buscar en internet…", "", "Traer de otro programa…", "Importar archivo (.txt, .pro)…"],
            rows.Select(r => r.Header));
        Assert.Equal([1, 3], rows.Select((r, i) => (r.Kind, i)).Where(r => r.Kind == MenuRowKind.Separator).Select(r => r.i));
        var items = rows.Where(r => r.Kind == MenuRowKind.Item).ToList();
        Assert.Equal(
            [vm.NewSongCommand, vm.SearchSongsOnlineCommand, vm.ImportFromOtherProgramCommand, vm.ImportSongsCommand],
            items.Select(r => r.Command));
        Assert.Equal(
            ["Una canción nueva en blanco, para escribir la letra",
             "Por nombre, artista o una frase de la letra, en musica.com y lrclib.net",
             "ProPresenter o EasyWorship: busca solo dónde están instaladas sus bibliotecas y las trae enteras",
             "Elegir archivos sueltos de texto o de ProPresenter"],
            items.Select(r => r.ToolTip));
        Assert.All(items, r => Assert.True(r.IsEnabled && !r.Checkable));
    }
}
