using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// The right click menus of the media bar (WPF's MediaTab_Loaded,
/// MediaMenu_Opened and MoveToTab_SubmenuOpened, before): both windows build
/// them from these rows.
/// </summary>
public sealed class MediaMenusTests
{
    private static string Headers(IReadOnlyList<MenuRow> rows) =>
        string.Join(" | ", rows.Select(r => r.Kind == MenuRowKind.Separator ? "—" : r.Header));

    // ── El menú de una pestaña ───────────────────────────────────

    [Fact]
    public void A_plain_tab_offers_to_become_a_presentation_and_to_be_silenced()
    {
        using var world = new ViewModelWorld();
        world.Media.Add(new MediaItem { Name = "Cielo", Type = MediaType.Image, Category = "Fondos" });
        var vm = world.Build();

        var rows = MediaMenus.Tab(vm, "Fondos");

        Assert.Equal(
            "📑 Usar como presentación y abrirla | — | Cambiar nombre… | Configurar… | 🔇 Silenciar la pestaña"
            + " | 📡 Sacar en la transmisión | — | Eliminar…",
            Headers(rows));
        var items = rows.Where(r => r.Kind == MenuRowKind.Item).ToList();
        Assert.Equal(
            [vm.OpenPresentationTabCommand, vm.RenameMediaTabCommand, vm.ConfigureMediaTabCommand,
             vm.ToggleMediaTabMuteCommand, vm.ToggleMediaTabStreamCommand, vm.DeleteMediaTabCommand],
            items.Select(r => r.Command));
        Assert.All(items, r => Assert.Equal("Fondos", r.CommandParameter));
    }

    [Fact]
    public void A_presentation_tab_opens_and_can_go_to_the_playlist_and_a_silenced_one_offers_its_sound_back()
    {
        using var world = new ViewModelWorld();
        world.Media.Add(new MediaItem { Name = "Página 1", Type = MediaType.Image, Category = "Charla" });
        world.Settings.Set("media.tab.charla.presentation", "1");
        world.Settings.Set("media.tab.charla.rule", new MediaTabRule(MediaTabMode.PerItem, false, Muted: true).ToSetting());
        var vm = world.Build();

        var rows = MediaMenus.Tab(vm, "Charla");

        Assert.Equal(
            "📑 Abrir como presentación | Agregar a la playlist como presentación | — | Cambiar nombre… | Configurar… | 🔊 Quitar el silencio"
            + " | 📡 Sacar en la transmisión | — | Eliminar…",
            Headers(rows));
        Assert.Same(vm.AddPresentationToPlaylistCommand, rows[1].Command);
        Assert.Same(vm.ToggleMediaTabMuteCommand, rows[5].Command);
    }

    // ── El menú de una tarjeta ───────────────────────────────────

    [Fact]
    public void An_image_has_the_logo_the_properties_and_its_file()
    {
        using var world = new ViewModelWorld();
        var image = world.Media.Add(new MediaItem { Name = "Cielo", Type = MediaType.Image, Category = "Fondos", Path = "cielo.jpg" });
        world.Media.Add(new MediaItem { Name = "Mar", Type = MediaType.Image, Category = "Paisajes", Path = "mar.jpg" });
        var vm = world.Build();

        var rows = MediaMenus.Card(vm, vm.FindMedia(image.Id)!);

        Assert.Equal(
            "Agregar a la playlist | Usar como logo | Mover a la pestaña… | — | Propiedades (Inspector)… | Abrir ubicación del archivo | — | Quitar de la biblioteca",
            Headers(rows));
        Assert.Equal(
            [vm.AddMediaToPlaylistCommand, vm.UseMediaAsLogoCommand, null, vm.InspectMediaCommand,
             vm.OpenMediaLocationCommand, vm.DeleteMediaCommand],
            rows.Where(r => r.Kind == MenuRowKind.Item).Select(r => r.Command));
        Assert.Equal("Lo suma a la lista de logos para mostrarlo con F3. No cambia el logo que está en pantalla.", rows[1].ToolTip);
        Assert.All(rows.Where(r => r.Command is not null), r => Assert.Same(vm.FindMedia(image.Id), r.CommandParameter));
    }

    [Fact]
    public void Moving_offers_every_other_tab_and_moves_what_the_card_acts_on()
    {
        using var world = new ViewModelWorld();
        var image = world.Media.Add(new MediaItem { Name = "Cielo", Type = MediaType.Image, Category = "Fondos", Path = "cielo.jpg" });
        world.Media.Add(new MediaItem { Name = "Mar", Type = MediaType.Image, Category = "mis_fotos", Path = "mar.jpg" });
        var vm = world.Build();

        var move = MediaMenus.Card(vm, vm.FindMedia(image.Id)!).Single(r => r.Header == "Mover a la pestaña…");

        Assert.Equal(vm.MediaTabs.Where(t => t != "Fondos"), move.Rows!.Select(r => r.Header));
        Assert.All(move.Rows!, r => Assert.True(r.IsName));
        move.Rows!.Single(r => r.Header == "mis_fotos").Click!();
        Assert.Equal("mis_fotos", vm.FindMedia(image.Id)!.Category);
    }

    [Fact]
    public void With_no_other_tab_moving_says_so_dimmed()
    {
        using var world = new ViewModelWorld();
        var image = world.Media.Add(new MediaItem { Name = "Cielo", Type = MediaType.Image, Category = "Fondos", Path = "cielo.jpg" });
        var vm = world.Build();
        // The program always has a few tabs of its own; here only this one is left.
        foreach (var other in vm.MediaTabs.Where(t => t != "Fondos").ToList())
            vm.MediaTabs.Remove(other);

        var move = MediaMenus.Card(vm, vm.FindMedia(image.Id)!).Single(r => r.Header == "Mover a la pestaña…");

        var none = Assert.Single(move.Rows!);
        Assert.Equal("(no hay otras pestañas)", none.Header);
        Assert.False(none.IsEnabled);
    }

    [Fact]
    public void A_video_can_be_made_lighter_and_a_song_open_offers_to_be_its_background()
    {
        using var world = new ViewModelWorld();
        world.Songs.Save(new Song
        {
            Title = "Sublime_gracia",
            Sections = { new SongSection { Label = "Verso 1", Text = "Sublime gracia" } },
        });
        var video = world.Media.Add(new MediaItem { Name = "Olas", Type = MediaType.Video, Category = "Fondos", Path = "olas.mp4" });
        var vm = world.Build();
        vm.SelectedSong = vm.Songs.Single();

        var rows = MediaMenus.Card(vm, vm.FindMedia(video.Id)!);

        Assert.Equal(
            "Agregar a la playlist | Usar como logo | Usar como fondo de «Sublime_gracia» | Mover a la pestaña… | — | Propiedades (Inspector)… | Hacer una copia liviana… | Abrir ubicación del archivo | — | Quitar de la biblioteca",
            Headers(rows));
        var song = rows[2];
        Assert.True(song.IsName);
        Assert.Same(vm.UseMediaAsSongBackgroundCommand, song.Command);
        Assert.Same(vm.MakeLightCopyOfCommand, rows[6].Command);
    }

    [Fact]
    public void A_saved_web_page_keeps_only_what_makes_sense_for_it()
    {
        using var world = new ViewModelWorld();
        var page = world.Media.Add(new MediaItem { Name = "Anuncios", Type = MediaType.Web, Category = "Fondos", Path = "https://example.org" });
        var vm = world.Build();

        var rows = MediaMenus.Card(vm, vm.FindMedia(page.Id)!);

        Assert.Equal(
            "Agregar a la playlist | Mover a la pestaña… | Cambiar nombre… | — | Quitar de la biblioteca",
            Headers(rows));
        Assert.Same(vm.RenameMediaCommand, rows[2].Command);
    }

    [Fact]
    public void A_page_drawn_from_a_document_can_be_imported_again_and_is_never_a_logo()
    {
        using var world = new ViewModelWorld();
        var vm = world.Build();
        var folder = Path.Combine(PlatformServices.Paths.DataFolder, "documents", "abc");
        var page = world.Media.Add(new MediaItem
        {
            Name = "Página 1", Type = MediaType.Image, Category = "Fondos", Path = Path.Combine(folder, "page-001.png"),
        });
        vm = world.Build();

        var rows = MediaMenus.Card(vm, vm.FindMedia(page.Id)!);

        Assert.Equal(
            "Agregar a la playlist | Mover a la pestaña… | — | Propiedades (Inspector)… | Volver a importar en alta calidad… | Abrir ubicación del archivo | — | Quitar de la biblioteca",
            Headers(rows));
        Assert.Same(vm.ReimportDocumentPageCommand, rows[4].Command);
    }

    [Fact]
    public void With_the_Bible_tab_open_it_offers_the_Bible_background_and_then_to_take_it_away()
    {
        using var world = new ViewModelWorld();
        var sky = world.Media.Add(new MediaItem { Name = "Cielo", Type = MediaType.Image, Category = "Fondos", Path = "cielo.jpg" });
        var sea = world.Media.Add(new MediaItem { Name = "Mar_azul", Type = MediaType.Image, Category = "Fondos", Path = "mar.jpg" });
        var vm = world.Build();
        vm.IsBibleTabActive = true;

        var before = MediaMenus.Card(vm, vm.FindMedia(sky.Id)!);
        Assert.Equal(
            "Agregar a la playlist | Usar como logo | Usar como fondo de la Biblia | Mover a la pestaña… | — | Propiedades (Inspector)… | Abrir ubicación del archivo | — | Quitar de la biblioteca",
            Headers(before));
        Assert.Equal("Se pone solo cada vez que proyectes un versículo después de otra cosa.", before[2].ToolTip);

        vm.UseMediaAsBibleBackgroundCommand.Execute(vm.FindMedia(sea.Id));
        var other = MediaMenus.Card(vm, vm.FindMedia(sky.Id)!);
        Assert.Equal("Reemplaza a «Mar_azul». Se pone solo cada vez que proyectes un versículo después de otra cosa.", other[2].ToolTip);
        var remove = other.Single(r => r.Header.StartsWith("Quitar el fondo de la Biblia", StringComparison.Ordinal));
        Assert.Equal("Quitar el fondo de la Biblia («Mar_azul»)", remove.Header);
        Assert.True(remove.IsName);
        Assert.Same(vm.RemoveBibleBackgroundCommand, remove.Command);

        // On the one that already is, «Quitar» takes the place of «Usar».
        var same = MediaMenus.Card(vm, vm.FindMedia(sea.Id)!);
        Assert.DoesNotContain(same, r => r.Header == "Usar como fondo de la Biblia");
    }

    [Fact]
    public void With_several_picked_the_words_say_how_many_and_the_one_card_rows_go()
    {
        using var world = new ViewModelWorld();
        var one = world.Media.Add(new MediaItem { Name = "Cielo", Type = MediaType.Image, Category = "Fondos", Path = "cielo.jpg" });
        var two = world.Media.Add(new MediaItem { Name = "Mar", Type = MediaType.Image, Category = "Fondos", Path = "mar.jpg" });
        var three = world.Media.Add(new MediaItem { Name = "Olas", Type = MediaType.Video, Category = "Fondos", Path = "olas.mp4" });
        var vm = world.Build();
        vm.SelectMediaIn([vm.FindMedia(one.Id)!, vm.FindMedia(two.Id)!, vm.FindMedia(three.Id)!], additive: false);

        var rows = MediaMenus.Card(vm, vm.FindMedia(one.Id)!);

        Assert.Equal(
            "Agregar a la playlist (3) | Mover a la pestaña… (3) | — | Propiedades (Inspector)… | Abrir ubicación del archivo | — | Quitar de la biblioteca (3)",
            Headers(rows));
    }

    [Fact]
    public void A_YouTube_video_can_be_downloaded_only_where_yt_dlp_exists()
    {
        using var world = new ViewModelWorld();
        var clip = world.Media.Add(new MediaItem { Name = "Clip", Type = MediaType.YouTube, Category = "Fondos", YouTubeId = "abc123def45" });

        var windows = world.Build();
        var rows = MediaMenus.Card(windows, windows.FindMedia(clip.Id)!).ToList();
        var download = rows.Single(r => r.Header == "Descargar para uso local");
        Assert.Same(windows.DownloadYouTubeCommand, download.Command);
        Assert.Equal("Guarda el video en la computadora para no depender de internet durante la reunión", download.ToolTip);
        Assert.Equal(MenuRowKind.Separator, rows[rows.IndexOf(download) - 1].Kind);

        var withoutYtDlp = world.Build(new AllFeatures(Feature.YouTubeTools));
        Assert.DoesNotContain(MediaMenus.Card(withoutYtDlp, withoutYtDlp.FindMedia(clip.Id)!), r => r.Header == "Descargar para uso local");
    }

    // ── Las teclas de la barra ───────────────────────────────────

    [Fact]
    public void Select_all_picks_every_card_of_the_tab()
    {
        using var world = new ViewModelWorld();
        world.Media.Add(new MediaItem { Name = "Cielo", Type = MediaType.Image, Category = "Fondos", Path = "cielo.jpg" });
        world.Media.Add(new MediaItem { Name = "Mar", Type = MediaType.Image, Category = "Fondos", Path = "mar.jpg" });
        var vm = world.Build();

        Assert.True(MediaBarKeys.Takes(vm, MediaBarKey.SelectAll));
        Assert.True(MediaBarKeys.Press(vm, MediaBarKey.SelectAll));

        Assert.Equal(2, vm.MediaSelection.Count);
    }

    [Fact]
    public void Escape_lets_go_of_several_but_leaves_a_lone_card_to_the_window()
    {
        using var world = new ViewModelWorld();
        var one = world.Media.Add(new MediaItem { Name = "Cielo", Type = MediaType.Image, Category = "Fondos", Path = "cielo.jpg" });
        world.Media.Add(new MediaItem { Name = "Mar", Type = MediaType.Image, Category = "Fondos", Path = "mar.jpg" });
        var vm = world.Build();

        vm.SelectMediaIn([vm.FindMedia(one.Id)!], additive: false);
        Assert.False(MediaBarKeys.Takes(vm, MediaBarKey.Escape));
        Assert.False(MediaBarKeys.Press(vm, MediaBarKey.Escape));
        Assert.Equal(1, vm.MediaSelection.Count);

        vm.SelectAllMedia();
        Assert.True(MediaBarKeys.Press(vm, MediaBarKey.Escape));
        Assert.Equal(0, vm.MediaSelection.Count);
    }

    [Fact]
    public void Delete_does_nothing_with_nothing_picked()
    {
        using var world = new ViewModelWorld();
        world.Media.Add(new MediaItem { Name = "Cielo", Type = MediaType.Image, Category = "Fondos", Path = "cielo.jpg" });
        var vm = world.Build();

        Assert.False(MediaBarKeys.Takes(vm, MediaBarKey.Delete));
        Assert.False(MediaBarKeys.Press(vm, MediaBarKey.Delete));
        Assert.Single(vm.MediaItems);
    }

    [Fact]
    public void Delete_takes_the_picked_ones_away_once_asked()
    {
        using var world = new ViewModelWorld();
        var one = world.Media.Add(new MediaItem { Name = "Cielo", Type = MediaType.Image, Category = "Fondos", Path = "cielo.jpg" });
        world.Media.Add(new MediaItem { Name = "Mar", Type = MediaType.Image, Category = "Fondos", Path = "mar.jpg" });
        var vm = world.Build();
        vm.SelectMediaIn([vm.FindMedia(one.Id)!], additive: false);

        Assert.True(MediaBarKeys.Takes(vm, MediaBarKey.Delete));
        Assert.True(MediaBarKeys.Press(vm, MediaBarKey.Delete));
    }
}
