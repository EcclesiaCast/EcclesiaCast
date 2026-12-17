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
            Row(marked ? "📑 Abrir como presentación" : "📑 Usar como presentación y abrirla", vm.OpenPresentationTabCommand),
        };
        if (marked)
            rows.Add(Row("Agregar a la playlist como presentación", vm.AddPresentationToPlaylistCommand));

        rows.Add(MenuRow.Separator);
        rows.Add(Row("Cambiar nombre…", vm.RenameMediaTabCommand));
        rows.Add(Row("Configurar…", vm.ConfigureMediaTabCommand));
        rows.Add(Row(vm.IsMediaTabMuted(tab) ? "🔊 Quitar el silencio" : "🔇 Silenciar la pestaña", vm.ToggleMediaTabMuteCommand));
        rows.Add(Row(
            vm.IsStreamMediaTab(tab) ? Textos.Medios_Pestana_NoSacarEnTransmision : Textos.Medios_Pestana_SacarEnTransmision,
            vm.ToggleMediaTabStreamCommand));
        rows.Add(MenuRow.Separator);
        rows.Add(Row("Eliminar…", vm.DeleteMediaTabCommand));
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

        var rows = new List<MenuRow> { Row("Agregar a la playlist" + suffix, vm.AddMediaToPlaylistCommand) };

        // A page drawn from a PDF or presentation, or the video made from a
        // GIF, is deleted with its media, and the logo would be left pointing
        // at nothing.
        if (one && media.Type is MediaType.Image or MediaType.Video
            && !DocumentImporter.IsRenderedPage(media.Path) && !GifImporter.IsConverted(media.Path))
        {
            rows.Add(Row("Usar como logo", vm.UseMediaAsLogoCommand,
                vm.Keys("Lo suma a la lista de logos para mostrarlo con F3. No cambia el logo que está en pantalla.")));
        }

        if (!vm.IsBibleTabActive && one && vm.SongForBackground is { } song && isPicture)
        {
            rows.Add(Row($"Usar como fondo de «{song.Title}»", vm.UseMediaAsSongBackgroundCommand,
                "Cada vez que proyectes esa canción, este fondo se pone solo (le gana al «al azar por canción»).",
                isName: true));
        }

        // The Bible's, with its tab open (instead of the song's). Not on the
        // one that already is: there «Quitar» takes its place.
        if (vm.IsBibleTabActive && one && isPicture && vm.BibleBackgroundMedia?.Id != media.Id)
        {
            rows.Add(Row("Usar como fondo de la Biblia", vm.UseMediaAsBibleBackgroundCommand,
                vm.BibleBackgroundMedia is { } previous
                    ? $"Reemplaza a «{previous.Name}». Se pone solo cada vez que proyectes un versículo después de otra cosa."
                    : "Se pone solo cada vez que proyectes un versículo después de otra cosa."));
        }

        if (vm.IsBibleTabActive && vm.BibleBackgroundMedia is { } bible)
        {
            rows.Add(new MenuRow(MenuRowKind.Item, $"Quitar el fondo de la Biblia («{bible.Name}»)",
                Command: vm.RemoveBibleBackgroundCommand, IsName: true));
        }

        rows.Add(new MenuRow(MenuRowKind.Item, "Mover a la pestaña…" + suffix, Rows: MoveTo(vm, media)));

        // A saved web page has no Propiedades: its name is changed from here.
        if (isWeb && one)
            rows.Add(Row("Cambiar nombre…", vm.RenameMediaCommand));

        // Without yt-dlp (the Mac, until batch 24b) there is nothing to download with.
        if (media.IsYouTube && vm.HasYouTubeTools)
        {
            rows.Add(MenuRow.Separator);
            rows.Add(Row("Descargar para uso local", vm.DownloadYouTubeCommand,
                "Guarda el video en la computadora para no depender de internet durante la reunión"));
        }

        if (!isWeb)
        {
            rows.Add(MenuRow.Separator);
            rows.Add(Row("Propiedades (Inspector)…", vm.InspectMediaCommand));
        }

        // Only a video file (a YouTube one has nothing to lighten).
        if (media.Type == MediaType.Video)
        {
            rows.Add(Row("Hacer una copia liviana…", vm.MakeLightCopyOfCommand,
                "Para un video de 4K o de 50 cuadros o más que anda a los saltos: se hace una copia más liviana para proyectar. El original queda donde está y la biblioteca guarda los dos."));
        }

        // Only a page the program drew from a PDF or a presentation.
        if (!isWeb && DocumentImporter.IsRenderedPage(media.Path))
        {
            rows.Add(Row("Volver a importar en alta calidad…", vm.ReimportDocumentPageCommand,
                "Dibuja de nuevo todas las páginas de este documento al doble de tamaño, para que no se pixelen con zoom."));
        }

        if (!isWeb)
            rows.Add(Row("Abrir ubicación del archivo", vm.OpenMediaLocationCommand));

        rows.Add(MenuRow.Separator);
        rows.Add(Row("Quitar de la biblioteca" + suffix, vm.DeleteMediaCommand));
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
            Row("Reproducir ahora", vm.PlayAudioCommand),
            Row("Reproducir en bucle sólo este", vm.PlayAudioLoopingCommand),
        };
        if (track.IsYouTube)
        {
            rows.Add(MenuRow.Separator);
            if (vm.HasYouTubeTools)
            {
                rows.Add(Row("Guardar para usar sin internet", vm.SaveAudioItemCommand,
                    "Baja el audio a la computadora: queda en su mismo lugar de la lista y funciona sin internet."));
            }

            rows.Add(Row("Copiar el link de YouTube", vm.CopyAudioLinkCommand));
        }
        else
        {
            rows.Add(Row("Mostrar en la carpeta", vm.ShowAudioInFolderCommand));
        }

        rows.Add(MenuRow.Separator);
        rows.Add(Row("Subir", vm.MoveAudioItemUpCommand));
        rows.Add(Row("Bajar", vm.MoveAudioItemDownCommand));
        rows.Add(MenuRow.Separator);
        rows.Add(Row("Eliminar de la lista", vm.RemoveAudioItemCommand));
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
            .Select(tab => new MenuRow(MenuRowKind.Item, tab,
                Click: () => vm.MoveMediaToTab(vm.MediaTargets(media), tab), IsName: true))
            .ToList();

        if (rows.Count == 0)
            rows.Add(new MenuRow(MenuRowKind.Item, "(no hay otras pestañas)", IsEnabled: false));
        return rows;
    }
}
