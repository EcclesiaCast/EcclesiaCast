using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The right click menus of the media bar, as rows (see <see cref="MenuRow"/>):
/// the one of a tab and the one of a card. What each shows depends on how
/// things are when it opens, so both windows ask for the rows then and build
/// their menu from them (WPF's MediaTab_Loaded and MediaMenu_Opened, before).
/// </summary>
public static class MediaMenus
{
    /// <summary>
    /// The menu of a tab. A tab marked as a presentation just opens, and can go
    /// to the playlist as one; any other is marked by the same click. The sound
    /// row says what it will do now.
    /// </summary>
    public static IReadOnlyList<MenuRow> Tab(MainViewModel vm, string tab)
    {
        MenuRow Row(string header, System.Windows.Input.ICommand command) =>
            new(MenuRowKind.Item, header, Command: command, CommandParameter: tab);

        var marked = vm.IsPresentationTab(tab);
        var rows = new List<MenuRow>
        {
            Row(marked ? Textos.Medios_Menu_AbrirPresentacion : Textos.Medios_Menu_UsarPresentacion, vm.OpenPresentationTabCommand),
        };
        if (marked)
            rows.Add(Row(Textos.Medios_Menu_PlaylistPresentacion, vm.AddPresentationToPlaylistCommand));

        rows.Add(MenuRow.Separator);
        rows.Add(Row(Textos.Medios_Menu_CambiarNombre, vm.RenameMediaTabCommand));
        rows.Add(Row(Textos.Medios_Menu_Configurar, vm.ConfigureMediaTabCommand));
        rows.Add(Row(vm.IsMediaTabMuted(tab) ? Textos.Medios_Menu_QuitarSilencio : Textos.Medios_Menu_Silenciar, vm.ToggleMediaTabMuteCommand));
        rows.Add(Row(
            vm.IsStreamMediaTab(tab) ? Textos.Medios_Pestana_NoSacarEnTransmision : Textos.Medios_Pestana_SacarEnTransmision,
            vm.ToggleMediaTabStreamCommand));
        rows.Add(MenuRow.Separator);
        rows.Add(Row(Textos.Medios_Menu_EliminarPestana, vm.DeleteMediaTabCommand));
        return rows;
    }

    /// <summary>
    /// The menu of a card. The words say how many cards it acts on (all the
    /// picked ones when this card is one of them: «(3)»); each row is there
    /// only where it makes sense for this media.
    /// </summary>
    public static IReadOnlyList<MenuRow> Card(MainViewModel vm, MediaItem media)
    {
        MenuRow Row(string header, System.Windows.Input.ICommand command, string? tip = null, bool isName = false) =>
            new(MenuRowKind.Item, header, Command: command, CommandParameter: media, ToolTip: tip, IsName: isName);

        var count = vm.MediaTargets(media).Count;
        var suffix = count > 1 ? $" ({count})" : string.Empty;
        var one = count == 1;

        // A saved web page (or window) has no file and no framing: only what
        // makes sense for it stays (rename, move, playlist, remove).
        var isWeb = media.IsWeb || media.IsWindow;
        var isPicture = media.Type is MediaType.Image or MediaType.Video or MediaType.YouTube;

        var rows = new List<MenuRow> { Row(Textos.Medios_Menu_AgregarPlaylist + suffix, vm.AddMediaToPlaylistCommand) };

        // A page drawn from a PDF or presentation, or the video made from a
        // GIF, is deleted with its media, and the logo would be left pointing
        // at nothing.
        if (one && media.Type is MediaType.Image or MediaType.Video
            && !DocumentImporter.IsRenderedPage(media.Path) && !GifImporter.IsConverted(media.Path))
        {
            rows.Add(Row(Textos.Medios_Menu_UsarComoLogo, vm.UseMediaAsLogoCommand,
                vm.Keys(Textos.Medios_Menu_UsarComoLogoAyuda)));
        }

        if (!vm.IsBibleTabActive && one && vm.SongForBackground is { } song && isPicture)
        {
            rows.Add(Row(string.Format(Textos.Medios_Menu_FondoDeCancion, song.Title), vm.UseMediaAsSongBackgroundCommand,
                Textos.Medios_Menu_FondoDeCancionAyuda,
                isName: true));
        }

        // The Bible's, with its tab open (instead of the song's). Not on the
        // one that already is: there «Quitar» takes its place.
        if (vm.IsBibleTabActive && one && isPicture && vm.BibleBackgroundMedia?.Id != media.Id)
        {
            rows.Add(Row(Textos.Medios_Menu_FondoBiblia, vm.UseMediaAsBibleBackgroundCommand,
                vm.BibleBackgroundMedia is { } previous
                    ? string.Format(Textos.Medios_Menu_FondoBibliaReemplaza, previous.Name)
                    : Textos.Medios_Menu_FondoBibliaAyuda));
        }

        if (vm.IsBibleTabActive && vm.BibleBackgroundMedia is { } bible)
        {
            rows.Add(new MenuRow(MenuRowKind.Item, string.Format(Textos.Medios_Menu_QuitarFondoBiblia, bible.Name),
                Command: vm.RemoveBibleBackgroundCommand, IsName: true));
        }

        rows.Add(new MenuRow(MenuRowKind.Item, Textos.Medios_Menu_MoverAPestana + suffix, Rows: MoveTo(vm, media)));

        // A saved web page has no Propiedades: its name is changed from here.
        if (isWeb && one)
            rows.Add(Row(Textos.Medios_Menu_CambiarNombre, vm.RenameMediaCommand));

        // Without yt-dlp (the Mac, until batch 24b) there is nothing to download with.
        if (media.IsYouTube && vm.HasYouTubeTools)
        {
            rows.Add(MenuRow.Separator);
            rows.Add(Row(Textos.Medios_Menu_DescargarLocal, vm.DownloadYouTubeCommand,
                Textos.Medios_Menu_DescargarAyuda));
        }

        if (!isWeb)
        {
            rows.Add(MenuRow.Separator);
            rows.Add(Row(Textos.Medios_Menu_Propiedades, vm.InspectMediaCommand));
        }

        // Only a video file (a YouTube one has nothing to lighten).
        if (media.Type == MediaType.Video)
        {
            rows.Add(Row(Textos.Medios_Menu_CopiaLiviana, vm.MakeLightCopyOfCommand,
                Textos.Medios_Menu_CopiaLivianaAyuda));
        }

        // Only a page the program drew from a PDF or a presentation.
        if (!isWeb && DocumentImporter.IsRenderedPage(media.Path))
        {
            rows.Add(Row(Textos.Medios_Menu_Reimportar, vm.ReimportDocumentPageCommand,
                Textos.Medios_Menu_ReimportarAyuda));
        }

        if (!isWeb)
            rows.Add(Row(Textos.Medios_Menu_AbrirUbicacion, vm.OpenMediaLocationCommand));

        rows.Add(MenuRow.Separator);
        rows.Add(Row(Textos.Medios_Quitar_Titulo + suffix, vm.DeleteMediaCommand));
        return rows;
    }

    /// <summary>
    /// The menu of an audio of the Music tab (WPF's menu of each row, before).
    /// What comes from YouTube can be saved, where yt-dlp is there, and its
    /// link copied; a file can be shown in its folder.
    /// </summary>
    public static IReadOnlyList<MenuRow> Audio(MainViewModel vm, AudioTrackItem track)
    {
        MenuRow Row(string header, System.Windows.Input.ICommand command, string? tip = null) =>
            new(MenuRowKind.Item, header, Command: command, CommandParameter: track, ToolTip: tip);

        var rows = new List<MenuRow>
        {
            Row(Textos.Musica_Menu_ReproducirAhora, vm.PlayAudioCommand),
            Row(Textos.Musica_Menu_Bucle, vm.PlayAudioLoopingCommand),
        };
        if (track.IsYouTube)
        {
            rows.Add(MenuRow.Separator);
            if (vm.HasYouTubeTools)
            {
                rows.Add(Row(Textos.Musica_Menu_GuardarSinInternet, vm.SaveAudioItemCommand,
                    Textos.Musica_Menu_GuardarAyuda));
            }

            rows.Add(Row(Textos.Musica_Menu_CopiarLink, vm.CopyAudioLinkCommand));
        }
        else
        {
            rows.Add(Row(Textos.Musica_Menu_MostrarCarpeta, vm.ShowAudioInFolderCommand));
        }

        rows.Add(MenuRow.Separator);
        rows.Add(Row(Textos.Placas_Menu_Subir, vm.MoveAudioItemUpCommand));
        rows.Add(Row(Textos.Placas_Menu_Bajar, vm.MoveAudioItemDownCommand));
        rows.Add(MenuRow.Separator);
        rows.Add(Row(Textos.Musica_Menu_EliminarLista, vm.RemoveAudioItemCommand));
        return rows;
    }

    /// <summary>
    /// «Mover a la pestaña…»: every tab but the one the media is in, each moving
    /// what the card acts on; a dimmed row when there is no other.
    /// </summary>
    private static IReadOnlyList<MenuRow> MoveTo(MainViewModel vm, MediaItem media)
    {
        var rows = vm.MediaTabs
            .Where(t => !string.Equals(t, media.Category, StringComparison.OrdinalIgnoreCase))
            .Select(tab => new MenuRow(MenuRowKind.Item, FactoryNames.Name(FactoryKind.MediaTab, tab),
                Click: () => vm.MoveMediaToTab(vm.MediaTargets(media), tab), IsName: true))
            .ToList();

        if (rows.Count == 0)
            rows.Add(new MenuRow(MenuRowKind.Item, Textos.Medios_Menu_SinPestanas, IsEnabled: false));
        return rows;
    }
}
